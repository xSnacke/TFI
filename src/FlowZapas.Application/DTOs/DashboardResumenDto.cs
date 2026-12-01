namespace FlowZapas.Application.DTOs;

public class DashboardResumenDto
{
    public int ProductosTotales { get; set; }
    public int ProductosStockBajo { get; set; }
    public int PedidosBorrador { get; set; }
    public int PedidosConfirmadosPendientesCobro { get; set; }
    public int VentasPagadasHoy { get; set; }
    public decimal MontoVendidoHoy { get; set; }
    public decimal ValorizacionInventarioCpp { get; set; }
}
