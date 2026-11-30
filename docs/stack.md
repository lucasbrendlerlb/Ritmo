# Ritmo — stack e infraestrutura

O stack espelha o do projeto **prototipoOnboarding** (.NET + SQL Server + React), para que o que for aprendido aqui sirva diretamente na publicação daquela plataforma.

## Visão geral

```
Navegador ──HTTPS──► ASP.NET Core (API + telas React compiladas) ──► SQL Server
```

Um único deployável: a API serve o build do React, como no Onboarding (`UseDefaultFiles` + `UseStaticFiles` + `MapFallbackToFile("index.html")`, deixando os caminhos `/api` de fora do fallback).

## Tecnologias

| Camada | Escolha | Motivo |
|---|---|---|
| Backend | ASP.NET Core (.NET 10, LTS), controllers | Mesmo do Onboarding |
| Banco | SQL Server + EF Core, com migrations | Mesmo do Onboarding; o Azure SQL tem plano gratuito |
| Autenticação | ASP.NET Core Identity, com cookie | Simples para um SPA servido pelo mesmo domínio |
| Erros da API | ProblemDetails, mensagens em português | Mesmo padrão do Onboarding |
| Frontend | React 19 + Vite + TypeScript | Mesmo do Onboarding |
| UI | Tailwind v4 + shadcn/ui | Mesmo do Onboarding |
| Dados no front | TanStack Query | Cache e recarga das chamadas à API |
| Rotas no front | React Router | |
| Testes | xUnit; testes de integração com `WebApplicationFactory` contra um banco descartável (`RitmoDb_Test_<guid>`) | Mesmo modelo do Onboarding |

### Diferença intencional em relação ao Onboarding

No Onboarding, o build do React fica versionado em `wwwroot`. Aqui, **não**: o build é gerado no momento da publicação, por um target do MSBuild no `Ritmo.Api.csproj` que roda `npm ci` e `npm run build` no publish. Mais tarde, o mesmo build acontece no CI e no Docker. `wwwroot` fica no `.gitignore`.

Motivo: aprender a montar um pipeline de build, e evitar o erro de esquecer o `npm run build` antes de publicar.

Como funciona:
- O target `PublishReactApp` roda só no `dotnet publish` (no `build` e no `run` comuns, não). Ele exige o Node.js na máquina que publica: no CI, o runner precisa instalar o Node antes.
- O Vite gera `web/dist`, e o target inclui esses arquivos em `wwwroot` dentro da pasta publicada (não em `src/Ritmo.Api/wwwroot`).
- A API serve os arquivos estáticos, depois os endpoints, e por último devolve o `index.html` para qualquer rota que não seja `/api` (rotas inexistentes de `/api` dão 404 em ProblemDetails).
- Cache: arquivos em `/assets` (com hash no nome) ficam em cache por um ano; o `index.html`, nunca (`no-cache`), para que um deploy novo seja visto na hora.

## Estrutura de pastas planejada

```
ritmo/
├─ CLAUDE.md
├─ docs/                     ideia.md, stack.md
├─ src/
│  ├─ Ritmo.Api/             controllers, autenticação, Program.cs; serve o SPA de wwwroot
│  ├─ Ritmo.Domain/          entidades e regras (frequência, sequência, taxa de conclusão)
│  ├─ Ritmo.Infrastructure/  DbContext, migrations, serviços externos (e-mail, armazenamento)
│  └─ Ritmo.Tests/           testes de unidade e de integração
├─ web/                      React + Vite
├─ infra/                    Bicep (a partir do nível 5)
└─ .github/workflows/        GitHub Actions (a partir do nível 3)
```

## Ambiente local

- **SQL Server:** o contêiner Docker já usado no Onboarding (`sqlserver_dev`, porta 1433), com um banco próprio, `RitmoDb`. O contêiner costuma ficar parado; inicie-o antes de rodar o app ou os testes.
- **Segredos:** `dotnet user-secrets`, fora do repositório.
- **Execução:** API em `http://localhost:5200` e Vite em `http://localhost:5173`, com proxy de `/api` para a API.
- **Migrations:** aplicadas automaticamente quando a API inicia (`MigrateAsync`), como no Onboarding. Ficam em `src/Ritmo.Infrastructure/Data/Migrations`.
- **Ferramentas .NET:** o `dotnet-ef` é ferramenta local, com a versão fixada em `dotnet-tools.json`; numa máquina nova, rode `dotnet tool restore`. A versão do EF Core acompanha o .NET 10 (linha 10.x); o EF Core 11 exige o .NET 11.
- **Frontend:** Vite 8, React 19, TypeScript 7, Tailwind v4 e shadcn/ui (estilo `radix-nova`; os componentes ficam copiados em `web/src/components/ui` e não passam pelo lint). Lint com `oxlint`.
- **Logs:** os comandos SQL do EF aparecem no log só em Development; em produção ficam em `Warning`, para não encher o log.

## Segredos e variáveis

No `appsettings.json` ficam só valores não sensíveis; os segredos ficam vazios. No Azure, o `:` vira `__` (dois sublinhados) nas variáveis de ambiente.

| Configuração | Variável no Azure | Local | A partir de |
|---|---|---|---|
| `ConnectionStrings:Default` | `ConnectionStrings__Default` | user-secrets | Nível 0 |
| `Smtp:Host`, `Smtp:User`, `Smtp:Password`, `Smtp:FromAddress` | `Smtp__Host` etc. | user-secrets | Lembrete por e-mail |
| `Storage:ConnectionString` | `Storage__ConnectionString` | user-secrets (ou o emulador Azurite) | Foto no check-in |

Regras: nenhum segredo no Git; ao trocar um segredo exposto, considere-o comprometido e gere outro.

## Trilha de infra por níveis

Um nível por vez. Cada um termina com um critério de "você aprendeu quando conseguir…".

**Pré-requisito do nível 1:** conta Azure com **alerta de orçamento** baixo (ex.: US$ 5/mês) em Cost Management → Budgets.

| Nível | O que fazer | Serviços | Custo aproximado | Você aprendeu quando conseguir… |
|---|---|---|---|---|
| 0. Local | Construir o MVP e rodá-lo na máquina | Docker (SQL Server) | Grátis | …subir o app do zero numa máquina limpa seguindo só o README |
| 1. Publicar pelo portal | Criar os recursos clicando no portal e publicar pelo Visual Studio | App Service **F1** (Linux) + **oferta gratuita** do Azure SQL (com pausa automática ao fim da cota) | Grátis | …explicar o que é cada recurso criado e por que o site alcança o banco |
| 2. Quebrar e diagnosticar | Errar de propósito: connection string errada, firewall fechado, variável faltando, migration com falha | Log stream, App Service logs | Grátis | …achar a causa de um erro só pelos logs, sem adivinhar |
| 3. CI/CD | GitHub Actions rodando testes em todo push e publicando a `main` | GitHub Actions + identidade federada (OIDC) no Azure | Grátis | …publicar só com um push e saber onde olhar quando o pipeline falha |
| 4. Docker | Empacotar o app numa imagem e publicá-la como contêiner | Dockerfile, GitHub Container Registry, App Service com contêiner | Grátis | …rodar a mesma imagem local e no Azure, e explicar o que há dentro dela |
| 5. Infra como código | Descrever todos os recursos em Bicep; destruir e recriar o ambiente com um comando | Bicep, Azure CLI | Grátis | …apagar o resource group e ter tudo de volta em minutos |
| 6. Domínio e HTTPS | Apontar um domínio próprio para o app, com certificado gerenciado | DNS, App Service **B1** (exigido para domínio com certificado), certificado gerenciado | Domínio ~R$ 40/ano + B1 ~US$ 13/mês enquanto estiver ligado | …explicar o caminho de um acesso: DNS → certificado → app |
| 7. VPS (opcional) | Fazer na mão o que o Azure fazia: servidor Linux, Docker Compose, proxy reverso com HTTPS (Caddy), backup do banco | VPS x86 com ≥ 2 GB de RAM (o SQL Server para Linux exige x86 e 2 GB) | ~US$ 4–6/mês | …recuperar o app de um backup num servidor novo |

**Recursos que entram depois do nível 3** (ver [ideia.md](ideia.md#evolução-funcionalidades-que-desbloqueiam-infra)):

- **Lembrete por e-mail (job agendado).** Começa como `BackgroundService` dentro da API. A lição esperada: no plano F1 o app "dorme" e o job não dispara. Depois, migra para uma função agendada (Azure Functions, timer trigger). Envio de e-mail pelo plano gratuito do Resend.
- **Foto no check-in.** Azure Blob Storage (centavos por mês no volume de estudo), com upload pela API e leitura por URLs com prazo (SAS). Localmente, usar o emulador Azurite.

Os custos acima são estimativas: confirme na calculadora de preços do Azure antes de criar recursos pagos, e apague o que não estiver usando.

## Convenções

- Código (classes, métodos, rotas, tabelas) em inglês; interface, mensagens de erro e documentação em português.
- Datas de check-in como `date` (sem hora); "hoje" calculado no fuso America/Sao_Paulo.
- Decisão técnica nova ou alterada → atualizar este documento.
