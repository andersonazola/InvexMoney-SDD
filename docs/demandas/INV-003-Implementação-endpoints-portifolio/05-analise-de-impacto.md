# INV-003 · Análise de impacto

> Documento produzido na etapa de **Análise de Impacto (Tech Lead)** da demanda `INV-003`, baseado na exploração real do repositório (`04-exploracao-repositorio.md`) e nos requisitos consolidados em `01-entendimento.md`, `02-historia-rica.md` e `03-criterios-de-aceite.md`. Nenhuma alteração de código-fonte foi realizada.

---

## 1. Por camada

| Camada | Impacto |
| --- | --- |
| **Domain** (`Invex.Domain`) | **Alto (novas entidades, enums e regras puras de domínio; sem novas dependências externas):**<br>- **Substituir/evoluir `Posicao.cs`** (hoje vazia e sem `namespace`) para o modelo real orientado a histórico de operações (`namespace Invex.Domain.Entidades`).<br>- **Novas entidades:**<br>  - `TransacaoRendaVariavel` (histórico de compras e vendas da B3: `Id`, `UsuarioId`, `Ticker`, `NomeAtivo`, `Categoria`, `TipoOperacao`, `DataOperacao`, `Quantidade`, `PrecoUnitario`, `DataCriacao`), validando invariantes no construtor (`Ticker` normalizado, `Quantidade > 0`, `PrecoUnitario > 0`, `DataOperacao <= hoje`).<br>  - `AplicacaoRendaFixa` (títulos de Renda Fixa: `Id`, `UsuarioId`, `NomeTitulo`, `TipoAplicacao`, `TipoIndexador`, `TaxaContratada`, `ValorAplicado`, `DataAplicacao`, `DataVencimento`, `DataResgate?`, `ValorResgatado?`, `DataCriacao`), validando invariantes no construtor (`ValorAplicado > 0`, `DataAplicacao <= hoje`, `DataVencimento > DataAplicacao`, taxa válida).<br>- **Novos enums (`Invex.Domain/Enums/`):** `TipoOperacao` (`Compra`, `Venda`), `CategoriaAtivo` (`Acao`, `Fii`, `Etf`, `RendaFixa` — com BDRs classificados em `Acao` conforme `RN-11`), `TipoAplicacaoRendaFixa` (`Cdb`, `TesouroDireto`, `Lci`, `Lca`, `Outro`), `TipoIndexadorRendaFixa` (`Prefixado`, `PercentualCdi`, `PercentualSelic`, `IpcaMaisTaxa`).<br>- **Serviços/calculadores puros de domínio (sem I/O):** cálculo cronológico de posição aberta e preço médio ponderado (incluindo validação de saldo negativo em qualquer data e reinício após zerar — `RN-04`, `RN-05`) e cálculo matemático de rendimento de Renda Fixa (`RN-06`) e métricas de carteira (drawdown/maior alta/maior queda/volatilidade — `RN-10`). Manter essas regras puras em `Domain` (ou `Application`) facilita testes unitários determinísticos.<br>- **`Usuario.cs` e `Relatorio.cs`:** sem quebra; não é necessário alterar construtores ou invariantes existentes. |
| **Application** (`Invex.Application`) | **Alto (novos casos de uso, orquestração de APIs externas e DTOs):**<br>- **Novas interfaces e classes de caso de uso:** `IPortifolioApplication` / `PortifolioApplication` (orquestrando consultas de resumo, distribuição, desempenho e meus ativos + CRUD de transações de Renda Variável e aplicações de Renda Fixa). Se ficar grande, dividir de forma simples em `IPortifolioApplication` (consultas consolidadas) e `ILancamentoPortifolioApplication` (CRUD de RV e RF), sem criar camadas extras.<br>- **Novos DTOs em `Dtos/Request/` e `Dtos/Response/`:** contratos explícitos de entrada e saída para transações, Renda Fixa, resumo, distribuição, desempenho e meus ativos (nunca expor entidades — `RN-15`).<br>- **Resiliência e cache:** reutilizar `IMemoryCache`, `TimeProvider` e `ILogger<T>` (já registrados em `Program.cs` e adotados em `MercadoApplication.cs`) para cachear cotações/históricos da Brapi e séries SGS do Banco Central e produzir **aviso parcial** (`RN-14` / `CA-19`) sem derrubar a requisição em falhas externas.<br>- **Exceções de domínio/aplicação padronizadas:** usar exceções claras (ex.: `ArgumentException` → `400`, `KeyNotFoundException` → `404`, `UnauthorizedAccessException` → `403`/`401`) sem alterar `UsuarioApplication`, `MercadoApplication` ou `RelatorioApplication`. |
| **Repository** (`Invex.Repository`) | **Alto (novas tabelas, configurações EF Core, migration e repositório Dapper):**<br>- **`InvexContext.cs`:** registrar `DbSet<TransacaoRendaVariavel>` e `DbSet<AplicacaoRendaFixa>` e aplicar suas `IEntityTypeConfiguration` em `OnModelCreating`.<br>- **Novas `Configurations/`:** `TransacaoRendaVariavelConfiguration.cs` e `AplicacaoRendaFixaConfiguration.cs` com precisão decimal adequada (`decimal(18,6)` para quantidade fracionária, `decimal(18,4)` para preço unitário/taxas, `decimal(18,2)` para valores monetários), FKs para `Usuarios(UsuarioId)` e índices por `(UsuarioId, Ticker, DataOperacao)` e `(UsuarioId, DataAplicacao)`.<br>- **Nova migration EF Core:** gerada via `dotnet ef migrations add EstruturaPortifolio --project InvexMoney-API/src/Invex.Repository --startup-project InvexMoney-API/src/Invex.Api`.<br>- **Novo repositório:** `IPortifolioRepository` (em `Interfaces/`) + `PortifolioRepository` herdando `BaseRepository`, com **consultas e escritas Dapper sempre parametrizadas** (sem concatenar SQL). Preferir SQL parametrizado no próprio repositório (como `UsuarioRepository.Obter`) — ou versionar eventuais stored procedures dentro da migration — para garantir reprodutibilidade via `dotnet ef database update`.<br>- **`UsuarioRepository.cs` e `RelatorioRepository.cs`:** inalterados. |
| **Services** (`Invex.Services`) | **Médio (ampliação retrocompatível dos clientes existentes; sem quebrar métodos atuais):**<br>- **`IBrapiService` / `BrapiService`:** manter `ObterAtivosAsync` e `ObterIndiceAsync` intactos (evitando regressão na tela de Mercado — `CA-20`) e adicionar:<br>  - Consulta de cotação atual por lista de tickers (para Ações, BDRs, FIIs e ETFs), retornando preço atual, nome (`shortName`/`longName`) e sinalização de tickers não encontrados.<br>  - Consulta de série histórica por ticker e janela (`range`: `1mo`, `3mo`, `6mo`, `1y`, `max`; `interval=1d`) com novo DTO em `Invex.Services/Dtos/Response/` (ex.: `BrapiHistoricoItemResponse`).<br>- **`IBancoCentralService` / `BancoCentralService`:** manter `ObterUltimosValores` e `ObterUltimosRegistrosAsync` intactos e adicionar método `ObterRegistrosPorPeriodoAsync(int codigoSerie, DateOnly dataInicial, DateOnly dataFinal)` consumindo `dados/serie/bcdata.sgs.{codigo}/dados?formato=json&dataInicial=dd/MM/yyyy&dataFinal=dd/MM/yyyy` (com fatiamento automático caso o período exceda a janela de 10 anos do SGS para séries diárias: CDI `12`, Selic `11` e IPCA `433`).<br>- **`AIService`:** inalterado. |
| **Api** (`Invex.Api`) | **Médio (novo controller fino + registro de DI em `Program.cs`):**<br>- **Novo controller:** `PortifolioController.cs` com `[ApiController]`, `[Route("[controller]")]` e `[Authorize]`. Extrair `usuarioId` diretamente da claim `JwtRegisteredClaimNames.Sub` (`"sub"`, pois `Program.cs` L65 define `MapInboundClaims = false`), retornando `401` se ausente/inválida.<br>- **Mapeamento de erros HTTP no `PortifolioController`:** traduzir validações (`400`), recurso inexistente (`404`) e acesso a registro de outro investidor (`403`/`404`) sem introduzir middleware global que possa alterar os códigos HTTP atuais de `UsuarioController` (`CA-20`).<br>- **`Program.cs`:** registrar `IPortifolioRepository`/`PortifolioRepository` e `IPortifolioApplication`/`PortifolioApplication` como `Scoped`. Manter JWT, CORS (`http://localhost:5173`), Swagger e demais registros intactos.<br>- **Controllers existentes (`Usuario`, `Mercado`, `Relatorio`, `Brapi`, `BancoCentral`):** inalterados. |
| **APP** (`InvexMoney-APP`) | **Nenhum.** Explicitamente fora de escopo na `INV-003` (`RN-15`). A rota `/portifolio` permanece intacta e a preferência de ocultar/mostrar patrimônio será tratada exclusivamente na futura US de frontend. |
| **Testes** (`InvexMoney-API/tests`) | **Alto (garantia de correção financeira):**<br>- Reaproveitar o projeto **já existente** `tests/Invex.Application.Tests` (`xUnit 2.9.3` + `Moq 4.20.72` + `TempoFixoProvider`), criando suítes dedicadas (ex.: `PortifolioCalculosTests.cs`, `PortifolioLancamentosTests.cs`, `PortifolioConsultasTests.cs`) cobrindo `CA-01` a `CA-19` e todos os casos de borda (fração decimal, recompra após zerar, edição/exclusão retroativa com bloqueio de saldo negativo, Renda Fixa vencida, 1 dia/1 lançamento sem `NaN`, aviso parcial em falha de Brapi/BCB).<br>- *Opcional (mediante aprovação):* criar `tests/Invex.Domain.Tests` espelhando `Invex.Domain` para testes puros de entidades e calculadoras. |

---

## 2. Contratos propostos (rotas, DTOs, erros e migrations)

> Os contratos abaixo são a **proposta técnica inicial do Tech Lead** para validação no `06-plan.md`, aderentes ao estilo de rotas já adotado em `MercadoController`, `UsuarioController` e `RelatorioController` (`[Route("[controller]")]`, nomes em português, JSON camelCase padrão do ASP.NET Core).

### 2.1 Rotas REST (`PortifolioController` — todas com `[Authorize]`)

| Grupo | Método e Rota | Finalidade | Status esperados |
| --- | --- | --- | --- |
| **Consultas da tela** | `GET /Portifolio/Resumo` | Retorna KPIs patrimoniais (`RN-08`): Patrimônio atual, Quantidade de ativos, Total investido, Resultado (R\$ e %), `carteiraVazia`, `possuiAvisoParcial` e `avisos`. | `200`, `401` |
| **Consultas da tela** | `GET /Portifolio/Distribuicao` | Retorna **todos** os ativos abertos e seus percentuais sobre o Patrimônio atual somando 100% (`RN-09`), sem "Outros", + `carteiraVazia` e `avisos`. | `200`, `401` |
| **Consultas da tela** | `GET /Portifolio/Desempenho?periodo={valor}` | Aceita `DesdeInicio`, `1M`, `3M`, `6M`, `12M` (`RN-10`). Retorna série temporal (data, valor da carteira, variação acumulada %) e métricas da **carteira inteira**: `maiorAltaPercentual`, `maiorQuedaPercentual`, `volatilidadePercentual`, + `carteiraVazia` e `avisos`. | `200`, `400`, `401` |
| **Consultas da tela** | `GET /Portifolio/MeusAtivos?verTodos={bool}&categoria={opcional}` | Retorna exatamente as **4 listas ordenadas** (`Acoes` incluindo BDRs, `Fiis`, `Etfs`, `RendaFixa` — `RN-11`), com até **10 itens por lista** por padrão (`verTodos=false`), `totalItens` e `possuiMais` (`RN-12`). Com `verTodos=true` (global ou filtrado por `categoria`), retorna a lista completa sem o corte de 10. | `200`, `400`, `401` |
| **Transações B3 (RV)** | `GET /Portifolio/Transacoes` | Lista histórico de compras e vendas do investidor autenticado (`CA-08`). Filtros opcionais: `ticker`, `dataInicio`, `dataFim` (*Should*). | `200`, `401` |
| **Transações B3 (RV)** | `POST /Portifolio/Transacoes` | Cadastra nova compra ou venda na B3 (`CA-03`, `CA-04`, `CA-05`, `CA-06`). | `201`, `400`, `401` |
| **Transações B3 (RV)** | `PUT /Portifolio/Transacoes/{id}` | Edita transação existente revalidando consistência cronológica (`CA-07`). | `200`, `400`, `401`, `403`/`404` |
| **Transações B3 (RV)** | `DELETE /Portifolio/Transacoes/{id}` | Exclui transação existente revalidando consistência cronológica (`CA-07`). | `204`, `400`, `401`, `403`/`404` |
| **Renda Fixa** | `GET /Portifolio/RendaFixa` | Lista aplicações de Renda Fixa do investidor autenticado. | `200`, `401` |
| **Renda Fixa** | `POST /Portifolio/RendaFixa` | Cadastra nova aplicação de Renda Fixa (`CA-09`, `CA-11`). | `201`, `400`, `401` |
| **Renda Fixa** | `PUT /Portifolio/RendaFixa/{id}` | Edita dados ou registra resgate de título de Renda Fixa (`CA-10`, `CA-11`). | `200`, `400`, `401`, `403`/`404` |
| **Renda Fixa** | `DELETE /Portifolio/RendaFixa/{id}` | Exclui título de Renda Fixa (`CA-10`). | `204`, `401`, `403`/`404` |

> **Por que 4 endpoints de consulta em vez de um único endpoint monolítico?**
> Separar `Resumo`, `Distribuicao`, `Desempenho` e `MeusAtivos` segue o mesmo padrão modular da tela de Mercado (`Indicadores`, `Destaques`, `Buscar`) e evita que o cálculo mais pesado (`Desempenho`, que consulta históricos na Brapi/BCB e muda ao trocar o filtro `1M`/`3M`/`6M`/`12M`/`DesdeInicio`) atrase o carregamento dos KPIs e da tabela de posições. Internamente, o cache em memória (`IMemoryCache`) evita chamadas duplicadas às APIs externas entre os endpoints.

### 2.2 Principais DTOs (estruturas conceituais — sem expor entidades)

- **Request — `TransacaoRendaVariavelRequest`:** `ticker` (string), `categoria` (`Acao` | `Fii` | `Etf`, sendo BDRs em `Acao` — ver decisão pendente #3), `tipoOperacao` (`Compra` | `Venda`), `dataOperacao` (`DateOnly`), `quantidade` (`decimal`, `> 0`), `precoUnitario` (`decimal`, `> 0`).
- **Request — `AplicacaoRendaFixaRequest`:** `nomeTitulo` (string, máx. 120), `tipoAplicacao` (`Cdb` | `TesouroDireto` | `Lci` | `Lca` | `Outro`), `tipoIndexador` (`Prefixado` | `PercentualCdi` | `PercentualSelic` | `IpcaMaisTaxa`), `taxaContratada` (`decimal`, ex.: `110` para 110% CDI, `12.5` para 12,5% a.a. ou `6.0` para IPCA + 6% a.a.), `valorAplicado` (`decimal`, `> 0`), `dataAplicacao` (`DateOnly`), `dataVencimento` (`DateOnly`), `dataResgate` (`DateOnly?`), `valorResgatado` (`decimal?`).
- **Response — `ResumoPortifolioResponse`:** `carteiraVazia` (`bool`), `mensagemCarteiraVazia` (`string?`), `patrimonioAtual` (`decimal`), `quantidadeAtivos` (`int`), `totalInvestido` (`decimal`), `resultadoValor` (`decimal`), `resultadoPercentual` (`decimal`), `possuiAvisoParcial` (`bool`), `avisos` (`List<string>`), `atualizadoEm` (`DateTime`).
- **Response — `DistribuicaoPortifolioResponse`:** `carteiraVazia` (`bool`), `patrimonioAtual` (`decimal`), `itens` (`List<ItemDistribuicaoResponse>` com `identificador`, `nome`, `categoria`, `saldoAtual`, `percentual`, `cotacaoDisponivel`), `possuiAvisoParcial` (`bool`), `avisos` (`List<string>`).
- **Response — `DesempenhoPortifolioResponse`:** `carteiraVazia` (`bool`), `periodo` (`string`), `maiorAltaPercentual` (`decimal`), `maiorQuedaPercentual` (`decimal`), `volatilidadePercentual` (`decimal`), `serie` (`List<PontoDesempenhoResponse>` com `data`, `valorCarteira`, `retornoAcumuladoPercentual`), `possuiAvisoParcial` (`bool`), `avisos` (`List<string>`).
- **Response — `MeusAtivosPortifolioResponse`:** `carteiraVazia` (`bool`), `grupos` (exatamente 4 objetos `GrupoAtivosResponse` na ordem fixa `Acoes`, `Fiis`, `Etfs`, `RendaFixa`, contendo `codigoGrupo`, `tituloGrupo`, `totalItens`, `possuiMais`, `itens` com `identificador`, `nome`, `quantidade`, `precoMedio`, `cotacaoAtual?`, `saldoAtual`, `resultadoValor?`, `resultadoPercentual?`, `cotacaoDisponivel`, `avisoItem?`), `possuiAvisoParcial` (`bool`), `avisos` (`List<string>`).

### 2.3 Contrato de erros e degradação graciosa

| Situação | HTTP | Payload / Comportamento |
| --- | --- | --- |
| Token ausente, inválido ou expirado (`CA-01`) | `401 Unauthorized` | Padrão JwtBearer (sem dados expostos). |
| Validação de entrada, saldo negativo em venda/edição/exclusão, ticker inválido, período inválido (`CA-06`, `CA-07`, `CA-11`, `CA-15`) | `400 Bad Request` | `{ "mensagem": "<descrição clara do erro>" }` |
| Registro não encontrado ou pertencente a outro usuário (`CA-02`) | `404 Not Found` (ou `403 Forbidden`) | `{ "mensagem": "Registro não encontrado." }` — retornar `404` evita enumerar IDs de outros usuários (boa prática contra IDOR). |
| Carteira sem posições abertas (`CA-18`) | `200 OK` | `carteiraVazia: true`, totais `0`, listas vazias (e nos 4 grupos de `MeusAtivos`, grupos presentes com `itens: []`, `totalItens: 0`, `possuiMais: false`). |
| Falha parcial/total na Brapi ou Banco Central (`CA-19`) | `200 OK` | `possuiAvisoParcial: true`, `avisos: ["..."]`, ativos afetados com `cotacaoDisponivel: false`, mantendo `quantidade` e `precoMedio`/`valorAplicado` salvos (fallback para valor investido no cálculo de saldo ou `null` na cotação, documentado claramente no DTO). |

### 2.4 Schema de banco de dados (nova migration EF Core — SQL Server)

- **Tabela `TransacoesRendaVariavel`:**
  - `Id` (`int`, PK, Identity)
  - `UsuarioId` (`int`, FK → `Usuarios.UsuarioId`, `NOT NULL`)
  - `Ticker` (`nvarchar(12)`, `NOT NULL`)
  - `NomeAtivo` (`nvarchar(120)`, `NOT NULL`)
  - `Categoria` (`int` ou `nvarchar(20)`, `NOT NULL` — `Acao`, `Fii`, `Etf`)
  - `TipoOperacao` (`int`, `NOT NULL` — `1 = Compra`, `2 = Venda`)
  - `DataOperacao` (`date`, `NOT NULL`)
  - `Quantidade` (`decimal(18,6)`, `NOT NULL`)
  - `PrecoUnitario` (`decimal(18,4)`, `NOT NULL`)
  - `DataCriacao` (`datetime2`, `NOT NULL`)
  - Índice: `IX_TransacoesRendaVariavel_Usuario_Ticker_Data` em `(UsuarioId, Ticker, DataOperacao, Id)`
- **Tabela `AplicacoesRendaFixa`:**
  - `Id` (`int`, PK, Identity)
  - `UsuarioId` (`int`, FK → `Usuarios.UsuarioId`, `NOT NULL`)
  - `NomeTitulo` (`nvarchar(120)`, `NOT NULL`)
  - `TipoAplicacao` (`int`, `NOT NULL`)
  - `TipoIndexador` (`int`, `NOT NULL`)
  - `TaxaContratada` (`decimal(18,4)`, `NOT NULL`)
  - `ValorAplicado` (`decimal(18,2)`, `NOT NULL`)
  - `DataAplicacao` (`date`, `NOT NULL`)
  - `DataVencimento` (`date`, `NOT NULL`)
  - `DataResgate` (`date`, `NULL`)
  - `ValorResgatado` (`decimal(18,2)`, `NULL`)
  - `DataCriacao` (`datetime2`, `NOT NULL`)
  - Índice: `IX_AplicacoesRendaFixa_Usuario_Data` em `(UsuarioId, DataAplicacao)`

### 2.5 Documentação impactada (alinhamento pós-aprovação)

- **`docs/product.md` e `AGENTS.md`:** atualizar oportunamente para refletir (1) a inclusão oficial de **Renda Fixa** no escopo do produto e (2) a existência real do projeto `tests/Invex.Application.Tests`.

---

## 3. Riscos e mitigações

| Risco | Probabilidade | Impacto | Mitigação |
| --- | --- | --- | --- |
| **Restrições do plano da Brapi** para múltiplos tickers por chamada, ativos FII/ETF/BDR ou janelas históricas (`6M`, `12M`, `Desde o início`) em `Desempenho`. | **Alta** | Alto | Verificar a capacidade real do token antes do `06-plan.md`; implementar chamadas resilientes por lote com fallback individual + cache em `IMemoryCache` + degradação graciosa (`possuiAvisoParcial: true` quando histórico completo não estiver disponível). |
| **Instabilidade, lentidão ou limite de 10 anos na API SGS do Banco Central** (séries `12` CDI diário, `11` Selic diária, `433` IPCA mensal). | **Média** | Alto | Adicionar método com intervalo de datas fatiando automaticamente períodos > 10 anos; cachear séries históricas por dia em `IMemoryCache`; em falha do BCB, preservar `ValorAplicado` e sinalizar aviso parcial (`RN-14`). |
| **Ambiguidade de classificação de tickers terminados em `11`** na B3 (Units como `TAEE11` vão em `Ações`, FIIs como `MXRF11` vão em `FIIs`, ETFs como `BOVA11` vão em `ETFs`). | **Alta** | Médio | Definir regra explícita no `06-plan.md`: exigir ou validar `categoria` no cadastro da transação (não depender apenas de regex de sufixo), garantindo que cada ativo caia exatamente na lista correta (`CA-16`). |
| **Corrupção do saldo/preço médio ao editar ou excluir transações antigas** (ex.: reduzir uma compra de janeiro que torna inválida uma venda de março). | **Média** | Alto | Recalcular e validar toda a linha do tempo do ticker em ordem cronológica `(DataOperacao, Id)` antes de confirmar `POST`, `PUT` ou `DELETE`, rejeitando com HTTP `400` se o saldo ficar negativo em qualquer ponto (`CA-07`). |
| **Erro de leitura do `usuarioId` no JWT** devido a `MapInboundClaims = false` em `Program.cs` (L65), ou vazamento de dados entre investidores (IDOR). | **Média** | Crítico | Extrair sempre via `JwtRegisteredClaimNames.Sub` (`"sub"`); todas as queries Dapper filtram obrigatoriamente por `WHERE UsuarioId = @UsuarioId` (inclusive `UPDATE`/`DELETE` por `Id AND UsuarioId`); cobrir `CA-01` e `CA-02` em testes automatizados. |
| **Erros numéricos de precisão/arredondamento ou `NaN` / divisão por zero** (quantidades fracionárias, distribuição não fechando 100,00%, volatilidade com 1 dia de histórico ou `TotalInvestido = 0`). | **Média** | Médio | Usar exclusivamente `decimal` para valores monetários e quantidades (`decimal(18,6)` no SQL), guardar divisões por zero explicitamente, ajustar arredondamento da distribuição e cobrir todos os casos de borda com testes unitários em `Invex.Application.Tests`. |
| **Regressão nas rotas legadas de Login, Cadastro e Mercado (`CA-20`)** por mudança acidental em `BrapiService`, `BancoCentralService` ou middleware global de exceções. | **Baixa** | Alto | Manter assinaturas e comportamentos atuais de `ObterAtivosAsync`, `ObterIndiceAsync`, `ObterUltimosValores` e `ObterUltimosRegistrosAsync` 100% intactos; isolar tratamento de exceções no `PortifolioController` (ou sem alterar exceções das controllers antigas); rodar `dotnet test` nos testes existentes de Mercado e Relatório. |
| **Projeção indevida de Renda Fixa após vencimento ou resgate.** | **Média** | Médio | Limitar a data final de acumulação do rendimento a `Min(hoje, DataVencimento, DataResgate)` e remover títulos totalmente resgatados das posições abertas (mantendo-os no desempenho histórico). |

---

## 4. Decisões abertas para destravar o `06-plan.md`

Antes de redigir o plano de execução passo a passo (`06-plan.md`) para a skill `dev-aspnet`, confirme os 4 pontos abaixo:

1. **Aprovação formal dos critérios (`CA-01` a `CA-20`):** registrar a aprovação em `03-criterios-de-aceite.md` (requisito de `AGENTS.md` antes de implementar).
2. **Plano do `Brapi:Token` em uso:** confirmar se o token permite consulta de múltiplos tickers e históricos (`1mo`/`3mo`/`6mo`/`1y`/`max`) para Ações, FIIs, ETFs e BDRs, ou se estamos no plano gratuito (onde precisaremos reforçar cache/fallback para janelas maiores).
3. **Classificação de categoria na B3 (`Acao`/`Fii`/`Etf`):** confirmar que o request de cadastro de transação receberá a `categoria` informada pelo usuário (para desambiguar corretamente `TAEE11` vs `MXRF11` vs `BOVA11`).
4. **Estrutura de testes:** confirmar se concentramos todos os testes da `INV-003` no projeto já existente `tests/Invex.Application.Tests` ou se também aprovamos criar `tests/Invex.Domain.Tests`.
