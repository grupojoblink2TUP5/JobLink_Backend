namespace Domain.Exceptions;

public class InvalidSalaryException : DomainException
{
    public InvalidSalaryException(decimal salary)
        : base($"El salario '{salary}' debe ser mayor a cero.")
    {
    }
}