using StockManager.Domain.Enums;

namespace StockManager.Domain.Models;

/// <summary>
/// Projeção de leitura de uma movimentação de estoque com os dados de produto, lote e usuário.
/// </summary>
public class StockMovementView
{
    public Guid Id { get; set; }
    public MovementType Type { get; set; }
    public int Quantity { get; set; }
    public DateTime Date { get; set; }
    public string Observation { get; set; } = string.Empty;
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string BatchNumber { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
}
