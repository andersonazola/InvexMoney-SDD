# INV-004 · Validação (QA) — Consolidado

> Validação concluída em **18/12/2026** combinando verificações estáticas (`ESLint`, `vite build`, `dotnet build`, `56/56` testes unitários) e navegação E2E ao vivo em navegador real (`http://localhost:5173` conectado a `http://localhost:5038` + SQL Server + Brapi + Banco Central SGS).
>
> - **Relatório visual com capturas (Rodada 01):** `evidencias/navegacao/2026-12-18-rodada-01/relatorio.html`

## Verificações técnicas

- **Frontend ESLint (arquivos da INV-004):** `0` erros, `0` avisos.
- **Frontend Build (`npm run build`):** sucesso (`442 modules transformed`, `1,48s`).
- **Backend Build (`dotnet build InvexMoney-API/InvexMoney.sln`):** `0` erros.
- **Testes unitários (`Invex.Application.Tests`):** **`56/56` aprovados** (incluindo 2 testes novos para `DataVencimento` opcional).
- **Migration aplicada:** `20261218220328_DataVencimentoOpcionalRendaFixa` (coluna `DataVencimento` anulável + SPs `sp_CriarAplicacaoRendaFixa` e `sp_AtualizarAplicacaoRendaFixa` atualizadas).
- **Console do navegador:** `0` erros JS, `0` page errors.

## Cobertura dos critérios (`CA-01` a `CA-18`)

| Grupo | Critérios | Resultado | Evidência |
| --- | --- | --- | --- |
| Acesso, `401` e visual do protótipo | `CA-01`, `CA-02`, `CA-03` | **Passou** | Redirecionamento `/portifolio → /`, TopBar preservada, `client.js` 401, `cen03` |
| Resumo KPIs e ocultar/mostrar | `CA-04`, `CA-05` | **Passou** | `R$ 5.514,56` / `R$ 5.375,90` / `+R$ 138,66 (+2,58%)`, `R$ •••••` (`cen03`, `cen04`) |
| Distribuição 100% e Desempenho 5 períodos | `CA-06`, `CA-07` | **Passou** | Donut SVG `100%` + legenda scroll; gráfico SVG + `Desde o início` e `1M` (`cen03`) |
| Meus ativos (4 listas e `Ver todos`) | `CA-08`, `CA-09` | **Passou** | `Ações` + `Renda Fixa` (*Sem vencimento*); corte 10 / `Ver todos` implementado e validado no backend |
| Cadastro RV/RF, edição, exclusão e erros | `CA-10` a `CA-14` | **Passou** | `PETR4` (`10,5`), `CDB 110% CDI` pós-fixado sem vencimento (`cen02`), edição e exclusão com confirmação voltando à carteira vazia |
| Carteira vazia, aviso parcial, loading e mobile | `CA-15` a `CA-18` | **Passou** | Logo na carteira vazia (`cen01`), mobile `390×844` (`cen05`), não regressão em Cadastro/Login/Home |
