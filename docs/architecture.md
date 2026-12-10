# Arquitetura

Invex Money é um monorepositório com `InvexMoney-API` (.NET 8) e `InvexMoney-APP` (React + Vite).

O caminho de uma ação do aplicativo até o banco é este:

```text
React (Vite)
     ↓
ASP.NET Core API (Invex.Api)
     ↓
Application (Invex.Application)
     ↓
Domain (Invex.Domain)
     ↙                           ↘
Repository / EF Core + Dapper     Services / APIs externas
     ↓
SQL Server
```

Application orquestra o caso de uso. Persistência e APIs externas ficam em camadas de infraestrutura no mesmo nível: Repository e Services.

## Dependências reais entre projetos

```text
InvexMoney-APP --HTTP--> Invex.Api

Invex.Api          referencia  Application, Repository, Services, Domain
Invex.Application  referencia  Repository, Domain, Services
Invex.Repository   referencia  Domain
Invex.Services     não referencia nenhum projeto do solution
Invex.Domain       não referencia ninguém
```

```mermaid
flowchart TB
  App[React_Vite]
  Api[Invex.Api]
  Application[Invex.Application]
  Domain[Invex.Domain]
  Repository[Invex.Repository]
  Services[Invex.Services]
  Sql[SQL_Server]
  Externos[Brapi_BancoCentral_IA]

  App -->|"HTTP REST"| Api
  Api --> Application
  Api --> Repository
  Api --> Services
  Api --> Domain
  Application --> Repository
  Application --> Services
  Application --> Domain
  Repository --> Domain
  Repository --> Sql
  Services --> Externos
```

O `Program.cs` do Api é o composition root: registra `InvexContext`, repositórios, serviços externos, JWT, CORS e Swagger.

## Por que Application e Services estão separados

Application guarda os casos de uso (cadastro, login, relatório) e os contratos. Services consome APIs que **não** pertencem ao Invex (Brapi, Banco Central e IA via Groq; o `DocumentacaoInvex.md` cita GitHub Models, mas o código usa Groq) e não implementa caso de uso.

## Modelo

- **Usuario:** nome (até 100), e-mail (até 100, contém `@`), senha (hash) e data de criação. As validações ficam no construtor da entidade.
- **Relatorio:** data de referência, data de geração e conteúdo.
- **Posicao:** existe no código sem campos definidos. **(a confirmar)**

## Persistência

SQL Server. EF Core para `Configurations/` e `Migrations/`. Dapper para consultas, usando stored procedures e views.

## Frontend

`InvexMoney-APP/src` com `componentes/`, `paginas/` e `Services/`. O cliente HTTP (`axios`) fica em `Services/client.js` e anexa o token Bearer; resposta 401 limpa a sessão e volta ao login. Rotas: `/` (login), `/cadastro`, `/home` e `/portifolio` (as duas últimas protegidas).
