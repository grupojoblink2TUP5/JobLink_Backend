namespace Domain.Exceptions;

public class InvalidWebsiteException : DomainException
{
    public InvalidWebsiteException(string website)
        : base($"'{website}' no es un sitio web válido.")
    {
    }
}