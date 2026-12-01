namespace FlowZapas.Domain.Entities;

public class ProductoH
{
    public int IdProductoH { get; set; }
    public int IdProducto { get; set; }
    public decimal PrecioHistorico { get; set; }
    public DateTime FechaDesde { get; set; }
    public DateTime? FechaHasta { get; set; }
    public bool EsVigente => FechaHasta == null;
}
