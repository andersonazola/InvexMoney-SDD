# INV-002 · Critérios de aceite

> Só são válidos depois de aprovados pelo responsável do negócio.

| ID | Dado | Quando | Então |
| --- | --- | --- | --- |
| CA-01 | Que um visitante acessa a rota de Login (`/`) em desktop ou mobile | A página é renderizada | A interface exibe o novo padrão visual escuro alinhado à tela de Mercado (fundo, superfície do formulário, tipografia, destaque e identidade visual Invex Money), sem exibir a imagem estática antiga, sem rolagem horizontal e sem exibição da `TopBar`. |
| CA-02 | Que um visitante acessa a rota de Cadastro (`/cadastro`) em desktop ou mobile | A página é renderizada | A interface exibe o mesmo novo padrão visual escuro da tela de Login e da tela de Mercado, com todos os 4 campos (`Nome`, `E-mail`, `Senha`, `Confirmar senha`), botão `Criar conta` e link `Entrar` legíveis e alinhados, sem rolagem horizontal e sem exibição da `TopBar`. |
| CA-03 | Que o usuário está na tela de Login (`/`) | Interage com o campo de senha e clica no botão de mostrar/ocultar senha | A senha alterna entre oculta e visível mantendo o ícone alinhado dentro do campo e com contraste legível sobre o novo fundo escuro. |
| CA-04 | Que o usuário está na tela de Cadastro (`/cadastro`) | Interage com o botão de mostrar/ocultar senha | Os campos `Senha` e `Confirmar senha` alternam entre oculto e visível simultaneamente (comportamento atual preservado), com contraste legível. |
| CA-05 | Que o usuário está na tela de Login (`/`) | Clica no link `"Cadastre-se"` | O link apresenta estilização visual consistente com o tema (cor de destaque e hover, corrigindo a divergência atual) e navega corretamente para `/cadastro`. |
| CA-06 | Que o usuário está na tela de Cadastro (`/cadastro`) | Clica no link `"Entrar"` | O link apresenta estilização visual consistente com o tema e navega corretamente para `/`. |
| CA-07 | Que o usuário está na tela de Login (`/`) | Submete credenciais válidas | A lógica atual é preservada integralmente: `LoginAPI.loginAsync` é chamado, a sessão é salva, o alerta de boas-vindas (`"Bem-Vindo, <nome>!"`) é exibido e o usuário é redirecionado para `/home`. |
| CA-08 | Que o usuário está na tela de Login (`/`) | Submete dados inválidos (validação local, HTTP 400, HTTP 401 ou erro genérico) | As mesmas validações, limpezas de campos e mensagens de alerta atuais são exibidas exatamente como antes, sem alteração de lógica. |
| CA-09 | Que o usuário está na tela de Cadastro (`/cadastro`) | Submete dados válidos | A lógica atual é preservada integralmente: `UsuarioAPI.cadastrarAsync` é chamado, o alerta `"Cadastro realizado com sucesso!"` é exibido e o usuário é redirecionado para `/`. |
| CA-10 | Que o usuário está na tela de Cadastro (`/cadastro`) | Submete dados inválidos (campos inválidos/senha < 8 caracteres, senhas divergentes, HTTP 400, HTTP 409 ou erro genérico) | As mesmas validações e mensagens de alerta atuais são exibidas exatamente como antes, sem alteração de lógica. |
| CA-11 | Que o usuário navega pelas telas de Login (`/`) e Cadastro (`/cadastro`) usando apenas o teclado (`Tab` / `Enter`) | Move o foco entre campos, botão de ver senha, botão de envio e link de navegação | Todos os elementos interativos apresentam indicador de foco visível alinhado ao padrão da tela de Mercado e permitem concluir o fluxo normalmente. |
| CA-12 | Que o usuário acessa Login (`/`) e Cadastro (`/cadastro`) em largura mobile (`<= 768px`) | Visualiza e preenche os formulários | Os campos, rótulos, botões, links e identidade visual se ajustam à tela sem cortes, sem sobreposição de elementos e sem barra de rolagem horizontal. |

## Casos de borda a validar na entrega

- Texto longo nos campos (até o limite atual de 100 caracteres em Nome/E-mail e 50 em Senha) não quebra o layout nem sobrepõe o ícone de mostrar/ocultar senha.
- Preenchimento automático do navegador (*autofill*) em E-mail e Senha não deixa o texto ilegível (ex.: texto claro sobre fundo claro do autofill).
- Exibição dos alertas flutuantes (`warning`, `danger`, `success`) permanece visível e legível sobre o novo fundo escuro.

## Aprovação

- **Status:** Aprovado (todas as dúvidas `P-01` a `P-05` respondidas: manter `Confirmar senha` no Cadastro, adotar textos das referências com selo inferior personalizável pela persona React, ocultar painel esquerdo no mobile exibindo marca + formulário, manter `Alert` atual sem alterações).
- **Aprovado por:** Solicitante / Responsável pelo produto
- **Data:** 14/12/2026
