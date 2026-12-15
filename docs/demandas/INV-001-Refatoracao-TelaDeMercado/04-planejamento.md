# INV-001 · Plano técnico

> Plano técnico elaborado pelo **Tech Lead** para a demanda **INV-001 — Refatoração da Tela de Mercado**.  
> **Fontes:** [INV-001-Historia-de-Usuario.pdf](./INV-001-Historia-de-Usuario.pdf), [01-entendimento.md](./01-entendimento.md), [02-exploracao-repositorio.md](./02-exploracao-repositorio.md), [03-analise-de-impacto.md](./03-analise-de-impacto.md), `AGENTS.md` e `docs/architecture.md`.  
> **Status:** Aguardando aprovação antes de iniciar a fase **Desenvolver**.

---

## 1. Decisões técnicas aprovadas

| Tema | Decisão | Impacto |
| --- | --- | --- |
| **Testes automatizados** | Criar projeto de testes mocados (`Invex.Application.Tests`, xUnit + Moq, `net8.0`) | Adicionado à `InvexMoney.sln` espelhando `src/`. |
| **Elegibilidade dos ativos (`RN-10`)** | Manter apenas **ações e units da B3** (`^[A-Z]{4}(3\|4\|5\|6\|11)$`) + `IsActive != false` | Exclui mercado fracionário (`F`), subscrições/direitos (`97`/`99`) e BDRs (`34`/`35`). |
| **Organização das rotas** | Criar **`MercadoController`** unificando os endpoints da tela de Mercado | Controllers finos delegando para `IMercadoApplication`. `BrapiController` e `BancoCentralController` permanecem intactos para evitar quebra de compatibilidade. |
| **Stack visual (`InvexMoney-APP`)** | Manter `react-bootstrap`, `react-icons` e **CSS Modules** (sem adicionar Tailwind ou `lucide-react`) | Respeita `AGENTS.md` (sem novas bibliotecas sem necessidade) reproduzindo fielmente o protótipo em `prototipo/`. |
| **Persistência / Banco** | Sem novas tabelas, migrations ou stored procedures | `Domain` e `Repository` não são alterados. |

---

## 2. Contratos HTTP e DTOs (Front ↔ API)

Todos os endpoints de `MercadoController` usam `[Authorize]` (JWT Bearer).

### 2.1 `GET /Mercado/Indicadores`
Retorna os 4 indicadores obrigatórios (`RN-02`, `RN-03`), isolando falhas individualmente (`200 OK` mesmo se 1 ou mais fontes falharem):

```json
{
  "atualizadoEm": "2026-12-12T19:20:00Z",
  "indicadores": [
    { "codigo": "DOLAR", "nome": "Dólar", "valor": 5.42, "variacao": -0.38, "unidade": "BRL", "dataReferencia": "11/12/2026", "disponivel": true },
    { "codigo": "SELIC", "nome": "Selic (a.a.)", "valor": 15.00, "variacao": null, "unidade": "%", "dataReferencia": "11/12/2026", "disponivel": true },
    { "codigo": "IPCA", "nome": "IPCA (12m)", "valor": 4.68, "variacao": null, "unidade": "%", "dataReferencia": "01/11/2026", "disponivel": true },
    { "codigo": "IBOV", "nome": "Ibovespa", "valor": 158412, "variacao": 0.92, "unidade": "PTS", "dataReferencia": "11/12/2026", "disponivel": true }
  ]
}
```
- **Regra da variação do Dólar:** consultar os **2 últimos valores** da série SGS `1` (PTAX) no Banco Central; `variacao = ((atual - anterior) / anterior) * 100`.
- **Falha isolada:** se uma chamada falhar, o item correspondente retorna `disponivel: false`, `valor: null`, `variacao: null` (o frontend exibe `"indisponível"`).

### 2.2 `GET /Mercado/Destaques`
Retorna os rankings filtrados, a faixa de cotações e o status do pregão (`RN-10`, `RN-17`, `RN-18`):

```json
{
  "dataReferencia": "2026-12-11",
  "pregaoAberto": false,
  "maioresAltas": [ { "ticker": "PETR4", "nome": "Petrobras", "setor": "Energia", "preco": 38.42, "variacao": 1.57 } ],
  "maioresQuedas": [ { "ticker": "VALE3", "nome": "Vale S.A.", "setor": "Mineração", "preco": 61.18, "variacao": -0.77 } ],
  "faixaCotacoes": [ { "ticker": "PETR4", "nome": "Petrobras", "setor": "Energia", "preco": 38.42, "variacao": 1.57 } ],
  "ativosSubindo": 153,
  "ativosCaindo": 126
}
```
- **Cache em memória (`IMemoryCache`):** a lista de 300 ativos da Brapi é mantida em cache por **2 minutos** (evita multiplicar chamadas à Brapi entre `/Destaques` e `/Buscar`).
- **Faixa de cotações (`RN-17`):** os **12 primeiros** ativos elegíveis da lista (já ordenada por `marketCap desc` pela Brapi).
- **Horário de pregão (`RN-17`, `RN-18`):** calculado via `TimeProvider` convertido para fuso `America/Sao_Paulo` (`seg–sex`, `10:00` às `17:00`). Fora desse intervalo, `pregaoAberto = false` e `dataReferencia` aponta para o último dia útil (sexta-feira em fins de semana; dia útil anterior antes das 10h).

### 2.3 `GET /Mercado/Buscar?termo={q}`
- Filtra os ativos elegíveis (reaproveitando o cache de 2 min) por `Ticker` ou `Nome` (case-insensitive), retornando até **6 itens** (`List<AtivoResponse>`).
- Termo vazio ou com menos de 1 caractere retorna lista vazia `[]` (`200 OK`).

### 2.4 Relatório da IA (sem alteração de contrato)
- Mantém `GET /Relatorio/UltimoRelatorio` e `GET /Relatorio/GerarRelatorio`. O frontend passa a ler `reaproveitado` (`bool`) para exibir o aviso da `RN-06`.

---

## 3. Passos ordenados

| # | Passo | Responsável | Critério de pronto |
| --- | --- | --- | --- |
| **1** | **Evoluir `Invex.Services`** (`BrapiService` + `BancoCentralService`) | `dev-aspnet` | `IBrapiService` ganha `ObterIndiceAsync(string simbolo)` (para `^BVSP`) e usa `HttpClient` injetado via `AddHttpClient`; `IBancoCentralService` ganha `ObterUltimosRegistrosAsync(int codigo, int quantidade)` preservando `Data` e `Valor` (sem quebrar `ObterUltimosValores`). |
| **2** | **Criar DTOs e `MercadoApplication` em `Invex.Application`** | `dev-aspnet` | Criar `IMercadoApplication` / `MercadoApplication`, `IndicadoresMercadoResponse`, `MercadoDestaquesResponse` e atualizar `IndicadorResponse`. Implementar filtro `^[A-Z]{4}(3\|4\|5\|6\|11)$`, variação PTAX, falha isolada nos 4 indicadores, cache `IMemoryCache` (2 min), busca (máx. 6), faixa (top 12) e status de pregão/fechamento via `TimeProvider`. |
| **3** | **Criar `MercadoController` e ajustar `Program.cs` em `Invex.Api`** | `dev-aspnet` | `MercadoController` fino com `[Authorize]` expondo `Indicadores`, `Destaques` e `Buscar`. `Program.cs` registra `AddMemoryCache()`, `AddScoped<IMercadoApplication, MercadoApplication>()`, `AddHttpClient<IBrapiService, BrapiService>()` e remove o `TimeProvider.System` duplicado. `dotnet build` verde. |
| **4** | **Criar projeto de testes `Invex.Application.Tests` (xUnit + Moq)** | `qa` | Projeto `net8.0` em `InvexMoney-API/tests/Invex.Application.Tests`, incluído em `InvexMoney.sln`. Testes unitários mocados cobrindo `MercadoApplication` e `RelatorioApplication`. `dotnet test` passando 100%. |
| **5** | **Atualizar camada de serviço HTTP no frontend** (`mercadoApi.js` e imports) | `react` | Corrigir imports case-sensitive (`MercadoApi` → `mercadoApi`); adicionar métodos `indicadores()`, `destaques()` (`/Mercado/Destaques`) e `buscarAtivos(termo)`. |
| **6** | **Refatorar `Topbar` e criar `FaixaCotacoes` + `BuscaAtivo`** | `react` | `Topbar` exibe iniciais do usuário (avatar) e mantém navegação Mercado/Portfólio + Sair. `FaixaCotacoes` exibe ticker tape com pausa no hover, clique abre modal e indicador `B3` verde/vermelho. `BuscaAtivo` usa debounce (~250ms), lista até 6 sugestões, abre modal ao clicar e mostra `"Ativo não encontrado"`. |
| **7** | **Refatorar `Indicadores`, `Relatorio`, `Destaques` e `Home`** | `react` | `Indicadores`: 4 cards com variação (`+`/`−` + seta + cor), skeleton e `"indisponível"` isolado. `Relatorio`: resumo + `"Ler análise completa"`/`"Recolher"`, aviso de `reaproveitado`, impressão completa no `@media print`. `Destaques`: posição `1..5`, barra proporcional, setas, rodapé, erro com `"Tentar novamente"` e selo `"desatualizado"`. `Home`: data por extenso, aviso de fechamento fora do pregão (`RN-18`), modal reformulado com restauração de foco (`RN-11`), tema escuro + fonte monoespaçada + mobile `<= 768px`. `npm run lint` e `npm run build` verdes. |
| **8** | **Revisão de bugs (`debugger`) + Validação ponta a ponta (`qa`)** | `debugger` / `qa` | Revisão read-only do `git diff` buscando bugs (async, concorrência, erros, regressão). Validação manual de `CA-01` a `CA-32` (incluindo falhas simuladas e `401`) com prints/logs salvos em `evidencias/`. |

---

## 4. Estratégia de testes

### 4.1 Testes unitários automatizados (`Invex.Application.Tests` — xUnit + Moq)
- **Filtro de elegibilidade (`RN-10`):** garantir que `PETR4`, `VALE3`, `ITUB4`, `TAEE11`, `USIM5`, `KLBN6` passam; e que `PRIO3F`, `ENMT3F`, `AZUL97`, `AZUL99`, `AAPL34` e ativos com `IsActive = false` são excluídos.
- **Rankings e faixa (`RN-10`, `RN-17`):** garantir ordenação decrescente (top 5 altas), crescente (top 5 quedas), contagem correta de alta/queda e preservação da ordem por `marketCap` na faixa de cotações.
- **Variação do Dólar e falha isolada (`RN-02`, `RN-03`):** calcular corretamente `((atual - anterior) / anterior) * 100` com 2 registros PTAX; garantir que falha em Ibovespa ou Banco Central marca apenas aquele indicador como `Disponivel = false` sem lançar exceção.
- **Busca com sugestões (`RN-12`):** filtrar por ticker e por nome (case-insensitive), respeitar limite de 6 itens, retornar vazio para termo em branco e aproveitar cache sem chamar `IBrapiService` novamente dentro do TTL.
- **Status de pregão e data de fechamento (`RN-17`, `RN-18`):** usando `TimeProvider` falso/mockado, validar dia útil às 11h (`PregaoAberto = true`), sábado/domingo (`PregaoAberto = false` + sexta-feira) e dia útil às 08h (`PregaoAberto = false` + dia útil anterior).
- **Relatório (`RN-06`):** garantir reaproveitamento `< 5 min` (`Reaproveitado = true`) sem chamar `IAIService`, e nova geração `>= 5 min` (`Reaproveitado = false`).

### 4.2 Validação funcional e evidências (`evidencias/`)
- Evidências de todos os critérios aprovados (`CA-01` a `CA-32`), incluindo:
  - Resposta HTTP dos 3 endpoints novos em `/Mercado/*` (com e sem token → `401`).
  - Simulação de falha parcial (1 indicador fora → `"indisponível"`) e falha total na 1ª carga (`"Tentar novamente"` sem spinner infinito) e no refresh (`"desatualizado"`).
  - Análise da IA resumida, expandida, aviso de reaproveitamento e pré-visualização de impressão (PDF em fundo claro com texto completo).
  - Busca com sugestões, `"Ativo não encontrado"`, modal de detalhe (fechamento por `X`, `Esc` e clique fora) e layout mobile (`<= 768px`).
  - Checagem de não-regressão em Login, Cadastro e Portfólio (`CA-32`).

---

## 5. Comandos de validação

```powershell
# Backend — build e testes unitários
dotnet build InvexMoney-API/InvexMoney.sln
dotnet test InvexMoney-API/InvexMoney.sln

# Frontend — lint e build de produção
cd InvexMoney-APP
npm run lint
npm run build
```

---

## 6. Riscos e plano de contingência

- **Ibovespa (`^BVSP`) na Brapi:** caso o plano/token da Brapi retorne `401`/`403` para `^BVSP`, a estrutura de falha isolada (`Disponivel = false`) já protege a tela, e o `BrapiService` pode ser apontado para fonte alternativa sem alterar `MercadoApplication` ou o frontend.
- **Feriados nacionais/B3:** o cálculo inicial de `PregaoAberto` cobre dias úteis `10h–17h` BRT. Se o negócio desejar reconhecimento de feriados nacionais/B3, pode-se adicionar uma lista anual de feriados em uma pequena evolução sem mudar contratos.

---

## 7. Aprovação do plano

- Aprovado por:
- Data:
