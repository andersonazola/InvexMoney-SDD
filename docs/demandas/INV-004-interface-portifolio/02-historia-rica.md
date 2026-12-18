# INV-004 · História de usuário

> **Status:** Pronto para revisão e aprovação do responsável pelo produto. Não iniciar implementação antes da aprovação formal dos critérios de aceite em `03-criterios-de-aceite.md` e validação técnica pelo Tech Lead.

## Título (Work Item)

**Criar interface web da tela de Portfólio com visualização da carteira, privacidade de valores e gestão de lançamentos (Renda Variável B3 e Renda Fixa)**

## História

**Como** investidor autenticado no Invex Money,  
**quero** visualizar minha carteira completa na tela de Portfólio — com resumo patrimonial, opção de ocultar/mostrar valores, distribuição, desempenho por período e meus ativos agrupados — além de cadastrar, editar e excluir meus lançamentos de Renda Variável e Renda Fixa,  
**para** acompanhar de forma clara, visual e prática a evolução real dos meus investimentos em um só lugar.

## Contexto e objetivo

Na entrega anterior (`INV-003`), todo o backend da tela de **Portfólio** foi desenvolvido e validado com 12 endpoints REST autenticados, cobrindo Renda Variável da B3 (Ações, FIIs, ETFs e BDRs) e Renda Fixa com rendimento automático via Banco Central. Entretanto, a rota `/portifolio` em `InvexMoney-APP/` ainda apresenta apenas uma página provisória *"Em construção"*.

O objetivo desta demanda é **implementar toda a interface da tela de Portfólio em `InvexMoney-APP/`**, seguindo fielmente o protótipo visual ([prototipo-01-portfolio.jpg](prototipo/prototipo-01-portfolio.jpg)) e a identidade escura do Invex Money, entregando:

- Resumo patrimonial com os 3 cards de KPIs (`Patrimônio atual` + quantidade de ativos, `Total investido` e `Resultado da carteira` em R$ e %) e botão para **ocultar/mostrar valores**;
- Card **Distribuição da carteira** com gráfico de rosca (`100% da carteira`) e legenda com todos os ativos (sem grupo "Outros") e rolagem interna quando houver muitos ativos;
- Card **Desempenho da carteira** com gráfico de evolução, seletor dos 5 períodos (`Desde o início`, `1M`, `3M`, `6M`, `12M`) e indicadores de **Maior alta**, **Maior queda** e **Volatilidade**;
- Seção **Meus ativos** organizada em **4 listas empilhadas verticalmente** na ordem fixa (`Ações [incluindo BDRs]`, `FIIs`, `ETFs`, `Renda Fixa`), com limite padrão de 10 itens por lista e botão `Ver todos` / `Ver menos`;
- Fluxo completo de gestão de investimentos por meio dos botões **"+ Novo lançamento"** (modal com abas Renda Variável e Renda Fixa) e **"Histórico / Gerenciar"** (e acesso clicando no ativo) para consultar, editar (incluindo resgate em Renda Fixa) e excluir com confirmação;
- Experiência cuidada para **carteira vazia** (tela personalizada com a logo do projeto convidando a cadastrar o primeiro investimento), **carregamento**, **aviso parcial** em falhas de APIs externas e **responsividade** em desktop e mobile.

## Resultado esperado

- Um investidor recém-cadastrado que acessa `/portifolio` encontra uma tela convidativa com a logo do Invex Money e consegue registrar seu primeiro investimento em poucos cliques.
- Um investidor com ativos cadastrados visualiza instantaneamente seu patrimônio, distribuição 100%, evolução histórica nos 5 períodos e posições agrupadas nas 4 categorias, podendo expandir listas com mais de 10 ativos (`Ver todos`) e ocultar os valores em `R$` quando desejar privacidade.
- Qualquer cadastro, edição ou exclusão de lançamento (Renda Variável ou Renda Fixa) atualiza automaticamente todos os indicadores da tela, exibindo mensagens claras em sucesso e em erro.
- Falhas parciais da Brapi ou do Banco Central não quebram a experiência: o investidor vê um aviso informativo claro e continua acessando seus dados salvos.
- Nenhuma alteração é feita no backend (`InvexMoney-API/`) e nenhuma tela existente (Login, Cadastro e Mercado) sofre regressão.

## Regras de negócio

- **RN-01 — Acesso autenticado e preservação da navegação:** A tela de Portfólio permanece acessível somente para investidores autenticados na rota `/portifolio`, utilizando a `TopBar` existente com o menu `Portfólio` ativo. Caso a sessão expire ou a API retorne não autorizado (`401`), o usuário é desconectado com segurança e redirecionado para a tela de Login (`/`).
- **RN-02 — Identidade visual e fidelidade ao protótipo:** A página segue o tema escuro do Invex Money e a hierarquia visual do protótipo (`prototipo/prototipo-01-portfolio.jpg`): cabeçalho (`SEU PATRIMÔNIO EM PERSPECTIVA` / `Portfólio` / subtítulo abrangendo Renda Variável e Renda Fixa), linha dos 3 KPIs, linha com `Distribuição da carteira` e `Desempenho da carteira`, seção `Meus ativos` e aviso de rodapé.
- **RN-03 — Ações de gestão no cabeçalho:** O cabeçalho da tela disponibiliza as ações principais da carteira: botão **"+ Novo lançamento"**, botão **"Histórico / Gerenciar"** e botão de **ocultar/mostrar valores** (ícone de olho).
- **RN-04 — Privacidade visual (ocultar/mostrar valores):** O investidor pode ocultar e exibir novamente os valores monetários em `R$` com um clique (controle exclusivo no frontend, sem chamada de API). *(Hipótese `H-01` a confirmar na revisão: ao ocultar, mascarar todos os valores em `R$` dos KPIs e das tabelas, mantendo percentuais e quantidades visíveis.)*
- **RN-05 — Resumo patrimonial (3 KPIs):** Exibe **Patrimônio atual** (com a quantidade de ativos abertos logo abaixo), **Total investido** e **Resultado da carteira** (valor em `R$` e percentual sobre o valor investido, com destaque verde quando positivo, vermelho quando negativo e neutro quando zero).
- **RN-06 — Distribuição da carteira (100% com legenda rolável):** Exibe gráfico de rosca (donut) com rótulo central `"Total 100% da carteira"` e legenda com **todos** os ativos abertos retornados pela API (sem agrupamento em "Outros"). Quando houver muitos ativos, a legenda utiliza **rolagem interna (scroll)** para preservar o equilíbrio visual do card.
- **RN-07 — Desempenho da carteira e 5 períodos:** Exibe o gráfico de evolução patrimonial, seletor com exatamente os 5 períodos (`Desde o início`, `1M`, `3M`, `6M` e `12M`, iniciando em `Desde o início`) e os indicadores **Maior alta**, **Maior queda** e **Volatilidade** da carteira inteira no período selecionado. A troca de período recarrega o desempenho com feedback visual de carregamento.
- **RN-08 — "Meus ativos" em 4 listas empilhadas na ordem fixa:** Exibe as posições abertas em **4 listas empilhadas verticalmente** na ordem fixa: **1) Ações (incluindo BDRs)**, **2) FIIs**, **3) ETFs** e **4) Renda Fixa**, cada uma com título da categoria e total de ativos. *(Hipóteses `H-02` e `H-03` a confirmar na revisão: exibir apenas categorias que tenham ativos abertos mantendo a ordem fixa, e usar colunas próprias para Renda Fixa refletindo Valor aplicado, Rentabilidade/Vencimento, Saldo atual e Resultado.)*
- **RN-09 — Encurtamento em 10 ativos e expansão "Ver todos":** Cada lista exibe por padrão no máximo **10 ativos**. Quando a categoria possuir mais de 10 ativos abertos, exibe o botão **"Ver todos"** (consultando a lista completa daquela categoria na API) e permite recolher novamente com **"Ver menos"**.
- **RN-10 — Cadastro de lançamentos (Modal "+ Novo lançamento"):** O botão **"+ Novo lançamento"** (tanto no topo quanto na tela de carteira vazia) abre um modal com abas para **Renda Variável (B3)** (ticker, compra/venda, data, quantidade fracionária `> 0`, preço unitário `> 0`) e **Renda Fixa** (nome/título, tipo de aplicação, valor aplicado `> 0`, data da aplicação, vencimento e rentabilidade: Prefixado, `% CDI`, `% Selic` ou `IPCA + taxa`). Ao concluir com sucesso, exibe alerta de confirmação, fecha o modal e atualiza todos os blocos da tela.
- **RN-11 — Histórico, edição e exclusão de lançamentos:** O botão **"Histórico / Gerenciar"** (e o clique sobre um ativo na seção "Meus ativos", abrindo o histórico filtrado) abre a área de gerenciamento listando transações de Renda Variável e aplicações de Renda Fixa, permitindo **editar** registros (inclusive informar/editar resgate em Renda Fixa) e **excluir** com diálogo de confirmação explícito. Após salvar ou excluir, todos os dados da tela são recarregados.
- **RN-12 — Validações de entrada e mensagens de erro da API:** Os formulários validam preenchimento obrigatório e valores básicos no cliente e exibem de forma clara todas as mensagens de erro retornadas pela API (ex.: venda maior que saldo, data futura, exclusão retroativa que geraria saldo negativo, vencimento inválido ou indisponibilidade da Brapi — HTTP `400` / `503`), preservando os dados já digitados pelo investidor.
- **RN-13 — Estado de carteira vazia personalizado:** Quando a API sinalizar `carteiraVazia: true`, a tela substitui os gráficos e listas vazias por um painel personalizado e estilizado exibindo a **logo oficial do Invex Money** (`logo.png`), uma mensagem convidativa incentivando o usuário a começar a acompanhar seus investimentos e um botão principal que abre diretamente o modal **"+ Novo lançamento"**.
- **RN-14 — Carregamento, aviso parcial e falha de rede:** Exibe indicador de carregamento durante as buscas iniciais e trocas de período. Quando a API retornar `avisoParcial: true` (falha parcial na Brapi ou Banco Central), apresenta um aviso informativo discreto mantendo os dados salvos visíveis (quantidade, preço médio/valor aplicado) e sinalizando os ativos sem cotação/índice atualizado no momento. Em falha total de comunicação, exibe mensagem amigável com botão **"Tentar novamente"**.
- **RN-15 — Rodapé informativo, responsividade e isolamento de escopo:** O rodapé exibe o aviso *"Valores sem custos operacionais, impostos ou proventos. Esta visualização não representa uma recomendação de investimento."* A tela se adapta bem a desktop e dispositivos móveis. Nenhuma alteração é feita no backend (`InvexMoney-API/`) nem nas telas existentes.

## Priorização sugerida (MoSCoW)

- **Must (obrigatório nesta entrega):** `RN-01` a `RN-15` — layout completo fiel ao protótipo, KPIs, ocultar/mostrar valores, Distribuição 100% com scroll, Desempenho nos 5 períodos, 4 listas empilhadas com limite de 10 e `Ver todos`, modais de `+ Novo lançamento` e `Histórico / Gerenciar` (CRUD RV e RF), carteira vazia personalizada com logo, aviso parcial e responsividade.
- **Should:** filtro rápido por ticker/tipo dentro do modal `"Histórico / Gerenciar"` para facilitar a localização de lançamentos em carteiras com muito histórico.
- *A priorização final cabe ao responsável pelo negócio.*

## Fora de escopo

- Alterações no backend (`InvexMoney-API/`), banco de dados, migrations ou contratos REST já entregues na `INV-003`.
- Alterações visuais ou funcionais nas telas de Login (`/`), Cadastro (`/cadastro`), Mercado (`/home`) ou na lógica da `TopBar`.
- Custos operacionais (corretagem/taxas), impostos (IR/IOF) e proventos (dividendos, JCP, rendimentos de FIIs).
- Exportação de relatórios (PDF/CSV), importação de notas de corretagem ou recomendações automáticas de investimento.

## Próximo passo (handoff para o Tech Lead)

Após a aprovação dos critérios de aceite em `03-criterios-de-aceite.md` (e confirmação das hipóteses `H-01` a `H-03`), encaminhar ao **Tech Lead** (`personas/tech-lead.md`) para explorar `InvexMoney-APP/`, definir a arquitetura de componentes e o serviço HTTP (`portifolioApi.js`), decidir a abordagem de gráficos (biblioteca vs. SVG nativo) e montar o plano técnico de implementação.

## Tags sugeridas

`frontend`, `react`, `portfolio`, `interface`, `renda-variavel`, `renda-fixa`, `INV-004`
