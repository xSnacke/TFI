using FlowZapas.Domain.Exceptions;

namespace FlowZapas.Domain.Entities;

public class Compra
{
    public int IdCompra { get; set; }
    public DateTime Fecha { get; set; }
    public string NumeroRemito { get; set; } = string.Empty;
    public decimal Total { get; private set; }
    public int IdUsuario { get; set; }
    public string? UsuarioNombre { get; set; }
    public int? UserResp { get; set; }
    public string? UserRespNombre { get; set; }
    public int IdProveedor { get; set; }
    public string? ProveedorRazonSocial { get; set; }
    public List<DetalleCompra> Detalles { get; set; } = new();

    public void RecalcularTotal()
    {
        if (Detalles.Count == 0)
            throw new DomainException("Una compra debe contener al menos un ítem.");
        foreach (var d in Detalles)
            d.CalcularSubtotal();
        Total = Math.Round(Detalles.Sum(d => d.Subtotal), 2);
    }

    public void SetTotalDesdeDb(decimal total) => Total = total;
}
