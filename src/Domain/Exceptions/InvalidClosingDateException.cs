namespace Domain.Exceptions;

public class InvalidClosingDateException : DomainException
{
    public InvalidClosingDateException(DateTime closingDate)
        : base($"La fecha de cierre '{closingDate:dd/MM/yyyy}' debe ser posterior a hoy.")
    {
    }
}