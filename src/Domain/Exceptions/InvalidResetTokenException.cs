namespace Domain.Exceptions;

public class InvalidResetTokenException : DomainException
{
    public InvalidResetTokenException()
        : base("El token de restablecimiento de contraseña no es válido o expiró.")
    {
    }
}
