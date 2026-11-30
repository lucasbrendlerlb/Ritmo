# Ritmo — ideia do projeto

## Por que este projeto existe

O Ritmo é um projeto de **estudo de infraestrutura e publicação**. O app em si é propositalmente simples: o objetivo é ter algo real para colocar no ar, quebrar, diagnosticar, automatizar e evoluir, aprendendo infra sem mexer em sistemas ou dados de empresa.

Por isso, cada funcionalidade nova só entra quando ensina algo novo de infra (veja [Evolução](#evolução-funcionalidades-que-desbloqueiam-infra)).

## O que é

Um registro pessoal de hábitos: a pessoa cadastra os hábitos que quer manter, marca os dias em que os cumpriu e acompanha a própria constância.

## Público

Uso pessoal, uma pessoa por conta. Não há compartilhamento entre usuários no MVP.

## MVP (nível 1)

### Conta
- Cadastro com e-mail e senha; login e logout. O cadastro já deixa a pessoa logada.
- Senha com pelo menos 8 caracteres, sem outras exigências de composição.
- O login dura 14 dias e é renovado enquanto a pessoa usa o app.
- Após 5 senhas erradas seguidas, o login daquela conta fica bloqueado por 5 minutos.
- A mensagem de falha no login é a mesma para "e-mail não cadastrado" e "senha errada".
- Cada pessoa vê e altera apenas os próprios hábitos e registros.

### Hábitos
- Criar, editar e **arquivar** um hábito.
- Campos:
  - **Nome** (obrigatório, até 80 caracteres);
  - **Descrição** (opcional, até 500 caracteres);
  - **Cor** (escolhida numa paleta fixa, usada no calendário);
  - **Frequência**, de um destes tipos:
    - **Diária**: previsto todos os dias;
    - **Dias da semana**: previsto em dias específicos (ex.: seg, qua e sex);
    - **X vezes por semana**: meta semanal sem dias fixos (ex.: 3 vezes por semana).
- Arquivar oculta o hábito das telas do dia a dia, mas **mantém o histórico**. Um hábito arquivado pode ser reativado.

### Execução (check-in)
- Marcar e desmarcar um hábito como **feito** em um dia.
- Permitido registrar o dia de hoje e até **7 dias atrás**. Datas futuras não são aceitas.
- Não é possível registrar dias anteriores à criação do hábito, nem registrar num hábito arquivado.
- No máximo um registro por hábito por dia.

### Tela "Hoje"
- Lista os hábitos previstos para hoje, cada um com um checkbox.
- Hábitos "X vezes por semana" aparecem todos os dias até a meta da semana ser atingida, com o progresso (ex.: "2 de 3 nesta semana"). No dia em que forem marcados, continuam aparecendo, para poderem ser desmarcados.
- Um link leva a um seletor para registrar os dias anteriores (até 7 dias).

### Tela do hábito
- **Calendário em heatmap** dos últimos 12 meses (estilo do gráfico de contribuições do GitHub), na cor do hábito.
- **Sequência atual** e **maior sequência**.
- **Taxa de conclusão** em 30 e em 90 dias.

### Tela "Meus hábitos"
- Lista dos hábitos ativos, com a sequência atual de cada um; filtro para ver os arquivados.

## Regras de negócio

- **Fuso horário:** "hoje" é sempre calculado no fuso de Brasília (America/Sao_Paulo), independentemente do fuso do servidor. As datas de check-in são gravadas como data (sem hora).
- **Dia previsto:**
  - Diária: todos os dias.
  - Dias da semana: só os dias escolhidos.
  - X vezes por semana: a unidade é a semana (segunda a domingo). A meta vai de 1 a 6 (7 é o mesmo que diária). Na semana em que o hábito é criado, a meta fica limitada aos dias que sobram: "3 vezes por semana" criado num sábado tem meta 2 nessa semana.
- **Sequência:**
  - Diária e dias da semana: quantidade de **dias previstos** consecutivos cumpridos. Dias não previstos não contam nem quebram a sequência (um hábito de seg/qua/sex não quebra na terça).
  - X vezes por semana: quantidade de **semanas** consecutivas em que a meta foi atingida.
  - O dia de hoje (ou a semana atual) ainda em aberto **não quebra** a sequência: ela só quebra quando um dia previsto (ou uma semana) termina sem cumprimento.
- **Taxa de conclusão:** dias cumpridos ÷ dias previstos no período, considerando só o período em que o hábito existia (a partir da data de criação).
  - Como na sequência, o dia de hoje em aberto não conta contra: só entra na conta se já foi cumprido.
  - X vezes por semana: cada semana vale a meta (limitada aos dias da semana dentro do período), e o que passar da meta não conta a mais. A semana atual entra só com o que já foi feito.
  - Sem nenhum dia previsto no período (ex.: hábito criado hoje e ainda não feito), a taxa fica sem valor e a tela mostra "—".
- **Mudança de frequência:** vale dali em diante; o histórico de registros não é alterado. Para simplificar, as estatísticas usam a frequência atual em todo o período (limitação aceita no MVP).

## Fora do MVP

### Evolução: funcionalidades que desbloqueiam infra

| Funcionalidade | Quando entra | O que ensina de infra |
|---|---|---|
| Lembrete diário por e-mail ("faltam 2 hábitos hoje"), com horário configurável | Depois do nível 3 (CI/CD) | Tarefa agendada, envio de e-mail, segredos de SMTP |
| Foto ou nota no check-in | Depois do nível 3 | Blob Storage, upload de arquivos, URLs com prazo de validade |
| Exportar o histórico em CSV | Nível 3 (CI/CD) | Testes automatizados no pipeline |
| Página pública de um hábito (link compartilhável, só leitura) | Nível 6 (domínio e HTTPS) | DNS, certificado, cache, acesso anônimo |

Os níveis estão descritos em [stack.md](stack.md#trilha-de-infra-por-níveis).

### Fora de escopo
- App mobile nativo.
- Recursos sociais (amigos, ranking, comentários).
- Gamificação (pontos, medalhas).
- Login social (Google, Microsoft).
