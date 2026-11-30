using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Ritmo.Infrastructure.Data;

namespace Ritmo.Tests.Infrastructure;

/// <summary>
/// Sobe a API inteira em memória, apontando para um banco descartável (RitmoDb_Test_&lt;guid&gt;).
/// O servidor de banco vem da mesma connection string da API: user-secrets na máquina local,
/// ou a variável de ambiente ConnectionStrings__Default (por exemplo, no CI). Só o nome do banco muda.
/// O banco é criado pelas migrations quando a API sobe e apagado ao final dos testes da classe.
/// </summary>
public class RitmoApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string TestDatabasePrefix = "RitmoDb_Test_";

    private readonly string _connectionString = BuildTestConnectionString();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Fontes adicionadas aqui entram por último e, por isso, têm prioridade sobre o user-secrets.
        builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = _connectionString,
            }));
    }

    public Task InitializeAsync() => Task.CompletedTask;

    async Task IAsyncLifetime.DisposeAsync()
    {
        await using (var scope = Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<RitmoDbContext>();

            // Trava de segurança: só apaga bancos de teste. Se a troca de banco acima falhar,
            // o teste estoura aqui em vez de apagar o RitmoDb de desenvolvimento.
            var databaseName = new SqlConnectionStringBuilder(db.Database.GetConnectionString()).InitialCatalog;
            if (!databaseName.StartsWith(TestDatabasePrefix, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"Os testes estão apontando para o banco '{databaseName}', que não é um banco de teste. Nada foi apagado.");
            }

            await db.Database.EnsureDeletedAsync();
        }

        await DisposeAsync();
    }

    private static string BuildTestConnectionString()
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<Program>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        var baseConnectionString = configuration.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(baseConnectionString))
        {
            throw new InvalidOperationException(
                "Os testes de integração precisam da connection string 'Default' (user-secrets do Ritmo.Api " +
                "ou variável de ambiente ConnectionStrings__Default) para saber qual SQL Server usar.");
        }

        return new SqlConnectionStringBuilder(baseConnectionString)
        {
            InitialCatalog = $"{TestDatabasePrefix}{Guid.NewGuid():N}",
        }.ConnectionString;
    }
}
