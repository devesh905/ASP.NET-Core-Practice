namespace OrderHub.Models.Exceptions;

public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }
}

public class InsufficientStockException : Exception
{
    public InsufficientStockException(string message) : base(message) { }
}

public class BusinessValidationException : Exception
{
    public BusinessValidationException(string message) : base(message) { }
}
