using FlowZapas.Domain.Entities;
using FlowZapas.Domain.Enums;

namespace FlowZapas.Application.Interfaces;

public interface IPedidoRepository
{
    List<Pedido> Listar(EstadoPedido? estado = null, string? filtroCliente = null, DateTime? fechaDesde = null, DateTime? fechaHasta = null);
    Pedido? ObtenerPorIdConDetalles(int idPedido);
    List<TipoPago> ListarTiposPago();
    int CrearBorrador(Pedido pedido);
    void ActualizarBorrador(Pedido pedido);
    void ConfirmarConBloqueoPesimista(int idPedido);
    Comprobante RegistrarPagoTotalAtomico(int idPedido, TipoComprobante tipoComprobante, List<(int IdTipoPago, decimal Monto)> pagos);
    Comprobante RegistrarVentaMinoristaAtomica(Pedido pedido, TipoComprobante tipoComprobante, List<(int IdTipoPago, decimal Monto)> pagos);
    void CancelarBorrador(int idPedido);
    void CancelarConfirmadoRestituyendoStock(int idPedido);
    void CancelarPagadoConDevolucion(int idPedido);
    void EliminarCanceladoSinDevolucion(int idPedido);
}
