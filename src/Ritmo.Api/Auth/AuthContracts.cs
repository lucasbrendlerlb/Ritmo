using System.ComponentModel.DataAnnotations;

namespace Ritmo.Api.Auth;

public record RegisterRequest(
    [Required(ErrorMessage = "Informe o e-mail.")]
    [EmailAddress(ErrorMessage = "E-mail inválido.")]
    [MaxLength(256, ErrorMessage = "O e-mail pode ter no máximo 256 caracteres.")]
    string Email,

    [Required(ErrorMessage = "Informe a senha.")]
    [MaxLength(128, ErrorMessage = "A senha pode ter no máximo 128 caracteres.")]
    string Password);

public record LoginRequest(
    [Required(ErrorMessage = "Informe o e-mail.")]
    string Email,

    [Required(ErrorMessage = "Informe a senha.")]
    string Password);

public record UserResponse(string Email);
