# INV-004 · Critérios de aceite

> Só são válidos depois de aprovados pelo responsável do negócio.

## Acesso, navegação e identidade visual

| ID | Dado | Quando | Então |
| --- | --- | --- | --- |
| CA-01 | Que um visitante não autenticado tenta acessar `/portifolio` ou que um investidor autenticado navega pelo menu `Portfólio` na `TopBar` | Acessa a rota `/portifolio` | O visitante não autenticado é redirecionado para o Login (`/`). O investidor autenticado visualiza a tela de Portfólio com a `TopBar` preservada e o item `Portfólio` destacado. |
| CA-02 | Que o investidor está na tela de Portfólio e sua sessão/token JWT expira (`401`) | A tela realiza uma consulta ou ação na API | A sessão é encerrada com segurança, é exibido aviso apropriado e o investidor é redirecionado para o Login (`/`), sem exibir dados quebrados. |
| CA-03 | Que o investidor autenticado visualiza a tela de Portfólio com ativos | Inspeciona a organização visual e os textos da tela | A tela segue o tema escuro do Invex Money e a estrutura do protótipo (`prototipo/prototipo-01-portfolio.jpg`), apresentando cabeçalho com subtítulo abrangendo Renda Variável e Renda Fixa, botões `"+ Novo lançamento"`, `"Histórico / Gerenciar"` e ocultar/mostrar valores, os blocos de Resumo, Distribuição, Desempenho, Meus ativos e o aviso informativo no rodapé. |

## Resumo patrimonial e privacidade visual

| ID | Dado | Quando | Então |
| --- | --- | --- | --- |
| CA-04 | Que o investidor possui ativos abertos na carteira | A tela carrega os dados do resumo patrimonial | Os 3 cards exibem **Patrimônio atual** (com quantidade de ativos abertos), **Total investido** e **Resultado da carteira** (em `R$` e `%` sobre o valor investido), formatados em padrão brasileiro (`R$`) e com cor verde para resultado positivo, vermelha para negativo e neutra para zero. |
| CA-05 | Que o investidor está visualizando sua carteira | Aciona o botão de **ocultar/mostrar valores** (ícone de olho) | Os valores monetários em `R$` da tela são imediatamente mascarados (ex.: `R$ •••••`) sem disparar chamadas à API; ao acionar novamente, os valores voltam a ser exibidos normalmente. |

## Distribuição e Desempenho da carteira

| ID | Dado | Quando | Então |
| --- | --- | --- | --- |
| CA-06 | Que o investidor possui posições abertas (inclusive em grande quantidade, ex.: mais de 10 ativos) | Visualiza o card **Distribuição da carteira** | O gráfico de rosca exibe `"Total 100% da carteira"` no centro e a legenda lista **todos** os ativos abertos (sem grupo "Outros") com seus percentuais sobre o Patrimônio atual, utilizando rolagem interna na legenda quando houver muitos itens sem distorcer o layout do card. |
| CA-07 | Que o investidor possui histórico de carteira | Visualiza o card **Desempenho da carteira** e alterna o seletor entre `Desde o início`, `1M`, `3M`, `6M` e `12M` | O gráfico de evolução patrimonial e as 3 métricas (**Maior alta**, **Maior queda** e **Volatilidade** da carteira inteira) são atualizados para o período selecionado, exibindo feedback de carregamento durante a troca. |

## Meus ativos (4 listas empilhadas e expansão "Ver todos")

| ID | Dado | Quando | Então |
| --- | --- | --- | --- |
| CA-08 | Que o investidor possui ativos abertos em diferentes classes (Ações, BDRs, FIIs, ETFs e Renda Fixa) | Visualiza a seção **Meus ativos** | As posições são exibidas em **4 listas empilhadas verticalmente** na ordem fixa: **1) Ações (incluindo BDRs)**, **2) FIIs**, **3) ETFs** e **4) Renda Fixa**, com título da categoria, contador de ativos, valores formatados em `R$`/`%` e cores semânticas no resultado. |
| CA-09 | Que uma categoria possui mais de 10 ativos abertos | Visualiza a lista no estado padrão e aciona **"Ver todos"** (e depois **"Ver menos"**) | Inicialmente são exibidos no máximo 10 ativos com indicação do total e botão **"Ver todos"**; ao clicar em **"Ver todos"**, todos os ativos abertos daquela categoria são carregados e exibidos; ao clicar em **"Ver menos"**, a lista volta ao limite de 10 itens. |

## Cadastro e gestão de lançamentos (Renda Variável e Renda Fixa)

| ID | Dado | Quando | Então |
| --- | --- | --- | --- |
| CA-10 | Que o investidor abre o modal **"+ Novo lançamento"** na aba **Renda Variável (B3)** | Preenche uma compra ou venda válida (inclusive com quantidade decimal/fracionária, ex.: `10,5`) e confirma | O lançamento é enviado à API, uma mensagem de sucesso é exibida, o modal é fechado e todos os blocos da carteira (Resumo, Distribuição, Desempenho e Meus ativos) são atualizados automaticamente. |
| CA-11 | Que o investidor abre o modal **"+ Novo lançamento"** na aba **Renda Fixa** | Preenche uma aplicação válida (`Prefixado`, `% CDI`, `% Selic` ou `IPCA + taxa`) com valor, datas e taxa e confirma | A aplicação é salva na API, uma mensagem de sucesso é exibida, o modal é fechado e a nova aplicação passa a compor imediatamente o Resumo, a Distribuição, o Desempenho e a lista **Renda Fixa**. |
| CA-12 | Que o investidor possui lançamentos cadastrados | Abre **"Histórico / Gerenciar"** (ou clica em um ativo na tabela "Meus ativos") e **edita** uma transação de Renda Variável ou uma aplicação/resgate de Renda Fixa | O formulário carrega os dados atuais do registro; ao salvar alterações válidas, a tela exibe confirmação e recarrega todos os indicadores e listas da carteira com os valores recalculados. |
| CA-13 | Que o investidor visualiza um lançamento em **"Histórico / Gerenciar"** | Aciona **Excluir** e confirma no diálogo de confirmação | A exclusão só ocorre após confirmação explícita; confirmada, o registro é removido na API, a tela exibe mensagem de sucesso e recarrega toda a carteira (entrando em estado de carteira vazia caso fosse o último ativo). |
| CA-14 | Que o investidor informa dados inválidos no formulário (campos vazios, valores `<= 0`, data futura, venda acima do saldo, exclusão retroativa que geraria saldo negativo) ou ocorre indisponibilidade de cotação na API (`400` / `503`) | Submete o cadastro, edição ou exclusão | A tela exibe mensagem clara e compreensível de validação ou do erro retornado pela API sem fechar o modal e sem apagar os dados preenchidos pelo usuário. |

## Estados de borda, resiliência, responsividade e não regressão

| ID | Dado | Quando | Então |
| --- | --- | --- | --- |
| CA-15 | Que o investidor autenticado ainda não possui nenhum ativo em carteira (`carteiraVazia: true`) | Acessa a tela de Portfólio | A tela exibe um estado vazio personalizado e estilizado contendo a **logo oficial do Invex Money** (`logo.png`), mensagem convidativa para começar a investir e botão principal que abre diretamente o modal **"+ Novo lançamento"**. |
| CA-16 | Que a API retorna `avisoParcial: true` por falha temporária na Brapi ou no Banco Central | O investidor consulta a tela de Portfólio | A tela permanece funcional, exibe um banner informativo claro avisando sobre a indisponibilidade parcial de cotações/índices, mantém os dados salvos (quantidade, preço médio/valor aplicado) e sinaliza os ativos sem atualização no momento. |
| CA-17 | Que os dados estão carregando ou ocorre falha total de comunicação com a API | A tela realiza a carga inicial ou troca de período | Durante o carregamento, exibe estado visual de carregando sem erros falsos; em falha total de rede/API, exibe mensagem amigável acompanhada do botão **"Tentar novamente"**. |
| CA-18 | Que a entrega da `INV-004` foi concluída em `InvexMoney-APP/` | O usuário utiliza a tela de Portfólio em desktop e em telas menores (mobile `<= 768px`) e navega para Login, Cadastro e Mercado | A tela de Portfólio adapta cards, gráficos, tabelas e modais sem sobreposição ou quebra de layout; Login, Cadastro, Mercado e o backend (`InvexMoney-API/`) permanecem sem regressão. |

## Casos de borda a validar na entrega

- **Entrada decimal em formato brasileiro (`10,5` ou `35,80`):** garantir que quantidades fracionárias e valores monetários digitados com vírgula ou ponto sejam tratados sem perda de precisão ou erro inesperado ao enviar para a API.
- **Resultado negativo e zero:** conferir formatação e cores semânticas (vermelho para queda, verde para alta, neutro para `0,00%`) tanto no KPI `Resultado da carteira` quanto nas linhas de `Meus ativos` e em `Maior alta` / `Maior queda`.
- **Resgate total de Renda Fixa ou venda total de Renda Variável:** ao encerrar 100% da posição de um ativo, ele sai de `Meus ativos` e `Distribuição` imediatamente após o recarregamento, permanecendo consultável em `"Histórico / Gerenciar"`.
- **Carteira com 1 único ativo ou 1 único dia de histórico:** gráfico de rosca fecha 100% corretamente e gráfico de desempenho renderiza sem quebrar (sem `NaN` ou erro de renderização).
- **Legenda da Distribuição com muitos ativos (ex.: 15+):** rolagem interna funciona sem cortar percentuais ou empurrar o card `Desempenho da carteira` para fora do alinhamento.
- **Modais em telas pequenas (mobile):** formulários de `+ Novo lançamento` e listagem de `Histórico / Gerenciar` permanecem utilizáveis e roláveis em smartphones.

## Definition of Ready (pronta para desenvolver)

- Dúvidas funcionais (`P-01` a `P-05` em `01-entendimento.md`) respondidas pelo responsável do negócio.
- Hipóteses de refinamento (`H-01`, `H-02` e `H-03` em `01-entendimento.md`) revisadas e critérios de aceite (`CA-01` a `CA-18`) aprovados pelo responsável do negócio.
- Exploração do frontend, impacto técnico, escolha da abordagem de gráficos e plano técnico validados pelo Tech Lead (`personas/tech-lead.md`).

## Definition of Done (pronta para entregar)

- Todos os CAs aprovados (`CA-01` a `CA-18`) atendidos, com evidências visuais e funcionais (desktop, mobile, carteira vazia, cadastro/edição/exclusão RV e RF, ocultar/mostrar valores, 5 períodos, `Ver todos` e aviso parcial) registradas em `evidencias/` desta demanda.
- `npm run lint` e `npm run build` em `InvexMoney-APP/` executados sem erros.
- Integração real validada contra `InvexMoney-API/` em execução, sem regressão em Login, Cadastro e Mercado e sem alterações indevidas no backend.
- Nenhuma nova biblioteca introduzida sem aprovação do Tech Lead.

## Aprovação

- **Status:** Aprovado pelo responsável pelo negócio e validado pelo Tech Lead.
- **Aprovado por (Responsável do negócio):** Solicitante / Responsável pelo produto
- **Validado por (Tech Lead):** Tech Lead (`personas/tech-lead.md`)
- **Data:** 18/12/2026
