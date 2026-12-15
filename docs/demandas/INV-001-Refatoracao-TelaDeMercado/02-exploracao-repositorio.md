# INV-001 · Exploração do repositório

> Análise técnica somente leitura realizada pelo Tech Lead com base em [INV-001-Historia-de-Usuario.pdf](./INV-001-Historia-de-Usuario.pdf), [01-entendimento.md](./01-entendimento.md), `AGENTS.md`, `docs/architecture.md` e leitura direcionada dos arquivos do fluxo de Mercado. Nenhum código de produção foi alterado e nenhum teste foi executado.

## Arquivos e símbolos relevantes

| Camada | Arquivo | Símbolos / Observação |
| --- | --- | --- |
| **Solution / Projetos** | `InvexMoney-API/InvexMoney.sln` e `src/*/*.csproj` | 5 projetos (`Api`, `Application`, `Domain`, `Repository`, `Services`), todos em `<TargetFramework>net8.0</TargetFramework>`. **Sem projeto de testes.** |
| **Api (Composition Root)** | `InvexMoney-API/src/Invex.Api/Program.cs` | Registra EF Core (`InvexContext`), repositórios, `BrapiService` (`AddScoped`), `BancoCentralService` (`AddHttpClient`), `AIService`, `RelatorioApplication`, JWT, CORS (`http://localhost:5173`) e Swagger. `TimeProvider.System` está registrado duas vezes (`L24` e `L46`). Sem `IMemoryCache`. |
| **Api (Controllers)** | `InvexMoney-API/src/Invex.Api/Controllers/BrapiController.cs` | `[Authorize]`. `GET /Brapi/ObterAtivos` expõe `List<TickerResponse>` (DTO de `Services`). `GET /Brapi/DestaquesDoDia` contém lógica de mapeamento, ordenação, `Take(5)`, contagem (`AtivoSubindo`/`AitvoCaindo`) e `DataReferencia = DateTime.Now` diretamente no controller, sem filtro de elegibilidade. |
| **Api (Controllers)** | `InvexMoney-API/src/Invex.Api/Controllers/BancoCentralController.cs` | `[Authorize]`. `ObterSelic` (série `432`, qtd `1`), `ObterIpca` (série `13522`, qtd `1`), `ObterPtax` (série `1`, qtd `1`). Chama `IBancoCentralService` diretamente, sem `Application`. |
| **Api (Controllers)** | `InvexMoney-API/src/Invex.Api/Controllers/RelatorioController.cs` | `[Authorize]`. Delega para `IRelatorioApplication` (`GerarRelatorio`, `UltimoRelatorio`). Typo `mensgaem` no retorno `404` (`L32`). |
| **Application (Casos de uso)** | `InvexMoney-API/src/Invex.Application/RelatorioApplication.cs` | Aplica cache de 5 minutos (`IntervaloCache`), retorna `RelatorioResponse` com `Reaproveitado = true/false`, chama Brapi (100 ativos, envia 10 à IA) e persiste via `IRelatorioReposirory` (typo no nome da interface). |
| **Application (DTOs)** | `InvexMoney-API/src/Invex.Application/Dtos/Response/DestaquesResponse.cs`, `AtivoResponse.cs`, `RelatorioResponse.cs`, `IndicadorResponse.cs` | `DestaquesResponse` tem typo `AitvoCaindo`. `IndicadorResponse` (`Nome`, `Valor`, `Variacao`, `Unidade`) já existe mas **não é utilizado**. `RelatorioResponse` já devolve `Reaproveitado`. |
| **Repository** | `InvexMoney-API/src/Invex.Repository/RelatorioRepository.cs` | Usa Dapper com stored procedures (`sp_CriarRelatorio`, `sp_AtualizarRelatorio`, `sp_ObterUltimoRelatorio`). Não há persistência para cotações ou indicadores. |
| **Services (Brapi)** | `InvexMoney-API/src/Invex.Services/BrapiService/BrapiService.cs` e `Dtos/Response/{BrapiTickersResponse,TickerResponse,QuoteResponse}.cs` | Apenas `ObterAtivosAsync(int limite)` (`/api/v2/tickers?type=stock&sortBy=marketCap&sortOrder=desc&limit={limite}`). Cria `new HttpClient()` no construtor. Não possui método para índices (`^BVSP`) nem campos de status de pregão/tipo de ativo. |
| **Services (Banco Central)** | `InvexMoney-API/src/Invex.Services/BancoCentralService/BancoCentralService.cs` e `Dtos/Response/BancoCentralResponse.cs` | `ObterUltimosValores(int codigo, int quantidade)` lê `Data` e `Valor` da API SGS do BCB, mas devolve apenas `List<decimal>` (descartando `Data`). |
| **APP (Roteamento e HTTP)** | `InvexMoney-APP/src/App.jsx`, `src/Services/client.js`, `src/Services/mercadoApi.js`, `src/Services/formatadores.js` | `react 19`, `react-bootstrap 2.10`, `bootstrap 5.3`, `react-icons 5.7`, `react-router-dom 7.18`, `axios 1.20`. **Sem Tailwind, `lucide-react` ou testes.** `client.js` anexa Bearer e trata `401` voltando para `/`. `formatadores.js` já formata moeda, número, percentual e hora UTC→local. |
| **APP (Tela Mercado)** | `InvexMoney-APP/src/paginas/Home/Home.jsx` e `Home.module.css` | Carrega `DestaquesDoDia` a cada 5 min; `catch {}` engole erro e mantém `<Spinner />` infinito na 1ª falha. Modal básico de ativo. CSS escuro com `@media (max-width: 768px)` e `@media print`. Importa `MercadoApi` com M maiúsculo (arquivo é `mercadoApi.js`). |
| **APP (Componentes)** | `Indicadores.jsx`, `Relatorio.jsx`, `Relatorio.module.css`, `Destaques.jsx`, `Topbar.jsx`, `TopBar.module.css`, `AlertContext.jsx` | `Indicadores.jsx` usa `Promise.all` + `catch {}` (falha de 1 indicador derruba os 3). `Relatorio.jsx` ignora `Reaproveitado`, exibe texto completo e não importa `Relatorio.module.css`. `Destaques.jsx` sem posição, barra ou seta. `AlertContext.jsx` fecha alerta automaticamente em 2s. |

## O que foi lido e o que NÃO foi lido

- **Lido:** documentação da demanda (`INV-001-Historia-de-Usuario.pdf`, `01-entendimento.md`), documentação do repositório (`AGENTS.md`, `docs/architecture.md`, `docs/product.md`, `docs/ui.md`), solução/CSPROJs (apenas `TargetFramework`), `Program.cs`, controllers/DTOs/serviços/repositório do fluxo de Mercado e Relatório, e componentes/serviços/CSS da tela `Home` (`InvexMoney-APP`).
- **NÃO lido (fora do escopo da demanda ou restrito):** telas e código de `Login`, `Cadastro`, `Portifolio`, `Usuario*`, `AIService.cs`, `Migrations/`, `Alert.jsx`/`Alert.module.css`, arquivos de configuração com segredos (`appsettings*`, `.env`) e o link interativo do protótipo Lovable (usado apenas o trecho de código enviado e as 4 capturas em `prototipo/`).

## Padrões encontrados e divergências

### Padrões positivos já estabelecidos
- Autenticação JWT ponta a ponta (`[Authorize]`, `RotaProtegida`, interceptor `401` em `client.js`).
- Padrão `Controller → Application → Repository/Services` já implementado no módulo de `Relatorio`.
- Formatação `pt-BR` centralizada em `formatadores.js` e estilo de impressão (`@media print`) já previsto em `Home.module.css` e `TopBar.module.css`.
- Listagem da Brapi já vem ordenada por `marketCap desc`, facilitando a montagem da faixa de cotações (`RN-17`).

### Divergências e dívidas técnicas observadas
1. **Lógica de negócio em controllers:** `BrapiController` e `BancoCentralController` não passam por `Invex.Application`, contrariando `AGENTS.md`.
2. **Exposição de DTO de `Services`:** `BrapiController.ObterAtivos` devolve `TickerResponse` diretamente.
3. **Gestão de `HttpClient`:** `BrapiService` instancia `new HttpClient()` em serviço `Scoped` (risco de exaustão de sockets), diferente de `BancoCentralService` que usa `AddHttpClient`.
4. **Erros silenciosos e carregamento infinito:** `catch {}` em `Home.jsx` e `Indicadores.jsx` viola `RN-03`, `RN-13` e `RN-14`.
5. **Inconsistência de case nos imports:** `MercadoApi` vs. `mercadoApi.js` (risco de quebra em ambientes Linux/CI).
6. **Stack do protótipo vs. projeto real:** protótipo Lovable usa Tailwind + `lucide-react` + `@tanstack/react-router`; projeto real usa `react-bootstrap` + CSS Modules + `react-icons` + `react-router-dom`.
7. **Typos e redundâncias:** `AitvoCaindo`, `IRelatorioReposirory`, `mensgaem`, `Relatorio.module.css` não importado e `AddSingleton(TimeProvider.System)` duplicado em `Program.cs`.
8. **Sem testes automatizados:** nenhum projeto xUnit ou runner de testes no frontend.
