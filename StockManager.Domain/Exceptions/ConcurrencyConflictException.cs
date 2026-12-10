namespace StockManager.Domain.Exceptions;

/// <summary>
/// Conflito de concorrência otimista: o registro foi alterado por outra operação
/// entre a leitura e a gravação (RowVersion divergente). Diferente de outros
/// conflitos (ex.: chave única), costuma ser resolvido simplesmente repetindo a operação.
/// </summary>
public class ConcurrencyConflictException : ConflictException
{
    public ConcurrencyConflictException(string message, Exception? innerException = null) : base(message, innerException)
    {
    }
}
