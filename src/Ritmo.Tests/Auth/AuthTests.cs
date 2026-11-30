using System.Net;
using System.Net.Http.Json;
using Ritmo.Tests.Infrastructure;

namespace Ritmo.Tests.Auth;

public class AuthTests(RitmoApiFactory factory) : IClassFixture<RitmoApiFactory>
{
    private const string ValidPassword = "senha-de-teste";

    [Fact]
    public async Task Register_logs_the_user_in()
    {
        var client = factory.CreateClient();
        var email = NewEmail();

        var register = await client.PostAsJsonAsync("/api/auth/register", new { email, password = ValidPassword });
        Assert.Equal(HttpStatusCode.OK, register.StatusCode);

        var me = await client.GetFromJsonAsync<UserDto>("/api/auth/me");
        Assert.Equal(email, me!.Email);
    }

    [Fact]
    public async Task Me_without_login_returns_401()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Register_with_existing_email_returns_400_in_portuguese()
    {
        var email = NewEmail();
        await factory.CreateClient().PostAsJsonAsync("/api/auth/register", new { email, password = ValidPassword });

        var response = await factory.CreateClient()
            .PostAsJsonAsync("/api/auth/register", new { email, password = ValidPassword });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Este e-mail já está cadastrado.", body);
    }

    [Fact]
    public async Task Register_with_short_password_returns_400()
    {
        var response = await factory.CreateClient()
            .PostAsJsonAsync("/api/auth/register", new { email = NewEmail(), password = "curta" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("pelo menos 8 caracteres", body);
    }

    [Fact]
    public async Task Login_with_wrong_password_returns_401()
    {
        var email = NewEmail();
        await factory.CreateClient().PostAsJsonAsync("/api/auth/register", new { email, password = ValidPassword });

        var response = await factory.CreateClient()
            .PostAsJsonAsync("/api/auth/login", new { email, password = "senha-errada" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Logout_then_login_again()
    {
        var client = factory.CreateClient();
        var email = NewEmail();
        await client.PostAsJsonAsync("/api/auth/register", new { email, password = ValidPassword });

        var logout = await client.PostAsync("/api/auth/logout", content: null);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);

        // O e-mail é comparado sem diferenciar maiúsculas de minúsculas.
        var login = await client.PostAsJsonAsync("/api/auth/login", new { email = email.ToUpperInvariant(), password = ValidPassword });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    private static string NewEmail() => $"teste-{Guid.NewGuid():N}@ritmo.test";

    private record UserDto(string Email);
}
