# Ritmo

Registro pessoal de hábitos: cadastre os hábitos que quer manter, marque os dias em que os cumpriu e acompanhe sua constância com sequências, taxa de conclusão e um calendário dos últimos 12 meses.

O app é propositalmente simples: ele existe para estudar **infraestrutura e publicação**. O escopo está em [docs/ideia.md](docs/ideia.md), e as decisões técnicas e a trilha de níveis, em [docs/stack.md](docs/stack.md).

| Camada | Tecnologia |
|---|---|
| Backend | ASP.NET Core (.NET 10), EF Core, ASP.NET Core Identity (login por cookie) |
| Banco | SQL Server |
| Frontend | React 19 + Vite + TypeScript, Tailwind v4, shadcn/ui, TanStack Query |

Em produção é **um único deployável**: a API serve o React compilado. Em desenvolvimento são dois processos: a API e o Vite, que repassa `/api` para ela.

---

## Rodar na sua máquina

Os comandos abaixo são para PowerShell, no Windows. Rode todos **a partir da pasta do repositório**, salvo quando o passo disser outra coisa.

### 1. Pré-requisitos

| Ferramenta | Versão | Para quê | Como conferir |
|---|---|---|---|
| [.NET SDK](https://dotnet.microsoft.com/download) | 10.x | Compilar e rodar a API | `dotnet --list-sdks` |
| [Node.js](https://nodejs.org) | 24.x (com npm) | Compilar e rodar o React | `node --version` |
| [Docker Desktop](https://www.docker.com/products/docker-desktop/) | qualquer recente | Rodar o SQL Server | `docker --version` |

O Docker Desktop precisa estar **aberto**. Sem isso, os comandos `docker` falham com `failed to connect to the docker API`.

### 2. SQL Server (Docker)

O banco roda num contêiner chamado `sqlserver_dev`, na porta 1433.

**Se o contêiner ainda não existe**, crie-o uma única vez. Escolha uma senha para o usuário `sa`: o SQL Server exige pelo menos 8 caracteres, com três destes quatro tipos (maiúsculas, minúsculas, números e símbolos).

```powershell
docker run -d --name sqlserver_dev -p 1433:1433 -e "ACCEPT_EULA=Y" -e 'MSSQL_SA_PASSWORD=SUA_SENHA' mcr.microsoft.com/mssql/server:2022-latest
```

O servidor leva uns 20 segundos para ficar pronto. Ele está pronto quando este comando mostrar uma linha:

```powershell
docker logs sqlserver_dev | Select-String "ready for client connections"
```

**Se o contêiner já existe**, mas está parado (o normal depois de reiniciar a máquina), basta iniciá-lo:

```powershell
docker start sqlserver_dev
```

Os dados ficam dentro do contêiner. `docker stop` e `docker start` não perdem nada, mas `docker rm sqlserver_dev` apaga o contêiner **e todos os bancos**.

### 3. Connection string (segredo local)

A API lê a connection string da chave `ConnectionStrings:Default`. No repositório ela fica vazia, porque tem senha. Localmente, o valor vai para o **user-secrets**, um arquivo fora do repositório, na sua pasta de usuário:

```powershell
dotnet user-secrets set "ConnectionStrings:Default" 'Server=localhost,1433;Database=RitmoDb;User ID=sa;Password=SUA_SENHA;TrustServerCertificate=True' --project src/Ritmo.Api
```

- Troque `SUA_SENHA` pela senha do passo 2.
- Use **aspas simples** no valor: com aspas duplas, um `$` na senha seria lido pelo PowerShell como variável.
- O nome da chave é exatamente `ConnectionStrings:Default`, com "s" em `ConnectionStrings`. Com outro nome, a API não encontra o valor.
- O banco `RitmoDb` não precisa existir: a API o cria na primeira execução.

Para conferir sem mostrar a senha na tela:

```powershell
dotnet user-secrets list --project src/Ritmo.Api | ForEach-Object { $_.Split('=')[0] }
```

O resultado esperado é `ConnectionStrings:Default`.

### 4. Dependências

```powershell
dotnet tool restore
```

```powershell
npm ci --prefix web
```

- `dotnet tool restore` instala o `dotnet-ef` na versão fixada em [dotnet-tools.json](dotnet-tools.json).
- `npm ci` instala exatamente as versões do `web/package-lock.json`.

### 5. Rodar

Abra **dois terminais**.

Terminal 1, a API, em `http://localhost:5200`:

```powershell
dotnet run --project src/Ritmo.Api
```

Na primeira vez, ela cria o banco `RitmoDb` e aplica as migrations sozinha. Está pronta quando aparecer `Now listening on: http://localhost:5200`.

Terminal 2, o frontend, em `http://localhost:5173`:

```powershell
npm run dev --prefix web
```

Abra **http://localhost:5173** e crie uma conta.

Para conferir só a API, sem o frontend: http://localhost:5200/api/health deve responder `Healthy`.

### 6. Testes

Com o SQL Server rodando:

```powershell
dotnet test
```

- Os testes de **unidade** (regras de sequência e taxa) não usam banco.
- Os de **integração** sobem a API em memória e usam um banco descartável (`RitmoDb_Test_<guid>`), criado no mesmo servidor da connection string e apagado ao final. O seu `RitmoDb` não é tocado.

Para o frontend:

```powershell
npm run lint --prefix web
```

```powershell
npm run build --prefix web
```

O `build` roda a checagem de tipos do TypeScript e gera os arquivos de produção.

---

## Publicar (gerar a versão de produção)

```powershell
dotnet publish src/Ritmo.Api -c Release -o publish
```

O publish também compila o React: ele roda `npm ci` e `npm run build` em `web/` e coloca o resultado em `publish/wwwroot`. Por isso, **o Node.js precisa estar instalado** em qualquer máquina que publique, inclusive no CI.

Para rodar a versão publicada como se fosse produção:
- o ambiente é `Production`, então o user-secrets **não** é lido;
- a configuração vem de variáveis de ambiente, com `__` no lugar de `:`.

```powershell
$env:ConnectionStrings__Default = 'Server=localhost,1433;Database=RitmoDb;User ID=sa;Password=SUA_SENHA;TrustServerCertificate=True'
$env:ASPNETCORE_URLS = 'http://localhost:5300'
dotnet .\publish\Ritmo.Api.dll
```

Abra http://localhost:5300. As variáveis valem só para aquele terminal.

---

## Estrutura

```
ritmo/
├─ docs/                     ideia.md (escopo e regras) e stack.md (decisões e trilha de infra)
├─ src/
│  ├─ Ritmo.Api/             controllers, autenticação, Program.cs; serve o React em produção
│  ├─ Ritmo.Domain/          entidades e regras (frequência, sequência, taxa de conclusão)
│  ├─ Ritmo.Infrastructure/  DbContext e migrations
│  └─ Ritmo.Tests/           testes de unidade e de integração
├─ web/                      React + Vite
└─ dotnet-tools.json         ferramentas .NET locais (dotnet-ef)
```

### Migrations

Ao mudar uma entidade ou o `RitmoDbContext`, gere uma migration:

```powershell
dotnet ef migrations add NomeDaMudanca --project src/Ritmo.Infrastructure --startup-project src/Ritmo.Api --output-dir Data/Migrations
```

Ela é aplicada sozinha na próxima vez que a API iniciar. Para conferir se alguma mudança no modelo ficou sem migration:

```powershell
dotnet ef migrations has-pending-model-changes --project src/Ritmo.Infrastructure --startup-project src/Ritmo.Api
```

---

## Problemas comuns

| Sintoma | Causa provável | O que fazer |
|---|---|---|
| A API para na partida com `A connection string 'Default' não foi configurada` | O segredo não foi gravado ou está com outro nome de chave | Refaça o passo 3 e confira o nome com o comando de listagem |
| `Login failed for user 'sa'` | O erro do cliente é genérico de propósito; o motivo real fica no log do SQL Server | `docker logs sqlserver_dev --since 10m \| Select-String "Reason"` e leia o texto depois de `Reason:`. Por exemplo, `Password did not match` é senha errada, e `Failed to open the explicitly specified database` é o nome do banco errado. |
| `A network-related or instance-specific error` ao iniciar a API | O SQL Server não está rodando | `docker start sqlserver_dev`, com o Docker Desktop aberto |
| `failed to connect to the docker API` | O Docker Desktop está fechado | Abra o Docker Desktop e espere ele iniciar |
| `MSB3026`: arquivo "being used by another process" no build | Uma instância da API ainda está rodando e trava o `.exe` | Pare a API (Ctrl+C no terminal dela) e compile de novo |
| `Port 5173 is already in use` ou a API não sobe na 5200 | Outra instância já está rodando | Feche a instância antiga |
| Erro `0x800711C7` no `dotnet build`, `test` ou `run` | O Smart App Control do Windows bloqueou uma DLL recém-compilada | Tente de novo; costuma ser intermitente |
| O frontend abre, mas toda ação dá erro de servidor | A API não está rodando, e o proxy do Vite não tem para onde repassar | Suba a API (terminal 1) |
| Uma tela nova do React dá 404 depois de publicar | O fallback para `index.html` não está funcionando | Rotas que não são `/api` devem devolver o `index.html` (ver [Program.cs](src/Ritmo.Api/Program.cs)) |
