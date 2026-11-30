using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Ritmo.Api.Auth;

namespace Ritmo.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(
    UserManager<IdentityUser> userManager,
    SignInManager<IdentityUser> signInManager) : ControllerBase
{
    /// <summary>Cria a conta e já deixa a pessoa logada.</summary>
    [HttpPost("register")]
    public async Task<ActionResult<UserResponse>> Register(RegisterRequest request)
    {
        var email = request.Email.Trim();
        var user = new IdentityUser { UserName = email, Email = email };

        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            // Como o e-mail também é o nome de usuário, o Identity pode devolver o mesmo erro duas vezes
            // (DuplicateUserName e DuplicateEmail); Distinct evita mensagens repetidas.
            foreach (var error in result.Errors.DistinctBy(e => e.Description))
            {
                var field = error.Code.StartsWith("Password", StringComparison.Ordinal)
                    ? nameof(RegisterRequest.Password)
                    : nameof(RegisterRequest.Email);
                ModelState.AddModelError(field, error.Description);
            }

            return ValidationProblem(ModelState);
        }

        await signInManager.SignInAsync(user, isPersistent: true);
        return Ok(new UserResponse(user.Email!));
    }

    [HttpPost("login")]
    public async Task<ActionResult<UserResponse>> Login(LoginRequest request)
    {
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            return InvalidCredentials();
        }

        var result = await signInManager.PasswordSignInAsync(
            user, request.Password, isPersistent: true, lockoutOnFailure: true);

        if (result.IsLockedOut)
        {
            return Problem(
                statusCode: StatusCodes.Status429TooManyRequests,
                title: "Muitas tentativas de login. Tente de novo em alguns minutos.");
        }

        if (!result.Succeeded)
        {
            return InvalidCredentials();
        }

        return Ok(new UserResponse(user.Email!));
    }

    /// <summary>Apaga o cookie de login. Funciona mesmo se a pessoa já não estiver logada.</summary>
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return NoContent();
    }

    /// <summary>Quem está logado. O frontend chama ao abrir para saber se mostra o login ou o app.</summary>
    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserResponse>> Me()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            // O cookie é válido, mas o usuário foi apagado do banco.
            return Unauthorized();
        }

        return Ok(new UserResponse(user.Email!));
    }

    // Mesma resposta para "e-mail não existe" e "senha errada": assim ninguém usa o login
    // para descobrir quais e-mails têm conta.
    private ObjectResult InvalidCredentials() =>
        Problem(statusCode: StatusCodes.Status401Unauthorized, title: "E-mail ou senha inválidos.");
}
