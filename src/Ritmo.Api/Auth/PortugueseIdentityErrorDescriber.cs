using Microsoft.AspNetCore.Identity;

namespace Ritmo.Api.Auth;

/// <summary>Mensagens de erro do Identity em português. O código (Code) continua o original, em inglês.</summary>
public class PortugueseIdentityErrorDescriber : IdentityErrorDescriber
{
    public override IdentityError DefaultError() =>
        Error(nameof(DefaultError), "Ocorreu um erro inesperado.");

    public override IdentityError ConcurrencyFailure() =>
        Error(nameof(ConcurrencyFailure), "Os dados foram alterados por outra operação. Tente de novo.");

    public override IdentityError PasswordMismatch() =>
        Error(nameof(PasswordMismatch), "Senha incorreta.");

    public override IdentityError InvalidToken() =>
        Error(nameof(InvalidToken), "Token inválido.");

    // O e-mail também é usado como nome de usuário, então os erros de "usuário" falam de e-mail.
    public override IdentityError InvalidUserName(string? userName) =>
        Error(nameof(InvalidUserName), "E-mail inválido.");

    public override IdentityError InvalidEmail(string? email) =>
        Error(nameof(InvalidEmail), "E-mail inválido.");

    public override IdentityError DuplicateUserName(string userName) =>
        Error(nameof(DuplicateUserName), "Este e-mail já está cadastrado.");

    public override IdentityError DuplicateEmail(string email) =>
        Error(nameof(DuplicateEmail), "Este e-mail já está cadastrado.");

    public override IdentityError PasswordTooShort(int length) =>
        Error(nameof(PasswordTooShort), $"A senha precisa ter pelo menos {length} caracteres.");

    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) =>
        Error(nameof(PasswordRequiresUniqueChars), $"A senha precisa ter pelo menos {uniqueChars} caracteres diferentes.");

    public override IdentityError PasswordRequiresNonAlphanumeric() =>
        Error(nameof(PasswordRequiresNonAlphanumeric), "A senha precisa ter pelo menos um símbolo.");

    public override IdentityError PasswordRequiresDigit() =>
        Error(nameof(PasswordRequiresDigit), "A senha precisa ter pelo menos um número.");

    public override IdentityError PasswordRequiresLower() =>
        Error(nameof(PasswordRequiresLower), "A senha precisa ter pelo menos uma letra minúscula.");

    public override IdentityError PasswordRequiresUpper() =>
        Error(nameof(PasswordRequiresUpper), "A senha precisa ter pelo menos uma letra maiúscula.");

    private static IdentityError Error(string code, string description) =>
        new() { Code = code, Description = description };
}
