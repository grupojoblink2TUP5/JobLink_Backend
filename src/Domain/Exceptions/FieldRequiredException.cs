namespace Domain.Exceptions;

public class FieldRequiredException : DomainException
{
    public FieldRequiredException(string fieldName)
        : base($"El campo '{fieldName}' es obligatorio.")
    {
    }
}