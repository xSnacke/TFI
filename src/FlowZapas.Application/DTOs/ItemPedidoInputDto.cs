namespace FlowZapas.Application.DTOs;

public class ItemPedidoInputDto
{
    public int IdProducto { get; set; }
    public int Cantidad { get; set; }
    /// <summary>
    /// Solo utilizado internamente al conservar el precio congelado de líneas existentes en un borrador (RN-03).
    /// Para líneas nuevas siempre se copia PRODUCTO.precio_actual desde la capa Application.
    /// </summary>
    public decimal? PrecioCongeladoExistente { get; set; }
}
