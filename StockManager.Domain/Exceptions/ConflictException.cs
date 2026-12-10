namespace StockManager.Domain.Exceptions;

/// <summary>
/// Indica que a operação conflita com o estado atual dos dados
/// (registro alterado por outra requisição, chave única duplicada etc.).
/// </summary>
public class ConflictException : Exception
{
    public ConflictException(string message, Exception? innerException = null) : base(message, innerException)
    {
    }
}
