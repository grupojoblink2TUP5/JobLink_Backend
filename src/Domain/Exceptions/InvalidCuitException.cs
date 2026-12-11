namespace Domain.Exceptions;

public class InvalidCuitException : DomainException
{
    public InvalidCuitException(string cuit)
        : base($"El CUIT '{cuit}' debe tener 11 dígitos.")
    {
    }
}