# INV-002 · História de usuário

> **Status:** Rascunho para revisão e aprovação do responsável pelo produto. Não iniciar implementação antes da aprovação dos critérios de aceite em `03-criterios-de-aceite.md`.

## Título (Work Item)

**Refatorar a interface visual das telas de Login e Cadastro para alinhar ao novo padrão da tela de Mercado**

## História

**Como** visitante ou investidor cadastrado no Invex Money,  
**quero** visualizar as telas de Login e Cadastro com a mesma identidade visual moderna e escura da tela de Mercado,  
**para** ter uma experiência consistente, clara e confiável desde o acesso à plataforma, sem mudanças no funcionamento atual de login e cadastro.

## Contexto e objetivo

Após a refatoração da tela de Mercado (`/home`) na `INV-001`, o Invex Money passou a adotar uma identidade visual moderna em tema escuro (gradiente azul-marinho profundo, cartões translúcidos com bordas sutis, tipografia clara e destaques em azul-ciano). No entanto, as telas de **Login** (`/`) e **Cadastro** (`/cadastro`) permanecem com o visual antigo baseado em imagens estáticas de fundo claras/escuras, gerando quebra visual na transição para a tela de Mercado.

O objetivo desta demanda é **atualizar exclusivamente a interface visual** das telas de Login e Cadastro para refletir o novo padrão visual da tela de Mercado, **preservando 100% da lógica existente**.

## Resultado esperado

- As telas de Login (`/`) e Cadastro (`/cadastro`) apresentam identidade visual coerente com a tela de Mercado (`/home`), tanto em desktop quanto em dispositivos móveis (`<= 768px`).
- Todos os fluxos existentes de autenticação, cadastro, validações, exibição de senha, navegação entre `/` e `/cadastro`, mensagens de alerta e redirecionamentos continuam funcionando exatamente como antes, sem regressões.
- O contraste de textos, rótulos, campos, placeholders, botões e links garante leitura confortável e foco visível para navegação por teclado.

## Regras de negócio

- **RN-01 — Preservação integral da lógica:** Nenhuma regra de negócio, validação, chamada de API, mensagem de feedback, armazenamento de sessão ou redirecionamento das telas de Login e Cadastro pode ser alterada.
- **RN-02 — Alinhamento visual com a tela de Mercado:** As telas de Login e Cadastro devem seguir a mesma linguagem visual da tela de Mercado (tema escuro, paleta de superfícies, tipografia, bordas, destaques e identidade da marca Invex Money).
- **RN-03 — Preservação dos campos e limites de entrada:**
  - **Login (`/`):** deve manter os campos E-mail (obrigatório, máximo 100 caracteres) e Senha (obrigatório, máximo 50 caracteres, com ação de mostrar/ocultar senha), botão de envio (`Entrar`) e link de navegação para Cadastro (`/cadastro`).
  - **Cadastro (`/cadastro`):** deve manter os campos Nome (obrigatório, máximo 100 caracteres), E-mail (obrigatório, máximo 100 caracteres), Senha (obrigatório, máximo 50 caracteres, com ação de mostrar/ocultar senha) e Confirmar senha (obrigatório, máximo 50 caracteres, acompanhando a visibilidade da senha), botão de envio (`Criar conta`) e link de navegação para Login (`/`).
- **RN-04 — Consistência entre Login e Cadastro:** Ambas as telas devem compartilhar o mesmo padrão estrutural e visual (cores, espaçamentos, estilo de campos, botões, links e presença da marca), evitando divergências entre si.
- **RN-05 — Responsividade e legibilidade:** Ambas as telas devem se adaptar a telas desktop e mobile (`<= 768px`) sem corte de conteúdo, sem rolagem horizontal indevida e mantendo contraste adequado em todos os elementos interativos (incluindo estado de foco visível e correção da estilização do link `"Cadastre-se"` na tela de Login).
- **RN-06 — Acesso público preservado:** As telas de Login e Cadastro continuam sendo rotas públicas sem exibição da `TopBar` da área autenticada.

## Fora de escopo

- Alterações na lógica de validação, autenticação, cadastro, sessão ou chamadas de API.
- Novas funcionalidades (ex.: "Esqueci minha senha", "Lembrar de mim", login social, medidor de força de senha, validação em tempo real por campo).
- Alterações no backend (`InvexMoney-API/`) ou no banco de dados.
- Alterações nas telas de Mercado (`/home`), Portfólio (`/portifolio`) ou na `TopBar`.

## Tags sugeridas

`frontend`, `ui-ux`, `refatoracao-visual`, `login`, `cadastro`, `INV-002`
