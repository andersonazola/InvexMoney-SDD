# INV-002 · Exploração do repositório e contexto consolidado

> Documento produzido na etapa de **Exploração / Construção de Contexto (Tech Lead)** da demanda `INV-002`. Nenhuma linha de código-fonte foi alterada e nenhum teste foi executado nesta etapa.

---

## 1. Objetivo

Refatorar **exclusivamente a interface visual** das telas públicas de **Login** (`/`) e **Cadastro** (`/cadastro`) do `InvexMoney-APP`, alinhando-as ao novo padrão visual escuro da tela de Mercado (`/home`) e às referências visuais fornecidas (**"OPÇÃO 02 · DUAL-TONE ATUALIZADO"**), **preservando 100% da lógica existente** (validações, chamadas à API, armazenamento de sessão JWT, alertas e redirecionamentos).

---

## 2. Fatos da necessidade e decisões confirmadas pelo solicitante

| Ref. | Fato / Decisão | Origem |
| --- | --- | --- |
| **F-01** | Escopo estritamente visual em Login (`/`) e Cadastro (`/cadastro`); nenhuma lógica de negócio, validação, chamada HTTP, sessão ou backend pode ser alterada (`RN-01`). | Solicitante + `02-historia-rica.md` |
| **F-02** | Referência visual desktop para **Login** e **Cadastro**: card centralizado **dual-tone** em 2 colunas (`OPÇÃO 02`), com painel institucional à esquerda (foto arquitetônica + overlay azul-marinho, logo `INVEX MONEY`, headline, subtítulo e selo inferior) e formulário em fundo azul-marinho escuro sólido à direita. | Imagens de referência anexadas |
| **F-03** | Imagem arquitetônica de prédios usada no painel esquerdo foi fornecida pelo solicitante e deverá ser adicionada em `InvexMoney-APP/src/assets/` na etapa de implementação. | Imagem anexada pelo solicitante |
| **F-04** | **Campo `Confirmar senha` mantido no Cadastro:** mesmo não aparecendo na imagem de referência, o 4º campo `Confirmar senha` e sua validação (`senha !== confirmarSenha`) **devem ser mantidos**, garantindo aderência total a `RN-01` e `RN-04`. | Decisão #1 do solicitante |
| **F-05** | **Textos (copy) das imagens aprovados:** Login (`"Acesse sua carteira"`, subtítulo `"Entre para acompanhar o que importa para você."`, placeholders `"Digite seu e-mail"` e `"Digite sua senha"`, `"Não tem conta? Cadastre-se"`); Cadastro (`"Crie sua conta"`, subtítulo `"Preencha os dados abaixo para começar."`, `"Nome completo"`, placeholders `"Digite seu nome completo"`, `"Digite seu e-mail"`, `"Crie uma senha forte"`, campo `"Confirmar senha"`, `"Já tem conta? Entre"`). Para o **selo inferior do painel esquerdo**, a personalização fica a critério da persona React (`personas/react.md`) para reforçar a proposta do produto. | Decisão #2 do solicitante |
| **F-06** | **Comportamento mobile (`<= 768px`):** ocultar o painel esquerdo com foto/copy e exibir apenas a marca `INVEX MONEY` + formulário em coluna única. | Decisão #3 do solicitante |
| **F-07** | **Componente global `Alert` mantido sem alterações:** mantém o visual atual (fundos sólidos verde/laranja/vermelho com texto branco, já legíveis sobre fundo escuro), reduzindo risco e escopo de diff. | Decisão #4 do solicitante |

---

## 3. Conhecimento do sistema — Arquivos e símbolos relevantes

| Camada | Arquivo | Símbolos / Observações constatadas no código |
| --- | --- | --- |
| **APP · Entrada/Rotas** | `InvexMoney-APP/src/main.jsx` | Importa `./index.css` (L3) e `bootstrap/dist/css/bootstrap.min.css` (L5, Bootstrap 5.3.8). `App.css` não é importado. |
| **APP · Entrada/Rotas** | `InvexMoney-APP/src/App.jsx` | `AlertProvider` envolve `BrowserRouter` → `Routes` (L12-L21). `/` renderiza `<Login />` (L15) e `/cadastro` renderiza `<Cadastro />` (L16), ambos públicos e sem `Topbar`. |
| **APP · Estilos globais** | `InvexMoney-APP/src/index.css` | Apenas `* { box-sizing: border-box; }` e `body { margin: 0; }` (L1-L7). |
| **APP · Página Login** | `InvexMoney-APP/src/paginas/Login/Login.jsx` | Lógica isolada em L12-L71 (`email`, `senha`, `verSenha`, `isFormValid`, `handleSenha`, `handleLogin` → `LoginAPI.loginAsync` + `salvarSessao`). JSX em L75-L118 usando `react-bootstrap` (`Form`, `Form.Group`, `Form.Label`, `Form.Control`) e `IoIosEye`/`IoIosEyeOff`. **Bug constatado em L113:** `style.Link_cadastro` (L maiúsculo) não casa com `.link_cadastro` do CSS. |
| **APP · Estilo Login** | `InvexMoney-APP/src/paginas/Login/Login.module.css` | Layout antigo baseado em `LoginInvexMoney.png` (L9). Regra `.botao_novo` duplicada (L19-L21 e L82-L94). `.link_cadastro` em minúsculo (L107). |
| **APP · Página Cadastro** | `InvexMoney-APP/src/paginas/Cadastro/Cadastro.jsx` | Lógica isolada em L10-L58 (`nome`, `email`, `senha`, `confirmarSenha`, `verSenha`, `isFormValid`, `handleSenha`, `handleCadastro` → `UsuarioAPI.cadastrarAsync`). JSX em L61-L132 com 4 campos; `confirmarSenha` acompanha `type={verSenha}` (L113). |
| **APP · Estilo Cadastro** | `InvexMoney-APP/src/paginas/Cadastro/Cadastro.module.css` | Layout antigo baseado em `CadastroInvexMoney.png` (L9), praticamente duplicando regras de `Login.module.css`. |
| **APP · Referência visual** | `InvexMoney-APP/src/paginas/Home/Home.module.css` | Tokens reais do tema escuro: fundo radial `#0e1e36` → `#07101d` → `#050a14` (L7), textos `#f8fafc` / `#94a3b8` / `#64748b`, superfícies escuras translúcidas com bordas `rgba(255, 255, 255, 0.09)`, foco acessível `outline: 2px solid #38bdf8; outline-offset: 2px;` (L150-L154). |
| **APP · Referência marca** | `InvexMoney-APP/src/componentes/TopBar/Topbar.jsx` e `TopBar.module.css` | Marca renderizada com `src/assets/logo.png` + `INVEX` (`#38bdf8`, `700`) + `MONEY` (`#94a3b8`, `500`) (L26-L30 / L33-L54). |
| **APP · Alertas** | `InvexMoney-APP/src/componentes/Alert/Alert.jsx`, `Alert.module.css`, `AlertContext.jsx` | Alerta fixo no topo direito (`z-index: 9999`), fundos sólidos (`#2e7d32`, `#ed6c02`, `#d32f2f`) com texto `#ffffff`. Fecha em `2000ms` e executa `aoConfirmar()`. Não será alterado (Decisão #4). |
| **APP · Assets** | `InvexMoney-APP/src/assets/` | Contém `logo.png`, `LoginInvexMoney.png`, `CadastroInvexMoney.png`, `Home-InvexMoney.png`, `hero.png`, `react.svg`, `vite.svg`. |
| **APP · Config / Testes** | `InvexMoney-APP/package.json` | Scripts: `dev`, `build`, `lint`, `preview` (L6-L11). Nenhum framework de testes configurado no frontend. Dependências já incluem `react-bootstrap`, `bootstrap`, `react-icons`, `react-router-dom`, `axios`. |

---

## 4. Padrões encontrados e pontos de atenção técnicos

1. **Separação limpa entre lógica e JSX:** Em `Login.jsx` e `Cadastro.jsx`, todos os estados, validações e chamadas de API ficam acima do `return (...)`. Isso permite refatorar toda a interface sem alterar nenhuma linha de lógica (`RN-01`).
2. **Oportunidade de reuso visual (sem duplicação):** Como as referências de Login e Cadastro compartilham exatamente o mesmo card dual-tone e o mesmo painel esquerdo institucional, faz sentido centralizar essa casca visual (ex.: um componente de layout ou CSS Module compartilhado para autenticação) em vez de duplicar CSS entre `Login.module.css` e `Cadastro.module.css`.
3. **Sobrescrita obrigatória de Bootstrap 5 em inputs e autofill:** Como `bootstrap.min.css` é importado globalmente em `main.jsx`, os `<Form.Control>` herdam fundo claro e brilho padrão no `:focus`. Será obrigatório estilizar no CSS Module: fundo escuro do input, texto claro, placeholder, `:focus` / `:focus-visible` com `#38bdf8` e `:-webkit-autofill` para evitar fundo branco/amarelo do navegador.
4. **Correção do bug de classe no Login:** Substituir `style.Link_cadastro` em `Login.jsx` (L113) pela classe correta do novo CSS Module (atendendo `CA-05`).
5. **Ausência de testes automatizados:** Confirmado que não há testes automatizados no repositório (`AGENTS.md` e `package.json`). A validação da entrega dependerá de `npm run lint`, `npm run build`, conferência de `git diff` (garantindo zero alteração de lógica) e evidências visuais/funcionais desktop + mobile.

---

## 5. O que foi lido e o que NÃO foi lido

- **Documentação lida:** `AGENTS.md`, `docs/architecture.md`, `docs/product.md`, `docs/ui.md`, `docs/backlog.md`, `docs/demandas/INV-002-Refatoracao-telaCadastro-telaLogin/01-entendimento.md`, `02-historia-rica.md`, `03-criterios-de-aceite.md`, `INV-002-Historia-de-Usuario.pdf` e as 3 imagens anexadas (referência Login, referência Cadastro e imagem arquitetônica de fundo).
- **Código lido:** `InvexMoney-APP/package.json`, `src/main.jsx`, `src/App.jsx`, `src/index.css`, `src/App.css`, `src/paginas/Login/Login.jsx`, `Login.module.css`, `src/paginas/Cadastro/Cadastro.jsx`, `Cadastro.module.css`, `src/paginas/Home/Home.module.css`, `src/componentes/TopBar/Topbar.jsx`, `TopBar.module.css`, `src/componentes/Alert/Alert.jsx`, `Alert.module.css`, `AlertContext.jsx`, além da listagem de `src/` e `src/assets/`.
- **Não lido (fora de escopo ou sem pergunta justificadora):**
  - Todo o backend (`InvexMoney-API/`), pois `RN-01` e `02-historia-rica.md` excluem qualquer alteração de backend.
  - Serviços HTTP (`src/Services/loginAPI.js`, `usuarioAPI.js`, `client.js`, `sessao.js`), pois não serão alterados.
  - Demais páginas (`Portifolio`, `Home.jsx` e componentes internos da tela de Mercado).

---

## 6. Dúvidas abertas

- **Nenhuma dúvida funcional ou visual bloqueante em aberto** após as 4 respostas do solicitante.
- **Pendência apenas de governança (Definition of Ready):**
  1. Atualizar `01-entendimento.md`, `02-historia-rica.md` e `03-criterios-de-aceite.md` (e o PDF, se desejado) com as 4 decisões confirmadas e registrar a **aprovação formal** na seção 4 de `03-criterios-de-aceite.md`.
  2. Definir na etapa de Análise de Impacto / Plano Técnico (`05-analise-de-impacto.md` e `06-plan.md`) se os assets antigos `LoginInvexMoney.png` e `CadastroInvexMoney.png` serão removidos ou mantidos.

---

## 7. Próximo contexto necessário

1. **Formalizar aprovação dos critérios** (PO / responsável pelo negócio) incorporando as 4 decisões acima.
2. **Análise de impacto e plano técnico (`05-analise-de-impacto.md` e `06-plan.md` — Tech Lead):** definir o menor diff seguro no `InvexMoney-APP` (estrutura do layout dual-tone compartilhado, destino da imagem arquitetônica em `src/assets/`, tratamento de Bootstrap/autofill/foco/mobile e checklist de validação).
3. **Implementação (`personas/react.md`):** somente após critérios aprovados e plano técnico validado.
