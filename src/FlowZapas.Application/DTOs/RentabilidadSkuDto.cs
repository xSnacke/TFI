namespace FlowZapas.Application.DTOs;

public class RentabilidadSkuDto
{
    public int IdProducto { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string Producto { get; set; } = string.Empty;
    public int StockActual { get; set; }
    public int TotalParesComprados { get; set; }
    public decimal TotalInvertido { get; set; }
    public decimal CostoPromedioPonderado { get; set; }
    public int ParesVendidos { get; set; }
    public decimal IngresosVentas { get; set; }
    public decimal CostoVentasCpp { get; set; }
    public decimal GananciaBruta { get; set; }
    public decimal MargenPorcentaje { get; set; }
    public decimal ValorizacionStockCpp { get; set; }
}
