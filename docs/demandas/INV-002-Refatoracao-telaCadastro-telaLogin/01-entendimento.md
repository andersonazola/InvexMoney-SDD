# INV-002 · Entendimento da demanda

> Fato é o que foi informado ou verificado no repositório. Hipótese é interpretação ainda sem confirmação. Pergunta é lacuna a responder. Este documento não aprova nada.

## 1. Problema, usuário e valor

- **Problema:** As telas públicas de **Login** (`/`) e **Cadastro** (`/cadastro`) ainda utilizam a identidade visual antiga (tema claro baseado em imagens estáticas de fundo `LoginInvexMoney.png` e `CadastroInvexMoney.png`, paleta azul-marinho claro/cinza `#dde2e7` no mobile), criando uma quebra brusca de experiência visual assim que o usuário entra na nova tela de **Mercado** (`/home`), que adota o novo padrão visual escuro da Invex Money. Além disso, em dispositivos móveis a imagem de fundo é ocultada e a marca desaparece da tela, e o link "Cadastre-se" na tela de Login está sem a estilização esperada por uma divergência de nome de classe CSS.
- **Usuário:** Visitante (novo investidor criando conta) e investidor já cadastrado acessando sua conta no Invex Money.
- **Valor:** Garantir consistência visual desde o primeiro contato com o produto, transmitindo mais credibilidade e alinhando toda a jornada de entrada (Login e Cadastro) ao novo padrão visual da tela de Mercado, **sem risco de regressão nas regras de autenticação e cadastro**, já que nenhuma lógica será alterada.

## 2. Fluxo e regras

### Leitura do que existe hoje (verificado no repositório)

| Tela / Rota | Elementos de interface atuais | Comportamento e lógica atuais (não alterar) |
| --- | --- | --- |
| **Login** (`/`) | Título `"Acesse sua Carteira"`; campos **E-mail** (até 100 caracteres) e **Senha** (até 50 caracteres) com botão de mostrar/ocultar senha; botão `"Entrar"`; link `"Não tem conta? Cadastre-se"` (`/cadastro`). Fundo com imagem estática `LoginInvexMoney.png` no desktop e fundo cinza `#dde2e7` no mobile. | Valida e-mail preenchido e senha com no mínimo 8 caracteres (alerta de aviso se inválido). Envia para `LoginAPI.loginAsync(email, senha)`. Em sucesso (200), salva sessão (`token`, `nome`, `email`), exibe `"Bem-Vindo, <nome>!"` e redireciona para `/home`. Em erro: 400 (`"Login inválido"`, limpa e-mail e senha), 401 (`"Senha incorreta, por favor tente novamente"`, limpa senha), demais erros (`"Erro ao fazer login"`). |
| **Cadastro** (`/cadastro`) | Título `"Faça seu cadastro"`; campos **Nome** (até 100 caracteres), **E-mail** (até 100 caracteres), **Senha** (até 50 caracteres) com botão de mostrar/ocultar senha e **Confirmar senha** (até 50 caracteres, cuja visibilidade acompanha o botão da senha); botão `"Criar conta"`; link `"Já tem conta? Entrar"` (`/`). Fundo com imagem estática `CadastroInvexMoney.png` no desktop e fundo cinza `#dde2e7` no mobile. | Valida campos preenchidos e senha com no mínimo 8 caracteres (alerta de aviso); valida se senha e confirmação coincidem (`"As senhas não coincidem"`). Envia para `UsuarioAPI.cadastrarAsync(nome, email, senha)`. Em sucesso, exibe `"Cadastro realizado com sucesso!"` e redireciona para `/`. Em erro: 400 (`"Dados inválidos, confira as informações e tente novamente"`), 409 (`"Este e-mail já está cadastrado"`), demais erros (`"Erro ao realizar o cadastro"`). |
| **Referência visual — Mercado** (`/home`) | Tema escuro com gradiente azul-marinho profundo (`#0e1e36` → `#07101d` → `#050a14`), cartões escuros translúcidos com bordas sutis, tipografia clara (`#f8fafc`, `#94a3b8`, `#64748b`), destaque em azul-ciano (`#38bdf8`), marca `INVEX MONEY` com logo (`logo.png`), foco visível acessível e layout responsivo (`<= 768px`). | Nenhuma alteração nesta tela; serve apenas como referência visual. |

### Fatos confirmados

| Ref. | Fato |
| --- | --- |
| F-01 | O objetivo é refatorar exclusivamente a **interface** das telas de Login (`/`) e Cadastro (`/cadastro`), **sem alterar nenhuma lógica** (informado pelo solicitante). |
| F-02 | O novo visual deve ser alinhado ao padrão visual recém-implantado na tela de **Mercado** (`/home`) (informado pelo solicitante). |
| F-03 | Login (`/`) e Cadastro (`/cadastro`) são rotas públicas; `TopBar` não é exibida nessas telas (verificado no repositório). |
| F-04 | As regras de validação de entrada, integração com `LoginAPI` / `UsuarioAPI`, persistência de sessão (`salvarSessao`), mensagens de alerta (`useAlert`) e redirecionamentos (`/` ↔ `/cadastro` → `/home`) já existem e devem permanecer intactas (verificado no repositório). |
| F-05 | O arquivo `docs/ui.md` ainda não documenta a paleta de cores nem os tokens do novo visual; a referência concreta hoje está nos estilos da tela de Mercado (`Home.module.css` e `TopBar.module.css`) (verificado no repositório). |
| F-06 | Na tela de Login atual, o link `"Cadastre-se"` referencia `style.Link_cadastro` enquanto o CSS define `.link_cadastro`, deixando o link sem a estilização planejada (verificado no repositório). |

## 3. Hipóteses (não confirmadas)

- **H-01:** Não há um protótipo externo (ex.: Figma/Lovable) pronto para Login e Cadastro; o visual será derivado diretamente da identidade da tela de Mercado (`/home`).
- **H-02:** Os textos atuais de títulos, rótulos, placeholders e botões (`"Acesse sua Carteira"`, `"Faça seu cadastro"`, `"Entrar"`, `"Criar conta"`) serão mantidos sem alteração de copy.
- **H-03:** O layout substituirá as imagens de fundo estáticas antigas (`LoginInvexMoney.png` e `CadastroInvexMoney.png`) por uma composição nativa em CSS alinhada ao tema escuro e à marca `INVEX MONEY` (`logo.png`), mantendo legibilidade tanto no desktop quanto no mobile.
- **H-04:** O componente global de alerta (`Alert`) não será alterado em lógica nem em mensagens; eventual ajuste visual no alerta depende de confirmação do responsável pelo produto.

## 4. Perguntas abertas, por prioridade

| ID | Pergunta | Status | Decisão registrada |
| --- | --- | --- | --- |
| P-01 | Existe um **protótipo visual** para as telas de Login e Cadastro? | **Respondida** | Sim. Referências `OPÇÃO 02 · DUAL-TONE ATUALIZADO` (Login e Cadastro) e imagem arquitetônica salvas em `prototipo/`. |
| P-02 | Qual disposição de tela no **desktop** (cartão centralizado vs. tela dividida)? | **Respondida** | Card centralizado **dual-tone** em 2 colunas (painel institucional com foto arquitetônica à esquerda + formulário escuro à direita), conforme `prototipo/`. |
| P-03 | Os **textos atuais** devem permanecer iguais ou adotar os textos das referências? | **Respondida** | Adotar os textos das referências (`"Acesse sua carteira"`, `"Crie sua conta"`, subtítulos, placeholders e links). O selo inferior do painel esquerdo fica à escolha da persona React (`personas/react.md`) para fortalecer o projeto. O 4º campo `Confirmar senha` no Cadastro **deve ser mantido** (preservando `RN-01`). |
| P-04 | O componente de **alerta flutuante** (`Alert`) mantém o visual atual ou muda para o tema escuro? | **Respondida** | Manter o `Alert` atual sem alterações (menor diff e sem impacto colateral em outras telas). |
| P-05 | Em **dispositivos móveis** (`<= 768px`), como exibir o painel esquerdo e a marca? | **Respondida** | Ocultar o painel esquerdo com foto/copy e exibir apenas a marca `INVEX MONEY` + formulário em coluna única. |

## 5. Riscos, dependências e o que não foi verificado

- **Risco de regressão funcional acidental:** Mesmo sendo uma refatoração apenas visual, alterações na estrutura JSX dos formulários podem afetar `onSubmit`, `controlId`, `name`, `value`, `maxLength`, `required` ou o botão de mostrar/ocultar senha se não forem preservados com cuidado.
- **Ausência de tokens centralizados em `docs/ui.md`:** Como a paleta e os tokens da tela de Mercado ainda não foram consolidados em um documento de design system, o Tech Lead precisará garantir consistência com `Home.module.css` e `TopBar.module.css`.
- **Sem testes automatizados:** Conforme `AGENTS.md`, ainda não existe projeto de testes automatizados no repositório; a validação dependerá de build, lint e evidências manuais/visuais de todos os fluxos de Login e Cadastro.
- **Não verificado nesta etapa:** Backend de autenticação (`Invex.Api` / `Invex.Application`), conteúdo visual renderizado das imagens `LoginInvexMoney.png` e `CadastroInvexMoney.png`, e comportamento do `Alert.module.css` sobre fundo escuro.

## 6. Fora de escopo

- Qualquer alteração de **lógica de negócio**, validações de formulário, chamadas de API, endpoints, DTOs, regras de autenticação JWT ou armazenamento de sessão.
- Criação de novas funcionalidades nas telas de acesso (ex.: "Esqueci minha senha", "Lembrar de mim", login social/OAuth, validação em tempo real campo a campo, indicador de força de senha, termos de uso).
- Alterações nas telas de **Mercado** (`/home`) e **Portfólio** (`/portifolio`), ou na `TopBar`.
- Alterações no backend (`InvexMoney-API/`) ou no banco de dados.

## 7. Próximo passo (handoff para o Tech Lead)

1. Responder às perguntas em aberto (`P-01` a `P-05`) e aprovar formalmente a História de Usuário (`02-historia-rica.md`) e os Critérios de Aceite (`03-criterios-de-aceite.md`).
2. Levar a demanda aprovada ao **Tech Lead** para:
   - Analisar o impacto no frontend (`Login`, `Cadastro`, eventual reutilização de estilos/componentes de layout entre as duas telas e uso de `logo.png`).
   - Definir se as imagens antigas (`LoginInvexMoney.png` e `CadastroInvexMoney.png`) serão removidas ou mantidas.
   - Definir o plano técnico de implementação e o roteiro de validação visual e funcional (desktop e mobile) garantindo zero alteração de lógica.
3. Somente após critérios aprovados e plano técnico validado, iniciar o desenvolvimento.
