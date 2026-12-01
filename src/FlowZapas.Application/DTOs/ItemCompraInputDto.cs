namespace FlowZapas.Application.DTOs;

public class ItemCompraInputDto
{
    public int IdProducto { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string ProductoDescripcion { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public decimal CostoUnitario { get; set; }
}
