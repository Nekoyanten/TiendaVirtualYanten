using System.Text;
using Microsoft.AspNetCore.Identity;
using TiendaVirtualYanten.Models;

namespace TiendaVirtualYanten.Services;

public class HasherBcrypt : IPasswordHasher<Usuario>
{
    private const int Costo = 12;

    public string HashPassword(Usuario user, string password) => BCrypt.Net.BCrypt.HashPassword(password, Costo);

    public PasswordVerificationResult VerifyHashedPassword(Usuario user, string hashedPassword, string providedPassword)
    {
        if (!BCrypt.Net.BCrypt.Verify(providedPassword, hashedPassword)) return PasswordVerificationResult.Failed;
        return BCrypt.Net.BCrypt.PasswordNeedsRehash(hashedPassword, Costo)
            ? PasswordVerificationResult.SuccessRehashNeeded : PasswordVerificationResult.Success;
    }
}

/// <summary>BCrypt ignora lo que pase de 72 bytes; es mejor avisar que recortar en silencio.</summary>
public class LimiteBcrypt : IPasswordValidator<Usuario>
{
    public Task<IdentityResult> ValidateAsync(UserManager<Usuario> manager, Usuario user, string? password) =>
        Task.FromResult(Encoding.UTF8.GetByteCount(password ?? "") <= 72 ? IdentityResult.Success
            : IdentityResult.Failed(new IdentityError { Description = "La contraseña es demasiado larga (máximo 72 caracteres)." }));
}

public class ErroresEnEspanol : IdentityErrorDescriber
{
    public override IdentityError PasswordTooShort(int length) => new() { Code = nameof(PasswordTooShort), Description = $"La contraseña debe tener al menos {length} caracteres." };
    public override IdentityError DuplicateEmail(string email) => new() { Code = nameof(DuplicateEmail), Description = "Ya existe una cuenta con ese correo." };
    public override IdentityError DuplicateUserName(string userName) => new() { Code = nameof(DuplicateUserName), Description = "Ya existe una cuenta con ese correo." };
    public override IdentityError InvalidEmail(string? email) => new() { Code = nameof(InvalidEmail), Description = "Escribe un correo válido." };
    public override IdentityError InvalidUserName(string? userName) => new() { Code = nameof(InvalidUserName), Description = "Ese correo tiene caracteres no permitidos." };
    public override IdentityError InvalidToken() => new() { Code = nameof(InvalidToken), Description = "El enlace venció o ya se usó." };
    public override IdentityError PasswordMismatch() => new() { Code = nameof(PasswordMismatch), Description = "La contraseña actual no coincide." };
}
