# INV-003 · Critérios de aceite

> Só são válidos depois de aprovados pelo responsável do negócio.

## Autenticação e isolamento de dados

| ID | Dado | Quando | Então |
| --- | --- | --- | --- |
| CA-01 | Que uma requisição é enviada sem token JWT válido ou com sessão expirada | Chama qualquer endpoint do Portfólio | A API recusa o acesso com HTTP `401` e não expõe nenhum dado de carteira ou lançamento. |
| CA-02 | Que existem dois investidores (A e B) autenticados com lançamentos cadastrados | O Investidor A consulta o portfólio ou tenta editar/excluir um lançamento pertencente ao Investidor B | A consulta retorna exclusivamente os dados do Investidor A; a tentativa de alterar ou excluir registro do Investidor B é bloqueada (HTTP `403` ou `404`) sem modificar o banco. |

## Transações de Renda Variável (B3: Ações, BDRs, FIIs e ETFs)

| ID | Dado | Quando | Então |
| --- | --- | --- | --- |
| CA-03 | Que o investidor autenticado informa uma compra válida de ativo da B3 (inclusive com quantidade decimal/fracionária, ex.: `10,5`) | Envia o lançamento de compra | A operação é persistida com sucesso e a posição do ativo passa a refletir a quantidade comprada e o preço médio correspondente. |
| CA-04 | Que o investidor já possui posição aberta em um ativo da B3 | Registra nova compra do mesmo ativo com preço diferente | A quantidade é somada e o preço médio é recalculado pela média ponderada das compras, sem custos, impostos ou proventos. |
| CA-05 | Que o investidor possui posição aberta em um ativo da B3 | Registra uma venda parcial e, posteriormente, a venda do saldo restante (zerando a posição) | Na venda parcial, a quantidade diminui mantendo o preço médio vigente; ao zerar (saldo `0`), o ativo sai de "Meus ativos" e da "Distribuição", permanecendo no histórico de transações e no desempenho histórico. |
| CA-06 | Que o investidor envia um lançamento inválido (venda acima do saldo disponível, quantidade `<= 0`, preço `<= 0`, data futura ou ticker inexistente/inválido na B3) | Submete o cadastro ou edição da transação | A API rejeita a operação com HTTP `400` e mensagem clara de validação, sem gravar dados inconsistentes. |
| CA-07 | Que o investidor possui lançamentos cadastrados | Edita ou exclui um lançamento existente | Se o histórico permanecer consistente (sem saldo negativo em nenhuma data), a alteração é salva e posição/preço médio são recalculados; se gerar saldo negativo em venda posterior, a API recusa com HTTP `400`. |
| CA-08 | Que o investidor possui histórico de compras e vendas registrado | Consulta a listagem de transações | A API retorna os lançamentos do investidor autenticado com ativo, tipo de operação, data, quantidade e preço unitário. |

## Aplicações de Renda Fixa (cálculo automático via Banco Central)

| ID | Dado | Quando | Então |
| --- | --- | --- | --- |
| CA-09 | Que o investidor autenticado informa uma aplicação válida de Renda Fixa (`Prefixado`, `% CDI/Selic` ou `IPCA + taxa`) | Cadastra o título de Renda Fixa | A aplicação é persistida e passa a compor o patrimônio, com saldo atual e rendimento acumulado calculados automaticamente a partir dos indicadores do Banco Central (sem impostos ou taxas). |
| CA-10 | Que o investidor possui título de Renda Fixa cadastrado | Edita ou exclui (ou registra resgate de) o título | As alterações são persistidas e o resumo patrimonial, a distribuição e o grupo "Renda Fixa" refletem imediatamente o novo estado. |
| CA-11 | Que o investidor informa dados inválidos de Renda Fixa (valor aplicado `<= 0`, data futura, vencimento anterior à aplicação ou tipo de rentabilidade/taxa inválido) | Submete o cadastro ou edição | A API rejeita com HTTP `400` e mensagem explicativa, sem persistir o registro. |

## Resumo patrimonial e Distribuição da carteira

| ID | Dado | Quando | Então |
| --- | --- | --- | --- |
| CA-12 | Que o investidor possui posições abertas em Renda Variável e/ou Renda Fixa | Consulta o resumo do Portfólio | Retorna Patrimônio atual, quantidade de ativos abertos, Total investido e Resultado (em R$ e % sobre o valor investido) consistentes com a soma das posições abertas. |
| CA-13 | Que o investidor possui posições abertas (independentemente da quantidade de ativos) | Consulta a Distribuição da carteira | Retorna **todos** os ativos abertos (sem agrupamento em "Outros") com percentual calculado sobre o Patrimônio atual, somando 100% da carteira. |

## Desempenho da carteira

| ID | Dado | Quando | Então |
| --- | --- | --- | --- |
| CA-14 | Que o investidor possui histórico na carteira | Consulta o desempenho informando qualquer período válido (`Desde o início`, `1M`, `3M`, `6M` ou `12M`) | Retorna a série temporal de evolução da carteira no período solicitado e as métricas de **Maior alta**, **Maior queda** e **Volatilidade** calculadas para a carteira inteira no período. |
| CA-15 | Que o investidor informa um período fora da lista permitida | Consulta o endpoint de desempenho | A API rejeita a requisição com HTTP `400` indicando os períodos válidos aceitos. |

## Meus ativos (4 listas e limite de 10 itens)

| ID | Dado | Quando | Então |
| --- | --- | --- | --- |
| CA-16 | Que o investidor possui ativos de diferentes classes (incluindo BDRs e Renda Fixa) | Consulta "Meus ativos" no modo padrão | Retorna exatamente 4 listas na ordem: **Ações (incluindo BDRs)**, **FIIs**, **ETFs** e **Renda Fixa**; cada lista traz no máximo 10 ativos, o total real de ativos da categoria e a sinalização de que existem mais itens quando houver mais de 10. |
| CA-17 | Que uma ou mais categorias possuem mais de 10 ativos abertos | Solicita a visualização completa ("Ver todos") da lista | A API retorna todos os ativos abertos daquela categoria sem o limite de 10 itens, mantendo os campos de posição, cotação/valor atual e resultado. |

## Estados de borda, resiliência e não regressão

| ID | Dado | Quando | Então |
| --- | --- | --- | --- |
| CA-18 | Que o investidor autenticado ainda não possui nenhum ativo em carteira | Consulta os endpoints de leitura do Portfólio | A API retorna HTTP `200` com totais zerados, listas vazias e sinalização explícita de carteira vazia para habilitar a futura tela personalizada de boas-vindas com a logo do projeto. |
| CA-19 | Que uma API externa (Brapi ou Banco Central) falha ou não retorna cotação/índice para parte ou totalidade dos ativos | O investidor consulta o Portfólio | A API retorna HTTP `200` com **aviso parcial** claro, mantendo os dados salvos (quantidade, preço médio/valor aplicado) e identificando os ativos sem atualização no momento. |
| CA-20 | Que a entrega da `INV-003` foi concluída na `InvexMoney-API` | As rotas existentes de Login, Cadastro e Mercado são utilizadas | Todas continuam funcionando sem regressão e sem alteração de contrato existente. |

## Casos de borda a validar na entrega

- **Quantidade decimal e arredondamento:** compras e vendas com quantidades fracionárias e preços com casas decimais mantêm precisão financeira e soma da distribuição fechando em 100%.
- **Recompra após zerar posição:** vender 100% de um ticker e voltar a comprá-lo em data posterior reinicia o preço médio corretamente sem misturar o custo da posição encerrada.
- **Edição/exclusão retroativa:** tentar excluir ou reduzir uma compra antiga que tornaria uma venda posterior inválida é bloqueado de forma consistente.
- **Carteira com apenas 1 dia ou 1 lançamento:** série de desempenho e volatilidade respondem de forma segura (sem divisão por zero ou `NaN`).
- **Título de Renda Fixa vencido:** o rendimento respeita a data de vencimento (não projeta rendimento infinito após o vencimento).

## Definition of Ready (pronta para desenvolver)

- Dúvidas funcionais (`P-01` a `P-10` em `01-entendimento.md`) respondidas pelo responsável do negócio.
- Critérios de aceite (`CA-01` a `CA-20`) aprovados pelo responsável do negócio.
- Impacto técnico, modelagem de dados, contratos REST, viabilidade na Brapi/Banco Central e fórmulas financeiras validados pelo Tech Lead.

## Definition of Done (pronta para entregar)

- Todos os CAs aprovados atendidos, com evidências anexadas (chamadas HTTP/Swagger, respostas JSON, cenários de erro e aviso parcial) na pasta `evidencias/` desta demanda.
- `dotnet build InvexMoney-API/InvexMoney.sln` e testes afetados (caso projeto de testes seja aprovado) executados sem erros.
- Migrations EF Core aplicadas corretamente no SQL Server; consultas Dapper parametrizadas; nenhum segredo no código ou Git; novos serviços e repositórios registrados no `Program.cs`.
- Documentação de produto (`docs/product.md` / `AGENTS.md`) alinhada quanto à inclusão de Renda Fixa e endpoints de Login, Cadastro e Mercado validados sem regressão.

## Aprovação

- **Status:** Aprovado pelo responsável pelo negócio e validado pelo Tech Lead.
- **Aprovado por (Responsável do negócio):** Solicitante / Responsável pelo produto
- **Validado por (Tech Lead):** Tech Lead (`personas/tech-lead.md`)
- **Data:** 16/12/2026
