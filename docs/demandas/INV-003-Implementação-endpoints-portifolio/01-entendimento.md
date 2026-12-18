# INV-003 · Entendimento da demanda

> Fato é o que foi informado ou verificado no repositório. Hipótese é interpretação ainda sem confirmação. Pergunta é lacuna a responder. Este documento não aprova nada.

## 1. Problema, usuário e valor

- **Problema:** Atualmente a tela de **Portfólio** (`/portifolio`) está sem implementação, e no backend (`InvexMoney-API/`) não existem persistência, regras de negócio nem endpoints para gestão de carteira — a entidade `Posicao` existe vazia no projeto `Invex.Domain`. Sem essa camada lógica e de API, o investidor não consegue registrar seus ativos nem acompanhar a evolução do seu patrimônio.
- **Usuário:** Investidor autenticado no Invex Money que deseja registrar suas operações de investimentos (Renda Variável da B3 e Renda Fixa) e acompanhar o resumo patrimonial, a distribuição, o desempenho ao longo do tempo e suas posições detalhadas.
- **Valor:** Construir toda a base funcional e os endpoints REST da carteira de investimentos seguindo a arquitetura em camadas do projeto, entregando cálculos confiáveis (preço médio, rendimento de Renda Fixa, distribuição e métricas de desempenho), resiliência a falhas de APIs externas e contratos prontos para o desenvolvimento posterior da interface visual.

## 2. Fluxo e regras

### Leitura do que existe hoje (verificado no repositório)

| Bloco / Camada | Estado atual verificado | Lacunas para a INV-003 |
| --- | --- | --- |
| **Domínio (`Invex.Domain`)** | Possui `Usuario`, `Relatorio` e uma classe `Posicao` completamente vazia (`public class Posicao { }`). | Não há modelagem de transações de compra/venda, posições consolidadas nem aplicações de Renda Fixa. |
| **Persistência (`Invex.Repository`)** | SQL Server com EF Core (migrations) + Dapper (stored procedures/views) para `Usuario` e `Relatorio`. | Não existem tabelas, configurações EF, migrations nem repositórios para carteira/transações/Renda Fixa. |
| **Aplicação e API (`Invex.Application` / `Invex.Api`)** | Controllers e casos de uso implementados apenas para `Usuario`, `Mercado`, `Relatorio`, `Brapi` e `BancoCentral`. Autenticação via JWT Bearer. | Não existem `PortifolioController` (ou equivalentes), casos de uso de carteira/lançamentos nem DTOs de Portfólio. |
| **Serviço Brapi (`Invex.Services`)** | `IBrapiService` oferece `ObterAtivosAsync(int limite)` (`/api/v2/tickers?type=stock...`) e `ObterIndiceAsync(string simbolo)` (`/api/quote/{simbolo}`). | Precisará de avaliação técnica do Tech Lead para consultas de cotação de múltiplos ativos (Ações, BDRs, FIIs, ETFs), classificação de tipo de ativo e séries históricas para o gráfico de desempenho. |
| **Serviço Banco Central (`Invex.Services`)** | `IBancoCentralService` consulta séries SGS (`api.bcb.gov.br`), já consumidas para Selic, IPCA e PTAX. | Precisará de avaliação técnica do Tech Lead para séries de CDI/Selic/IPCA necessárias ao cálculo automático de rendimento de Renda Fixa. |
| **Documentação de escopo (`docs/product.md` / `AGENTS.md`)** | Documenta o escopo inicial como "somente ativos listados na B3", prevendo Renda Fixa como evolução futura. | Decisão do solicitante nesta demanda **expande o escopo** para já incluir **Renda Fixa** com cálculo automático por indexador; documentação de produto deverá ser atualizada após aprovação. |
| **Frontend (`InvexMoney-APP`)** | Rota `/portifolio` protegida por `RotaProtegida`, sem implementação de tela. | **Fora de escopo desta US** (será construído posteriormente consumindo os endpoints da INV-003). |

### Fatos confirmados

| Ref. | Fato |
| --- | --- |
| F-01 | O foco exclusivo da **INV-003** é o **backend da tela de Portfólio** (regras de negócio, persistência e endpoints REST); nenhuma tela ou alteração visual de frontend entra nesta entrega (informado pelo solicitante). |
| F-02 | Existe um protótipo visual de referência da tela de Portfólio salvo em `prototipo/prototipo-01-portfolio.jpg`, contendo: Resumo patrimonial (Patrimônio atual, quantidade de ativos, Total investido, Resultado em R$ e %), Distribuição da carteira (100%), Desempenho da carteira (gráfico + filtro de período + Maior alta, Menor queda e Volatilidade), tabela Meus ativos (`Ver todos`) e aviso informativo no rodapé. |
| F-03 | Todas as rotas de Portfólio exigem autenticação JWT e cada investidor acessa e gerencia exclusivamente a própria carteira (alinhado ao padrão do repositório e confirmado pelo solicitante). |
| F-04 | A gestão de Renda Variável será feita por **histórico de lançamentos de compra e venda** (Opção B), com suporte completo a **cadastrar, listar, editar e excluir** operações; quantidade atual e preço médio são calculados automaticamente pelo sistema (confirmado em P-01 e P-07). |
| F-05 | As regras padrão de cálculo de posição para Renda Variável estão confirmadas: preço médio ponderado nas compras, vendas reduzem quantidade mantendo o preço médio, bloqueio de venda acima do saldo disponível (e validação de consistência histórica ao editar/excluir), e posição zerada sai de "Meus ativos" e "Distribuição" permanecendo no histórico e no desempenho (confirmado em P-07). |
| F-06 | Os períodos do card **Desempenho da carteira** são exatamente: `Desde o início`, `1M`, `3M`, `6M` e `12M` (confirmado em P-02). |
| F-07 | As métricas **Maior alta**, **Menor queda** (maior queda) e **Volatilidade** representam o comportamento da **carteira inteira** dentro do período selecionado (confirmado em P-02). |
| F-08 | **Não entram** custos operacionais (corretagem/emolumentos), impostos (IR/IOF) nem proventos (dividendos, JCP, rendimentos de FIIs) nesta versão (confirmado em P-03 e presente no rodapé do protótipo). |
| F-09 | O portfólio aceita ativos listados na B3 (**Ações, FIIs, ETFs e BDRs**) e também já inclui **Renda Fixa** nesta entrega (confirmado em P-03 e P-06). |
| F-10 | A quantidade de cada ativo de Renda Variável **não precisa ser inteira** — aceita valores decimais/fracionários positivos (`> 0`) (confirmado em P-03). |
| F-11 | Na **Renda Fixa**, o cálculo de saldo atual e rendimento acumulado será **automático por indexador** (Prefixado, % do CDI/Selic ou IPCA + taxa), utilizando os dados oficiais do Banco Central já integrados ao projeto (confirmado em P-09). |
| F-12 | Na **Distribuição da carteira**, o percentual de cada ativo é calculado sobre o **Patrimônio atual** e o backend retorna **todos** os ativos abertos, sem agrupamento em "Outros" (confirmado em P-04 e P-08). |
| F-13 | Na listagem **Meus ativos**, as posições abertas são retornadas agrupadas em **4 listas** nesta ordem fixa: **1) Ações (incluindo BDRs)**, **2) FIIs**, **3) ETFs** e **4) Renda Fixa** (confirmado em P-04 e P-10). |
| F-14 | Cada uma das 4 listas de **Meus ativos** exibe/retorna no máximo **10 ativos** por padrão, com suporte a encurtador e opção de o usuário expandir e ver a lista completa (confirmado em P-04). |
| F-15 | Quando o investidor ainda **não possui nenhum ativo**, a API retorna estado vazio válido (HTTP 200, totais zerados, listas vazias e indicador de carteira vazia) para permitir que o futuro frontend exiba uma mensagem personalizada e estilizada com a logo do projeto convidando o usuário a começar a investir (confirmado em P-05). |
| F-16 | Quando uma API externa (Brapi ou Banco Central) falhar ou não retornar cotação/índice de algum ativo, o backend retorna um **aviso parcial** mantendo os dados salvos do usuário (quantidade e preço médio/valor aplicado), sem derrubar a consulta inteira (confirmado em P-05). |
| F-17 | A opção de **ocultar/mostrar o valor do patrimônio** será controlada apenas no frontend, sem necessidade de endpoint ou persistência nesta US (confirmado em P-08). |

## 3. Hipóteses (não confirmadas — encaminhadas ao Tech Lead para definição técnica)

- **H-01:** A fórmula de **Volatilidade** da carteira utilizará o desvio padrão dos retornos diários da carteira no período selecionado (anualizado ou do período — convenção matemática a alinhar com o Tech Lead e validar com o negócio no plano técnico).
- **H-02:** Para montar a série temporal de **Desempenho da carteira** (`1M`, `3M`, `6M`, `12M`, `Desde o início`), o Tech Lead avaliará a disponibilidade de cotações históricas no plano atual da Brapi (incluindo BDRs, FIIs e ETFs) e definirá estratégia de cache/persistência se houver limitação de taxa ou janela histórica.
- **H-03:** A classificação automática de um ticker B3 entre `Ações (incluindo BDRs)`, `FIIs` e `ETFs` poderá ser inferida via metadados da Brapi ou informada/validada no cadastro do lançamento (decisão técnica a definir com o Tech Lead).
- **H-04:** Operações de resgate total ou parcial em Renda Fixa seguirão a mesma proteção contra saldo negativo adotada para Renda Variável (a detalhar no modelo de domínio com o Tech Lead).

## 4. Perguntas abertas, por prioridade

Todas as dúvidas funcionais críticas foram tratadas com o solicitante antes da geração deste documento:

| ID | Pergunta | Status | Decisão registrada |
| --- | --- | --- | --- |
| P-01 | Como os ativos entram e são atualizados na carteira (CRUD direto, histórico de compra/venda ou somente leitura)? | **Respondida** | **Opção B** — Histórico de lançamentos de compra e venda, com cálculo automático de quantidade e preço médio (`F-04`). |
| P-02 | Quais períodos entram em "Desempenho da carteira" e o que representam Maior alta, Menor queda e Volatilidade? | **Respondida** | Períodos: `Desde o início`, `1M`, `3M`, `6M` e `12M`. Maior alta, Maior queda e Volatilidade representam a **carteira inteira** no período selecionado (`F-06`, `F-07`). |
| P-03 | Confirmar exclusão de custos/impostos/proventos, tipos de ativos da B3 e se a quantidade é sempre inteira. | **Respondida** | Sem custos, impostos nem proventos; aceita Ações, FIIs, ETFs e BDRs; quantidade **aceita decimais/fracionários positivos** (`F-08`, `F-09`, `F-10`). |
| P-04 | Cálculo da Distribuição da carteira e estrutura da lista "Meus ativos" (`Ver todos`). | **Respondida** | Percentual sobre o Patrimônio atual; "Meus ativos" agrupado por listas com limite de 10 ativos por lista e opção de expandir para lista completa (`F-12`, `F-13`, `F-14`). |
| P-05 | Comportamento para carteira vazia e falha de API externa (Brapi). | **Respondida** | Carteira vazia: API sinaliza estado vazio para tela personalizada no frontend; falha externa: retorna **aviso parcial** preservando quantidade e preço médio (`F-15`, `F-16`). |
| P-06 | O 4º grupo de "Meus ativos" é BDRs ou já inclui Renda Fixa nesta US? | **Respondida** | **Já incluir Renda Fixa** nesta US (`F-09`). |
| P-07 | Permitir editar e excluir lançamentos e adotar regras padrão de preço médio, bloqueio de venda > saldo e posição zerada? | **Respondida** | **Sim** — editar e excluir habilitados e regras padrão confirmadas (`F-04`, `F-05`). |
| P-08 | Distribuição retorna todos os ativos (sem "Outros")? Ocultar patrimônio fica só no frontend? | **Respondida** | **Sim** para ambos — backend retorna todos os ativos na distribuição e ocultar patrimônio fica apenas no frontend (`F-12`, `F-17`). |
| P-09 | Modelo de Renda Fixa: cálculo automático por indexador via Banco Central (Opção A) ou manual simplificado (Opção B)? | **Respondida** | **Opção A** — Cálculo automático por indexador utilizando dados do Banco Central (`F-11`). |
| P-10 | Ordem/quantidade de listas em "Meus ativos" com BDRs e Renda Fixa: 5 listas ou 4 listas (Ações + BDRs juntos)? | **Respondida** | **4 listas**: `Ações` (incluindo BDRs), `FIIs`, `ETFs` e `Renda Fixa` (`F-13`). |

## 5. Riscos, dependências e o que não foi verificado

- **Expansão de escopo do produto (Renda Fixa):** `AGENTS.md` e `docs/product.md` indicam que a versão atual cobriria apenas ativos listados na B3. A decisão de incluir Renda Fixa já na `INV-003` aumenta a complexidade de modelagem e cálculo (indexadores Prefixado, % CDI/Selic e IPCA + taxa) e exigirá atualização posterior da documentação de produto.
- **Limites do plano da Brapi (cotações em lote e histórico):** Calcular a evolução diária da carteira para `1M`, `3M`, `6M`, `12M` e `Desde o início` exige histórico de cotações dos ativos da carteira. Dependendo do token/plano da Brapi configurado em user secrets, pode haver restrições de janela histórica ou limite de requisições — ponto crítico para análise do Tech Lead.
- **Séries históricas do Banco Central (SGS):** O cálculo de rendimento diário/acumulado de Renda Fixa (CDI/Selic/IPCA) depende de séries históricas da API do Banco Central (`api.bcb.gov.br`), que pode apresentar lentidão ou instabilidade; estratégias de cache/fallback serão essenciais para cumprir `F-16`.
- **Consistência cronológica ao editar/excluir transações:** Editar ou excluir uma compra antiga pode invalidar uma venda posterior (gerando saldo negativo em data intermediária). A validação precisará percorrer o histórico em ordem cronológica.
- **Ausência de projeto de testes automatizados:** Conforme `AGENTS.md`, o repositório ainda não possui projeto de testes (`xUnit + Moq`), e sua criação exige aprovação. Dada a quantidade de regras matemáticas financeiras na `INV-003` (preço médio, renda fixa, volatilidade, drawdown), recomenda-se fortemente aprovar a criação do projeto de testes com o Tech Lead.
- **Não verificado nesta etapa:** Limites do plano atual do token `Brapi:Token`, disponibilidade de séries históricas específicas de CDI no `BancoCentralService`, banco SQL Server em execução e estrutura de stored procedures existentes.

## 6. Fora de escopo

- Qualquer criação ou alteração de **interface visual / frontend** em `InvexMoney-APP/` (incluindo a tela personalizada de carteira vazia com a logo, gráficos, tabelas e controle de ocultar/mostrar patrimônio — que serão desenvolvidos na US de frontend).
- Cálculo de custos operacionais (corretagem, emolumentos, taxas B3), impostos (IR, IOF, come-cotas) e proventos (dividendos, JCP, rendimentos de FIIs, bonificações/desdobramentos).
- Criptomoedas e ativos negociados diretamente em bolsas estrangeiras (apenas BDRs listados na B3 entram no grupo `Ações`).
- Integração automática com B3/CEI ou corretoras para importação de notas de corretagem.
- Recomendações automáticas de compra, venda ou rebalanceamento de carteira.
- Alterações nas regras de negócio existentes de Login, Cadastro e Mercado.

## 7. Próximo passo (handoff para o Tech Lead)

1. Aprovação formal da História de Usuário e dos Critérios de Aceite em `INV-003-Historia-de-Usuario.pdf`.
2. Encaminhar a demanda aprovada ao **Tech Lead** (`personas/tech-lead.md`) para análise de impacto, viabilidade e plano técnico cobrindo:
   - Modelagem de entidades em `Invex.Domain` (evolução de `Posicao`, transações de Renda Variável, títulos/movimentações de Renda Fixa) e migrations EF Core + consultas Dapper em `Invex.Repository`.
   - Desenho dos contratos REST (endpoints, rotas, verbos HTTP e DTOs) atendendo todas as visões do protótipo e o CRUD de lançamentos.
   - Viabilidade de cotações em lote, classificação de ativos (Ações/BDRs, FIIs, ETFs) e histórico na Brapi para os 5 períodos (`Desde o início`, `1M`, `3M`, `6M`, `12M`).
   - Estratégia e séries SGS do Banco Central para cálculo automático de Renda Fixa (Prefixado, % CDI/Selic e IPCA + taxa).
   - Definição formal das fórmulas de evolução da carteira, Maior alta, Maior queda e Volatilidade, e política de degradação graciosa (aviso parcial) quando Brapi/BCB falharem.
   - Decisão sobre criação do projeto de testes unitários (`xUnit + Moq`) para validar cálculos financeiros e regras de negócio, além de alinhamento para atualizar `docs/product.md` / `AGENTS.md` com Renda Fixa.
3. Somente após critérios aprovados e plano técnico validado, iniciar o desenvolvimento.
