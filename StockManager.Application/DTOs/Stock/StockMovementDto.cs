namespace StockManager.Application.DTOs.Stock;

public class StockMovementDto
{
    public Guid Id { get; set; }
    /// <summary>ENTRY, OUTPUT, ADJUSTMENT ou DISPOSAL.</summary>
    public string Type { get; set; } = string.Empty;
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string BatchNumber { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public DateTime Date { get; set; }
    public string Observation { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
}
