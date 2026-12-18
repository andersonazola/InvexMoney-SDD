# INV-004 · Exploração do repositório (Tech Lead)

> Análise somente leitura do estado atual de `InvexMoney-APP/` e dos contratos reais expostos em `InvexMoney-API/` para sustentar a análise de impacto e o plano técnico da `INV-004`.

## 1. Estrutura e dependências do Frontend (`InvexMoney-APP/`)

- **Stack verificado em `InvexMoney-APP/package.json`:**
  - `react`: `^19.2.8`, `react-dom`: `^19.2.8`
  - `vite`: `^8.3.0` (`npm run dev`, `npm run lint`, `npm run build`)
  - `react-router-dom`: `^7.18.4`
  - `react-bootstrap`: `^2.10.10` + `bootstrap`: `^5.3.8`
  - `react-icons`: `^5.7.0`
  - `axios`: `^1.20.0`
  - **Nenhuma biblioteca de gráficos instalada.**
- **Roteamento (`src/App.jsx`):**
  - `/portifolio` já está registrada e envolvida por `<RotaProtegida><Portifolio /></RotaProtegida>`, dentro de `<AlertProvider>`.
  - `RotaProtegida.jsx` valida `tokenValido()` (expiração do JWT em `localStorage`) e redireciona para `/` quando inválido.
- **Cliente HTTP e sessão (`src/Services/client.js`, `src/Services/sessao.js`):**
  - `HTTPClient` (`axios.create({ baseURL: "http://localhost:5038" })`) anexa automaticamente `Authorization: Bearer <token>` no interceptor de request.
  - O interceptor de response já trata HTTP `401` (exceto `usuario/login`), chamando `limparSessao()` e redirecionando via `window.location.href = "/"` — atendendo nativamente `CA-02`.
- **Formatadores existentes (`src/Services/formatadores.js`):**
  - Já existem `moeda(v)`, `numero(v)`, `inteiro(v)`, `percentual(v)` (com sinal `+/-`), `horaDoServidor(iso)`, `dataCurtaIso(iso)` e `iniciaisUsuario(nome)`.
  - Ainda não existem formatadores para quantidade decimal variável (`10,5` / `200`), data completa `dd/MM/yyyy`, conversão de data ISO para `<input type="date">` (`yyyy-MM-dd`) ou parser seguro de números digitados com vírgula brasileira.
- **Padrão de alertas (`src/componentes/Alert/AlertContext.jsx`):**
  - `useAlert()` expõe `mostrarAlerta(mensagem, tipo)` (`"success"`, `"warning"`, `"danger"`), já usado em Login, Cadastro e Home.
- **Estado atual da página (`src/paginas/Portifolio/Portifolio.jsx` e `.module.css`):**
  - Exibe apenas um card placeholder *"Em construção. Aqui ficarão os ativos carteira do usuário."* usando a imagem de fundo antiga (`Home-InvexMoney.png`).
  - A referência visual moderna do projeto está em `src/paginas/Home/Home.module.css`: gradiente escuro radial (`#0e1e36 → #07101d → #050a14`), cartões escuros translúcidos (`rgba(13, 23, 39, 0.88)`), bordas `rgba(255, 255, 255, 0.09)`, tipografia `#f8fafc` / `#94a3b8` / `#64748b`, destaque ciano `#38bdf8`, verde `#22c55e`, vermelho `#ef4444`, âmbar `#f59e0b`, modais Bootstrap estilizados no tema escuro e breakpoint mobile em `max-width: 768px`.
- **Navegação (`src/componentes/TopBar/Topbar.jsx`):**
  - Já exibe marca + logo (`src/assets/logo.png`), links `Mercado` (`/home`) e `Portfólio` (`/portifolio`), nome/avatar do usuário e botão sair. Não precisa de alterações.

## 2. Contratos reais verificados no Backend (`InvexMoney-API/`)

Todos os 12 endpoints de `PortifolioController.cs` (`[Route("[controller]")]`, `[Authorize]`) já estão implementados e validados (`INV-003`):

| Verbo e Rota | Parâmetros / Body | Resposta (principais campos verificados) |
| --- | --- | --- |
| `GET /Portifolio/Resumo` | — | `carteiraVazia`, `mensagemCarteiraVazia`, `patrimonioAtual`, `quantidadeAtivos`, `totalInvestido`, `resultadoValor`, `resultadoPercentual`, `possuiAvisoParcial`, `avisos[]`, `atualizadoEm` |
| `GET /Portifolio/Distribuicao` | — | `carteiraVazia`, `patrimonioAtual`, `itens[{ identificador, nome, categoria, saldoAtual, percentual, cotacaoDisponivel }]`, `possuiAvisoParcial`, `avisos[]` |
| `GET /Portifolio/Desempenho` | `?periodo=DesdeInicio\|1M\|3M\|6M\|12M` | `carteiraVazia`, `periodo`, `maiorAltaPercentual`, `maiorQuedaPercentual`, `volatilidadePercentual`, `serie[{ data, valorCarteira, retornoAcumuladoPercentual }]`, `possuiAvisoParcial`, `avisos[]` |
| `GET /Portifolio/MeusAtivos` | `?verTodos=bool&categoria=Acoes\|Fiis\|Etfs\|RendaFixa` | `carteiraVazia`, `grupos[{ codigoGrupo, tituloGrupo, totalItens, possuiMais, itens[{ identificador, nome, quantidade, precoMedio, cotacaoAtual, saldoAtual, resultadoValor, resultadoPercentual, cotacaoDisponivel, avisoItem }] }]`, `possuiAvisoParcial`, `avisos[]` |
| `GET /Portifolio/Transacoes` | `?ticker=&dataInicio=&dataFim=` | Lista de `{ id, ticker, nomeAtivo, categoria, tipoOperacao, dataOperacao, quantidade, precoUnitario, valorTotal, dataCriacao }` |
| `POST /Portifolio/Transacoes` | `{ ticker, categoria, tipoOperacao, dataOperacao, quantidade, precoUnitario }` | `201` + `TransacaoRendaVariavelResponse` / `400` ou `503` `{ mensagem }` |
| `PUT /Portifolio/Transacoes/{id}` | Mesmo body do `POST` | `200` + `TransacaoRendaVariavelResponse` / `400`, `404`, `503` |
| `DELETE /Portifolio/Transacoes/{id}` | — | `204` / `400`, `404` |
| `GET /Portifolio/RendaFixa` | — | Lista de `{ id, nomeTitulo, tipoAplicacao, tipoIndexador, taxaContratada, valorAplicado, dataAplicacao, dataVencimento, dataResgate, valorResgatado, ativa, dataCriacao }` |
| `POST /Portifolio/RendaFixa` | `{ nomeTitulo, tipoAplicacao, tipoIndexador, taxaContratada, valorAplicado, dataAplicacao, dataVencimento, dataResgate?, valorResgatado? }` | `201` + `AplicacaoRendaFixaResponse` / `400` `{ mensagem }` |
| `PUT /Portifolio/RendaFixa/{id}` | Mesmo body do `POST` | `200` + `AplicacaoRendaFixaResponse` / `400`, `404` |
| `DELETE /Portifolio/RendaFixa/{id}` | — | `204` / `400`, `404` |

### Valores aceitos pelos enums do backend (verificados em `PortifolioApplication.cs`)

- **`categoria` (Renda Variável):** `Acao` (inclui BDRs), `Fii`, `Etf`.
- **`tipoOperacao`:** `Compra`, `Venda`.
- **`tipoAplicacao` (Renda Fixa):** `Cdb`, `TesouroDireto`, `Lci`, `Lca`, `Outro`.
- **`tipoIndexador` (Renda Fixa):** `Prefixado`, `PercentualCdi`, `PercentualSelic`, `IpcaMaisTaxa`.
- **`periodo` (Desempenho):** `DesdeInicio`, `1M`, `3M`, `6M`, `12M`.
- **`categoria` (filtro `MeusAtivos`):** `Acoes`, `Fiis`, `Etfs`, `RendaFixa`.

## 3. Achado importante para `H-03` (Colunas de Renda Fixa sem alterar backend)

- No endpoint `GET /Portifolio/MeusAtivos`, os itens do grupo `RendaFixa` retornam `identificador: "RF-{id}"`, `nome`, `precoMedio` (= valor aplicado), `saldoAtual`, `resultadoValor` e `resultadoPercentual`, mas **não** retornam `tipoAplicacao`, `tipoIndexador`, `taxaContratada` nem `dataVencimento`.
- Esses metadados já existem em `GET /Portifolio/RendaFixa`. Portanto, o frontend pode carregar `GET /Portifolio/RendaFixa` em paralelo (custo desprezível, leitura direta do banco) e cruzar `RF-${app.id}` com `item.identificador` para exibir **Tipo, Rentabilidade e Vencimento** na tabela de Renda Fixa com **zero alteração no backend**.
