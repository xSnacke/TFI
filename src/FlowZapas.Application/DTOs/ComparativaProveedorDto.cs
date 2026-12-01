namespace FlowZapas.Application.DTOs;

public class ComparativaProveedorDto
{
    public int IdProducto { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string Producto { get; set; } = string.Empty;
    public int IdProveedor { get; set; }
    public string Proveedor { get; set; } = string.Empty;
    public int CantidadCompras { get; set; }
    public int UnidadesCompradas { get; set; }
    public decimal PrimerCosto { get; set; }
    public decimal UltimoCosto { get; set; }
    public decimal VariacionPorcentaje { get; set; }
    public decimal CostoPromedio { get; set; }
    public decimal MejorCostoProducto { get; set; }
    public decimal DiferenciaVsMejor { get; set; }
    public bool EsMejorProveedor { get; set; }
    public string EstadoComparativa { get; set; } = string.Empty;
    public DateTime UltimaFechaCompra { get; set; }
}
