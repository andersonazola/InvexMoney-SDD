# INV-003 · Exploração do repositório e contexto consolidado

> Documento produzido na etapa de **Exploração / Construção de Contexto (Tech Lead)** da demanda `INV-003`. Nenhuma linha de código-fonte foi alterada, nenhum segredo (`appsettings*`, user secrets, `.env`) foi lido e nenhum comando destrutivo foi executado nesta etapa.

---

## 1. Objetivo

Explorar o estado real do repositório `InvexMoney` (com foco em `InvexMoney-API/`) frente aos requisitos funcionais consolidados em `01-entendimento.md`, `02-historia-rica.md`, `03-criterios-de-aceite.md` e `INV-003-Historia-de-Usuario.pdf`, mapeando estrutura, padrões existentes, divergências em relação à documentação, pontos de extensão e lacunas técnicas para implementar o **backend completo da tela de Portfólio** (Renda Variável na B3 + Renda Fixa com rendimento automático via Banco Central).

---

## 2. Fatos da demanda e estado do Git

| Ref. | Fato constatado | Origem |
| --- | --- | --- |
| **F-01** | Escopo estritamente de backend (`InvexMoney-API/`): regras de negócio, persistência e endpoints REST protegidos por JWT para Portfólio; nenhuma alteração visual/frontend em `InvexMoney-APP/` (`RN-15`). | `01-entendimento.md` / `02-historia-rica.md` |
| **F-02** | Renda Variável (B3: Ações, BDRs, FIIs e ETFs) será gerida por **histórico de transações de compra e venda** (cadastrar, listar, editar e excluir), com quantidade decimal/fracionária positiva (`> 0`), preço médio ponderado automático, proteção cronológica contra saldo negativo e suporte a posição zerada (`RN-03`, `RN-04`, `RN-05`). | `02-historia-rica.md` / `03-criterios-de-aceite.md` |
| **F-03** | **Renda Fixa** foi incluída no escopo da `INV-003` (expandindo `docs/product.md` e `AGENTS.md`), com cadastro, listagem, edição e exclusão/resgate e cálculo automático de saldo/rendimento por indexador (`Prefixado`, `% do CDI/Selic`, `IPCA + taxa`) utilizando a API do Banco Central (`RN-02`, `RN-06`). | `01-entendimento.md` (`P-06`, `P-09`) |
| **F-04** | Consultas da tela de Portfólio: Resumo patrimonial (KPIs sem taxas/impostos/proventos), Distribuição completa (100% sobre Patrimônio atual, sem "Outros"), Desempenho (`Desde o início`, `1M`, `3M`, `6M`, `12M` com Maior alta, Maior queda e Volatilidade da carteira inteira) e "Meus ativos" em **4 listas ordenadas** (`Ações` incluindo BDRs → `FIIs` → `ETFs` → `Renda Fixa`), corte padrão de 10 itens por lista e expansão ("Ver todos") (`RN-07` a `RN-12`). | `02-historia-rica.md` / `prototipo-01-portfolio.jpg` |
| **F-05** | Bordas obrigatórias: carteira vazia responde HTTP `200` com estado vazio explícito (`RN-13`); falha em Brapi ou Banco Central responde HTTP `200` com **aviso parcial** preservando quantidade e preço médio/valor aplicado (`RN-14`). | `02-historia-rica.md` / `03-criterios-de-aceite.md` |
| **F-06** | Estado do Git: últimos commits em `main`/branch atual são `4680cf6` (Refatoração Login/Cadastro), `8f7aef3` (Refatoração interface Mercado) e `0c9d1c3` (Backend tela de Mercado). Working tree tem apenas `.obsidian/workspace.json` modificado e os documentos da própria `INV-003` não rastreados. | `git status --short` / `git log -n 5` |
| **F-07** | Governança (*Definition of Ready*): em `03-criterios-de-aceite.md` (L68-L71), a aprovação formal do responsável pelo negócio ainda consta como **pendente**. | `03-criterios-de-aceite.md` |

---

## 3. Conhecimento do sistema — Arquivos e símbolos relevantes

### 3.1 Solução, projetos e dependências (`.sln` e `.csproj`)

| Camada / Projeto | Arquivo | `TargetFramework` / `Nullable` / Pacotes e referências constatadas |
| --- | --- | --- |
| **Solução** | `InvexMoney-API/InvexMoney.sln` | Organizada em pastas de solução `src` (5 projetos: `Invex.Domain`, `Invex.Repository`, `Invex.Application`, `Invex.Api`, `Invex.Services`) e **`tests`** (1 projeto: **`Invex.Application.Tests`**, L18-L20). |
| **Domain** | `InvexMoney-API/src/Invex.Domain/Invex.Domain.csproj` | `net8.0`, `<Nullable>disable</Nullable>`, sem pacotes externos nem referências a outros projetos (conforme `AGENTS.md`). |
| **Repository** | `InvexMoney-API/src/Invex.Repository/Invex.Repository.csproj` | `net8.0`, `<Nullable>enable</Nullable>`, referencia `Invex.Domain`. Pacotes: `Dapper 2.1.89`, `Microsoft.EntityFrameworkCore 8`, `SqlServer 8`, `Design 8`, `Tools 8`. |
| **Services** | `InvexMoney-API/src/Invex.Services/Invex.Services.csproj` | `net8.0`, `<Nullable>enable</Nullable>`, sem referência a outros projetos da solução. Pacote: `Microsoft.Extensions.Configuration.Abstractions 10.0.14` (L10). |
| **Application** | `InvexMoney-API/src/Invex.Application/Invex.Application.csproj` | `net8.0`, `<Nullable>disable</Nullable>`, referencia `Repository`, `Domain`, `Services`. Pacotes: `BCrypt.Net-Next 4.2.0`, `System.IdentityModel.Tokens.Jwt 8.23.0`. |
| **Api** | `InvexMoney-API/src/Invex.Api/Invex.Api.csproj` | `net8.0`, `<Nullable>enable</Nullable>`, `<UserSecretsId>` configurado (L7), referencia `Repository`, `Domain`, `Application`, `Services`. Pacotes: `JwtBearer 8`, `OpenApi 8.0.20`, `EF Core Design 8`, `Swashbuckle 6.6.2`. |
| **Testes** | `InvexMoney-API/tests/Invex.Application.Tests/Invex.Application.Tests.csproj` | `net8.0`, `<Nullable>enable</Nullable>`, referencia `Invex.Application`. Pacotes: `Microsoft.NET.Test.Sdk 17.14.1`, `xunit 2.9.3`, `xunit.runner.visualstudio 3.1.4`, `Moq 4.20.72`. |

### 3.2 Código-fonte inspecionado por camada

| Camada | Arquivo | Símbolos / Observações constatadas no código |
| --- | --- | --- |
| **Api · Composition Root** | `Invex.Api/Program.cs` | Registra `TimeProvider.System` (L24), `InvexContext` via SQL Server (L27), `AddHttpClient<IBrapiService, BrapiService>()` (L37), `AddHttpClient<IBancoCentralService, BancoCentralService>()` (L40), `AddMemoryCache()` (L43), aplicações e repositórios (`AddScoped`). JWT Bearer configura `options.MapInboundClaims = false` (L65) e `ClockSkew = TimeSpan.Zero` (L75). CORS libera `http://localhost:5173` com `AllowAnyHeader().AllowAnyMethod()` (L84-L90). **Não existe middleware global de tratamento de exceções** (L93-L109). |
| **Api · Controllers** | `Invex.Api/Controllers/MercadoController.cs` | Controller fino com `[ApiController]`, `[Route("[controller]")]`, `[Authorize]` (L8-L10), delegando diretamente para `IMercadoApplication`. Modelo de referência mais recente do projeto. |
| **Api · Controllers** | `Invex.Api/Controllers/UsuarioController.cs` | Rotas públicas `POST /Usuario/Cadastro` (retorna `201`) e `POST /Usuario/Login` (retorna `200`). Não captura exceções localmente (deixa propagar). |
| **Api · Controllers** | `Invex.Api/Controllers/RelatorioController.cs` | Rotas protegidas `GET /Relatorio/GerarRelatorio` e `GET /Relatorio/UltimoRelatorio` (retorna `404` quando nulo; obs.: typo `mensgaem` em L33). |
| **Api · Controllers** | `Invex.Api/Controllers/BrapiController.cs` e `BancoCentralController.cs` | Rotas protegidas legadas que chamam `IBrapiService` e `IBancoCentralService` diretamente (ex.: `ObterSelic` série `432`, `ObterIpca` série `13522`, `ObterPtax` série `1`). Manter intactas para evitar regressão (`CA-20`). |
| **Application · Segurança** | `Invex.Application/Seguranca/TokenService.cs` | `GerarToken(Usuario)` (L19-L46) grava `usuario.Id.ToString()` na claim `JwtRegisteredClaimNames.Sub` (`"sub"`, L31), `Email` (L32) e `Jti` (L33). |
| **Application · Casos de uso** | `Invex.Application/MercadoApplication.cs` | Referência madura do projeto: usa `IMemoryCache` (L22-L25, L53, L140), `TimeProvider` (L34, L298), `ILogger<MercadoApplication>` (L35), `Task.WhenAll` (L61) e degradação graciosa por indicador (`Disponivel = false` em exceções, L215-L219, L242-L246, L275-L279). Filtro de ticker atual `^[A-Z]{4}(3|4|5|6|11)$` (L29) **exclui BDRs (34/35)** e é específico da tela de Mercado — **não reutilizar cegamente no Portfólio**. |
| **Application · Casos de uso** | `Invex.Application/UsuarioApplication.cs` e `RelatorioApplication.cs` | Padrão de validação de entrada (`Validar...` lançando `ArgumentException`, `ArgumentNullException`, `InvalidOperationException`). `RelatorioApplication` usa `TimeProvider` e cache de 5 minutos. |
| **Domain · Entidades** | `Invex.Domain/Entidades/Posicao.cs` | Classe **completamente vazia** (`public class Posicao { }`, L1-L4) e **sem `namespace` declarado**. |
| **Domain · Entidades** | `Invex.Domain/Entidades/Usuario.cs` | PK `int Id` (mapeado para coluna `UsuarioId`), invariantes validados no construtor (L15-L46). Possui propriedade comentada `// public List<Posicao> Posicoes { get; set; } = new List<Posicao>();` (L11). |
| **Domain · Entidades** | `Invex.Domain/Entidades/Relatorio.cs` | Entidade simples com `Id`, `DataReferencia`, `GeradoEm`, `Conteudo`. |
| **Repository · Context/Config** | `Invex.Repository/Context/InvexContext.cs`, `Configurations/UsuarioConfiguration.cs`, `RelatorioConfigurations.cs`, `Migrations/InvexContextModelSnapshot.cs` | EF Core 8 mapeia `Usuarios` (PK `UsuarioId`, `int` identity) e `Relatorio` (PK `Id`, `int` identity). Nenhuma tabela de portfólio/transação/renda fixa existe ainda. |
| **Repository · Dapper** | `Invex.Repository/BaseRepository.cs`, `UsuarioRepository.cs`, `RelatorioRepository.cs` | Herdam `BaseRepository` (`protected readonly InvexContext _context`). Abrem `new SqlConnection(_context.Database.GetDbConnection().ConnectionString)` e executam stored procedures (`sp_...`) ou SQL parametrizado (`UsuarioRepository.cs` L77-L85) com Dapper. |
| **Services · Brapi** | `Invex.Services/BrapiService/BrapiService.cs`, `Interfaces/IBrapiService.cs`, `Dtos/Response/BrapiQuoteItemResponse.cs`, `TickerResponse.cs` | `HttpClient` com `BaseAddress = https://brapi.dev/`, `Bearer` via `config["Brapi:Token"]` (L18-L25). Possui apenas `ObterAtivosAsync(int limite)` (`/api/v2/tickers?type=stock&...` — **somente ações**, L32) e `ObterIndiceAsync(string simbolo)` (`/api/quote/{simbolo}`, L50) sem histórico (`range`/`interval`) nem tipo/classe do ativo. |
| **Services · Banco Central** | `Invex.Services/BancoCentralService/BancoCentralService.cs`, `Interfaces/IBancoCentralService.cs` | `HttpClient` com `BaseAddress = https://api.bcb.gov.br/` (L16). Possui apenas `ObterUltimosValores` e `ObterUltimosRegistrosAsync(codigo, quantidade)` (`.../dados/ultimos/{quantidade}?formato=json`, L36). **Não possui ainda consulta por intervalo de datas** (`dataInicial` / `dataFinal`), necessária para rentabilidade histórica de Renda Fixa. |
| **Testes** | `Invex.Application.Tests/MercadoApplicationTests.cs`, `RelatorioApplicationTests.cs`, `Helpers/TempoFixoProvider.cs` | Padrão de testes unitários com `xUnit` + `Moq` + `MemoryCache` + `TempoFixoProvider` (`TimeProvider` determinístico) + `NullLogger<T>`. |
| **APP · Rotas** | `InvexMoney-APP/src/App.jsx` | Rota `/portifolio` já existe protegida por `<RotaProtegida>` apontando para `<Portifolio />` (L18). Nenhuma alteração necessária na `INV-003`. |

---

## 4. Padrões encontrados e achados (divergências e pontos de atenção)

### 4.1 Divergências em relação à documentação do projeto (achados)
1. **Projeto de testes já existe (`AGENTS.md` desatualizado):** `AGENTS.md` informa *"Ainda não existe projeto de testes"*, mas `InvexMoney.sln` (L18-L20) já contém `tests/Invex.Application.Tests` configurado com `xUnit + Moq` e `TempoFixoProvider`. Podemos adicionar novos testes de Portfólio diretamente nesse projeto existente (ou criar `Invex.Domain.Tests` se aprovado).
2. **`Posicao.cs` sem namespace:** `Invex.Domain/Entidades/Posicao.cs` (L1-L4) está no namespace global e vazia. Ao modelar o domínio do Portfólio, deve ser corrigida (ou substituída pelas entidades definitivas dentro de `namespace Invex.Domain.Entidades;`).
3. **Escopo de produto vs. `INV-003`:** `docs/product.md` e `AGENTS.md` restringem esta versão a ativos listados na B3, enquanto a `INV-003` já inclui **Renda Fixa** por decisão do solicitante (`P-06`, `P-09`).
4. **Pacote `Configuration.Abstractions` 10.x em projeto `net8.0`:** `Invex.Services.csproj` (L10) referencia versão `10.0.14`. Não alterar sem necessidade para manter menor diff.

### 4.2 Pontos técnicos críticos descobertos na exploração
1. **Leitura do `usuarioId` no JWT (`MapInboundClaims = false`):** Como `Program.cs` (L65) desativa o remapeamento de claims e `TokenService.cs` (L31) usa `JwtRegisteredClaimNames.Sub`, a extração do ID do investidor autenticado no `PortifolioController` deve buscar **`JwtRegisteredClaimNames.Sub`** (`"sub"`) e **não** `ClaimTypes.NameIdentifier` (que viria nulo!). Se a claim faltar ou não for inteiro positivo, retornar `401 Unauthorized`.
2. **Mapeamento de exceções para status HTTP (`400`, `403`, `404`):** Hoje a API não tem middleware global de exceções. Como `CA-02`, `CA-06`, `CA-07`, `CA-11` e `CA-15` exigem `400`/`403`/`404` com mensagens claras **sem alterar o comportamento das rotas legadas de Login/Cadastro** (`CA-20`, que o frontend atual já trata pelos status atuais), o tratamento de exceções da `INV-003` precisa ser desenhado com cuidado (ex.: tratar exceções tipadas no `PortifolioController` ou via filtro/middleware que preserve 100% dos contratos atuais).
3. **Limitações atuais da Brapi para `INV-003`:**
   - `/api/v2/tickers?type=stock` não cobre FIIs (`fund`), BDRs (`bdr`) nem ETFs de forma abrangente.
   - `BrapiQuoteItemResponse` não mapeia `historicalDataPrice` nem o tipo/classe do papel.
   - Planos da Brapi têm restrições de quantidade de tickers por chamada e de janela histórica (`range`: `1mo`, `3mo`, `6mo`, `1y`, `max`) — exigindo avaliação no plano técnico sobre cache (`IMemoryCache`), chamadas individuais vs. lote e degradação graciosa (`RN-14`).
4. **Séries do Banco Central (SGS) para Renda Fixa (`RN-06`):**
   - As séries já usadas na tela de Mercado (`432` Selic meta a.a. e `13522` IPCA 12m) **não** são as ideais para acumular rentabilidade diária desde a data de aplicação.
   - Para cálculo financeiro real de Renda Fixa, as séries oficiais do SGS são: **`12`** (CDI diário em % a.d.), **`11`** (Selic diária em % a.d.) e **`433`** (IPCA mensal em % a.m.), consultadas por intervalo (`dataInicial` e `dataFinal`), respeitando o limite de janela de 10 anos por chamada da API SGS para séries diárias.
5. **Estratégia SQL Server (EF Core Migrations + Dapper):**
   - As tabelas são versionadas por EF Core Migrations (`Invex.Repository/Migrations`), enquanto as consultas/gravações usam Dapper parametrizado (ou stored procedures).
   - **Atenção:** As stored procedures de `Usuario` e `Relatorio` não estão versionadas nas migrations existentes. Para a `INV-003`, usar SQL parametrizado diretamente via Dapper (seguindo `UsuarioRepository.Obter`, L77-L85) ou versionar eventuais SPs dentro da própria migration EF Core garante que `dotnet ef database update` deixe qualquer ambiente 100% funcional sem scripts manuais soltos.
6. **Reaproveitamento da infraestrutura já registrada:** `IMemoryCache` (`Program.cs` L43) e `TimeProvider` (`Program.cs` L24) já estão no container de DI e permitem cache de cotações/séries BCB e testes unitários determinísticos idênticos aos de `MercadoApplicationTests`.

---

## 5. O que foi lido e o que NÃO foi lido

- **Documentação lida:** `AGENTS.md`, `docs/architecture.md`, `docs/product.md`, `docs/backlog.md`, `DocumentacaoInvex.md`, `docs/demandas/INV-003-Implementação-endpoints-portifolio/01-entendimento.md`, `02-historia-rica.md`, `03-criterios-de-aceite.md`, `INV-003-Historia-de-Usuario.pdf`, `prototipo/prototipo-01-portfolio.jpg`, além de `_modelo/04-exploracao-repositorio.md`, `_modelo/05-analise-de-impacto.md`, `INV-002/04-exploracao-repositorio.md` e `INV-002/05-analise-de-impacto.md`.
- **Código lido:** `InvexMoney.sln`, todos os 6 `.csproj` (`Api`, `Application`, `Domain`, `Repository`, `Services`, `Application.Tests`), `Program.cs`, todos os controllers (`Mercado`, `Usuario`, `Relatorio`, `Brapi`, `BancoCentral`), `TokenService.cs`, `MercadoApplication.cs`, `UsuarioApplication.cs`, `RelatorioApplication.cs`, todas as entidades (`Usuario`, `Relatorio`, `Posicao`), `InvexContext.cs`, `BaseRepository.cs`, `UsuarioRepository.cs`, `RelatorioRepository.cs`, `UsuarioConfiguration.cs`, `RelatorioConfigurations.cs`, `InvexContextModelSnapshot.cs`, `BrapiService.cs`, `IBrapiService.cs`, `BrapiQuoteItemResponse.cs`, `TickerResponse.cs`, `BancoCentralService.cs`, `IBancoCentralService.cs`, trecho de `MercadoApplicationTests.cs` (L1-L80) e `InvexMoney-APP/src/App.jsx`.
- **Não lido (intencionalmente, por segurança ou escopo):**
  - **Segredos e configurações:** `appsettings.json`, `appsettings.Development.json`, user secrets e arquivos `.env` (proibido pelas diretrizes de segurança).
  - **Serviço de IA:** `Invex.Services/AIService/AIService.cs` (sem relação com Portfólio).
  - **Migrations antigas individuais:** `Inicial.cs`, `RestruturacaoUsuario.cs`, `EntidadeRelatorio.cs` (o estado consolidado do schema foi verificado em `InvexContextModelSnapshot.cs`).
  - **Frontend (`InvexMoney-APP/`):** páginas, componentes, estilos e serviços HTTP (exceto `App.jsx` para confirmar a rota `/portifolio`), por estarem fora do escopo da `INV-003`.

---

## 6. Hipóteses e dúvidas técnicas a resolver antes da implementação

### Hipóteses técnicas (a confirmar no `06-plan.md` / com o solicitante)
- **HT-01:** O plano/token atual configurado em `Brapi:Token` suporta consulta `/api/quote/{ticker}` para ações, FIIs, ETFs e BDRs e histórico (`range`/`interval`) pelo menos até `3mo` ou `1y`; caso o plano limite o `range` para `6M`/`12M`/`Desde o início`, o sistema deverá usar degradação graciosa (aviso parcial) ou estratégia de persistência/cache de histórico.
- **HT-02:** Na `INV-003`, consultas e escritas de Portfólio via Dapper utilizarão **SQL parametrizado** no repositório (seguindo o padrão de `UsuarioRepository.Obter` e `AGENTS.md`), evitando dependência de stored procedures criadas manualmente fora das migrations (ou, se mantiver SPs, criá-las na própria migration EF Core).
- **HT-03:** A volatilidade da carteira será calculada como desvio padrão amostral dos retornos diários da carteira no período selecionado, anualizada por `× √252` (padrão de mercado brasileiro, dias úteis), retornando `0` quando houver menos de 2 pontos válidos (evitando divisão por zero/`NaN`).

### Dúvidas / decisões pendentes antes de codar
1. **Aprovação formal do PO/Negócio:** Os critérios `CA-01` a `CA-20` em `03-criterios-de-aceite.md` ainda aguardam registro formal de aprovação.
2. **Plano da Brapi disponível no ambiente:** Qual o plano do `Brapi:Token` em uso (gratuito vs. pago) — especificamente, permite consultar múltiplos tickers por chamada e históricos de `6mo`/`1y`/`max` (além de FIIs, ETFs e BDRs)? *(Define a arquitetura de coleta do gráfico de Desempenho.)*
3. **Classificação de categoria na B3 (`Ações` incluindo BDRs, `FIIs`, `ETFs`):** Ao cadastrar uma transação de Renda Variável, o investidor informará a categoria do ativo no payload (validada pelo backend) ou o backend tentará inferir automaticamente via Brapi/convenção de ticker? *(Informar/validar no cadastro elimina ambiguidade entre FIIs e ETFs que terminam em `11`, ex.: `BOVA11` vs. `MXRF11` vs. Unit `TAEE11`!)*
4. **Projeto de testes:** Os novos testes unitários de Portfólio (incluindo cálculos financeiros de preço médio, Renda Fixa e volatilidade) serão adicionados no projeto já existente `tests/Invex.Application.Tests` ou também devemos aprovar a criação de `tests/Invex.Domain.Tests`?

---

## 7. Próximo passo

1. Consolidar a **Análise de Impacto** (`05-analise-de-impacto.md`) detalhando impacto por camada, proposta de contratos REST/DTOs/migrations, erros HTTP e matriz de riscos/mitigações.
2. Alinhar as 4 decisões pendentes acima (aprovação dos critérios, capacidade do plano Brapi, classificação de `11` entre Ações/Units, FIIs e ETFs, e estrutura de testes).
3. Somente então gerar o **Plano Técnico em etapas** (`06-plan.md`) para execução pela persona/skill de desenvolvimento (`dev-aspnet`) e validação pelo `qa`.
