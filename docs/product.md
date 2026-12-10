# Produto: comportamento desta versão

Invex Money é um sistema web de gestão de carteira de investimentos, para o investidor que quer monitorar seus investimentos, consultar ativos específicos e acessar relatórios diários do mercado.

> Fonte: `DocumentacaoInvex.md` e leitura do código. Itens marcados **(a confirmar)** foram observados no código e ainda não foram validados pelo PO.

## O que a pessoa consegue fazer

1. Cadastrar-se e fazer login com e-mail e senha (JWT).
2. Navegar pela TopBar entre **Carteira** e **Mercado**.
3. Na tela **Mercado** (inicial): buscar um ativo específico, gerar um relatório de mercado com IA e ver as maiores altas e quedas.
4. Na tela **Carteira**: ver patrimônio e evolução, resumo (quantidade de ativos, custo total, resultado) e posições. **(a confirmar)** a entidade `Posicao` existe vazia no código, então a carteira pode estar incompleta.
5. Ocultar ou mostrar o valor do patrimônio.
6. A API também expõe indicadores do Banco Central: Selic, IPCA e PTAX (rotas protegidas). **(a confirmar)** se e onde o frontend os exibe.

## O que esta versão não faz

- Ativos fora da B3: renda fixa, criptomoedas e ativos estrangeiros (planejados para o futuro).

## Regras observadas no código (a confirmar com o PO)

- O e-mail é normalizado (sem espaços, minúsculas), deve conter `@`, ter até 100 caracteres e ser único.
- O nome é obrigatório e tem até 100 caracteres.
- A senha tem de 8 a 50 caracteres e é guardada com hash BCrypt.
- O relatório de mercado é reaproveitado por 5 minutos antes de gerar outro.
- O relatório não recomenda compra, venda ou alocação de ativos.
- As rotas de Brapi, Banco Central e Relatório exigem autenticação.
- O relatório de mercado é gerado por IA (Groq). O `DocumentacaoInvex.md` cita GitHub Models; o código usa Groq.
