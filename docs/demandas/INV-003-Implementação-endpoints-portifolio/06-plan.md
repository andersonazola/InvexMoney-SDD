# INV-003 · Plano técnico

> Plano técnico elaborado pelo **Tech Lead** para a demanda **INV-003 — Backend da Tela de Portfólio**.  
> **Fontes:** [INV-003-Historia-de-Usuario.pdf](./INV-003-Historia-de-Usuario.pdf), [01-entendimento.md](./01-entendimento.md), [02-historia-rica.md](./02-historia-rica.md), [03-criterios-de-aceite.md](./03-criterios-de-aceite.md), [04-exploracao-repositorio.md](./04-exploracao-repositorio.md), [05-analise-de-impacto.md](./05-analise-de-impacto.md), `AGENTS.md` e `docs/architecture.md`.  
> **Status:** **Aprovado** pelo solicitante em 16/12/2026 — execução progressiva em andamento (iniciando pela Etapa 1: `Invex.Domain`).

---

## 1. Decisões técnicas e padrões adotados

| Tema | Decisão adotada | Por quê / Alternativa descartada |
| --- | --- | --- |
| **Arquitetura e dependências** | Seguir estritamente `Api → Application → Domain / Repository / Services`, em `net8.0`, sem instalar novos pacotes NuGet nem criar novas camadas. | Preserva `AGENTS.md` e evita overengineering. `IMemoryCache` (`Program.cs` L43) e `TimeProvider` (`Program.cs` L24) já existem no container de DI. |
| **Testes automatizados** | Reutilizar o projeto **já existente** `tests/Invex.Application.Tests` (`xUnit 2.9.3`, `Moq 4.20.72`, `TempoFixoProvider`), que referencia `Invex.Application` (e transitivamente `Invex.Domain`). | Evita criar novo projeto sem aprovação explícita. *(Caso o solicitante deseje separar `Invex.Domain.Tests`, pode ser feito em ajuste simples.)* |
| **Persistência (EF Core + Dapper)** | Criar tabelas `TransacoesRendaVariavel` e `AplicacoesRendaFixa` via `IEntityTypeConfiguration` + EF Core Migration (`EstruturaPortifolio`); realizar leitura e escrita via **Dapper chamando Stored Procedures** (`sp_...`) versionadas na própria Migration EF Core (`CREATE OR ALTER PROCEDURE` / `DROP PROCEDURE IF EXISTS`). | Mantém 100% o padrão de `RelatorioRepository` e `UsuarioRepository` (decisão do solicitante em 17/12/2026) e garante que `dotnet ef database update` crie tabelas e procedures automaticamente em qualquer ambiente. |
| **Autenticação e anti-IDOR (`RN-01`)** | Todas as rotas em `PortifolioController` usam `[Authorize]`. O `usuarioId` é lido de `User.FindFirst(JwtRegisteredClaimNames.Sub)` (`"sub"`, pois `Program.cs` L65 define `MapInboundClaims = false`). Todas as queries filtram por `UsuarioId = @UsuarioId`. | Evita o bug clássico de buscar `ClaimTypes.NameIdentifier` (que viria nulo). Retornar `404` quando um ID não pertence ao usuário impede enumeração de registros de terceiros. |
| **Classificação de categoria B3 (`RN-11`)** | O payload de transação de Renda Variável recebe `categoria` (`Acao`, `Fii`, `Etf`; BDRs entram em `Acao`). | Na B3, Units (`TAEE11`), FIIs (`MXRF11`) e ETFs (`BOVA11`) terminam todos em `11`; inferir só por regex causaria classificação errada entre as 4 listas obrigatórias. |
| **Mapeamento de erros sem regressão (`CA-20`)** | Tratar exceções tipadas no `PortifolioController` (`ArgumentException` → `400`, `KeyNotFoundException` → `404`, `UnauthorizedAccessException` → `401`/`403`) com payload `{ "mensagem": "..." }`. | Não altera o pipeline global nem os códigos HTTP atuais de `UsuarioController`, `MercadoController` ou `RelatorioController`. |
| **Resiliência na Brapi e BCB (`RN-14`)** | Manter métodos legados de `IBrapiService` e `IBancoCentralService` intactos; adicionar consultas novas com cache em `IMemoryCache` (cotações atuais: 2 min; históricos Brapi e séries SGS BCB: 6 h), fatiamento automático de chamadas SGS > 10 anos e fallback individual de tickers na Brapi (compatível com plano gratuito e pago). | Garante funcionamento mesmo sob limites de plano/rate-limit da Brapi ou instabilidade do Banco Central, respondendo HTTP `200` com `possuiAvisoParcial: true` e preservando quantidade e preço médio/valor aplicado. |
| **Frontend (`InvexMoney-APP`)** | **Nenhuma alteração** nesta demanda (`RN-15`). | Escopo estrito de backend; preferência de ocultar/mostrar patrimônio ficará na US de interface. |

---

## 2. Fórmulas financeiras e regras de cálculo (referência para `dev-aspnet` e `qa`)

Todas as grandezas monetárias e quantidades utilizam `decimal` (nunca `float`/`double` para dinheiro). Nenhum cálculo considera corretagem, emolumentos, IR, IOF, come-cotas ou proventos (`RN-07`).

### 2.1 Renda Variável (preço médio ponderado e consistência cronológica — `RN-03`, `RN-04`, `RN-05`)
Para cada `Ticker` do usuário, ordenar todos os lançamentos por `(DataOperacao ASC, Id ASC)` e percorrer sequencialmente:
- **Compra:**
  - `custoAnterior = quantidadeAtual * precoMedioAtual`
  - `novaQuantidade = quantidadeAtual + quantidadeCompra`
  - `novoPrecoMedio = (custoAnterior + quantidadeCompra * precoUnitarioCompra) / novaQuantidade`
- **Venda:**
  - Validar `quantidadeVenda <= quantidadeAtual` (com tolerância de 6 casas decimais); se violar, lançar `ArgumentException` (`400 Bad Request`).
  - `novaQuantidade = quantidadeAtual - quantidadeVenda`
  - Se `novaQuantidade == 0`, `novoPrecoMedio = 0` (posição zerada; próxima compra reinicia o preço médio). Caso contrário, mantém `precoMedioAtual`.
- **Edição (`PUT`) e Exclusão (`DELETE`):** simular a lista resultante do ticker em memória antes de persistir; só confirmar no banco se o saldo nunca ficar negativo em nenhuma data (`CA-07`).
- **Posição aberta:** apenas tickers com `quantidadeAtual > 0` entram em `Resumo`, `Distribuicao` e `MeusAtivos`. Tickers zerados continuam no histórico (`GET /Transacoes`) e na reconstrução de `Desempenho`.

### 2.2 Renda Fixa (rendimento automático via Banco Central — `RN-06`)
Para cada título com `ValorAplicado > 0`, definir `dataFimCalculo = Min(hojeBrasilia, DataVencimento, DataResgate ?? DateOnly.MaxValue)`:
- Se `dataFimCalculo <= DataAplicacao`: `saldoAtual = ValorAplicado`.
- Contagem de dias úteis (`du`): dias de segunda a sexta entre `DataAplicacao` (exclusivo) e `dataFimCalculo` (inclusivo).
- **`Prefixado` (taxa anual % a.a.):**
  $$\text{Saldo} = \text{ValorAplicado} \times \left(1 + \frac{\text{taxa}}{100}\right)^{du / 252}$$
- **`PercentualCdi` (série SGS `12`, CDI diário $r_i$ em % a.d.):**
  $$\text{Saldo} = \text{ValorAplicado} \times \prod_{i} \left(1 + \frac{r_i}{100} \times \frac{\text{taxaContratada}}{100}\right)$$
- **`PercentualSelic` (série SGS `11`, Selic diária $r_i$ em % a.d.):** mesma fórmula acima usando a série `11`.
- **`IpcaMaisTaxa` (série SGS `433`, IPCA mensal $m_j$ em % a.m. + taxa fixa anual % a.a.):**
  $$\text{Saldo} = \text{ValorAplicado} \times \left[\prod_{j} \left(1 + \frac{m_j}{100}\right)\right] \times \left(1 + \frac{\text{taxaContratada}}{100}\right)^{du / 252}$$
- **Falha no BCB (`RN-14`):** se a série necessária não estiver disponível, usar `saldoAtual = ValorAplicado`, marcar `cotacaoDisponivel = false` e registrar aviso parcial claro.
- **Título resgatado (`DataResgate != null`):** sai das posições abertas (`Resumo`, `Distribuicao`, `MeusAtivos`), permanecendo no histórico (`GET /RendaFixa`) e no cálculo de `Desempenho` até `DataResgate`.

### 2.3 Resumo patrimonial e Distribuição (`RN-08`, `RN-09`)
- `TotalInvestido = Σ(quantidade * precoMedio)` (RV abertas) `+ Σ(ValorAplicado)` (RF abertas).
- `PatrimonioAtual = Σ(saldoAtual)` de todas as posições abertas (para RV sem cotação Brapi no momento, usar `quantidade * precoMedio` como fallback de exibição e sinalizar `cotacaoDisponivel = false` + `possuiAvisoParcial = true`).
- `ResultadoValor = PatrimonioAtual - TotalInvestido`.
- `ResultadoPercentual = TotalInvestido > 0 ? Math.Round((ResultadoValor / TotalInvestido) * 100m, 2) : 0m`.
- **Distribuição:** retornar **todos** os ativos abertos ordenados por `saldoAtual DESC` (sem "Outros"); `percentual_i = Math.Round((saldoAtual_i / PatrimonioAtual) * 100m, 2)`. Se houver diferença de centésimos pelo arredondamento (ex.: `99,99%` ou `100,01%`) com `PatrimonioAtual > 0`, ajustar a diferença no ativo de maior saldo para totalizar exatamente `100,00%`.

### 2.4 Desempenho da carteira (`RN-10` — `DesdeInicio`, `1M`, `3M`, `6M`, `12M`)
- **Janela de datas:**
  - `1M`: últimos 30 dias; `3M`: últimos 90 dias; `6M`: últimos 180 dias; `12M`: últimos 365 dias; `DesdeInicio`: da data do primeiro lançamento (RV ou RF) até `hojeBrasilia`.
  - Se a data inicial do período for anterior ao primeiro lançamento do investidor, iniciar a série a partir da data do primeiro lançamento.
- **Valor diário da carteira ($V_t$):** reconstruir em cada dia útil $t$ da janela as quantidades de RV e títulos de RF ativos em $t$, valorizando RV pelo fechamento histórico da Brapi (usando último preço conhecido em caso de feriado/lacuna, ou preço médio em fallback com aviso parcial) e RF pela curva acumulada até $t$.
- **Retorno diário ajustado a aportes/resgates ($r_t$):** evita que um novo aporte pareça "lucro":
  $$r_t = \begin{cases} \dfrac{V_t - V_{t-1} - \text{FluxoLiquido}_t}{V_{t-1}} & \text{se } V_{t-1} > 0 \\ 0 & \text{caso contrário} \end{cases}$$
  onde $\text{FluxoLiquido}_t = \text{Compras/Aplicações em } t - \text{Vendas/Resgates em } t$.
- **Índice acumulado de retorno ($I_t$):** começa em `1.0` no primeiro dia da janela e evolui por $I_t = I_{t-1} \times (1 + r_t)$; o retorno acumulado em percentual é `(I_t - 1) * 100`.
- **Métricas da carteira inteira no período:**
  - **`MaiorAltaPercentual`:** maior retorno acumulado positivo atingido na janela (ou `0` se `< 2` pontos ou nunca superou `0`).
  - **`MaiorQuedaPercentual`:** maior queda (*drawdown* máximo em relação ao pico anterior de $I_t$, expressa como número negativo ou `0` se não houve queda; ex.: `-5,15%`).
  - **`VolatilidadePercentual`:** desvio padrão amostral dos retornos diários $r_t$ no período multiplicado por $\sqrt{252} \times 100$ (arredondado a 2 casas). Se houver `< 2` retornos diários, retorna `0` (nunca `NaN` nem divisão por zero).

---

## 3. Contratos HTTP e DTOs (referência de implementação)

Todos os endpoints ficam em `PortifolioController` (`[ApiController]`, `[Route("[controller]")]`, `[Authorize]`).

### 3.1 `GET /Portifolio/Resumo`
```json
{
  "carteiraVazia": false,
  "mensagemCarteiraVazia": null,
  "patrimonioAtual": 25087.60,
  "quantidadeAtivos": 5,
  "totalInvestido": 23942.00,
  "resultadoValor": 1145.60,
  "resultadoPercentual": 4.78,
  "possuiAvisoParcial": false,
  "avisos": [],
  "atualizadoEm": "2026-12-16T20:45:00Z"
}
```
- **Carteira vazia (`CA-18`):** HTTP `200`, `carteiraVazia: true`, `mensagemCarteiraVazia: "Você ainda não possui ativos cadastrados. Comece a registrar seus investimentos para acompanhar seu patrimônio."`, valores zerados, `avisos: []`.

### 3.2 `GET /Portifolio/Distribuicao`
```json
{
  "carteiraVazia": false,
  "patrimonioAtual": 25087.60,
  "itens": [
    {
      "identificador": "PETR4",
      "nome": "Petrobras PN",
      "categoria": "Acoes",
      "saldoAtual": 7684.00,
      "percentual": 30.63,
      "cotacaoDisponivel": true
    }
  ],
  "possuiAvisoParcial": false,
  "avisos": []
}
```

### 3.3 `GET /Portifolio/Desempenho?periodo=DesdeInicio`
- Valores aceitos para `periodo` (case-insensitive): `DesdeInicio`, `1M`, `3M`, `6M`, `12M` (padrão quando omitido: `DesdeInicio`). Qualquer outro valor retorna `400 Bad Request` (`CA-15`).
```json
{
  "carteiraVazia": false,
  "periodo": "DesdeInicio",
  "maiorAltaPercentual": 11.86,
  "maiorQuedaPercentual": -5.15,
  "volatilidadePercentual": 12.34,
  "serie": [
    { "data": "2026-11-17", "valorCarteira": 23942.00, "retornoAcumuladoPercentual": 0.00 },
    { "data": "2026-12-16", "valorCarteira": 25087.60, "retornoAcumuladoPercentual": 4.78 }
  ],
  "possuiAvisoParcial": false,
  "avisos": []
}
```

### 3.4 `GET /Portifolio/MeusAtivos?verTodos=false&categoria=`
- Retorna **sempre os 4 grupos na ordem fixa**: `Acoes` (inclui BDRs) → `Fiis` → `Etfs` → `RendaFixa` (`RN-11`).
- Com `verTodos=false` (padrão), cada grupo retorna no máximo **10 itens** ordenados por `saldoAtual DESC`, informando `totalItens` e `possuiMais` (`totalItens > 10`).
- Com `verTodos=true` (opcionalmente filtrando uma `categoria` específica: `Acoes`, `Fiis`, `Etfs` ou `RendaFixa`), retorna todos os itens sem o corte de 10 (`CA-17`). Categoria inválida retorna `400`.
```json
{
  "carteiraVazia": false,
  "grupos": [
    {
      "codigoGrupo": "Acoes",
      "tituloGrupo": "Ações",
      "totalItens": 12,
      "possuiMais": true,
      "itens": [
        {
          "identificador": "PETR4",
          "nome": "Petrobras PN",
          "quantidade": 200.0,
          "precoMedio": 35.80,
          "cotacaoAtual": 38.42,
          "saldoAtual": 7684.00,
          "resultadoValor": 524.00,
          "resultadoPercentual": 7.32,
          "cotacaoDisponivel": true,
          "avisoItem": null
        }
      ]
    },
    { "codigoGrupo": "Fiis", "tituloGrupo": "FIIs", "totalItens": 0, "possuiMais": false, "itens": [] },
    { "codigoGrupo": "Etfs", "tituloGrupo": "ETFs", "totalItens": 0, "possuiMais": false, "itens": [] },
    { "codigoGrupo": "RendaFixa", "tituloGrupo": "Renda Fixa", "totalItens": 0, "possuiMais": false, "itens": [] }
  ],
  "possuiAvisoParcial": false,
  "avisos": []
}
```

### 3.5 CRUD de Transações de Renda Variável (`/Portifolio/Transacoes`)
- `GET /Portifolio/Transacoes?ticker=&dataInicio=&dataFim=` → `200 OK` (`List<TransacaoRendaVariavelResponse>`)
- `POST /Portifolio/Transacoes` → `201 Created` (`TransacaoRendaVariavelResponse`)
- `PUT /Portifolio/Transacoes/{id}` → `200 OK` (`TransacaoRendaVariavelResponse`)
- `DELETE /Portifolio/Transacoes/{id}` → `204 No Content`

```json
// Request (POST / PUT)
{
  "ticker": "PETR4",
  "categoria": "Acao",
  "tipoOperacao": "Compra",
  "dataOperacao": "2026-10-15",
  "quantidade": 100.5,
  "precoUnitario": 35.80
}
```

### 3.6 CRUD de Aplicações de Renda Fixa (`/Portifolio/RendaFixa`)
- `GET /Portifolio/RendaFixa` → `200 OK` (`List<AplicacaoRendaFixaResponse>`)
- `POST /Portifolio/RendaFixa` → `201 Created` (`AplicacaoRendaFixaResponse`)
- `PUT /Portifolio/RendaFixa/{id}` → `200 OK` (`AplicacaoRendaFixaResponse`)
- `DELETE /Portifolio/RendaFixa/{id}` → `204 No Content`

```json
// Request (POST / PUT)
{
  "nomeTitulo": "CDB Banco Exemplo 110% CDI",
  "tipoAplicacao": "Cdb",
  "tipoIndexador": "PercentualCdi",
  "taxaContratada": 110.0,
  "valorAplicado": 5000.00,
  "dataAplicacao": "2026-06-01",
  "dataVencimento": "2028-06-01",
  "dataResgate": null,
  "valorResgatado": null
}
```

---

## 4. Passos ordenados de execução

| # | Passo | Arquivos principais | Responsável | Critério de pronto |
| --- | --- | --- | --- | --- |
| **1** | **Modelar `Invex.Domain` (entidades, enums e calculadoras puras):** criar enums (`TipoOperacao`, `CategoriaAtivo`, `TipoAplicacaoRendaFixa`, `TipoIndexadorRendaFixa`), entidades `TransacaoRendaVariavel` e `AplicacaoRendaFixa` (com validações de invariantes no construtor), atualizar `Posicao.cs` (colocando em `namespace Invex.Domain.Entidades` como modelo de posição consolidada em memória ou removendo o stub vazio sem namespace) e criar calculadoras puras (`CalculadoraPosicaoRendaVariavel`, `CalculadoraRendaFixa`, `CalculadoraDesempenhoCarteira`). | `src/Invex.Domain/Enums/*.cs`, `src/Invex.Domain/Entidades/TransacaoRendaVariavel.cs`, `AplicacaoRendaFixa.cs`, `Posicao.cs`, `src/Invex.Domain/Servicos/Calculadora*.cs` | `dev-aspnet` | `Invex.Domain` compila sem dependências externas; invariantes rejeitam quantidade `<= 0`, preço `<= 0`, data futura e vencimento inválido; calculadoras puras tratam decimal, posição zerada, recompra, vencimento e `< 2` dias sem `NaN`. |
| **2** | **Implementar persistência em `Invex.Repository` + Migration:** criar `TransacaoRendaVariavelConfiguration.cs` e `AplicacaoRendaFixaConfiguration.cs` (precisões `decimal(18,6)`/`(18,4)`/`(18,2)`, FKs para `Usuarios.UsuarioId`, índices compostos); registrar `DbSet`s e configurations em `InvexContext.cs`; gerar migration EF Core `EstruturaPortifolio`; criar `IPortifolioRepository` e `PortifolioRepository` (herdando `BaseRepository`) usando Dapper 100% parametrizado e sempre filtrando por `UsuarioId`. | `src/Invex.Repository/Configurations/TransacaoRendaVariavelConfiguration.cs`, `AplicacaoRendaFixaConfiguration.cs`, `Context/InvexContext.cs`, `Migrations/*_EstruturaPortifolio.cs`, `Interfaces/IPortifolioRepository.cs`, `PortifolioRepository.cs` | `dev-aspnet` | Migration gerada limpa (sem alterar `Usuarios` ou `Relatorio`); todas as queries Dapper parametrizadas e isoladas por `UsuarioId`; `dotnet build` verde. |
| **3** | **Estender clientes externos em `Invex.Services` (retrocompatível):** adicionar em `IBrapiService`/`BrapiService` a consulta de cotação atual por lista de tickers (com fallback individual se lote falhar) e consulta de série histórica por ticker + `range` (`1mo`, `3mo`, `6mo`, `1y`, `max`, `interval=1d`) com novos DTOs (`BrapiHistoricoItemResponse`, `BrapiCotacaoDetalheResponse`). Adicionar em `IBancoCentralService`/`BancoCentralService` o método `ObterRegistrosPorPeriodoAsync(int codigoSerie, DateOnly dataInicial, DateOnly dataFinal)` com fatiamento automático de janelas > 10 anos. **Não alterar** assinaturas nem comportamento dos métodos existentes. | `src/Invex.Services/Interfaces/IBrapiService.cs`, `BrapiService/BrapiService.cs`, `Interfaces/IBancoCentralService.cs`, `BancoCentralService/BancoCentralService.cs`, `Dtos/Response/Brapi*.cs` | `dev-aspnet` | Novos métodos compilam e tratam respostas vazias/erros sem quebrar `ObterAtivosAsync`, `ObterIndiceAsync`, `ObterUltimosValores` ou `ObterUltimosRegistrosAsync`. |
| **4** | **Implementar DTOs e casos de uso em `Invex.Application`:** criar DTOs Request/Response em `Dtos/Request/` e `Dtos/Response/`; criar `IPortifolioApplication` e `PortifolioApplication` orquestrando: (a) CRUD RV com validação de ticker B3 via Brapi e validação cronológica de saldo negativo; (b) CRUD RF; (c) `ObterResumoAsync`, `ObterDistribuicaoAsync`, `ObterDesempenhoAsync`, `ObterMeusAtivosAsync` (4 grupos fixos `Acoes`/`Fiis`/`Etfs`/`RendaFixa`, corte 10 + `verTodos`), usando `IMemoryCache`, `TimeProvider`, `ILogger<PortifolioApplication>`, estado vazio (`CA-18`) e aviso parcial em falhas externas (`CA-19`). | `src/Invex.Application/Dtos/Request/*Portifolio*.cs` / `*Transacao*.cs` / `*RendaFixa*.cs`, `Dtos/Response/*Portifolio*.cs`, `Interfaces/IPortifolioApplication.cs`, `PortifolioApplication.cs` | `dev-aspnet` | Todos os casos de uso implementados atendendo `RN-01` a `RN-15`; nenhuma entidade exposta fora da camada; `dotnet build` verde. |
| **5** | **Criar `PortifolioController` e registrar DI em `Invex.Api`:** criar `PortifolioController` fino com `[Authorize]`, método auxiliar privado lendo `JwtRegisteredClaimNames.Sub` (retornando `401` se ausente/inválida), expondo os 12 endpoints REST e traduzindo `ArgumentException` (`400`), `KeyNotFoundException` (`404`) e `UnauthorizedAccessException` (`403`). Registrar `IPortifolioRepository` e `IPortifolioApplication` em `Program.cs`. Não alterar controllers existentes. | `src/Invex.Api/Controllers/PortifolioController.cs`, `src/Invex.Api/Program.cs` | `dev-aspnet` | Swagger exibe os 12 endpoints documentados; rotas legadas intactas; `dotnet build InvexMoney-API/InvexMoney.sln` sem erros nem warnings críticos. |
| **6** | **Escrever testes unitários automatizados (`xUnit + Moq`):** adicionar em `tests/Invex.Application.Tests/` suítes cobrindo cálculos de RV (decimal, PM ponderado, venda parcial/total, recompra, bloqueio cronológico em edição/exclusão), cálculos de RF (Prefixado, % CDI, % Selic, IPCA + taxa, título vencido/resgatado), KPIs, distribuição 100% sem "Outros", desempenho nos 5 períodos + período inválido + 1 dia sem `NaN`, 4 listas na ordem + corte de 10 + `verTodos`, isolamento por usuário, carteira vazia e aviso parcial em falha de Brapi/BCB. | `tests/Invex.Application.Tests/PortifolioCalculosTests.cs`, `PortifolioLancamentosTests.cs`, `PortifolioConsultasTests.cs` | `qa` | `dotnet test InvexMoney-API/InvexMoney.sln` passa 100% (novos testes + testes existentes de `MercadoApplicationTests` e `RelatorioApplicationTests`). |
| **7** | **Revisão de bugs read-only (`git diff`):** auditar toda a implementação focando em `async/await`, concorrência de cache, parametrização Dapper/SQL, precisão decimal, vazamento de dados entre usuários (IDOR), tratamento de erros externos e não regressão. | *(somente leitura — sem edição de código)* | `debugger` | Relatório de revisão sem bugs bloqueantes em aberto (eventuais correções voltam para `dev-aspnet` e retestam em `qa`). |
| **8** | **Validação funcional, evidências e governança:** aplicar migration no SQL Server (`dotnet ef database update`), exercitar endpoints reais via Swagger/HTTP cobrindo `CA-01` a `CA-20` (incluindo `401`, IDOR, carteira vazia e falha simulada), salvar evidências em `docs/demandas/INV-003-Implementação-endpoints-portifolio/evidencias/`, registrar `08-validacao.md` / `09-review-e-testes.md` e alinhar `docs/product.md` / `AGENTS.md` quanto a Renda Fixa e projeto de testes. | `docs/demandas/INV-003-.../evidencias/*`, `08-validacao.md`, `09-review-e-testes.md`, `docs/product.md`, `AGENTS.md` | `qa` / `Tech Lead` | Todos os 20 CAs evidenciados; `dotnet build` e `dotnet test` verdes; zero regressão em Login, Cadastro e Mercado; pronto para entrega. |

---

## 5. Matriz de rastreabilidade (Critérios de Aceite → Etapas e Verificação)

| Critério | Tema | Etapas | Verificação principal |
| --- | --- | --- | --- |
| `CA-01` | Acesso sem JWT / expirado → `401` | 5, 8 | Chamada HTTP sem Bearer / token expirado (Swagger/curl) |
| `CA-02` | Isolamento entre Investidor A e B (anti-IDOR) | 2, 4, 5, 6, 8 | Teste unitário (filtro por `usuarioId` + `404`) + teste HTTP com 2 usuários |
| `CA-03` | Compra RV válida (inclusive decimal `10,5`) | 1, 2, 4, 5, 6, 8 | Teste unitário + `POST /Portifolio/Transacoes` (`201`) |
| `CA-04` | Nova compra recalcula preço médio ponderado | 1, 4, 6, 8 | Teste unitário determinístico + conferência em `GET /MeusAtivos` |
| `CA-05` | Venda parcial mantém PM; venda total zera posição | 1, 4, 6, 8 | Teste unitário (inclusive recompra posterior) + teste HTTP |
| `CA-06` | Validações RV (`<= 0`, venda > saldo, data futura, ticker inválido → `400`) | 1, 4, 5, 6, 8 | Testes unitários + chamadas HTTP retornando `400` |
| `CA-07` | Edição/exclusão RV com consistência cronológica | 1, 2, 4, 5, 6, 8 | Testes unitários (cenário válido e cenário que geraria saldo negativo → `400`) |
| `CA-08` | Listagem do histórico de transações | 2, 4, 5, 6, 8 | Teste unitário + `GET /Portifolio/Transacoes` |
| `CA-09` | Cadastro RF + rendimento automático via BCB | 1, 2, 3, 4, 5, 6, 8 | Testes unitários (Prefixado, % CDI, % Selic, IPCA + taxa) + teste HTTP |
| `CA-10` | Edição/exclusão/resgate RF atualiza carteira | 1, 2, 4, 5, 6, 8 | Teste unitário + `PUT`/`DELETE /Portifolio/RendaFixa/{id}` |
| `CA-11` | Validações RF (`<= 0`, data futura, vencimento anterior → `400`) | 1, 4, 5, 6, 8 | Testes unitários + chamadas HTTP retornando `400` |
| `CA-12` | Resumo patrimonial (KPIs coerentes, sem taxas/impostos/proventos) | 4, 5, 6, 8 | Teste unitário + `GET /Portifolio/Resumo` |
| `CA-13` | Distribuição 100% com todos os ativos (sem "Outros") | 4, 5, 6, 8 | Teste unitário (> 10 ativos somando `100,00%`) + `GET /Portifolio/Distribuicao` |
| `CA-14` | Desempenho nos 5 períodos + Maior alta, Maior queda e Volatilidade | 1, 3, 4, 5, 6, 8 | Testes unitários (5 períodos + 1 dia sem `NaN`) + `GET /Portifolio/Desempenho` |
| `CA-15` | Período inválido → `400` | 4, 5, 6, 8 | Teste unitário + `GET /Portifolio/Desempenho?periodo=2A` (`400`) |
| `CA-16` | "Meus ativos": 4 listas fixas (`Ações`+BDRs, `FIIs`, `ETFs`, `Renda Fixa`), máx. 10 | 4, 5, 6, 8 | Teste unitário (12 ações + BDR + FII + ETF + RF) + `GET /Portifolio/MeusAtivos` |
| `CA-17` | Expansão "Ver todos" retorna lista completa sem corte de 10 | 4, 5, 6, 8 | Teste unitário + `GET /Portifolio/MeusAtivos?verTodos=true&categoria=Acoes` |
| `CA-18` | Carteira vazia → `200` com totais zerados e flag `carteiraVazia: true` | 4, 5, 6, 8 | Teste unitário + teste HTTP com usuário recém-cadastrado |
| `CA-19` | Falha Brapi/BCB → `200` com `possuiAvisoParcial: true` preservando dados salvos | 3, 4, 5, 6, 8 | Testes unitários mocando exceção em Brapi e BCB + simulação controlada |
| `CA-20` | Não regressão em Login, Cadastro e Mercado | 3, 5, 6, 8 | `MercadoApplicationTests` + `RelatorioApplicationTests` + smoke test HTTP |

---

## 6. Estratégia de testes

### 6.1 Testes unitários automatizados (`tests/Invex.Application.Tests` — `xUnit + Moq`)
Reaproveitando `TempoFixoProvider` (`TimeProvider` fixo), `MemoryCache` e `NullLogger<T>`:
1. **`PortifolioCalculosTests.cs`:**
   - Preço médio ponderado com múltiplas compras e quantidades fracionárias (`10,5` + `4,25`).
   - Venda parcial preservando preço médio; venda total zerando posição; recompra posterior reiniciando preço médio.
   - Bloqueio cronológico ao inserir venda > saldo ou editar/excluir compra anterior a uma venda.
   - Renda Fixa: `Prefixado`, `% CDI` (série `12`), `% Selic` (série `11`), `IPCA + taxa` (série `433`), título vencido (trava na data de vencimento) e título resgatado.
   - Volatilidade, Maior alta e Maior queda com série normal, série com aportes intermediários (sem falso pico de rentabilidade) e série com apenas 1 dia (`0`, sem `NaN`).
   - Distribuição somando exatamente `100,00%` mesmo com dízimas periódicas (ex.: 3 ativos iguais).
2. **`PortifolioLancamentosTests.cs`:**
   - Cadastro, edição, exclusão e listagem de transações RV e títulos RF (caminhos felizes + erros `400`/`404`).
   - Validação de ticker na B3 e bloqueio de registro pertencente a outro `UsuarioId` (`CA-02`).
3. **`PortifolioConsultasTests.cs`:**
   - Resumo patrimonial consolidando RV + RF.
   - Distribuição com > 10 ativos retornando todos sem "Outros" (`CA-13`).
   - Desempenho para os 5 períodos (`DesdeInicio`, `1M`, `3M`, `6M`, `12M`) e rejeição de período inválido (`CA-14`, `CA-15`).
   - `MeusAtivos`: ordem fixa das 4 listas (`Acoes` contendo BDRs, `Fiis`, `Etfs`, `RendaFixa`), limite de 10 com `totalItens` e `possuiMais = true`, e expansão `verTodos = true` (`CA-16`, `CA-17`).
   - Carteira vazia (`CA-18`) e falhas isoladas/totais da Brapi e do Banco Central gerando `possuiAvisoParcial: true` preservando quantidade e preço médio/valor aplicado (`CA-19`).

### 6.2 Validação integrada e evidências (`evidencias/`)
- Aplicar a migration em SQL Server local e executar roteiro HTTP/Swagger autenticado com 2 usuários distintos (A e B), salvando payloads de requisição/resposta e status HTTP em `docs/demandas/INV-003-Implementação-endpoints-portifolio/evidencias/`.
- Executar smoke test de não regressão em `POST /Usuario/Login`, `GET /Mercado/Indicadores`, `GET /Mercado/Destaques` e `GET /Relatorio/UltimoRelatorio`.

---

## 7. Comandos de validação (PowerShell)

```powershell
# 1. Criar a migration (Etapa 2 — executar uma vez ao modelar o banco)
dotnet ef migrations add EstruturaPortifolio --project InvexMoney-API/src/Invex.Repository --startup-project InvexMoney-API/src/Invex.Api

# 2. Aplicar a migration no SQL Server local (Etapa 8)
dotnet ef database update --project InvexMoney-API/src/Invex.Repository --startup-project InvexMoney-API/src/Invex.Api

# 3. Compilar toda a solução
dotnet build InvexMoney-API/InvexMoney.sln

# 4. Rodar toda a suíte de testes automatizados (novos + existentes)
dotnet test InvexMoney-API/InvexMoney.sln --verbosity normal

# 5. Subir a API para coleta de evidências HTTP/Swagger (Etapa 8)
dotnet run --project InvexMoney-API/src/Invex.Api
```

---

## 8. Riscos residuais e contingências

- **Limite de janela histórica no plano gratuito da Brapi (`6M`/`12M`/`DesdeInicio`):** se a Brapi rejeitar `range` longo para algum ticker (HTTP `401`/`403`/`402`), `BrapiService` deve tentar fallback para janela suportada ou capturar a falha por ticker sem quebrar a requisição, devolvendo `possuiAvisoParcial: true` e avisando qual ativo/período ficou limitado. Em evolução futura, pode-se adicionar tabela de snapshot diário local sem quebrar nenhum contrato REST.
- **Indisponibilidade temporária do SGS (Banco Central):** o cache em memória de 6 horas reduz drasticamente a exposição à lentidão do BCB; em falha na primeira carga, a aplicação usa `ValorAplicado` como fallback e sinaliza `possuiAvisoParcial: true`.
- **Feriados nacionais no cálculo de dias úteis de Renda Fixa:** a contagem inicial considera segunda a sexta (`du/252`); pequenas diferenças de 1–2 dias úteis em títulos prefixados/IPCA são aceitáveis para o caráter informativo desta versão (`RN-07`), e séries reais do BCB (`12` e `11`) já vêm automaticamente filtradas apenas para os dias úteis oficiais de mercado!

---

## 9. Aprovação do plano

- **Pré-requisito:** aprovação formal dos critérios de aceite em `03-criterios-de-aceite.md` (concluída em 16/12/2026).
- **Aprovado por (Responsável do negócio / Solicitante):** Solicitante / Responsável pelo produto
- **Validado por (Tech Lead):** Tech Lead (`personas/tech-lead.md`)
- **Data:** 16/12/2026
