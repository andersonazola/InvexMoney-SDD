# INV-001 · Plano de Execução (O que foi feito)

> Resumo objetivo de tudo o que foi implementado na refatoração da tela de **Mercado** (`/home`), seguindo [INV-001-Historia-de-Usuario.pdf](./INV-001-Historia-de-Usuario.pdf) e [planejamento.md](./planejamento.md).

---

## 1. Arquivos criados e alterados

### Backend (`InvexMoney-API` — `.NET 8`)

| Camada | Arquivo | O que foi feito |
| --- | --- | --- |
| **Services** | `src/Invex.Services/Dtos/Response/BrapiQuoteItemResponse.cs`<br>`src/Invex.Services/Dtos/Response/BrapiQuoteResponse.cs`<br>`src/Invex.Services/Dtos/Response/BancoCentralRegistroResponse.cs` | Novos DTOs para cotação de índice na Brapi (`^BVSP`) e registros do Banco Central preservando `Data` + `Valor`. |
| **Services** | `src/Invex.Services/Interfaces/IBrapiService.cs`<br>`src/Invex.Services/BrapiService/BrapiService.cs` | Adicionado `ObterIndiceAsync(string simbolo)` e migrado para `HttpClient` injetado via `AddHttpClient` (evita criar `new HttpClient()` a cada request). |
| **Services** | `src/Invex.Services/Interfaces/IBancoCentralService.cs`<br>`src/Invex.Services/BancoCentralService/BancoCentralService.cs` | Adicionado `ObterUltimosRegistrosAsync(codigo, quantidade)` com `CultureInfo.InvariantCulture`, mantendo `ObterUltimosValores` compatível. |
| **Application** | `src/Invex.Application/Dtos/Response/IndicadorResponse.cs`<br>`src/Invex.Application/Dtos/Response/IndicadoresMercadoResponse.cs`<br>`src/Invex.Application/Dtos/Response/MercadoDestaquesResponse.cs` | Contratos de resposta para os 4 indicadores (com `Disponivel`, `Variacao` e `DataReferencia`) e para destaques + faixa de cotações + status do pregão. |
| **Application** | `src/Invex.Application/Interfaces/IMercadoApplication.cs`<br>`src/Invex.Application/MercadoApplication.cs` | Concentra toda a regra de Mercado: filtro de ações/units (`^[A-Z]{4}(3\|4\|5\|6\|11)$`), cálculo de variação do Dólar (2 últimos PTAX), falha isolada por indicador, cache em memória (`IMemoryCache`, 2 min), busca por ticker/nome (máx. 6), faixa top 12 (`marketCap`) e status de pregão/último fechamento via `TimeProvider` (`America/Sao_Paulo`). |
| **Api** | `src/Invex.Api/Controllers/MercadoController.cs`<br>`src/Invex.Api/Program.cs` | Novo controller fino `[Authorize]` com `GET /Mercado/Indicadores`, `GET /Mercado/Destaques` e `GET /Mercado/Buscar`. `Program.cs` registra `AddMemoryCache`, `AddHttpClient<IBrapiService, BrapiService>`, `IMercadoApplication` e remove `TimeProvider.System` duplicado. |
| **Testes** | `tests/Invex.Application.Tests/Invex.Application.Tests.csproj`<br>`tests/Invex.Application.Tests/Helpers/TempoFixoProvider.cs`<br>`tests/Invex.Application.Tests/MercadoApplicationTests.cs`<br>`tests/Invex.Application.Tests/RelatorioApplicationTests.cs` | Projeto xUnit + Moq adicionado à `InvexMoney.sln` com **13 testes unitários mocados** cobrindo filtros, ordenação, faixa, pregão/fechamento, variação do dólar, falha isolada, busca/cache e reaproveitamento de 5 min do relatório. |

*(Sem alterações em `Domain`, `Repository`, `BrapiController`, `BancoCentralController`, `RelatorioController` nem migrations.)*

### Frontend (`InvexMoney-APP` — React + Vite + `react-bootstrap` + CSS Modules)

| Área | Arquivo | O que foi feito |
| --- | --- | --- |
| **Services** | `src/Services/mercadoApi.js`<br>`src/Services/formatadores.js` | Rotas atualizadas para `/Mercado/*`, imports padronizados (`mercadoApi`), e novos formatadores (`inteiro`, `horaLocal`, `dataPorExtenso`, `dataCurtaIso`, `iniciaisUsuario`). |
| **Navegação e Topo** | `src/componentes/TopBar/Topbar.jsx` + `TopBar.module.css`<br>`src/componentes/FaixaCotacoes/FaixaCotacoes.jsx` + `FaixaCotacoes.module.css`<br>`src/componentes/BuscaAtivo/BuscaAtivo.jsx` + `BuscaAtivo.module.css` | `Topbar` com tema escuro, pílula ativa e avatar com iniciais. `FaixaCotacoes` com rolagem contínua (pausa no hover/foco) e ponto `B3` verde/vermelho. `BuscaAtivo` com debounce (250ms), sugestões clicáveis e `"Ativo não encontrado"`. |
| **Blocos de Mercado** | `src/componentes/Indicadores/Indicadores.jsx` + `Indicadores.module.css`<br>`src/componentes/Relatorio/Relatorio.jsx` + `Relatorio.module.css`<br>`src/componentes/Destaques/Destaques.jsx` + `Destaques.module.css` | `Indicadores`: 4 cards, falha isolada (`"Indisponível"`), skeleton e setas+cores. `Relatorio`: resumo com `"Ler análise completa"`/`"Recolher"`, aviso de reaproveitamento `< 5 min` e impressão completa no `@media print`. `Destaques`: posição `1..5`, barra proporcional e botões acessíveis por teclado. |
| **Página Home** | `src/paginas/Home/Home.jsx` + `Home.module.css` | Data por extenso, selo `"Fechamento de dd/mm"` fora do pregão, fim do spinner infinito (erro com `"Tentar novamente"` e aviso `"desatualizado"`), rodapé `N em alta · M em queda`, modal reformulado com restauração de foco e layout mobile (`<= 768px`). |

---

## 2. Decisões e o porquê

1. **Regras movidas para `MercadoApplication`:** atende ao `AGENTS.md` (controller fino, sem regra de negócio) e permitiu cobrir todas as regras com testes unitários mocados sem depender de rede ou banco.
2. **Cache de 2 minutos (`IMemoryCache`) nos ativos da Brapi:** evita multiplicar chamadas externas enquanto o usuário digita na busca ou recarrega os destaques.
3. **`BrapiController` e `BancoCentralController` preservados:** evita quebra de compatibilidade caso algo externo ainda chame as rotas antigas.
4. **Sem Tailwind ou `lucide-react` no frontend:** todo o visual do protótipo foi reproduzido com `react-bootstrap`, `react-icons` e CSS Modules, evitando novas dependências (conforme `AGENTS.md`).
5. **Efeitos assíncronos compatíveis com React 19 ESLint:** estados iniciais de carregamento/limpeza foram movidos para eventos (`aoDigitar`, `tentarNovamente`) e callbacks assíncronos para zerar erros de `react-hooks/set-state-in-effect`.

---

## 3. Desvios do plano e observações

- **Build Debug da API:** durante o desenvolvimento, `bin/Debug/net8.0/` estava travado por uma instância da `Invex.Api` em execução. O build foi validado em `Release` (`0 erros`) e os testes rodaram com `dotnet build -m:1 -nodeReuse:false` + `dotnet test` (**13/13 aprovados**). Para testar os novos endpoints `/Mercado/*` localmente, é necessário reiniciar a `Invex.Api`.
- **ESLint global:** todos os 9 arquivos JS/JSX criados/alterados passaram com **0 erros e 0 avisos**. Permanecem 4 erros pré-existentes em `Alert.jsx` e `AlertContext.jsx` (fora do escopo desta demanda).
- **Horário de pregão:** cobre dias úteis `10h–17h` (Brasília); feriados nacionais/B3 ficam como melhoria futura, conforme registrado em [planejamento.md](./planejamento.md).
