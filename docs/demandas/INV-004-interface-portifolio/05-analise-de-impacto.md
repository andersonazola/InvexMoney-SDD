# INV-004 · Análise de impacto (Tech Lead)

## 1. Impacto por camada

| Camada / Projeto | Impacto | Detalhamento |
| --- | --- | --- |
| `Invex.Domain` | **Nenhum** | Nenhuma alteração. |
| `Invex.Repository` / Banco | **Nenhum** | Nenhuma migration nem stored procedure alterada. |
| `Invex.Services` | **Nenhum** | Nenhuma alteração em Brapi/BCB/Groq. |
| `Invex.Application` / `Invex.Api` | **Nenhum** | Consome integralmente os 12 endpoints REST da `INV-003` sem alterar contratos, CORS ou JWT. |
| `Invex.Application.Tests` | **Nenhum** | Nenhuma alteração necessária. |
| **`InvexMoney-APP` (`Services`)** | **Adição + extensão mínima** | Novo `src/Services/portifolioApi.js` (12 chamadas HTTP) + 4 funções puras adicionadas em `src/Services/formatadores.js` (retrocompatíveis). |
| **`InvexMoney-APP` (`componentes/Portifolio`)** | **Novos componentes** | 7 componentes dedicados (KPIs, Distribuição, Desempenho, Meus Ativos, Carteira Vazia, Modal Novo Lançamento, Modal Histórico/Gerenciar), cada um com seu CSS Module. |
| **`InvexMoney-APP` (`paginas/Portifolio`)** | **Refatoração completa** | Substituição do placeholder `Portifolio.jsx` e `Portifolio.module.css` pela orquestração real da tela no tema escuro. |
| **`InvexMoney-APP` (Login, Cadastro, Home, TopBar, Alert, client)** | **Nenhum** | Preservados intactos (zero regressão). |

## 2. Decisão de arquitetura: Gráficos em SVG puro vs. Biblioteca externa

| Critério | **SVG puro (Recomendado)** | Biblioteca externa (ex.: Recharts / Chart.js) |
| --- | --- | --- |
| **Regra do `AGENTS.md`** | Zero dependências novas (menor diff, zero risco). | Exige aprovação e adição de pacote em `package.json`. |
| **Compatibilidade React 19** | 100% compatível (`react 19.2.8` + `vite 8.3`). | Pacotes de gráficos frequentemente apresentam avisos de peer dependency com React 19. |
| **Fidelidade visual ao protótipo** | Controle exato de gradiente escuro, anel donut, centro `"Total 100%"`, tooltip escuro e mascaramento de `R$` quando `ocultarValores = true`. | Exige sobrescritas de CSS/tooltips para casar com o tema escuro. |
| **Manutenibilidade para dev júnior** | ~120 linhas legíveis por gráfico, sem abstração opaca. | API própria adicional para aprender e manter. |

**Decisão recomendada:** implementar os dois gráficos (**Rosca de Distribuição** e **Linha/Área de Desempenho**) em **SVG puro responsivo** com interatividade de hover/foco (tooltip e destaque de fatia/ponto).

## 3. Estratégia de estado, carregamento e resiliência

1. **Carga inicial paralela:** `Promise.all` para `Resumo`, `Distribuicao`, `Desempenho("DesdeInicio")`, `MeusAtivos(false)` e `RendaFixa` (para metadados de vencimento/indexador).
2. **Troca de período no Desempenho:** recarrega apenas `GET /Portifolio/Desempenho?periodo=...` com estado de carregamento isolado no card (sem piscar o restante da tela).
3. **Expansão `Ver todos` / `Ver menos`:** ao clicar `Ver todos` em uma categoria (`Acoes`, `Fiis`, `Etfs`, `RendaFixa`), chama `GET /Portifolio/MeusAtivos?verTodos=true&categoria=<codigo>` e substitui apenas os itens daquele grupo no estado local; `Ver menos` volta aos 10 iniciais sem nova chamada.
4. **Atualização pós-CRUD:** após criar, editar ou excluir qualquer transação de RV ou aplicação de RF, dispara o recarregamento completo dos blocos da carteira mantendo o período selecionado no card de Desempenho.
5. **Privacidade visual (`ocultarValores`):** estado booleano local em `Portifolio.jsx` (opcionalmente persistido em `localStorage` para conveniência da sessão), repassado via props para `ResumoPortifolio`, `DesempenhoCarteira` (tooltip) e `MeusAtivos`. Zero chamadas extras à API.
6. **Tratamento de erros (`401`, `400`, `503`, rede):**
   - `401`: já tratado pelo interceptor em `client.js` (limpa sessão e volta para `/`).
   - `400` / `503` nos modais: lê `erro.response?.data?.mensagem` e exibe alerta inline dentro do modal sem fechar nem perder os campos digitados.
   - `possuiAvisoParcial === true`: consolida `avisos` únicos das respostas e exibe um único banner âmbar discreto no topo do conteúdo, preservando todos os dados salvos e sinalizando os itens com `cotacaoDisponivel === false`.
   - Falha total de rede na carga inicial: exibe card de erro amigável com botão **"Tentar novamente"**.

## 4. Riscos técnicos e mitigações

- **Concorrência na troca rápida de períodos (`Desempenho`):** usuário pode clicar `1M` e logo em seguida `12M`. *Mitigação:* usar contador/referência de requisição ativa para ignorar respostas antigas fora de ordem.
- **Formatação/parsing de decimais em pt-BR:** usuário pode digitar `10,5` ou `1.250,80`. *Mitigação:* helper dedicado `converterDecimalEntrada` que normaliza vírgula/ponto com segurança antes de enviar números válidos no JSON.
- **Modais Bootstrap no tema escuro:** por padrão o Bootstrap renderiza modal claro. *Mitigação:* seguir o mesmo padrão já comprovado em `Home.module.css` (`contentClassName={style.modal_conteudo}` + `data-bs-theme="dark"`).
- **Legenda da Distribuição com 15+ ativos:** *Mitigação:* altura máxima fixa na lista da legenda com `overflow-y: auto` e paleta de 12+ cores bem contrastadas com fallback determinístico em HSL para carteiras ainda maiores.
