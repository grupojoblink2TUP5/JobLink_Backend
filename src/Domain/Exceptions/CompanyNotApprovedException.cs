namespace Domain.Exceptions;

public class CompanyNotApprovedException : DomainException
{
    public CompanyNotApprovedException(string companyName)
        : base($"La empresa '{companyName}' todavía no está aprobada.")
    {
    }
}