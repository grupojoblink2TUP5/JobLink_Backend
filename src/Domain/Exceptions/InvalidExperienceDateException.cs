namespace Domain.Exceptions;

public class InvalidExperienceDateException : DomainException
{
    public InvalidExperienceDateException()
        : base("La fecha de fin debe ser posterior a la fecha de inicio.")
    {
    }
}