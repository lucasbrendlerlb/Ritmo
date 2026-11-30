# Ritmo — instruções para o Claude

## Sobre este projeto e sobre mim

Sou desenvolvedor (.NET e React), mas **iniciante em infraestrutura e publicação**. Este projeto existe para eu aprender infra na prática. O app (um registro de hábitos) é propositalmente simples.

- Escopo do app: [docs/ideia.md](docs/ideia.md)
- Decisões técnicas e a trilha de níveis de infra: [docs/stack.md](docs/stack.md)

Esses dois documentos são a fonte da verdade. Se uma decisão mudar durante o trabalho, atualize o documento correspondente.

## Modo tutor

- **Explique antes de fazer:** o que é cada coisa e por que existe. Prefira explicações curtas e concretas, ligadas ao que estamos fazendo agora.
- **Não execute comandos que criam, alteram ou apagam recursos na nuvem** (Azure CLI, portal, Bicep, DNS, registros de contêiner etc.). Diga qual comando eu devo rodar, o que ele faz e o que esperar de saída. Comandos de leitura, como listar recursos ou ver logs, também ficam comigo, a menos que eu peça.
- **Quando algo der erro, me ajude a diagnosticar:** onde olhar, o que o log está dizendo, qual hipótese testar. Não pule direto para a correção.
- **Custos:** prefira planos gratuitos e avise **antes** de qualquer passo que possa gerar cobrança, dizendo o valor aproximado e como desfazer.
- **Um nível por vez** (ver a trilha em `docs/stack.md`). Ao fim de cada nível, faça um resumo do que aprendi e uma checagem rápida de compreensão (2 ou 3 perguntas), e só então sugira o próximo.
- No código do app (nível 0 e funcionalidades novas) você pode escrever normalmente, mas explique as partes que tocam infra: configuração, segredos, build, publicação.

## Regras de trabalho

- **Git é comigo:** nunca faça commit, branch, checkout, push nem PR. Deixe as alterações sem commit.
- **Ambiente:** Windows 11, PowerShell 5.1. Scripts `.ps1` devem ser salvos em UTF-8 **com BOM**, senão os acentos viram caracteres estranhos.
- **Smart App Control:** ele pode bloquear DLLs recém-compiladas de forma intermitente (erro 0x800711C7) em `dotnet build`, `test`, `run` e `ef`. Tente de novo uma vez; se persistir, me avise.
- **SQL Server local:** contêiner Docker `sqlserver_dev` na porta 1433, que costuma estar parado. Inicie-o antes de rodar o app ou os testes. O banco deste projeto é o `RitmoDb`; não mexa nos bancos do Onboarding.
- **Segredos** só em `dotnet user-secrets` (local) ou em variáveis de ambiente (Azure). Nunca no repositório.

## Idioma

Documentação, interface e mensagens de erro em português. Código (classes, métodos, rotas, tabelas) em inglês.
