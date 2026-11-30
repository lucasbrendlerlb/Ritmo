using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Ritmo.Api.Auth;
using Ritmo.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

// Banco. A connection string é lida quando o DbContext é criado (e não aqui no início),
// para que os testes consigam trocá-la por um banco descartável.
builder.Services.AddDbContext<RitmoDbContext>((services, options) =>
    options.UseSqlServer(GetRequiredConnectionString(services.GetRequiredService<IConfiguration>())));

// Usuários: ASP.NET Core Identity, gravando nas tabelas AspNet* do RitmoDb.
builder.Services
    .AddIdentityCore<IdentityUser>(options =>
    {
        options.User.RequireUniqueEmail = true;

        // Regra de senha: só o tamanho mínimo (ver docs/ideia.md).
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;

        // Após 5 senhas erradas seguidas, a conta fica bloqueada por 5 minutos.
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    })
    .AddEntityFrameworkStores<RitmoDbContext>()
    .AddSignInManager()
    .AddErrorDescriber<PortugueseIdentityErrorDescriber>();

// Autenticação por cookie. O conteúdo do cookie é criptografado com as chaves do Data Protection.
builder.Services
    .AddAuthentication(IdentityConstants.ApplicationScheme)
    .AddIdentityCookies();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "ritmo.auth";
    options.Cookie.HttpOnly = true;                               // o JavaScript da página não lê o cookie
    options.Cookie.SameSite = SameSiteMode.Lax;                   // não vai em POSTs vindos de outros sites
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest; // "Secure" quando a requisição é HTTPS
    options.ExpireTimeSpan = TimeSpan.FromDays(14);
    options.SlidingExpiration = true;                             // renova enquanto a pessoa usa o app

    // Numa API, "não autenticado" é 401, e não um redirecionamento para uma página de login.
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

builder.Services.AddAuthorization();

// Relógio do sistema. Os testes podem trocá-lo por um relógio fixo.
builder.Services.AddSingleton(TimeProvider.System);

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
        // Enums como texto no JSON ("daily", "green", "monday"), e não como números.
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)))
    .ConfigureApiBehaviorOptions(options =>
    {
        // Erros de validação no formato ProblemDetails, com título em português.
        options.InvalidModelStateResponseFactory = context =>
            new BadRequestObjectResult(new ValidationProblemDetails(context.ModelState)
            {
                Title = "Dados inválidos.",
                Status = StatusCodes.Status400BadRequest,
            });
    });

builder.Services.AddOpenApi();

// Health check: um endpoint simples que diz se o app está de pé.
// Mais tarde, o App Service e o pipeline de CI/CD vão usá-lo.
builder.Services.AddHealthChecks();

var app = builder.Build();

// Aplica as migrations pendentes ao iniciar: o banco é criado ou atualizado sozinho.
// Se a connection string faltar ou o banco estiver inacessível, a API falha aqui,
// e o erro aparece no log de inicialização.
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<RitmoDbContext>();
    await db.Database.MigrateAsync();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Sem UseHttpsRedirection: localmente rodamos em HTTP, e no Azure o HTTPS
// é tratado pelo App Service, que fica na frente da aplicação.

// React compilado (wwwroot, gerado no dotnet publish). Em desenvolvimento o wwwroot não existe:
// quem serve o React é o Vite, em localhost:5173.
var spaFiles = new StaticFileOptions { OnPrepareResponse = context => SetCacheHeaders(context.Context) };
app.UseDefaultFiles();
app.UseStaticFiles(spaFiles);

app.UseAuthentication(); // lê o cookie e descobre quem é o usuário
app.UseAuthorization();  // decide se esse usuário pode acessar o endpoint

app.MapControllers();
app.MapHealthChecks("/api/health");

// Rota de API inexistente: 404 em ProblemDetails, e não o HTML do React.
app.MapFallback("/api/{**path}", () =>
    Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Rota da API não encontrada."));

// Qualquer outra rota (/habitos/3, por exemplo) devolve o index.html, e o React Router decide a tela.
// Sem isso, apertar F5 numa tela do React daria 404.
app.MapFallbackToFile("index.html", spaFiles);

await app.RunAsync();

// Os arquivos em /assets têm um hash no nome, que muda a cada build: podem ficar em cache por um ano.
// O index.html nunca fica em cache; senão, depois de um deploy, o navegador poderia carregar um
// index.html antigo que aponta para arquivos que já não existem (e a tela ficaria em branco).
static void SetCacheHeaders(HttpContext context)
{
    context.Response.Headers.CacheControl = context.Request.Path.StartsWithSegments("/assets")
        ? "public, max-age=31536000, immutable"
        : "no-cache";
}

static string GetRequiredConnectionString(IConfiguration configuration)
{
    var connectionString = configuration.GetConnectionString("Default");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException(
            "A connection string 'Default' não foi configurada. " +
            "Localmente, use 'dotnet user-secrets set \"ConnectionStrings:Default\" \"...\"' no projeto Ritmo.Api; " +
            "no Azure, crie a variável de ambiente 'ConnectionStrings__Default'.");
    }

    return connectionString;
}
