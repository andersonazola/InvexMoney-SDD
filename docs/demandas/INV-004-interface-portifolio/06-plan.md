# INV-004 · Plano técnico de implementação

> **Premissa:** Executar de forma progressiva pela persona **React** (`personas/react.md`), validando `npm run lint` e `npm run build` ao final de cada etapa, e encerrando com validação real (QA/navegação) contra `InvexMoney-API` em execução. Nenhuma alteração em `InvexMoney-API/` nem em novas bibliotecas npm.

---

## Etapa 1 — Camada de serviço HTTP e formatadores

**Arquivos:**
- Criar `InvexMoney-APP/src/Services/portifolioApi.js` (12 métodos cobrindo `/Portifolio/Resumo`, `/Portifolio/Distribuicao`, `/Portifolio/Desempenho`, `/Portifolio/MeusAtivos`, CRUD `/Portifolio/Transacoes` e CRUD `/Portifolio/RendaFixa`, mais helper `extrairMensagemErro`).
- Atualizar `InvexMoney-APP/src/Services/formatadores.js` (adicionar `quantidadeFracionaria`, `dataIsoParaBr`, `dataIsoParaInput` e `converterDecimalEntrada`, mantendo 100% de retrocompatibilidade).

**Critério de pronto:** serviço tipado/documentado por JSDoc leve, sem tocar em `client.js`, passando `npm run lint`.

---

## Etapa 2 — Blocos de leitura: Resumo, Distribuição (Donut SVG) e Desempenho (Linha/Área SVG)

**Arquivos:**
- Criar `InvexMoney-APP/src/componentes/Portifolio/ResumoPortifolio.jsx` + `ResumoPortifolio.module.css` (3 KPIs com cores semânticas e suporte a `ocultarValores`).
- Criar `InvexMoney-APP/src/componentes/Portifolio/DistribuicaoCarteira.jsx` + `DistribuicaoCarteira.module.css` (gráfico donut SVG puro, rótulo central `"Total 100% da carteira"` + hover interativo, legenda completa com rolagem interna sem "Outros").
- Criar `InvexMoney-APP/src/componentes/Portifolio/DesempenhoCarteira.jsx` + `DesempenhoCarteira.module.css` (seletor dos 5 períodos `DesdeInicio`, `1M`, `3M`, `6M`, `12M`, gráfico SVG responsivo com gradiente e tooltip interativo respeitando `ocultarValores`, 3 métricas `Maior alta`, `Maior queda` e `Volatilidade`, estado de loading isolado).

**Critério de pronto:** componentes desacoplados, acessíveis (`aria-label`, foco visível), fiéis ao protótipo e responsivos (`<= 768px`).

---

## Etapa 3 — Meus Ativos (4 listas empilhadas + Ver todos) e Carteira Vazia personalizada

**Arquivos:**
- Criar `InvexMoney-APP/src/componentes/Portifolio/MeusAtivos.jsx` + `MeusAtivos.module.css` (4 grupos na ordem fixa `Acoes`, `Fiis`, `Etfs`, `RendaFixa`, ocultando categorias vazias, colunas próprias para Renda Fixa cruzando metadados de `/Portifolio/RendaFixa`, limite de 10 + botões `Ver todos` / `Ver menos`, clique no ativo abrindo histórico filtrado, indicador de `cotacaoDisponivel === false` e suporte a `ocultarValores`).
- Criar `InvexMoney-APP/src/componentes/Portifolio/CarteiraVazia.jsx` + `CarteiraVazia.module.css` (estado vazio estilizado usando `src/assets/logo.png`, mensagem convidativa e CTA principal abrindo diretamente o modal `"+ Novo lançamento"`).

**Critério de pronto:** layout limpo em desktop e rolagem horizontal controlada em tabelas no mobile, sem quebrar com 1 ou 20+ ativos.

---

## Etapa 4 — Modais de Gestão (`+ Novo lançamento` e `Histórico / Gerenciar`)

**Arquivos:**
- Criar `InvexMoney-APP/src/componentes/Portifolio/ModalNovoLancamento.jsx` + `ModalNovoLancamento.module.css`:
  - Abas **Renda Variável (B3)** e **Renda Fixa** (modo cadastro) ou formulário focado na classe correspondente (modo edição).
  - Renda Variável: Ticker, Categoria (`Acao` [incl. BDR], `Fii`, `Etf`), Operação (`Compra`/`Venda`), Data, Quantidade (decimal `> 0`), Preço unitário (`> 0`).
  - Renda Fixa: Nome/Título, Tipo (`Cdb`, `TesouroDireto`, `Lci`, `Lca`, `Outro`), Indexador (`Prefixado`, `PercentualCdi`, `PercentualSelic`, `IpcaMaisTaxa`), Taxa contratada, Valor aplicado, Data aplicação, Data vencimento; na edição, seção opcional de **Resgate** (`DataResgate` e `ValorResgatado`).
  - Validações no cliente + exibição inline de erros da API (`400` / `503`) preservando todos os campos digitados.
- Criar `InvexMoney-APP/src/componentes/Portifolio/ModalHistoricoGerenciar.jsx` + `ModalHistoricoGerenciar.module.css`:
  - Abas **Renda Variável** e **Renda Fixa**, filtro rápido por ticker/título (e pré-filtro quando aberto ao clicar em um ativo de `MeusAtivos`).
  - Botões **Editar** (reaproveita `ModalNovoLancamento` preenchido) e **Excluir** com confirmação explícita antes de chamar `DELETE`.

**Critério de pronto:** CRUD completo de Renda Variável e Renda Fixa funcionando com feedback via `useAlert` e erros claros sem perda de dados.

---

## Etapa 5 — Orquestração da página `Portifolio.jsx` e estilização global da tela

**Arquivos:**
- Refatorar `InvexMoney-APP/src/paginas/Portifolio/Portifolio.jsx` e `InvexMoney-APP/src/paginas/Portifolio/Portifolio.module.css`:
  - Cabeçalho (`SEU PATRIMÔNIO EM PERSPECTIVA`, `Portfólio`, subtítulo abrangendo B3 e Renda Fixa) + ações (`+ Novo lançamento`, `Histórico / Gerenciar`, botão de ocultar/mostrar valores).
  - Orquestração de carga paralela, estado de loading (skeletons), erro total com `"Tentar novamente"`, banner único de `avisoParcial`, alternância automática entre `CarteiraVazia` e dashboard completo, recarregamento sincronizado após qualquer CRUD e aviso informativo no rodapé.

**Critério de pronto:** `npm run lint` e `npm run build` em `InvexMoney-APP/` sem erros nem warnings.

---

## Etapa 6 — Validação integrada (QA + evidências visuais e funcionais)

- Subir `InvexMoney-API` e `InvexMoney-APP` localmente e validar os critérios `CA-01` a `CA-18` (desktop e mobile `<= 768px`):
  - Rota protegida (`/portifolio`), carteira vazia com logo, cadastro RV (decimal) e RF, KPIs, ocultar/mostrar valores, Distribuição 100% com scroll, Desempenho nos 5 períodos, 4 listas empilhadas + `Ver todos`, edição/resgate e exclusão com confirmação, validação `400`/`503`, aviso parcial e não regressão em Login/Cadastro/Mercado.
- Coletar evidências em `docs/demandas/INV-004-interface-portifolio/evidencias/` e registrar consolidado em `08-validacao.md`.
