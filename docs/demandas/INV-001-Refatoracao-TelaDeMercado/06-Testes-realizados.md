# INV-001 · Testes Realizados (QA)

> Relatório de qualidade consolidado pela persona **QA** para a demanda **INV-001 — Refatoração da Tela de Mercado** em **13/12/2026**.  
> Relatório visual interativo de navegação (com screenshots e lightbox): [evidencias/navegacao/2026-12-13-rodada-01/relatorio.html](./evidencias/navegacao/2026-12-13-rodada-01/relatorio.html).

---

## 1. Resumo Geral

| Frente de Validação | Planejado | Executado | Passou | Falhou | Observação |
| --- | --- | --- | --- | --- | --- |
| **Testes unitários Backend (`Invex.Application.Tests`, xUnit + Moq)** | 13 | 13 | **13** | 0 | Tempo total: `1,08s` (`0` falhas, `0` ignorados). |
| **Build Backend (`InvexMoney-API`, `.NET 8`)** | 1 | 1 | **1** | 0 | `0` erros e `0` avisos nos arquivos novos/alterados. |
| **Lint + Build Frontend (`InvexMoney-APP`, Vite + ESLint)** | 2 | 2 | **2** | 0 | `0` erros nos 9 arquivos alterados; `vite build` em `1,06s`. |
| **Testes de Navegação Web (Chrome DevTools, `localhost:5173` + `5038`)** | 8 | 8 | **8** | 0 | **9 screenshots PNG** capturados; `0` erros no console; todas as rotas `/Mercado/*` e `/Relatorio/*` retornaram `HTTP 200`. |

---

## 2. Testes Unitários Automatizados (`Invex.Application.Tests`)

Executados com `dotnet test InvexMoney-API/tests/Invex.Application.Tests/Invex.Application.Tests.csproj --no-build -v normal`:

| Classe | Teste | Regra / CA | Resultado |
| --- | --- | --- | --- |
| `MercadoApplicationTests` | `ObterDestaquesAsync_DeveFiltrarApenasAcoesEUnitsDaB3_QuandoBrapiRetornarFracionariosEOutrosPapeis` | `RN-10`, `CA-21` | **PASSOU** |
| `MercadoApplicationTests` | `ObterDestaquesAsync_DeveOrdenarAltasQuedasEContarCorretamente_QuandoHouverAtivosElegiveis` | `RN-10`, `CA-16`, `CA-17` | **PASSOU** |
| `MercadoApplicationTests` | `ObterDestaquesAsync_DeveLimitarFaixaCotacoesA12ItensNaOrdemDaBrapi_QuandoHouverMaisDe12Ativos` | `RN-17`, `CA-26` | **PASSOU** |
| `MercadoApplicationTests` | `ObterDestaquesAsync_DeveIndicarPregaoAberto_QuandoForDiaUtilDentroDoHorarioDaB3` | `RN-17` | **PASSOU** |
| `MercadoApplicationTests` | `ObterDestaquesAsync_DeveIndicarPregaoFechadoEDataDeSexta_QuandoForSabado` | `RN-18`, `CA-31` | **PASSOU** |
| `MercadoApplicationTests` | `ObterDestaquesAsync_DeveIndicarPregaoFechadoEDataDeSexta_QuandoForSegundaAntesDas10h` | `RN-18`, `CA-31` | **PASSOU** |
| `MercadoApplicationTests` | `ObterIndicadoresAsync_DeveCalcularVariacaoDoDolarERetornarQuatroIndicadores_QuandoFontesResponderem` | `RN-02`, `CA-04`, `CA-05` | **PASSOU** |
| `MercadoApplicationTests` | `ObterIndicadoresAsync_DeveMarcarApenasIbovespaComoIndisponivel_QuandoBrapiFalhar` | `RN-03`, `CA-06` | **PASSOU** |
| `MercadoApplicationTests` | `BuscarAtivosAsync_DeveFiltrarPorTickerENomeLimitandoA6EReaproveitarCache_QuandoTermoForValido` | `RN-12`, `CA-24` | **PASSOU** |
| `MercadoApplicationTests` | `BuscarAtivosAsync_DeveRetornarListaVazia_QuandoTermoForVazioOuInexistente` | `CA-25` | **PASSOU** |
| `RelatorioApplicationTests` | `GerarRelatorio_DeveReaproveitarUltimoRelatorioSemChamarIa_QuandoGeradoHaMenosDe5Minutos` | `RN-06`, `CA-12` | **PASSOU** |
| `RelatorioApplicationTests` | `GerarRelatorio_DeveGerarESalvarNovoRelatorio_QuandoUltimoRelatorioTiverMaisDe5Minutos` | `RN-06`, `CA-11` | **PASSOU** |
| `RelatorioApplicationTests` | `ObterUltimoRelatorio_DeveRetornarNull_QuandoNaoExistirRelatorioSalvo` | `CA-09` | **PASSOU** |

---

## 3. Testes de Navegação Web (Rodada `2026-12-13-rodada-01`)

Executados em ambiente real (`http://localhost:5173` + `http://localhost:5038`) via Google Chrome DevTools (`1280×800` e `375×812`):

| ID | Cenário | Critérios | Resultado | Evidência |
| --- | --- | --- | --- | --- |
| **CEN-01** | Proteção de rota `/home` sem sessão ativa (redireciona para `/`) | `CA-01` | **PASSOU** | `cen01-01-redirect-login.png` |
| **CEN-02** | Visão geral Desktop: Topbar com iniciais (`AA`), Faixa `B3` (ponto vermelho — pregão fechado), Cabeçalho (`DOMINGO, 13 DE DEZEMBRO`, `Fechamento de 11/12`) e 4 cards de Indicadores com fallback isolado | `CA-02`, `CA-04`, `CA-06`, `CA-26`, `CA-30`, `CA-31` | **PASSOU** *(com obs.)* | `cen02-01-desktop-topo.png` |
| **CEN-03** | Análise da IA: horário (`Gerado às 16:20`), aviso informativo, botões `Gerar novo`/`PDF` e expandir/recolher (`Ler análise completa` ↔ `Recolher`) | `CA-08`, `CA-10`, `CA-15` | **PASSOU** | `cen03-01-ia-expandida.png` |
| **CEN-04** | Rankings Maiores altas e Maiores quedas: 5 itens cada, posições `1..5`, barras proporcionais, rodapé `69 em alta · 64 em queda` e zero fracionários/`AZUL97` | `CA-16`, `CA-17`, `CA-21` | **PASSOU** | `cen04-01-rankings-rodape.png` |
| **CEN-05** | Busca de ativos: `"PETR"` retornou 2 sugestões (`PETR4`, `PETR3`); `"ZZZZ9"` exibiu `"Ativo não encontrado."` | `CA-24`, `CA-25` | **PASSOU** | `cen05-01-busca-petr.png`, `cen05-02-busca-inexistente.png` |
| **CEN-06** | Modal de detalhe do ativo (`WHRL3`): ticker, nome, Preço atual, pílula de variação, Setor, Variação do dia e fechamento via `Esc` | `CA-22`, `CA-23` | **PASSOU** | `cen06-01-modal-ativo.png` |
| **CEN-07** | Responsividade Mobile (`375×812`): coluna única, rankings empilhados e zero rolagem horizontal (`scrollWidth 375 <= innerWidth 375`) | `CA-28` | **PASSOU** | `cen07-01-mobile-topo.png`, `cen07-02-mobile-rankings.png` |
| **CEN-08** | Não regressão: navegação `Mercado` ↔ `Portfólio` mantendo sessão e `0` erros no console | `CA-32` | **PASSOU** | Validado em rede/console |

---

## 4. Achados e Observações (sem alterar código nesta etapa)

1. **Indicadores externos retornando `disponivel: false` em runtime (Observação de ambiente/API externa):** na 1ª carga a Selic retornou `13,75% (Ref. 27/01/2027)` e Dólar/IPCA/Ibovespa apareceram como `Indisponível`; na recarga seguinte todos os 4 retornaram `disponivel: false`. O fallback isolado (`RN-03`/`CA-06`) funcionou exatamente como especificado, sem travar a tela. Recomenda-se investigar no `BrapiService`/`BancoCentralService` se houve bloqueio do token da Brapi para `^BVSP`, rate-limit do Banco Central ou impacto da data local do sistema (`13/12/2026`).
2. **Caracteres `?` no texto antigo salvo no banco (`1,5?%`, `0,7?%`):** dado pré-existente no registro de `15/11/2026` no SQL Server (não causado pela refatoração).
3. **Aviso menor do DevTools:** campo de busca sem atributo `id`/`name` (`A form field element should have an id or name attribute`). Não gera erro de console, mas é melhoria simples de acessibilidade.
4. **ESLint pré-existente fora do escopo:** 4 erros antigos em `Alert.jsx` e `AlertContext.jsx` (não tocados nesta demanda).

---

## 5. Itens não testados em tempo real no navegador

- **Intervalos longos de auto-refresh (`CA-07` — 30 min e `CA-18` — 5 min):** lógica validada no código; não aguardados 5/30 minutos em tempo real no navegador.
- **Disparo real do botão `"Gerar novo"` (`CA-11`/`CA-12`) e impressão física de PDF (`CA-14`):** regra de reaproveitamento `< 5 min` validada nos testes unitários (`RelatorioApplicationTests`); impressão física não acionada para não abrir diálogo nativo do SO.
- **Expiração real de JWT (`CA-03`):** comportamento preservado no `client.js` (não modificado nesta demanda).
