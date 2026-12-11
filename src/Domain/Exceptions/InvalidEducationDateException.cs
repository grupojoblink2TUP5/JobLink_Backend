namespace Domain.Exceptions;

public class InvalidEducationDateException : DomainException
{
    public InvalidEducationDateException()
        : base("La fecha de fin debe ser posterior a la fecha de inicio.")
    {
    }
}