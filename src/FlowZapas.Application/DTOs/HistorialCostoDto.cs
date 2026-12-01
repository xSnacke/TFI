namespace FlowZapas.Application.DTOs;

public class HistorialCostoDto
{
    public int IdCompra { get; set; }
    public DateTime FechaCompra { get; set; }
    public string NumeroRemito { get; set; } = string.Empty;
    public string Proveedor { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string Producto { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public decimal CostoUnitario { get; set; }
    public decimal Subtotal { get; set; }
    public string UsuarioOperador { get; set; } = string.Empty;
}
