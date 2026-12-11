namespace Domain.Exceptions;

public class UserAlreadyExistsException : DomainException
{
    public UserAlreadyExistsException(string email)
        : base($"Ya existe un usuario con el email '{email}'.")
    {
    }
}