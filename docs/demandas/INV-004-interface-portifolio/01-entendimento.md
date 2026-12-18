# INV-004 · Entendimento da demanda

> Fato é o que foi informado ou verificado no repositório. Hipótese é interpretação ainda sem confirmação. Pergunta é lacuna a responder. Este documento não aprova nada.

## 1. Problema, usuário e valor

- **Problema:** Todo o backend da tela de **Portfólio** foi concluído e validado na `INV-003` (12 endpoints REST autenticados para Renda Variável na B3 e Renda Fixa), porém a rota `/portifolio` em `InvexMoney-APP/` ainda exibe apenas um cartão provisório (*"Em construção. Aqui ficarão os ativos carteira do usuário."*). Sem a interface, o investidor não consegue cadastrar seus investimentos nem visualizar seu patrimônio, distribuição, desempenho e ativos no sistema.
- **Usuário:** Investidor autenticado no Invex Money que deseja registrar e gerenciar seus lançamentos (Renda Variável da B3 e Renda Fixa) e acompanhar visualmente sua carteira de investimentos em desktop e dispositivos móveis.
- **Valor:** Entregar a experiência completa da tela de **Portfólio** seguindo o protótipo visual e o padrão escuro do Invex Money, conectada aos endpoints reais da `INV-003`, com privacidade visual (ocultar/mostrar valores), estado de boas-vindas personalizado para novos investidores e resiliência visual diante de falhas temporárias de APIs externas.

## 2. Fluxo e regras

### Leitura do que existe hoje (verificado no repositório)

| Bloco / Área | Estado atual verificado | Lacunas para a INV-004 |
| --- | --- | --- |
| **Tela `/portifolio` (`InvexMoney-APP`)** | `Portifolio.jsx` protegido por `RotaProtegida`, usando `Topbar` e tema escuro com um card placeholder *"Em construção"*. | Construir toda a interface de leitura (KPIs, Distribuição, Desempenho, Meus ativos) e os modais de cadastro e gestão de lançamentos. |
| **Navegação (`TopBar`)** | Já possui link ativo para `/home` (`Mercado`) e `/portifolio` (`Portfólio`), avatar com iniciais e botão de sair. | Apenas reutilizar a `TopBar` existente, sem alterar sua lógica. |
| **Camada de serviços (`src/Services/`)** | Possui `client.js` (Axios), `sessao.js`, `formatadores.js`, `loginAPI.js`, `usuarioAPI.js` e `mercadoApi.js`. | Ainda não existe módulo de integração HTTP para os 12 endpoints do `PortifolioController` (`/Portifolio/*`). |
| **Identidade visual e ativos (`src/assets/`)** | Tema escuro consolidado nas telas de Mercado (`INV-001`), Login e Cadastro (`INV-002`); logo oficial disponível em `src/assets/logo.png`; componente global de feedback `Alert` (`AlertContext`). | `docs/ui.md` ainda não documenta formalmente a paleta/tokens; usar o protótipo e a tela de Mercado como referência visual. |
| **Backend (`InvexMoney-API`)** | `PortifolioController` entregue e validado (`INV-003`) com 12 endpoints autenticados (`Resumo`, `Distribuicao`, `Desempenho`, `MeusAtivos`, CRUD de `Transacoes` e CRUD de `RendaFixa`), `carteiraVazia` e `avisoParcial`. | **Fora de escopo desta US** (consumir os contratos já prontos, sem alterar backend). |

### Fatos confirmados

| Ref. | Fato |
| --- | --- |
| F-01 | O foco exclusivo da **INV-004** é o **frontend (interface e integração HTTP)** da tela de Portfólio (`/portifolio`) em `InvexMoney-APP/`, consumindo os endpoints entregues na `INV-003`; nenhuma regra de backend é alterada nesta US (informado pelo solicitante). |
| F-02 | A referência visual oficial da tela é o protótipo salvo em `prototipo/prototipo-01-portfolio.jpg`, contendo: cabeçalho `Portfólio`, 3 cards de resumo (`Patrimônio atual` + quantidade de ativos, `Total investido` e `Resultado da carteira`), `Distribuição da carteira` (rosca 100% + legenda), `Desempenho da carteira` (gráfico + seletor de período + `Maior alta`, `Menor queda` e `Volatilidade`), seção `Meus ativos` (`Ver todos`) e aviso de rodapé. |
| F-03 | A tela é acessada exclusivamente por investidores autenticados na rota protegida `/portifolio`, preservando a `TopBar` existente e sem regressão nas telas de Login, Cadastro e Mercado (verificado no repositório). |
| F-04 | O gerenciamento de lançamentos (Renda Variável B3 e Renda Fixa) seguirá a **Opção A**: botão principal **"+ Novo lançamento"** no topo da tela abrindo modal com abas *Renda Variável* e *Renda Fixa* + botão **"Histórico / Gerenciar"** (e acesso pelo clique no ativo) para visualizar lançamentos, editar e excluir com confirmação (confirmado em P-01). |
| F-05 | A seção **Meus ativos** exibirá **4 listas empilhadas verticalmente** na ordem fixa (**1) Ações [incluindo BDRs]**, **2) FIIs**, **3) ETFs** e **4) Renda Fixa**), com limite padrão de **10 ativos por lista**, contador e botão **`Ver todos` / `Ver menos`** para expandir ou recolher a lista completa (confirmado em P-02 e herdado da `INV-003`). |
| F-06 | A tela incluirá o **botão de ocultar/mostrar valores** (privacidade visual controlada no frontend), conforme previsto em `docs/product.md` e `INV-003` (confirmado em P-03). |
| F-07 | Na **Distribuição da carteira**, todos os ativos abertos são exibidos somando 100% (sem grupo "Outros"), utilizando **rolagem interna (scroll)** na legenda quando houver muitos ativos para não deformar a altura do card (confirmado em P-04). |
| F-08 | No card **Desempenho da carteira**, o seletor oferece exatamente os 5 períodos (`Desde o início`, `1M`, `3M`, `6M` e `12M`) e exibe **Maior alta**, **Maior queda** e **Volatilidade** da carteira inteira no período selecionado (herdado da `INV-003` e protótipo). |
| F-09 | Em **carteira vazia** (`carteiraVazia: true`), a tela exibe uma mensagem personalizada e estilizada com a **logo oficial do projeto** (`logo.png`) convidando o usuário a começar a investir, com botão principal abrindo diretamente o modal de **cadastrar o primeiro investimento** (confirmado em P-05 e herdado da `INV-003`). |
| F-10 | O subtítulo do cabeçalho será ajustado para abranger toda a carteira de investimentos (B3 + Renda Fixa), em vez de mencionar apenas "bolsa brasileira" (confirmado em P-05). |
| F-11 | Em **falha parcial de API externa** (`avisoParcial: true` na resposta do backend), a interface exibe um aviso claro mantendo visíveis os dados salvos do investidor (quantidade, preço médio/valor aplicado), sem quebrar a página (herdado da `INV-003`). |
| F-12 | O aviso informativo no rodapé deixa explícito que os valores não incluem custos operacionais, impostos ou proventos e que a tela não representa recomendação de investimento (presente no protótipo e herdado da `INV-003`). |

## 3. Hipóteses (a confirmar na revisão dos critérios de aceite)

- **H-01 — Escopo do botão ocultar/mostrar valores:** Ao ativar o modo oculto, todos os valores monetários em `R$` da tela (os 3 cards de resumo e as colunas financeiras de "Meus ativos") são mascarados (ex.: `R$ •••••`), mantendo percentuais e quantidades visíveis para preservar a utilidade analítica sem expor o patrimônio em reais. *(Ajustável caso o responsável pelo produto prefira ocultar apenas o card "Patrimônio atual".)*
- **H-02 — Categorias sem ativos em "Meus ativos":** Quando a carteira possui ativos em apenas parte das 4 categorias (ex.: apenas Ações e Renda Fixa), exibir apenas as seções que contêm ativos abertos, mantendo sempre a ordem fixa (`Ações → FIIs → ETFs → Renda Fixa`), para evitar tabelas vazias poluindo a página. *(Ajustável caso prefira exibir cabeçalhos vazios para todas as 4 listas.)*
- **H-03 — Colunas da lista de Renda Fixa:** Na 4ª lista (`Renda Fixa`), exibir colunas próprias adequadas aos dados retornados pelo backend (ex.: Título/Tipo, Valor aplicado, Rentabilidade/Vencimento, Saldo atual e Resultado em R$ e %), em vez de manter colunas de Renda Variável como "Cotação" com traço. *(Ajustável na revisão.)*
- **H-04 — Atualização automática pós-lançamento:** Após cadastrar, editar ou excluir qualquer transação de Renda Variável ou aplicação de Renda Fixa, a tela recarrega automaticamente Resumo, Distribuição, Desempenho e Meus ativos para manter todos os números sincronizados.

## 4. Perguntas abertas, por prioridade

Todas as perguntas de produto foram respondidas pelo solicitante antes da geração dos documentos da `INV-004`:

| ID | Pergunta | Status | Decisão registrada |
| --- | --- | --- | --- |
| P-01 | Como o usuário deve cadastrar, consultar histórico, editar e excluir investimentos (RV e RF) na tela? | **Respondida** | **Opção A** — Botão principal `"+ Novo lançamento"` no topo (modal com abas Renda Variável e Renda Fixa) + botão `"Histórico / Gerenciar"` (e clique no ativo) para listar, editar e excluir com confirmação (`F-04`). |
| P-02 | Como organizar visualmente as 4 listas de "Meus ativos" (`Ações`, `FIIs`, `ETFs`, `Renda Fixa`) e o `Ver todos`? | **Respondida** | **Opção A** — 4 listas empilhadas verticalmente na ordem fixa, com limite de 10 ativos por lista e botão `Ver todos` / `Ver menos` (`F-05`). |
| P-03 | Incluir o botão de ocultar/mostrar valores do patrimônio nesta US? | **Respondida** | **Sim** — incluir o botão de ocultar/mostrar valores na interface (`F-06`). |
| P-04 | Como exibir a legenda da "Distribuição da carteira" quando houver muitos ativos? | **Respondida** | **Opção A** — Exibir todos os ativos (sem "Outros") com rolagem interna (scroll) na legenda (`F-07`). |
| P-05 | Botão da carteira vazia abre direto o modal de primeiro lançamento? Ajustar subtítulo para incluir Renda Fixa? Gerar pasta completa da demanda com PDF e Markdowns? | **Respondida** | **Sim** para todos os pontos (`F-09`, `F-10` e entregáveis completos da pasta `INV-004-interface-portifolio/`). |

## 5. Riscos, dependências e o que não foi verificado

- **Escolha de biblioteca gráfica (Tech Lead):** O `InvexMoney-APP` atual utiliza `react-bootstrap`, `react-icons` e `axios`. Para renderizar o gráfico de rosca (`Distribuição da carteira`) e o gráfico de linha/área (`Desempenho da carteira`) de forma responsiva e acessível, o Tech Lead precisará avaliar se adota uma biblioteca de gráficos ou SVG nativo (respeitando a regra do `AGENTS.md` de não introduzir bibliotecas sem aprovação do Tech Lead).
- **Limitação do plano gratuito da Brapi no cadastro ao vivo:** Conforme validado na `INV-003`, com o token atual da Brapi em ambiente local, tickers fora do plano gratuito retornam HTTP `503` tratado pelo backend. A interface precisa apresentar essa mensagem de erro de forma clara e amigável no modal de cadastro, sem quebrar ou limpar o formulário.
- **Autenticação e sessão expirada:** O `client.js` precisa lidar de forma consistente com respostas `401` vindas dos endpoints `/Portifolio/*`, limpando sessão e redirecionando para `/` sem exibir telas quebradas.
- **Consistência visual sem Design System documentado:** `docs/ui.md` ainda não formaliza tokens de cor e tipografia; a equipe deverá manter aderência aos estilos já estabelecidos em `Home.module.css`, `TopBar.module.css` e no protótipo `prototipo-01-portfolio.jpg`.
- **Não verificado nesta etapa:** Estrutura interna dos componentes de `Home` (`Home.module.css`, `BuscaAtivo`, `Destaques`), `package.json` do frontend e tratamento global de interceptor `401` em `src/Services/client.js` (escope de exploração técnica do Tech Lead).

## 6. Fora de escopo

- Qualquer alteração em regras de negócio, cálculos financeiros, banco de dados, stored procedures ou endpoints no backend (`InvexMoney-API/`).
- Alterações funcionais ou visuais nas telas de **Login** (`/`), **Cadastro** (`/cadastro`), **Mercado** (`/home`) ou na lógica da `TopBar`.
- Cálculo ou exibição de custos operacionais (corretagem/emolumentos), impostos (IR, IOF) e proventos (dividendos, JCP, rendimentos de FIIs).
- Exportação de relatórios (PDF/CSV/Excel), importação de notas de corretagem ou integração com B3/CEI.
- Recomendações automáticas de compra, venda ou rebalanceamento.

## 7. Próximo passo (handoff para o Tech Lead)

1. Revisar e aprovar formalmente a História de Usuário (`02-historia-rica.md` / `INV-004-Historia-de-Usuario.pdf`) e os Critérios de Aceite (`03-criterios-de-aceite.md`), confirmando também as hipóteses `H-01`, `H-02` e `H-03`.
2. Encaminhar a demanda aprovada ao **Tech Lead** (`personas/tech-lead.md`) para exploração do frontend (`InvexMoney-APP/`), análise de impacto e plano técnico cobrindo:
   - Estrutura de componentes da tela de Portfólio, modais (`+ Novo lançamento` e `Histórico / Gerenciar`) e serviço HTTP (`portifolioApi.js`) consumindo os 12 endpoints da `INV-003`.
   - Decisão técnica para renderização dos gráficos (rosca de Distribuição e linha/área de Desempenho) respeitando o `AGENTS.md`.
   - Estratégia de carregamento paralelo das consultas, atualização pós-CRUD, tratamento de `401`, `400`, `503`, `avisoParcial` e `carteiraVazia`.
   - Padrão de responsividade (desktop e mobile) e plano de validação visual/funcional.
3. Somente após critérios aprovados e plano técnico validado, iniciar o desenvolvimento com a persona React (`personas/react.md`).
