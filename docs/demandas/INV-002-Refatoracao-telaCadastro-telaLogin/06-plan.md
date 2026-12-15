# INV-002 · Plano técnico

> **Decisão arquitetural (menor diff e sem duplicação):** criar um componente leve de apresentação `AuthLayout` (`src/componentes/AuthLayout/AuthLayout.jsx` + `AuthLayout.module.css`) para compartilhar o fundo escuro, o card dual-tone, o painel esquerdo institucional, a marca em mobile e os estilos de formulário entre `Login` e `Cadastro`. Nenhuma nova biblioteca será instalada; nenhuma linha de lógica em `Login.jsx` ou `Cadastro.jsx` será alterada.

## Passos ordenados

| # | Passo | Responsável (`aspnet-core` / `react` / `qa`) | Critério de pronto |
| --- | --- | --- | --- |
| 1 | **Adicionar asset arquitetônico:** copiar `docs/demandas/INV-002-Refatoracao-telaCadastro-telaLogin/prototipo/fundo-arquitetura.jpg` para `InvexMoney-APP/src/assets/auth-predios.jpg`. | `react` | Arquivo presente em `src/assets/auth-predios.jpg` e pronto para importação via Vite. |
| 2 | **Criar `AuthLayout` compartilhado:** criar `src/componentes/AuthLayout/AuthLayout.jsx` e `AuthLayout.module.css` seguindo os tokens de `Home.module.css`/`TopBar.module.css` e as referências em `prototipo/` (fundo escuro radial/sólido, card dual-tone centralizado com borda sutil, painel esquerdo com `auth-predios.jpg` + overlay azul-marinho + logo `logo.png` + `INVEX MONEY` + headline + subtítulo + selo inferior personalizado pela persona React; painel direito azul-marinho escuro para o formulário; em `<= 768px` ocultar painel esquerdo e exibir marca `INVEX MONEY` no topo). Incluir estilos reutilizáveis para campos escuros (sobrescrevendo Bootstrap `.form-control`, `:focus`, `:focus-visible`, `::placeholder` e `:-webkit-autofill`), botão de ver senha, botão primário e link de rodapé. | `react` | Componente `AuthLayout` renderiza corretamente em desktop e mobile, sem rolagem horizontal e com foco visível (`#38bdf8`). |
| 3 | **Refatorar interface de `Login.jsx`:** manter 100% da lógica intacta (`L12-L71`); envolver o `<Form>` com `AuthLayout`; aplicar os textos aprovados (`"Acesse sua carteira"`, subtítulo `"Entre para acompanhar o que importa para você."`, placeholders `"Digite seu e-mail"` e `"Digite sua senha"`, botão `"Entrar"`, rodapé `"Não tem conta? Cadastre-se"`); corrigir o bug `style.Link_cadastro` usando a classe correta do CSS Module; manter todos os atributos de formulário (`controlId`, `name`, `value`, `onChange`, `maxLength`, `required`, `type={verSenha}`). | `react` | `Login.jsx` exibe o novo visual dual-tone, sem alteração na lógica de `handleLogin`/`isFormValid`/`handleSenha`, e com link `"Cadastre-se"` estilizado corretamente (`CA-01`, `CA-03`, `CA-05`, `CA-07`, `CA-08`). |
| 4 | **Refatorar interface de `Cadastro.jsx`:** manter 100% da lógica intacta (`L10-L58`) e os **4 campos** (`Nome completo`, `E-mail`, `Senha`, `Confirmar senha` com `type={verSenha}`); envolver o `<Form>` com `AuthLayout`; aplicar os textos aprovados (`"Crie sua conta"`, subtítulo `"Preencha os dados abaixo para começar."`, rótulo `"Nome completo"`, placeholders `"Digite seu nome completo"`, `"Digite seu e-mail"`, `"Crie uma senha forte"`, `"Confirme sua senha"`, botão `"Criar conta"`, rodapé `"Já tem conta? Entre"`). | `react` | `Cadastro.jsx` exibe o novo visual dual-tone com os 4 campos bem distribuídos (sem corte em 1366×768 nem em mobile), sem alteração na lógica de `handleCadastro`/`isFormValid`/`senha !== confirmarSenha` (`CA-02`, `CA-04`, `CA-06`, `CA-09`, `CA-10`). |
| 5 | **Limpar CSS obsoleto das páginas:** remover regras antigas/duplicadas de `Login.module.css` e `Cadastro.module.css` (ou reduzir ao mínimo necessário se tudo ficar centralizado em `AuthLayout.module.css`). Não alterar `Alert.*`, `TopBar.*`, `Home.*`, `Portifolio.*` nem `InvexMoney-API/`. | `react` | Nenhum estilo morto ou duplicado restante em `Login.module.css` / `Cadastro.module.css`; `git diff` limpo e restrito ao escopo. |
| 6 | **Validação técnica e evidências:** executar `npm run lint` e `npm run build` em `InvexMoney-APP/`; revisar `git diff` para comprovar zero mudança de lógica; validar todos os critérios `CA-01` a `CA-12` e casos de borda (desktop 1440px/1366px, mobile 375px, teclado Tab/Enter, autofill, mostrar/ocultar senha, navegação `/` ↔ `/cadastro`, fluxo de erro e sucesso) registrando evidências em `docs/demandas/INV-002-Refatoracao-telaCadastro-telaLogin/evidencias/`. | `qa` | Lint e build passam sem erros; todos os CAs (`CA-01` a `CA-12`) evidenciados e sem regressão. |

## Estratégia de testes

Como o repositório ainda não possui projeto de testes automatizados (`AGENTS.md` e `InvexMoney-APP/package.json`), a validação será baseada em:

1. **Verificação estática e build:** `npm run lint` e `npm run build` em `InvexMoney-APP/`.
2. **Auditoria de diff (`RN-01`):** confirmar que `handleLogin`, `handleCadastro`, `isFormValid`, `handleSenha`, chamadas a `LoginAPI`/`UsuarioAPI`, `salvarSessao`, `useAlert` e `InvexMoney-API/` não sofreram nenhuma alteração funcional.
3. **Validação visual e funcional (QA):**
   - **Desktop (`1440×900` e `1366×768`):** conferência lado a lado com `prototipo/prototipo-01-login.jpg` e `prototipo/prototipo-02-cadastro.jpg` (considerando o 4º campo `Confirmar senha` mantido no Cadastro).
   - **Mobile (`375×812`):** confirmar painel esquerdo oculto, marca `INVEX MONEY` visível no topo, formulário em coluna única, zero rolagem horizontal.
   - **Interação e acessibilidade:** mostrar/ocultar senha (Login e Cadastro), navegação `/` ↔ `/cadastro`, navegação completa via `Tab`/`Enter` com foco visível (`#38bdf8`), texto longo (100/50 chars) e *autofill* do navegador.
   - **Fluxos de negócio (sem regressão):** validação local (senha < 8 chars, senhas divergentes), erro da API (400/401/409) e alertas legíveis sobre o tema escuro.

## Comandos de validação

```powershell
cd InvexMoney-APP
npm run lint
npm run build
```

## Aprovação do plano

- **Aprovado por:** Solicitante / Responsável pelo produto
- **Data:** 14/12/2026
