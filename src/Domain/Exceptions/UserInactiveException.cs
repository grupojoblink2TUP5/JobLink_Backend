namespace Domain.Exceptions;

public class UserInactiveException : DomainException
{
    public UserInactiveException(string email)
        : base($"La cuenta '{email}' está inactiva.")
    {
    }
}