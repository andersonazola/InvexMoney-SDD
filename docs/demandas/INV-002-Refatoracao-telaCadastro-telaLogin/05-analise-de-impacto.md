# INV-002 · Análise de impacto

## Por camada

| Camada | Impacto |
| --- | --- |
| **Domain** | **Nenhum.** Nenhuma entidade ou invariante é alterado (`RN-01`). |
| **Application** | **Nenhum.** Nenhum caso de uso, DTO ou regra de autenticação/cadastro é alterado (`RN-01`). |
| **Repository** | **Nenhum.** Nenhuma query, stored procedure ou migration é alterada. |
| **Services** | **Nenhum.** Nenhuma integração externa é tocada. |
| **Api** | **Nenhum.** Nenhum controller, rota, middleware, CORS ou configuração em `Program.cs` é alterado. |
| **APP** | **Restrito à apresentação de Login e Cadastro:**<br>- **Novo asset:** adicionar a foto arquitetônica (`prototipo/fundo-arquitetura.jpg`) em `InvexMoney-APP/src/assets/` (ex.: `auth-predios.jpg`).<br>- **Novo componente de layout compartilhado (recomendado):** `InvexMoney-APP/src/componentes/AuthLayout/AuthLayout.jsx` + `AuthLayout.module.css` para centralizar o fundo escuro, o card dual-tone, o painel esquerdo institucional (foto + overlay + marca `INVEX MONEY` + headline + selo inferior), a marca no topo em mobile (`<= 768px` com painel esquerdo oculto) e os estilos compartilhados de formulário escuro (inputs, foco, autofill, botão primário, link de rodapé).<br>- **`Login.jsx` e `Login.module.css`:** manter 100% da lógica (`L12-L71`), atualizar apenas o JSX dentro de `AuthLayout` com os textos aprovados, corrigir o bug de classe `style.Link_cadastro` e limpar CSS obsoleto (`.botao_novo` duplicado, fundo `LoginInvexMoney.png`).<br>- **`Cadastro.jsx` e `Cadastro.module.css`:** manter 100% da lógica (`L10-L58`) e os **4 campos** (incluindo `Confirmar senha` e sua validação), atualizar apenas o JSX dentro de `AuthLayout` com os textos aprovados e limpar CSS obsoleto.<br>- **`Alert` (`Alert.jsx`, `Alert.module.css`, `AlertContext.jsx`):** **não alterar** (Decisão #4).<br>- **Assets antigos (`LoginInvexMoney.png` e `CadastroInvexMoney.png`):** manter no repositório neste ciclo para evitar remoção irreversível não solicitada (podem ser removidos em limpeza futura). |
| **Testes** | **Nenhum projeto de testes existente.** Validação será feita via `npm run lint`, `npm run build`, inspeção de `git diff` (garantindo zero alteração de lógica) e evidências visuais/funcionais desktop + mobile em `evidencias/`. |

## Contratos (rotas, DTOs, erros, migrations)

- **Rotas frontend:** inalteradas (`/` → Login, `/cadastro` → Cadastro, `/home` → Mercado).
- **Contratos HTTP / DTOs / API:** inalterados (`LoginAPI.loginAsync(email, senha)` e `UsuarioAPI.cadastrarAsync(nome, email, senha)` mantidos intactos).
- **Sessão / JWT:** inalterada (`salvarSessao({ token, nome, email })` mantido intacto).
- **Tratamento de erros e alertas:** inalterados (400, 401, 409, validações locais e erro genérico exatamente como hoje).
- **Migrations / Banco de dados:** nenhuma alteração.

## Riscos e mitigações

| Risco | Probabilidade | Mitigação |
| --- | --- | --- |
| **Alteração acidental de lógica** ao reorganizar JSX em `Login.jsx` e `Cadastro.jsx` (ex.: `onSubmit`, `value`, `onChange`, `maxLength`, `required`, `type={verSenha}`). | Baixa | Não editar nenhuma linha acima do `return (...)` em `Login.jsx` e `Cadastro.jsx`; revisar o `git diff` linha a linha antes de concluir. |
| **Conflito com estilos padrão do Bootstrap 5** (`bootstrap.min.css` importado em `main.jsx`) deixando inputs brancos ou `:focus` claro. | Média | Estilizar explicitamente `.campo_input` (inclusive `:focus`, `:focus-visible`, `::placeholder` e `:-webkit-autofill`) no CSS Module com especificidade suficiente para sobrescrever `.form-control`. |
| **Overflow vertical no card de Cadastro** por conter 4 campos (`Nome completo`, `E-mail`, `Senha`, `Confirmar senha`) em vez dos 3 da imagem de referência. | Média | Ajustar espaçamento vertical equilibrado no painel de formulário e garantir `min-height: 100dvh` com padding confortável para não cortar o card em telas menores (ex.: notebooks 1366×768). |
| **Contraste ou sobreposição do ícone de olho** dentro do campo de senha em textos longos (até 50 caracteres). | Baixa | Manter `padding-right` generoso no input de senha e cor clara com bom contraste no botão de alternância (`aria-label` acessível + `:focus-visible`). |
| **Corte ou rolagem horizontal em mobile (`<= 768px`).** | Baixa | Ocultar o painel esquerdo em `<= 768px`, exibir marca compacta acima do formulário, usar `width: 100%` com `max-width` adequado e validar em viewport mobile (375px / 390px). |
