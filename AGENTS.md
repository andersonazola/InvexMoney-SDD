# AGENTS.md

Orientações para pessoas e para agentes de IA que forem modificar este repositório.

## Antes de mudar qualquer arquivo

1. Leia este arquivo, o `README.md`, `DocumentacaoInvex.md`, `docs/architecture.md` e `docs/ui.md`.
2. Explore a estrutura atual e o Git. Não sobrescreva trabalho existente.
3. Entenda o impacto da mudança. Prefira o menor diff que resolva o problema.
4. Não implemente demandas sem critérios de aceite aprovados.

Este projeto segue o ciclo **Entender → Planejar → Desenvolver → Validar → Entregar → Evoluir** (SDD). Planeje antes de implementar.

## Visão do produto

Invex Money é um sistema web de gestão de carteira de investimentos. Nesta versão, só ativos listados na B3. Renda fixa, criptomoedas e ativos estrangeiros são evoluções futuras. Detalhes em `docs/product.md`.

## Arquitetura e dependências

```text
InvexMoney-API/src/
  Invex.Api          → Application, Repository, Services, Domain
  Invex.Application  → Repository, Domain, Services
  Invex.Repository   → Domain
  Invex.Services     → (nenhum projeto do solution)
  Invex.Domain       → (nenhum)

InvexMoney-APP       → HTTP → Invex.Api
```

Não crie referências circulares.

### Responsabilidades

- **Domain:** entidades em `Entidades/` (`Usuario`, `Relatorio`, `Posicao`). Sem dependência de outros projetos. As entidades validam seus próprios invariantes no construtor (ex.: `Usuario` valida nome, e-mail e tamanhos máximos).
- **Application:** casos de uso (`XxxApplication` + `IXxxApplication` em `Interfaces/`), DTOs em `Dtos/Request` e `Dtos/Response`, JWT em `Seguranca/`. Valida a entrada do caso de uso (métodos `Validar...`, ex.: campos vazios e tamanho da senha); os invariantes da entidade ficam no Domain.
- **Repository:** `InvexContext` (EF Core, SQL Server), `Configurations/`, `Migrations/` e repositórios que herdam `BaseRepository` (consultas com Dapper, stored procedures e views).
- **Services:** apenas clientes de APIs externas: Brapi, Banco Central e IA (Groq, configurada em `Groq:ApiUrl`, `Groq:Model` e `Groq:Token`). Interfaces e DTOs próprios. Obs.: o `DocumentacaoInvex.md` cita GitHub Models; o código atual usa Groq.
- **Api:** controllers finos, `Program.cs` como composition root (DI, JWT, CORS, Swagger).

## Nomenclatura

Código em português (`Usuario`, `Relatorio`, `Cadastrar`). `Invex` permanece no nome do produto e dos projetos.

## Regras de implementação

- Lógica de negócio não fica no controller.
- A API não expõe entidades. Use DTOs.
- Consultas Dapper sempre com parâmetros; nunca concatenar SQL.
- Segredos (JWT, `Brapi:Token`, `Groq:Token`) ficam em user secrets. Nunca no código nem no Git.
- Novos serviços e repositórios são registrados no `Program.cs`.
- Não introduza novas bibliotecas, camadas ou padrões sem aprovação do Tech Lead.

## Persistência

SQL Server via EF Core (migrations) e Dapper (consultas). Novas migrations:

```bash
dotnet ef migrations add Nome --project InvexMoney-API/src/Invex.Repository --startup-project InvexMoney-API/src/Invex.Api
```

## Frontend (InvexMoney-APP)

React + Vite, `react-router-dom`, `react-bootstrap` e `axios`.

- Estrutura em `src/`: `componentes/`, `paginas/`, `Services/`.
- Cliente HTTP em `src/Services/client.js`; sessão em `src/Services/sessao.js`.
- Rotas protegidas por `RotaProtegida`.
- Padrões visuais: `docs/ui.md`.

## Comandos

```bash
dotnet build InvexMoney-API/InvexMoney.sln
dotnet run --project InvexMoney-API/src/Invex.Api

cd InvexMoney-APP
npm install
npm run dev
npm run lint
npm run build
```

## Testes

Padrão adotado: xUnit + Moq, espelhando `src/`. **Ainda não existe projeto de testes.** Criar o projeto exige aprovação.

## Validação

Não afirme "está funcionando" só porque compilou. Mostre evidência: teste, chamada HTTP, tela ou log. Depois de cada mudança relevante, rode o build e os testes afetados.

## Perfis e roteamento

Perfis reutilizáveis por papel ficam em `personas/`. **Carregue apenas o perfil correspondente à tarefa atual.**

| Necessidade / Fase | Perfil |
| --- | --- |
| Entendimento funcional, regras de negócio e critérios de aceite | `personas/po.md` |
| Arquitetura, análise de impacto, contratos e plano técnico | `personas/tech-lead.md` |
| Backend (`InvexMoney-API/`) | `personas/aspnet-core.md` |
| Frontend (`InvexMoney-APP/`) | `personas/react.md` |
| Estratégia de testes e auditoria de evidências | `personas/qa.md` |
| Caça a bugs e revisão de mudanças (somente leitura) | `personas/debugger.md` |

Regras de roteamento:

- Em tarefas com vários papéis, acione um perfil por vez conforme a fase (**Entender → Planejar → Desenvolver → Validar**), carregando o próximo somente no handoff.
- `AGENTS.md` é a referência normativa principal; nenhum perfil pode contrariá-lo.
