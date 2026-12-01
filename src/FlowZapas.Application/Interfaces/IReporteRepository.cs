using FlowZapas.Application.DTOs;

namespace FlowZapas.Application.Interfaces;

public interface IReporteRepository
{
    DashboardResumenDto ObtenerResumenDashboard();
    List<RentabilidadSkuDto> ObtenerDatosBaseRentabilidad(DateTime? ventasDesde = null, DateTime? ventasHasta = null);
    List<HistorialCostoDto> ObtenerHistorialCostos(int? idProducto = null, int? idProveedor = null);
    List<RankingVendedorDto> ObtenerDatosBaseRankingVendedores(DateTime? desde = null, DateTime? hasta = null);
    List<CierreCajaMedioPagoDto> ObtenerDatosBaseCierreCaja(DateTime? desde = null, DateTime? hasta = null);
    List<AlertaStockRotacionDto> ObtenerDatosBaseAlertasStock(DateTime? desde = null, DateTime? hasta = null);
    List<CompraProveedorLineaDto> ObtenerLineasComprasParaComparativa(DateTime? desde = null, DateTime? hasta = null);
}
