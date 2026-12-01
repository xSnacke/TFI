using FlowZapas.Domain.Entities;

namespace FlowZapas.Application.Interfaces;

public interface ICompraRepository
{
    List<Compra> Listar(DateTime? desde = null, DateTime? hasta = null);
    Compra? ObtenerPorIdConDetalles(int idCompra);
    int RegistrarCompraAtomica(Compra compra);
}
