# INV-001 · Entendimento da demanda

> Fato é o que foi informado ou verificado no repositório. Hipótese é interpretação ainda sem confirmação. Pergunta é lacuna a responder. Este documento não aprova nada.

## 1. Problema, usuário e valor

- **Problema:** A tela de Mercado (`/home`) foi a última construída e entrega o essencial de forma básica: indicadores em uma faixa simples, lista de destaques sem hierarquia visual, relatório da IA exibido por inteiro e nenhuma forma de buscar um ativo. Além disso, quando uma chamada falha, a tela não avisa o usuário (erros são ignorados silenciosamente) e, se os destaques falharem na primeira carga, o indicador de carregamento fica girando indefinidamente.
- **Usuário:** Investidor autenticado que entra no Invex Money para saber, em poucos segundos, como o mercado da B3 está hoje e consultar um ativo específico.
- **Valor:** Entregar uma tela confiável (que informa quando os dados foram atualizados e o que deu errado), rápida de ler (hierarquia visual, cores e sinais consistentes), prática (busca, detalhe do ativo, análise resumida com opção de expandir) e que estabelece a base visual para a futura tela de Portfólio.

## 2. Fluxo e regras

### Leitura ponta a ponta do que existe hoje (verificado no repositório)

| Bloco da tela | Comportamento atual | Origem dos dados e persistência |
| --- | --- | --- |
| Indicadores | Exibe Dólar, Selic (a.a.) e IPCA (12 meses) e a hora da atualização. Recarrega a cada 30 min. Erro é ignorado; os valores ficam como `-`. | `GET /BancoCentral/ObterPtax`, `ObterSelic`, `ObterIpca` (Banco Central, séries 1, 432 e 13522). Retornam apenas o **último valor**, sem variação e sem persistência local. |
| Análise da IA | Ao abrir, carrega o último relatório salvo sem acionar a IA. "Gerar relatório" cria outro; "Baixar PDF" usa a impressão do navegador (`window.print()`). Texto completo sempre visível, aviso de conteúdo informativo e hora de geração. Erro ao gerar exibe alerta. | `GET /Relatorio/UltimoRelatorio` e `GET /Relatorio/GerarRelatorio`. Relatório persistido no SQL Server via Dapper + stored procedures (`sp_CriarRelatorio`, `sp_AtualizarRelatorio`, `sp_ObterUltimoRelatorio`). Reaproveitado por 5 min; IA (Groq) usa 10 ativos como base. |
| Maiores altas e quedas | 5 maiores altas e 5 maiores quedas, com ticker, nome, preço e variação. Recarrega a cada 5 min. Rodapé com contador `X ativos em alta · Y em queda`. Clique abre modal com ticker, nome, setor, preço e variação. Erro na carga inicial deixa o spinner girando indefinidamente. | `GET /Brapi/DestaquesDoDia` (Brapi). Consulta 300 ativos do tipo `stock` ordenados por valor de mercado, sem persistência local. Campos: ticker, nome, setor, preço, variação. |
| Sessão e navegação | TopBar navega entre Mercado (`/home`) e Portfólio (`/portifolio`). Resposta HTTP `401` limpa a sessão e redireciona para o login (`/`). | Cliente HTTP central (`src/Services/client.js`) e `RotaProtegida`. Todas as rotas de mercado exigem autenticação JWT. |

**Lacunas entre o estado atual e o protótipo (para análise do Tech Lead):**
Não existe dado de **Ibovespa**, de **variação do dólar**, de **busca de ativo** nem de **faixa de cotações** em nenhuma rota atual da API. Além disso, o universo consultado hoje na Brapi é limitado a 300 ativos, e não a toda a B3.

### Fatos confirmados

| Ref. | Fato |
| --- | --- |
| F-01 | A tela de Mercado é a última desenvolvida; a tela de Portfólio será desenvolvida posteriormente (informado pelo solicitante). |
| F-02 | Existe um protótipo visual (Lovable) usado como referência pelo solicitante (4 capturas de tela recebidas e salvas em `prototipo/`). |
| F-03 | Stack atual: ASP.NET Core com Dapper e stored procedures no backend; React (Vite, `react-bootstrap`, `axios`) no frontend. |
| F-04 | Hoje a tela consome 6 rotas protegidas: Brapi (`DestaquesDoDia`), Banco Central (`ObterSelic`, `ObterIpca`, `ObterPtax`) e Relatório (`UltimoRelatorio`, `GerarRelatorio`). |
| F-05 | Falhas em indicadores e destaques são silenciosamente ignoradas; destaques sem primeira carga bem-sucedida permanecem em carregamento infinito. |
| F-06 | O protótipo apresenta, além do que já existe: campo de busca, card Ibovespa, variação do dólar, faixa de cotações no topo, análise recolhível ("Ler análise completa"), posição e barra proporcional nos rankings e painel de detalhe reformulado ("Preço atual", "Setor", "Variação do dia"). |
| F-07 | As stored procedures do banco hoje atendem apenas ao relatório. Indicadores e cotações vêm diretamente de APIs externas, sem persistência. |
| F-08 | **Ibovespa** e **variação do dólar** são obrigatórios nesta entrega (confirmado pelo solicitante em P-01). |
| F-09 | A **busca** exibe sugestões enquanto o usuário digita e abre o painel de detalhe do ativo ao clicar na sugestão (confirmado pelo solicitante em P-02). |
| F-10 | A **faixa de cotações** exibe os ativos de maior valor de mercado; o indicador `B3` à esquerda fica **verde** durante o horário de pregão e **vermelho** fora do pregão (confirmado pelo solicitante em P-03). |
| F-11 | Os **rankings** não incluem ativos do mercado fracionário (final `F`) nem papéis fora do padrão de ações/units como `AZUL97`/`AZUL99` (confirmado pelo solicitante em P-04). |
| F-12 | **Fora do horário do pregão** (fins de semana, feriados ou após encerramento), a tela exibe os dados do último fechamento com aviso da data de referência, ex.: "Fechamento de dd/mm" (confirmado pelo solicitante em P-05). |

## 3. Hipóteses (não confirmadas)

- **H-01:** O rótulo "Investidor" abaixo do nome do usuário no protótipo é ilustrativo/fixo (não há perfis de usuário diferentes no sistema hoje).
- **H-02:** A variação percentual do dólar compara a cotação atual com a do dia útil anterior.
- **H-03:** Quando nenhum ativo corresponder ao texto digitado na busca, a lista de sugestões exibe "Ativo não encontrado".
- **H-04:** O Ibovespa pode ser obtido pela mesma fonte de ativos (Brapi) — avaliação técnica pendente do Tech Lead.

## 4. Perguntas abertas, por prioridade

| ID | Pergunta | Status | Decisão / Próximo responsável |
| --- | --- | --- | --- |
| P-01 | O **Ibovespa** e a **variação do dólar** são obrigatórios nesta entrega? | **Respondida** | Obrigatórios nesta entrega (`F-08`). Definição da fonte de dados e contrato de API encaminhada ao **Tech Lead**. |
| P-02 | Como a **busca** deve funcionar? | **Respondida** | Sugestões enquanto digita; abre o painel ao clicar (`F-09`). Alcance da busca (300 ativos atuais vs. toda a B3) encaminhado ao **Tech Lead**. |
| P-03 | **Faixa de cotações:** quais ativos aparecem e o que significa o indicador `B3`? | **Respondida** | Maiores por valor de mercado; indicador `B3` verde em horário de pregão e vermelho fora do pregão (`F-10`). |
| P-04 | Os rankings devem excluir mercado fracionário (final `F`) e papéis como `AZUL97`/`AZUL99`? | **Respondida** | Sim, excluir ambos (`F-11`). |
| P-05 | Fora do pregão, exibir último fechamento com aviso de data de referência? | **Respondida** | Sim (`F-12`). |

**Dúvidas menores para refinamento (não bloqueantes):**
- O botão **PDF** continuará usando a impressão do navegador (`window.print()`) ou deverá gerar um arquivo PDF?
- O texto "Atualizado hoje" nos indicadores do Banco Central deve refletir a data real da série oficial ou a hora da última consulta?
- Qual o tamanho do resumo da análise da IA antes do botão "Ler análise completa" (ex.: 1º parágrafo ou número fixo de linhas)?

## 5. Riscos, dependências e o que não foi verificado

- **Dados novos (obrigatórios):** Ibovespa e variação do dólar são obrigatórios nesta entrega, mas ainda não existem em nenhuma rota da API; dependem de definição de fonte e contrato pelo Tech Lead.
- **Limites/custo da Brapi:** hoje `DestaquesDoDia` consulta 300 ativos por chamada. Busca com sugestões em tempo real e faixa de cotações podem aumentar o volume de requisições e precisam de avaliação técnica (ex.: busca local sobre lista carregada ou cache/debounce).
- **Horário de pregão / feriados:** o indicador verde/vermelho da B3 e o aviso de fechamento precisam de regra técnica clara (horário oficial da B3 e feriados, ou status retornado pela API externa).
- **Consistência visual:** o novo visual desta tela tende a virar referência para o futuro Portfólio (`docs/ui.md` ainda não define paleta nem tokens).
- **Não verificado nesta etapa:** tela de Portfólio, implementação de `AIService` (Groq), CSS dos demais componentes, banco de dados em execução e o link interativo do protótipo (foram analisadas apenas as 4 capturas de tela em `prototipo/`). Conforme `AGENTS.md`, ainda não existe projeto de testes automatizados no repositório.

## 6. Fora de escopo

- Tela de Portfólio, posições e patrimônio.
- Ativos fora da B3 (renda fixa, criptomoedas, ativos estrangeiros).
- Gráficos de histórico de preço, favoritos, alertas e comparação de ativos.
- Página dedicada de ativo (o detalhe permanece em painel/modal sobre a tela).
- Histórico de relatórios da IA e alteração no conteúdo/prompt da IA.
- Alterações em Login, Cadastro e regras de autenticação.
- Recomendação de compra, venda ou alocação de ativos.

## 7. Próximo passo (handoff para o Tech Lead)

1. Aprovação formal da US e dos critérios de aceite em `INV-001-Historia-de-Usuario.pdf`.
2. Levar ao **Tech Lead** para análise de impacto e plano técnico:
   - Fontes e contratos de API para **Ibovespa** e **variação do dólar** (obrigatórios nesta entrega).
   - Estratégia técnica para **busca com sugestões** (alcance: 300 ativos vs. toda a B3, debounce/cache).
   - Estratégia para **faixa de cotações** (maiores por valor de mercado) e regra de **horário de pregão da B3** (verde/vermelho + aviso de último fechamento).
   - Regra técnica de filtragem dos rankings (exclusão de fracionários com sufixo `F` e papéis fora do padrão de ações/units).
   - Tratamento padronizado de erros e estados de carregamento/vazio.
   - Decisão sobre criação do projeto de testes automatizados (exige aprovação, conforme `AGENTS.md`).
3. Somente após critérios aprovados e plano técnico validado, iniciar o desenvolvimento.
