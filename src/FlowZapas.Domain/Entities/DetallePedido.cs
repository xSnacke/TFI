using FlowZapas.Domain.Exceptions;

namespace FlowZapas.Domain.Entities;

public class DetallePedido
{
    public int IdDetalle { get; set; }
    public int IdPedido { get; set; }
    public int IdProducto { get; set; }
    public string? Sku { get; set; }
    public string? ProductoDescripcion { get; set; }
    public int Cantidad { get; set; }
    public decimal PrecioUnitarioPedido { get; set; }
    public decimal Subtotal { get; private set; }

    public void CalcularSubtotal()
    {
        if (Cantidad <= 0)
            throw new DomainException("La cantidad del ítem debe ser mayor a cero.");
        if (PrecioUnitarioPedido <= 0)
            throw new DomainException("El precio unitario del ítem debe ser mayor a cero.");
        Subtotal = Math.Round(Cantidad * PrecioUnitarioPedido, 2);
    }

    public void SetSubtotalDesdeDb(decimal subtotal) => Subtotal = subtotal;
}
