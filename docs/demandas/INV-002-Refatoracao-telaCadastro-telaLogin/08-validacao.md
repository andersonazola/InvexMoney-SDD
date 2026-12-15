# INV-002 · Validação (QA)

> Auditoria realizada em **15/12/2026** com base nos critérios aprovados em `03-criterios-de-aceite.md`, na auditoria de `git diff`, na execução de ESLint/Vite build e na inspeção visual das capturas em `evidencias/`.

## Matriz de validação por critério

| Critério | Verificação | Resultado | Evidência |
| --- | --- | --- | --- |
| **CA-01** | Renderização visual de Login (`/`) em desktop (`1440×900`) e mobile (`500×844`): tema escuro alinhado à tela de Mercado, sem imagem antiga, sem linha divisória clara, sem `TopBar` e sem rolagem horizontal. | **Passou** | `evidencias/login-desktop.png`, `evidencias/login-mobile.png` |
| **CA-02** | Renderização visual de Cadastro (`/cadastro`) em desktop e mobile com os **4 campos** (`Nome completo`, `E-mail`, `Senha`, `Confirmar senha`), botão `Criar conta` e link `Entre` alinhados e legíveis. | **Passou** | `evidencias/cadastro-desktop.png`, `evidencias/cadastro-mobile.png` |
| **CA-03** | Botão de mostrar/ocultar senha no Login: ícone alinhado à direita com contraste legível e `aria-label` acessível; handler `handleSenha` intacto no `git diff`. | **Passou (código + visual)** | `Login.jsx` (`handleSenha` inalterado), `evidencias/login-desktop.png` |
| **CA-04** | Botão de mostrar/ocultar senha no Cadastro: `Senha` e `Confirmar senha` mantêm `type={verSenha}` e handler `handleSenha` intacto no `git diff`. | **Passou (código + visual)** | `Cadastro.jsx` (`handleSenha` e `type={verSenha}` inalterados), `evidencias/cadastro-desktop.png` |
| **CA-05** | Link `"Cadastre-se"` no Login: corrigido o bug `style.Link_cadastro` → `style.link_rodape` (azul `#38bdf8` sublinhado) apontando para `/cadastro`. | **Passou** | `Login.jsx`, `evidencias/login-desktop.png` |
| **CA-06** | Link `"Entre"` no Cadastro: estilizado com `style.link_rodape` apontando para `/`. | **Passou** | `Cadastro.jsx`, `evidencias/cadastro-desktop.png` |
| **CA-07** | Login com credenciais válidas (`LoginAPI.loginAsync`, `salvarSessao`, alerta de boas-vindas, redirecionamento `/home`). | **Preservado no diff / Não executado contra API** | `git diff` confirma `L12-L71` de `Login.jsx` 100% intocadas |
| **CA-08** | Login com dados inválidos (validação local, HTTP 400, HTTP 401, erro genérico). | **Preservado no diff / Não executado contra API** | `git diff` confirma `isFormValid` e `catch` em `Login.jsx` 100% intocados |
| **CA-09** | Cadastro com dados válidos (`UsuarioAPI.cadastrarAsync`, alerta de sucesso, redirecionamento `/`). | **Preservado no diff / Não executado contra API** | `git diff` confirma `L10-L58` de `Cadastro.jsx` 100% intocadas |
| **CA-10** | Cadastro com dados inválidos (campos vazios/senha < 8, `senha !== confirmarSenha`, HTTP 400, HTTP 409, erro genérico). | **Preservado no diff / Não executado contra API** | `git diff` confirma `isFormValid`, validação `senha !== confirmarSenha` e `catch` em `Cadastro.jsx` 100% intocados |
| **CA-11** | Navegação por teclado (`Tab` / `Enter`) e foco visível (`#38bdf8`). | **Passou (revisão de CSS)** | `AuthLayout.module.css` (`:focus` e `:focus-visible` com `#38bdf8` em inputs, botão de olho, submit e links) |
| **CA-12** | Responsividade mobile (`<= 768px`): painel esquerdo oculto, marca `INVEX MONEY` no topo, formulário em coluna única sem cortes nem rolagem horizontal. | **Passou** | `evidencias/login-mobile.png`, `evidencias/cadastro-mobile.png` |

## Verificações técnicas executadas

- **ESLint nos arquivos da `INV-002`:** `npx eslint src/componentes/AuthLayout/AuthLayout.jsx src/paginas/Login/Login.jsx src/paginas/Cadastro/Cadastro.jsx` → **0 erros, 0 warnings**.
- **Build de produção (`npm run build`):** concluído sem erros (`vite build` em `1.22s`).
- **Auditoria de `git diff`:** confirmada preservação integral da lógica (`RN-01`) em `Login.jsx` e `Cadastro.jsx`, e zero alteração em `Alert.*`, `TopBar.*`, `Home.*`, `Portifolio.*` e `InvexMoney-API/`.

## O que NÃO foi verificado nesta rodada

- **Execução ponta a ponta (E2E) contra a API e SQL Server em execução** (`CA-07` a `CA-10`): o backend não foi subido nesta validação de interface; a integridade da lógica foi comprovada via auditoria de `git diff`.
- **Preenchimento automático (*autofill*) em navegador real com credenciais salvas:** as regras `:-webkit-autofill` foram implementadas em `AuthLayout.module.css`, mas não foram disparadas em sessão autenticada real do navegador.
- **Erros pré-existentes de ESLint fora do escopo:** `npm run lint` global ainda reporta 4 erros pré-existentes em `Alert.jsx` e `AlertContext.jsx` (mantidos intocados conforme Decisão #4).
