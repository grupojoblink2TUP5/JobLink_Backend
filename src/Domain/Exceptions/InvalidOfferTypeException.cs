namespace Domain.Exceptions;

using Domain.Enums;

public class InvalidOfferTypeException : DomainException
{
    public InvalidOfferTypeException(OfferType offerType)
        : base($"El tipo de oferta '{offerType}' no es válido.")
    {
    }
}