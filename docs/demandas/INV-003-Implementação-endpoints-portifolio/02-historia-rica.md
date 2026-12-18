# INV-003 · História de usuário

> **Status:** Pronto para revisão e aprovação do responsável pelo produto. Não iniciar implementação antes da aprovação formal dos critérios de aceite em `03-criterios-de-aceite.md` e validação técnica pelo Tech Lead.

## Título (Work Item)

**Criar regras de negócio, persistência e endpoints REST do backend da tela de Portfólio (Renda Variável B3 e Renda Fixa)**

## História

**Como** investidor autenticado no Invex Money,  
**quero** registrar, editar e excluir minhas operações de Renda Variável na B3 e aplicações de Renda Fixa e consultar, via API, o resumo patrimonial, a distribuição, o desempenho histórico e minhas posições agrupadas,  
**para** acompanhar com precisão a evolução real da minha carteira e viabilizar a futura interface da tela de Portfólio.

## Contexto e objetivo

Atualmente, a tela de **Portfólio** (`/portifolio`) está sem implementação e no backend (`InvexMoney-API/`) não existem persistência, regras de negócio nem endpoints de carteira — apenas uma classe `Posicao` vazia em `Invex.Domain`.

O objetivo desta demanda é **construir integralmente a camada de backend da tela de Portfólio** seguindo a arquitetura em camadas do projeto (`Api → Application → Domain → Repository / Services`), entregando:

- Histórico completo de lançamentos de compra e venda para ativos da B3 (**Ações, FIIs, ETFs e BDRs**) com cálculo automático de quantidade e preço médio ponderado;
- Cadastro e gestão de aplicações (e resgates) de **Renda Fixa** com cálculo automático de saldo e rendimento acumulado utilizando indicadores oficiais do Banco Central já integrados ao projeto;
- Endpoints de leitura para todas as funcionalidades previstas no protótipo (`prototipo/prototipo-01-portfolio.jpg`): Resumo patrimonial (KPIs), Distribuição da carteira, Desempenho histórico por período e listagem "Meus ativos" agrupada em 4 listas;
- Tratamento explícito para estado de carteira vazia e resiliência com aviso parcial em falhas de APIs externas (Brapi / Banco Central).

> **Observação de escopo de produto (PO):** A inclusão de **Renda Fixa** nesta entrega foi solicitada e confirmada pelo responsável do negócio (`P-06`, `P-09`) e amplia o escopo originalmente descrito em `docs/product.md` e `AGENTS.md` (que restringiam esta versão a ativos listados na B3). A documentação do produto deverá ser atualizada após a aprovação/entrega.

## Resultado esperado

- Investidores autenticados conseguem cadastrar, listar, editar e excluir lançamentos de compra/venda (B3) e títulos de Renda Fixa de forma isolada por usuário, sem permitir inconsistências de saldo negativo no histórico.
- A API entrega dados consistentes para todos os blocos da futura tela de Portfólio (KPIs patrimoniais, distribuição 100% sem agrupamento em "Outros", série temporal e métricas de desempenho nos 5 períodos definidos e 4 listas de "Meus ativos" com corte padrão de 10 itens e opção de expansão completa).
- Em carteira vazia, a API responde com sucesso e estado vazio estruturado; em falhas da Brapi ou do Banco Central, responde com aviso parcial mantendo os dados salvos do investidor.
- Nenhuma funcionalidade existente de Login, Cadastro ou Mercado sofre regressão, e nenhuma alteração visual/frontend é realizada nesta demanda.

## Regras de negócio

- **RN-01 — Acesso autenticado e isolamento por investidor:** Todos os endpoints do Portfólio exigem autenticação JWT. Cada investidor só pode consultar, cadastrar, editar ou excluir lançamentos e posições da própria carteira; qualquer tentativa de acessar ou alterar registro de outro usuário deve ser recusada.
- **RN-02 — Universo de ativos elegíveis (expansão de escopo):** O portfólio aceita ativos listados na B3 (**Ações, FIIs, ETFs e BDRs**) e títulos de **Renda Fixa** (ex.: CDB, Tesouro Direto, LCI/LCA). Criptomoedas e ativos negociados diretamente em bolsas estrangeiras permanecem fora desta versão.
- **RN-03 — Gestão de Renda Variável por histórico de transações:** O investidor pode **cadastrar, listar, editar e excluir** lançamentos de compra e venda informando ativo (ticker B3), tipo de operação (compra ou venda), data, quantidade e preço unitário. A quantidade atual e o preço médio são calculados automaticamente pela API.
- **RN-04 — Validações de lançamentos de Renda Variável:** A quantidade aceita valores **decimais/fracionários** desde que estritamente maiores que zero (`> 0`); o preço unitário deve ser maior que zero; a data não pode ser futura; o ticker deve corresponder a ativo válido da B3. Não é permitido registrar venda — nem editar ou excluir lançamento antigo — que gere saldo negativo em qualquer ponto cronológico do histórico do ativo.
- **RN-05 — Preço médio ponderado e posição zerada:** O preço médio é recalculado pela média ponderada a cada compra. Vendas reduzem a quantidade mantendo o preço médio vigente. Ao vender 100% de um ativo (saldo `0`), ele deixa de aparecer em "Meus ativos" e na "Distribuição", mas permanece no histórico de transações e no cálculo do desempenho histórico; nova compra posterior reinicia o preço médio.
- **RN-06 — Gestão de Renda Fixa com cálculo automático por indexador:** O investidor pode **cadastrar, listar, editar e excluir** aplicações (e resgates) de Renda Fixa informando título/identificação, tipo de aplicação, valor aplicado (`> 0`), data da aplicação (não futura), data de vencimento (posterior à aplicação) e rentabilidade (**Prefixado**, **% do CDI/Selic** ou **IPCA + taxa**). O saldo atual e o rendimento acumulado são calculados automaticamente utilizando os dados oficiais do Banco Central já integrados ao projeto.
- **RN-07 — Sem custos operacionais, impostos ou proventos:** Nenhum cálculo de valor investido, preço médio, saldo atual ou resultado inclui corretagem, taxas, impostos (IR/IOF) ou proventos (dividendos, JCP, rendimentos de FIIs). As informações retornadas têm caráter informativo e não representam recomendação de investimento.
- **RN-08 — Resumo patrimonial (KPIs):** A API retorna **Patrimônio atual** (soma dos saldos atuais das posições abertas), **Quantidade de ativos** com posição aberta, **Total investido** (soma do custo aplicado nas posições abertas) e **Resultado da carteira** em reais (`Patrimônio atual − Total investido`) e em percentual sobre o valor investido.
- **RN-09 — Distribuição da carteira:** Retorna **todos** os ativos com posição aberta e sua participação percentual calculada sobre o **Patrimônio atual**, totalizando 100% da carteira. Não há agrupamento de posições menores em "Outros".
- **RN-10 — Desempenho da carteira e filtros de período:** Aceita exatamente os períodos `Desde o início`, `1M`, `3M`, `6M` e `12M`. Retorna a série temporal de evolução da carteira e as 3 métricas referentes à **carteira inteira** no período selecionado: **Maior alta** (maior valorização), **Maior queda** (maior queda) e **Volatilidade**.
- **RN-11 — Agrupamento de "Meus ativos" em 4 listas ordenadas:** Retorna as posições abertas separadas exatamente em **4 grupos** nesta ordem fixa: **1) Ações (incluindo BDRs)**, **2) FIIs**, **3) ETFs** e **4) Renda Fixa**. Cada item traz identificador/ticker, nome, quantidade, preço médio (ou valor aplicado na Renda Fixa), cotação atual (quando aplicável), saldo atual e resultado (R$ e %).
- **RN-12 — Limite de 10 ativos por lista e expansão ("Ver todos"):** Cada uma das 4 listas de "Meus ativos" retorna por padrão no máximo **10 ativos**, acompanhada do total de ativos no grupo e de indicador de existência de mais itens, além de suportar consulta completa (sem corte de 10) para quando o usuário acionar a opção de ver a lista completa.
- **RN-13 — Estado de carteira vazia:** Quando o investidor ainda não possuir nenhum ativo em carteira, a API responde com sucesso (HTTP `200`), totais zerados, listas vazias e sinalização explícita de carteira vazia para que a futura tela exiba a mensagem personalizada com a logo do projeto convidando o usuário a começar a investir.
- **RN-14 — Resiliência e aviso parcial em falha externa:** Se a Brapi ou a API do Banco Central falharem ou não retornarem cotação/índice para um ou mais ativos, a API não derruba a consulta inteira: preserva os dados salvos (quantidade e preço médio/valor aplicado), sinaliza os ativos sem atualização no momento e retorna um **aviso parcial** claro.
- **RN-15 — Padrão arquitetural e privacidade visual:** A lógica de negócio permanece em `Invex.Domain` e `Invex.Application`; controllers finos expõem apenas DTOs (nunca entidades); consultas Dapper são sempre parametrizadas; segredos permanecem apenas em user secrets. A opção de ocultar/mostrar o patrimônio fica exclusivamente no frontend (sem endpoint nesta US).

## Priorização sugerida (MoSCoW)

- **Must (obrigatório nesta entrega):** `RN-01` a `RN-15` — persistência, CRUD completo de transações de B3 e aplicações de Renda Fixa com cálculo automático, resumo patrimonial, distribuição completa, desempenho nos 5 períodos, 4 listas agrupadas com limite de 10 e expansão "Ver todos", estado de carteira vazia e aviso parcial em falha externa.
- **Should:** filtros opcionais na consulta de histórico de lançamentos (ex.: por ticker ou intervalo de datas), caso não aumentem o risco técnico.
- *A priorização final cabe ao responsável pelo negócio.*

## Fora de escopo

- Qualquer criação ou alteração de **interface visual / frontend** em `InvexMoney-APP/` (incluindo tela personalizada de carteira vazia com a logo, gráficos, tabelas e botão de ocultar/mostrar patrimônio).
- Cálculo de custos operacionais (corretagem, emolumentos), impostos (IR, IOF, come-cotas) e proventos (dividendos, JCP, rendimentos de FIIs, eventos corporativos).
- Criptomoedas e ativos negociados diretamente em bolsas estrangeiras (apenas BDRs listados na B3 entram no grupo `Ações`).
- Importação automática via B3/CEI ou corretoras e recomendações automáticas de compra, venda ou alocação.
- Alterações nas funcionalidades existentes de Login, Cadastro e Mercado.

## Próximo passo (handoff para o Tech Lead)

Após a aprovação dos critérios de aceite em `03-criterios-de-aceite.md`, encaminhar ao **Tech Lead** (`personas/tech-lead.md`) para definir modelagem de domínio/banco, contratos REST (rotas e DTOs), viabilidade de histórico na Brapi e séries SGS do Banco Central, fórmulas financeiras de desempenho/volatilidade e decisão sobre criação do projeto de testes (`xUnit + Moq`).

## Tags sugeridas

`backend`, `api`, `portfolio`, `renda-variavel`, `b3`, `renda-fixa`, `INV-003`
