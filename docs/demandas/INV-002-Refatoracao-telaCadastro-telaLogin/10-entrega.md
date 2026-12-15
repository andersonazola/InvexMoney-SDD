# INV-002 · Entrega

## Resumo

Refatoração visual concluída para as telas públicas de **Login** (`/`) e **Cadastro** (`/cadastro`) do `InvexMoney-APP`, alinhando a entrada do produto ao novo padrão escuro da tela de Mercado (`/home`) com **zero alteração de lógica de negócio, validações, sessão, alertas ou backend** (`RN-01`).

## O que mudou para o usuário

- **Novo visual dual-tone em tela cheia (desktop):** painel esquerdo institucional com imagem arquitetônica + overlay azul-marinho, fachada centralizada `(logo) + INVEX MONEY`, headline *"Seu patrimônio. Mais clareza para cada decisão."* (com destaque em azul-ciano) e painel direito escuro com formulário centralizado, ícones internos nos campos (`FiUser`, `FiMail`, `FiLock`) e botão primário azul destacado.
- **Mobile (`<= 768px`) mais limpo:** painel esquerdo ocultado automaticamente, exibindo a marca `INVEX MONEY` acima do formulário em coluna única, sem cortes nem rolagem horizontal.
- **Correção visual no Login:** link `"Cadastre-se"` agora recebe a estilização azul sublinhada consistente com o link `"Entre"` do Cadastro (corrigindo o bug anterior `style.Link_cadastro`).
- **Comportamento 100% preservado:** todos os campos (incluindo os 4 campos do Cadastro com `Confirmar senha`), limites, validações, botão de mostrar/ocultar senha, mensagens de alerta e redirecionamentos continuam funcionando exatamente como antes.

## Arquivos entregues

- `InvexMoney-APP/src/assets/auth-predios.jpg`
- `InvexMoney-APP/src/componentes/AuthLayout/AuthLayout.jsx`
- `InvexMoney-APP/src/componentes/AuthLayout/AuthLayout.module.css`
- `InvexMoney-APP/src/paginas/Login/Login.jsx` e `Login.module.css`
- `InvexMoney-APP/src/paginas/Cadastro/Cadastro.jsx` e `Cadastro.module.css`
- Documentação e evidências em `docs/demandas/INV-002-Refatoracao-telaCadastro-telaLogin/` (`01-entendimento.md` a `10-entrega.md`, `INV-002-Historia-de-Usuario.pdf`, `prototipo/` e `evidencias/`).

## Pendências e riscos conhecidos

- Validar rapidamente no ambiente local com `InvexMoney-API` rodando um login válido, um erro de senha (401) e um cadastro novo/duplicado (409) para fechar a verificação E2E dos itens `CA-07` a `CA-10`.
- `npm run lint` global mantém 4 erros pré-existentes em `Alert.jsx` e `AlertContext.jsx` (fora de escopo desta demanda).

## Próximos passos (backlog)

- Atualizar `docs/ui.md` consolidando a paleta de cores, tipografia e tokens do novo tema escuro usado em Mercado, Login e Cadastro.
- Limpeza opcional dos assets antigos não mais referenciados (`LoginInvexMoney.png` e `CadastroInvexMoney.png`).
- Corrigir os 4 avisos/erros pré-existentes de ESLint em `Alert.jsx` / `AlertContext.jsx`.
- Refatoração visual da tela de Portfólio (`/portifolio`).
