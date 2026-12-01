using FlowZapas.Application.DTOs;
using FlowZapas.Application.Interfaces;
using FlowZapas.Application.Security;
using FlowZapas.Domain.Security;
using FlowZapas.Domain.Validation;

namespace FlowZapas.Application.Services;

public class ReporteRentabilidadService
{
    private readonly IReporteRepository _repo;
    private readonly ILocalSettingsStore _localStore;
    private readonly SesionActual _sesion;

    public ReporteRentabilidadService(IReporteRepository repo, ILocalSettingsStore localStore, SesionActual sesion)
    {
        _repo = repo;
        _localStore = localStore;
        _sesion = sesion;
    }

    public DashboardResumenDto ObtenerResumenDashboard()
    {
        _sesion.ObtenerUsuarioAutenticado();
        return _repo.ObtenerResumenDashboard();
    }

    // Sección 1.3 & RF-11: Cálculo en capa Application del Costo Promedio Ponderado (CPP) y Margen Bruto
    public List<RentabilidadSkuDto> CalcularRentabilidadPorSku(DateTime? ventasDesde = null, DateTime? ventasHasta = null)
    {
        _sesion.ExigirPermiso(Permisos.ReporteRentabilidadVer);

        ValidadorNegocio.ValidarRangoFechas(ventasDesde, ventasHasta);
        var datos = _repo.ObtenerDatosBaseRentabilidad(ventasDesde, ventasHasta);
        foreach (var item in datos)
        {
            item.CostoPromedioPonderado = item.TotalParesComprados > 0
                ? Math.Round(item.TotalInvertido / item.TotalParesComprados, 2)
                : 0m;

            item.CostoVentasCpp = Math.Round(item.ParesVendidos * item.CostoPromedioPonderado, 2);
            item.GananciaBruta = Math.Round(item.IngresosVentas - item.CostoVentasCpp, 2);
            item.MargenPorcentaje = item.IngresosVentas > 0
                ? Math.Round((item.GananciaBruta / item.IngresosVentas) * 100m, 2)
                : 0m;
            item.ValorizacionStockCpp = Math.Round(Math.Max(item.StockActual, 0) * item.CostoPromedioPonderado, 2);
        }

        return datos;
    }

    public List<HistorialCostoDto> ObtenerHistorialCostos(int? idProducto = null, int? idProveedor = null)
    {
        _sesion.ExigirPermiso(Permisos.ReporteRentabilidadVer);
        return _repo.ObtenerHistorialCostos(idProducto, idProveedor);
    }

    // RF-12 (1): Ranking de Vendedores (desempeño, ticket promedio y participación %)
    public List<RankingVendedorDto> ObtenerRankingVendedores(DateTime? desde = null, DateTime? hasta = null)
    {
        _sesion.ExigirPermiso(Permisos.ReporteRentabilidadVer);

        ValidadorNegocio.ValidarRangoFechas(desde, hasta);
        var datos = _repo.ObtenerDatosBaseRankingVendedores(desde, hasta);
        decimal totalGlobal = datos.Sum(x => x.TotalFacturado);

        foreach (var item in datos)
        {
            item.TicketPromedio = item.CantidadVentas > 0
                ? Math.Round(item.TotalFacturado / item.CantidadVentas, 2)
                : 0m;
            item.ParticipacionPorcentaje = totalGlobal > 0
                ? Math.Round((item.TotalFacturado / totalGlobal) * 100m, 2)
                : 0m;
        }

        return datos;
    }

    // RF-12 (2): Cierre de Caja por Medio de Pago (Cobros - Devoluciones = Neto real en caja/banco)
    public List<CierreCajaMedioPagoDto> ObtenerCierreCaja(DateTime? desde = null, DateTime? hasta = null)
    {
        _sesion.ExigirPermiso(Permisos.ReporteRentabilidadVer);

        ValidadorNegocio.ValidarRangoFechas(desde, hasta);
        var datos = _repo.ObtenerDatosBaseCierreCaja(desde, hasta);
        foreach (var item in datos)
            item.NetoEnCaja = Math.Round(item.TotalCobrado - item.TotalDevoluciones, 2);

        decimal totalNetoPositivo = datos.Where(x => x.NetoEnCaja > 0).Sum(x => x.NetoEnCaja);
        foreach (var item in datos)
        {
            item.ParticipacionPorcentaje = totalNetoPositivo > 0 && item.NetoEnCaja > 0
                ? Math.Round((item.NetoEnCaja / totalNetoPositivo) * 100m, 2)
                : 0m;
        }

        return datos;
    }

    // RF-12 (3): Alertas de Reposición (semáforo) y Capital Inmovilizado ("Huesos" sin rotación)
    public List<AlertaStockRotacionDto> ObtenerAlertasStockYRotacion(DateTime? desde = null, DateTime? hasta = null)
    {
        _sesion.ExigirPermiso(Permisos.ReporteRentabilidadVer);

        ValidadorNegocio.ValidarRangoFechas(desde, hasta);
        var datos = _repo.ObtenerDatosBaseAlertasStock(desde, hasta);
        var hoy = DateTime.Today;

        int umbral = Math.Max(0, _localStore.CargarLocal().UmbralStockBajo);

        foreach (var item in datos)
        {
            item.CostoPromedioCpp = Math.Round(item.CostoPromedioCpp, 2);
            item.CapitalInmovilizado = Math.Round(Math.Max(item.StockActual, 0) * item.CostoPromedioCpp, 2);
            item.DiasSinVenta = item.UltimaVenta.HasValue
                ? Math.Max(0, (hoy - item.UltimaVenta.Value.Date).Days)
                : null;

            if (item.StockActual < 0)
            {
                item.NivelAlerta = "STOCK NEGATIVO";
                item.PrioridadOrden = 1;
            }
            else if (item.StockActual <= umbral && item.VendidosPeriodo > 0)
            {
                item.NivelAlerta = "REPOSICIÓN URGENTE";
                item.PrioridadOrden = 2;
            }
            else if (item.StockActual <= umbral)
            {
                item.NivelAlerta = "STOCK BAJO";
                item.PrioridadOrden = 3;
            }
            else if (item.StockActual > 0 && item.VendidosPeriodo == 0)
            {
                item.NivelAlerta = "SIN ROTACIÓN (HUESO)";
                item.PrioridadOrden = 4;
            }
            else
            {
                item.NivelAlerta = "SALUDABLE";
                item.PrioridadOrden = 5;
            }
        }

        return datos
            .OrderBy(x => x.PrioridadOrden)
            .ThenByDescending(x => x.CapitalInmovilizado)
            .ThenBy(x => x.StockActual)
            .ToList();
    }

    // RF-12 (4): Comparativa de Proveedores por Producto (mejor costo + inflación de costos entre primera y última compra)
    public List<ComparativaProveedorDto> ObtenerComparativaProveedores(DateTime? desde = null, DateTime? hasta = null)
    {
        _sesion.ExigirPermiso(Permisos.ReporteRentabilidadVer);

        ValidadorNegocio.ValidarRangoFechas(desde, hasta);
        var lineas = _repo.ObtenerLineasComprasParaComparativa(desde, hasta);
        var grupos = lineas
            .GroupBy(l => new { l.IdProducto, l.Sku, l.Producto, l.IdProveedor, l.Proveedor })
            .Select(g =>
            {
                var ordenadas = g.OrderBy(x => x.FechaCompra).ThenBy(x => x.IdCompra).ToList();
                var primera = ordenadas.First();
                var ultima = ordenadas.Last();
                int totalUnidades = ordenadas.Sum(x => x.Cantidad);
                decimal totalInvertido = ordenadas.Sum(x => x.Subtotal);
                decimal costoProm = totalUnidades > 0 ? Math.Round(totalInvertido / totalUnidades, 2) : 0m;
                decimal variacion = primera.CostoUnitario > 0
                    ? Math.Round(((ultima.CostoUnitario - primera.CostoUnitario) / primera.CostoUnitario) * 100m, 2)
                    : 0m;

                return new ComparativaProveedorDto
                {
                    IdProducto = g.Key.IdProducto,
                    Sku = g.Key.Sku,
                    Producto = g.Key.Producto,
                    IdProveedor = g.Key.IdProveedor,
                    Proveedor = g.Key.Proveedor,
                    CantidadCompras = ordenadas.Select(x => x.IdCompra).Distinct().Count(),
                    UnidadesCompradas = totalUnidades,
                    PrimerCosto = primera.CostoUnitario,
                    UltimoCosto = ultima.CostoUnitario,
                    VariacionPorcentaje = variacion,
                    CostoPromedio = costoProm,
                    UltimaFechaCompra = ultima.FechaCompra
                };
            })
            .ToList();

        // Identificar el mejor (menor) último costo por producto entre todos los proveedores
        var mejorPorProducto = grupos
            .GroupBy(x => x.IdProducto)
            .ToDictionary(g => g.Key, g => g.Min(x => x.UltimoCosto));

        foreach (var item in grupos)
        {
            decimal mejor = mejorPorProducto[item.IdProducto];
            item.MejorCostoProducto = mejor;
            item.DiferenciaVsMejor = Math.Round(item.UltimoCosto - mejor, 2);
            item.EsMejorProveedor = item.DiferenciaVsMejor == 0m;
            item.EstadoComparativa = item.EsMejorProveedor
                ? "★ MEJOR COSTO"
                : $"+$ {item.DiferenciaVsMejor:N2} más caro";
        }

        return grupos
            .OrderBy(x => x.Producto)
            .ThenBy(x => x.UltimoCosto)
            .ToList();
    }
}
