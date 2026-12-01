namespace FlowZapas.Application.DTOs;

public class AlertaStockRotacionDto
{
    public int IdProducto { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string Producto { get; set; } = string.Empty;
    public int StockActual { get; set; }
    public int VendidosPeriodo { get; set; }
    public DateTime? UltimaVenta { get; set; }
    public int? DiasSinVenta { get; set; }
    public decimal CostoPromedioCpp { get; set; }
    public decimal CapitalInmovilizado { get; set; }
    public string NivelAlerta { get; set; } = string.Empty;
    public int PrioridadOrden { get; set; }
}
