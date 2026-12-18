# INV-003 · Validação (QA) — Consolidado (Rodadas 01, 02 e 03)

> Auditoria concluída em **18/12/2026** combinando: (1) build + suíte de **54 testes unitários (`xUnit + Moq`)**, (2) revisão de **Debugger** (4 achados confirmados corrigidos e cobertos por testes), (3) **Rodada 01** (descoberta do bug pré-existente `"sub":"0"` em `sp_ObterUsuarioPorEmail`), (4) **Rodada 02** (aprovação pós-correção) e (5) **Rodada 03 (Multiativos)** validando ao vivo 6 ativos reais (`PETR4`, `VALE3` em queda, `ITUB4` em alta + `CDB 110% CDI` via BCB SGS `12`, `Tesouro IPCA+ 6%` via BCB SGS `433` e `Tesouro Prefixado 12,5%`), com payloads JSON salvos em `payloads/`.
>
> - **Relatório visual Rodada 01 (histórico do bloqueio):** `evidencias/navegacao/2026-12-18-rodada-01/relatorio.html`
> - **Relatório visual Rodada 02 (aprovação inicial):** `evidencias/navegacao/2026-12-18-rodada-02/relatorio.html`
> - **Relatório visual Rodada 03 (multiativos + payloads JSON):** `evidencias/navegacao/2026-12-18-rodada-03/relatorio.html`

---

## Matriz de validação por critério (`CA-01` a `CA-20`)

| Critério | Testes unitários (`54/54`) | E2E ao vivo (Rodada 02) | Evidência principal |
| --- | --- | --- | --- |
| **CA-01** (`401` sem JWT/inválido) | **Passou** | **Passou** (`401` sem token no Swagger e HTTP) | `cen03-swagger-resumo-401-sem-token.png` |
| **CA-02** (Isolamento anti-IDOR) | **Passou** | **Passou** (Usuário B `7006` recebeu `404` ao tentar `PUT`/`DELETE` no Usuário A `7005`) | `CEN-05` (`relatorio.html` Rodada 02) |
| **CA-03** (Compra RV fracionária) | **Passou** | **Passou** (`PETR4` `10.5` × `R$ 35,00` → `201`) | `CEN-03` (`relatorio.html` Rodada 02) |
| **CA-04** (Preço médio ponderado) | **Passou** | **Passou** (`10.5×35 + 4.5×39` → PM exato `R$ 36,20`) | `CEN-03`, `CEN-04`, `CEN-08` |
| **CA-05** (Venda parcial e total) | **Passou** | **Passou** (venda parcial manteve PM; limpeza zerou carteira) | `CEN-04`, `CEN-10`, `PortifolioCalculosTests.cs` |
| **CA-06** (Validações RV → `400`) | **Passou** | **Passou** (venda > saldo → `400`; qtd `0` → `400`; ticker fora do plano free Brapi → `503` tratado) | `CEN-04` + `PortifolioLancamentosTests.cs` |
| **CA-07** (Edição/exclusão cronológica) | **Passou** | **Passou** (`DELETE` retroativo bloqueado com `400`; `PUT` válido → `200`) | `CEN-04` |
| **CA-08** (Listagem histórico RV) | **Passou** | **Passou** (`GET /Portifolio/Transacoes` → `200`) | `CEN-03` |
| **CA-09** (Renda Fixa + BCB) | **Passou** | **Passou** (`CDB 110% CDI` SGS `12`: `5.000 → 5.090,17`; `IPCA+ 6%` SGS `433`: `3.000 → 3.054,31`; `Prefixado 12,5%`: `2.000 → 2.032,99`) | `CEN-06`, `payloads/meus-ativos.json` |
| **CA-10** (Edição/exclusão/resgate RF) | **Passou** | **Passou** (`PUT` → `200`; `DELETE` → `204`) | `CEN-06`, `CEN-10` |
| **CA-11** (Validações RF → `400`) | **Passou** | **Passou** (`valorAplicado: 0` → `400`) | `CEN-06` |
| **CA-12** (Resumo patrimonial KPIs) | **Passou** | **Passou** (`Patrimônio 12.833,37`, `Investido 12.582,00`, `Resultado +251,37 / +2,00%`, `6` ativos) | `payloads/resumo-consolidado.json` |
| **CA-13** (Distribuição 100% sem "Outros") | **Passou** | **Passou** (`39,66% + 23,80% + 15,84% + 8,98% + 8,55% + 3,17% = 100,00%`) | `payloads/distribuicao.json` + unitários (12 ativos) |
| **CA-14** (Desempenho 5 períodos) | **Passou** | **Passou** (`1M`, `3M`, `6M`, `12M`, `DesdeInicio` → `200`, `avisoParcial: false`, `+4,91% / -1,62% / vol 5,48%`) | `payloads/desempenho-desde-inicio.json` |
| **CA-15** (Período inválido → `400`) | **Passou** | **Passou** (`periodo=2A` → `400`) | `CEN-09` |
| **CA-16** (4 listas fixas, limite 10) | **Passou** | **Passou com obs.** (4 grupos na ordem fixa `Acoes → Fiis → Etfs → RendaFixa`; FII/ETF barrados ao vivo pelo plano free Brapi; coberto 100% em unitários) | `CEN-08` + `PortifolioConsultasTests.cs` |
| **CA-17** (Expansão "Ver todos") | **Passou** | **Passou** (`verTodos=true&categoria=Acoes` → `200`; corte > 10 validado em unitários) | `CEN-08` + `PortifolioConsultasTests.cs` |
| **CA-18** (Carteira vazia → `200`) | **Passou** | **Passou** (antes dos lançamentos e após limpeza → `carteiraVazia: true`) | `CEN-02`, `CEN-10` |
| **CA-19** (Falha Brapi/BCB → aviso parcial) | **Passou** | **Validado em unitários** (na Rodada 02, `PETR4` e BCB SGS `12` estiveram 100% online; `503` tratado no cadastro fora do plano free) | `PortifolioConsultasTests.cs` |
| **CA-20** (Não regressão Login/Mercado/Relatório) | **Passou** (`15/15`) | **Passou** (`Cadastro 201`, `Login 200`, `Indicadores 200`, `Destaques 200`, `UltimoRelatorio 200`) | `CEN-11` |

---

## Verificações técnicas executadas

- **Compilação:** `dotnet build InvexMoney-API/InvexMoney.sln` → **0 erros, 0 avisos novos**.
- **Testes unitários:** `54/54` aprovados em `1,39s` (`Invex.Application.Tests`).
- **Migrations no SQL Server:** `EstruturaPortifolio`, `StoredProceduresPortifolio` (11 procedures) e `CorrigirSpObterUsuarioPorEmail` aplicadas com sucesso via `dotnet ef database update`.
- **Swagger UI (`http://localhost:5038/swagger`):** 0 erros JS/página; 12 endpoints + schemas evidenciados em 5 capturas PNG.

## Observação de ambiente (Brapi plano gratuito)

- Com o token atual da Brapi em user secrets, ativos do plano gratuito (`PETR4`, `VALE3`, `ITUB4`, `MGLU3`) respondem cotação atual e série histórica completa (`1M` a `DesdeInicio`, `avisoParcial: false`). Para outros tickers (como `MXRF11`, `BOVA11` ou tickers inexistentes), a Brapi responde `401/403` em vez de `404`, e o backend trata corretamente devolvendo HTTP `503` com mensagem clara.

## Pendência final de governança (DoD)

- Atualizar `docs/product.md` e `AGENTS.md` (registrando a inclusão de Renda Fixa e a existência de `Invex.Application.Tests`) e commitar a migration `CorrigirSpObterUsuarioPorEmail` + evidências de validação.
