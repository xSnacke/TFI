using FlowZapas.Application.DTOs;
using FlowZapas.Application.Interfaces;
using FlowZapas.Infrastructure.Config;
using MySqlConnector;

namespace FlowZapas.Infrastructure.Repositories;

public class ReporteRepository : IReporteRepository
{
    private readonly MySqlConnectionFactory _factory;
    private readonly ILocalSettingsStore _localStore;

    public ReporteRepository(MySqlConnectionFactory factory, ILocalSettingsStore localStore)
    {
        _factory = factory;
        _localStore = localStore;
    }

    public DashboardResumenDto ObtenerResumenDashboard()
    {
        var dto = new DashboardResumenDto();
        using var conn = _factory.CrearConexionAbierta();

        int umbral = Math.Max(0, _localStore.CargarLocal().UmbralStockBajo);
        using (var cmd = new MySqlCommand(@"
            SELECT
                (SELECT COUNT(*) FROM PRODUCTO WHERE activo = 1) AS prod_tot,
                (SELECT COUNT(*) FROM PRODUCTO WHERE activo = 1 AND stock <= @umbral) AS prod_bajo,
                (SELECT COUNT(*) FROM PEDIDO WHERE estado = 'BORRADOR') AS ped_borr,
                (SELECT COUNT(*) FROM PEDIDO WHERE estado = 'CONFIRMADO') AS ped_conf,
                (SELECT COUNT(*) FROM PEDIDO WHERE estado = 'PAGADO' AND fecha = CURDATE()) AS vtas_hoy,
                (SELECT IFNULL(SUM(total_pedido), 0) FROM PEDIDO WHERE estado = 'PAGADO' AND fecha = CURDATE()) AS monto_hoy", conn))
        {
            cmd.Parameters.AddWithValue("@umbral", umbral);
            using var rd = cmd.ExecuteReader();
            if (rd.Read())
            {
                dto.ProductosTotales = rd.GetInt32("prod_tot");
                dto.ProductosStockBajo = rd.GetInt32("prod_bajo");
                dto.PedidosBorrador = rd.GetInt32("ped_borr");
                dto.PedidosConfirmadosPendientesCobro = rd.GetInt32("ped_conf");
                dto.VentasPagadasHoy = rd.GetInt32("vtas_hoy");
                dto.MontoVendidoHoy = rd.GetDecimal("monto_hoy");
            }
        }

        using (var cmdVal = new MySqlCommand(@"
            SELECT IFNULL(SUM(
                GREATEST(p.stock, 0) * IFNULL((
                    SELECT SUM(dc.subtotal) / NULLIF(SUM(dc.cantidad), 0)
                    FROM DETALLE_COMPRA dc
                    WHERE dc.id_producto = p.id_producto
                ), 0)
            ), 0) AS valorizacion
            FROM PRODUCTO p", conn))
        {
            dto.ValorizacionInventarioCpp = Math.Round(Convert.ToDecimal(cmdVal.ExecuteScalar()), 2);
        }

        return dto;
    }

    public List<RentabilidadSkuDto> ObtenerDatosBaseRentabilidad(DateTime? ventasDesde = null, DateTime? ventasHasta = null)
    {
        var lista = new List<RentabilidadSkuDto>();
        using var conn = _factory.CrearConexionAbierta();

        var filtroFecha = "";
        if (ventasDesde.HasValue) filtroFecha += " AND ped.fecha >= @desde";
        if (ventasHasta.HasValue) filtroFecha += " AND ped.fecha <= @hasta";

        var sql = $@"
            SELECT
                p.id_producto,
                IFNULL(p.sku, '—') AS sku,
                TRIM(CONCAT(
                    p.marca, ' ', p.nombre,
                    IF(p.talle IS NOT NULL AND p.talle <> '', CONCAT(' T.', p.talle), ''),
                    IF(p.color IS NOT NULL AND p.color <> '', CONCAT(' (', p.color, ')'), '')
                )) AS producto,
                p.stock,
                IFNULL(c.total_pares_comprados, 0) AS total_pares_comprados,
                IFNULL(c.total_invertido, 0) AS total_invertido,
                IFNULL(v.pares_vendidos, 0) AS pares_vendidos,
                IFNULL(v.ingresos_ventas, 0) AS ingresos_ventas
            FROM PRODUCTO p
            LEFT JOIN (
                SELECT id_producto, SUM(cantidad) AS total_pares_comprados, SUM(subtotal) AS total_invertido
                FROM DETALLE_COMPRA
                GROUP BY id_producto
            ) c ON c.id_producto = p.id_producto
            LEFT JOIN (
                SELECT dp.id_producto, SUM(dp.cantidad) AS pares_vendidos, SUM(dp.subtotal) AS ingresos_ventas
                FROM DETALLE_PEDIDO dp
                JOIN PEDIDO ped ON ped.id_pedido = dp.id_pedido
                WHERE ped.estado = 'PAGADO' {filtroFecha}
                GROUP BY dp.id_producto
            ) v ON v.id_producto = p.id_producto
            ORDER BY p.marca, p.nombre, IFNULL(p.talle,'')";

        using var cmd = new MySqlCommand(sql, conn);
        if (ventasDesde.HasValue) cmd.Parameters.AddWithValue("@desde", ventasDesde.Value.Date);
        if (ventasHasta.HasValue) cmd.Parameters.AddWithValue("@hasta", ventasHasta.Value.Date);

        using var rd = cmd.ExecuteReader();
        while (rd.Read())
        {
            lista.Add(new RentabilidadSkuDto
            {
                IdProducto = rd.GetInt32("id_producto"),
                Sku = rd.GetString("sku"),
                Producto = rd.GetString("producto"),
                StockActual = rd.GetInt32("stock"),
                TotalParesComprados = rd.GetInt32("total_pares_comprados"),
                TotalInvertido = rd.GetDecimal("total_invertido"),
                ParesVendidos = rd.GetInt32("pares_vendidos"),
                IngresosVentas = rd.GetDecimal("ingresos_ventas")
            });
        }
        return lista;
    }

    public List<HistorialCostoDto> ObtenerHistorialCostos(int? idProducto = null, int? idProveedor = null)
    {
        var lista = new List<HistorialCostoDto>();
        using var conn = _factory.CrearConexionAbierta();
        var sql = @"
            SELECT
                c.id_compra, c.fecha, c.numero_remito,
                pr.razon_social AS proveedor,
                IFNULL(p.sku, '—') AS sku,
                TRIM(CONCAT(
                    p.marca, ' ', p.nombre,
                    IF(p.talle IS NOT NULL AND p.talle <> '', CONCAT(' T.', p.talle), ''),
                    IF(p.color IS NOT NULL AND p.color <> '', CONCAT(' (', p.color, ')'), '')
                )) AS producto,
                dc.cantidad, dc.costo_unitario, dc.subtotal,
                u.nombre AS usuario_operador
            FROM DETALLE_COMPRA dc
            JOIN COMPRA c ON c.id_compra = dc.id_compra
            JOIN PROVEEDOR pr ON pr.id_proveedor = c.id_proveedor
            JOIN PRODUCTO p ON p.id_producto = dc.id_producto
            JOIN USUARIO u ON u.id_usuario = c.id_usuario
            WHERE 1=1";
        if (idProducto.HasValue) sql += " AND dc.id_producto = @prod";
        if (idProveedor.HasValue) sql += " AND c.id_proveedor = @prov";
        sql += " ORDER BY c.fecha DESC, c.id_compra DESC";

        using var cmd = new MySqlCommand(sql, conn);
        if (idProducto.HasValue) cmd.Parameters.AddWithValue("@prod", idProducto.Value);
        if (idProveedor.HasValue) cmd.Parameters.AddWithValue("@prov", idProveedor.Value);

        using var rd = cmd.ExecuteReader();
        while (rd.Read())
        {
            lista.Add(new HistorialCostoDto
            {
                IdCompra = rd.GetInt32("id_compra"),
                FechaCompra = rd.GetDateTime("fecha"),
                NumeroRemito = rd.GetString("numero_remito"),
                Proveedor = rd.GetString("proveedor"),
                Sku = rd.GetString("sku"),
                Producto = rd.GetString("producto"),
                Cantidad = rd.GetInt32("cantidad"),
                CostoUnitario = rd.GetDecimal("costo_unitario"),
                Subtotal = rd.GetDecimal("subtotal"),
                UsuarioOperador = rd.GetString("usuario_operador")
            });
        }
        return lista;
    }

    public List<RankingVendedorDto> ObtenerDatosBaseRankingVendedores(DateTime? desde = null, DateTime? hasta = null)
    {
        var lista = new List<RankingVendedorDto>();
        using var conn = _factory.CrearConexionAbierta();

        var filtroFecha = "";
        if (desde.HasValue) filtroFecha += " AND p.fecha >= @desde";
        if (hasta.HasValue) filtroFecha += " AND p.fecha <= @hasta";

        var sql = $@"
            SELECT
                u.id_usuario,
                u.nombre AS vendedor,
                IFNULL(v.cantidad_ventas, 0) AS cantidad_ventas,
                IFNULL(v.unidades_vendidas, 0) AS unidades_vendidas,
                IFNULL(v.total_facturado, 0) AS total_facturado
            FROM USUARIO u
            LEFT JOIN (
                SELECT
                    p.id_usuario,
                    COUNT(DISTINCT p.id_pedido) AS cantidad_ventas,
                    IFNULL(SUM(dp.cantidad), 0) AS unidades_vendidas,
                    IFNULL(SUM(dp.subtotal), 0) AS total_facturado
                FROM PEDIDO p
                JOIN DETALLE_PEDIDO dp ON dp.id_pedido = p.id_pedido
                WHERE p.estado = 'PAGADO' {filtroFecha}
                GROUP BY p.id_usuario
            ) v ON v.id_usuario = u.id_usuario
            WHERE u.activo = 1 OR IFNULL(v.cantidad_ventas, 0) > 0
            ORDER BY total_facturado DESC, cantidad_ventas DESC, u.nombre ASC";

        using var cmd = new MySqlCommand(sql, conn);
        if (desde.HasValue) cmd.Parameters.AddWithValue("@desde", desde.Value.Date);
        if (hasta.HasValue) cmd.Parameters.AddWithValue("@hasta", hasta.Value.Date);

        using var rd = cmd.ExecuteReader();
        while (rd.Read())
        {
            lista.Add(new RankingVendedorDto
            {
                IdUsuario = rd.GetInt32("id_usuario"),
                Vendedor = rd.GetString("vendedor"),
                CantidadVentas = rd.GetInt32("cantidad_ventas"),
                UnidadesVendidas = rd.GetInt32("unidades_vendidas"),
                TotalFacturado = rd.GetDecimal("total_facturado")
            });
        }
        return lista;
    }

    public List<CierreCajaMedioPagoDto> ObtenerDatosBaseCierreCaja(DateTime? desde = null, DateTime? hasta = null)
    {
        var lista = new List<CierreCajaMedioPagoDto>();
        using var conn = _factory.CrearConexionAbierta();

        var filtroFecha = "";
        if (desde.HasValue) filtroFecha += " AND DATE(dp.fecha_pago) >= @desde";
        if (hasta.HasValue) filtroFecha += " AND DATE(dp.fecha_pago) <= @hasta";

        var sql = $@"
            SELECT
                tp.id_tipo_pago,
                tp.nombre_pago AS medio_pago,
                IFNULL(m.cant_cobros, 0) AS cant_cobros,
                IFNULL(m.total_cobrado, 0) AS total_cobrado,
                IFNULL(m.cant_devoluciones, 0) AS cant_devoluciones,
                IFNULL(m.total_devoluciones, 0) AS total_devoluciones
            FROM TIPO_PAGO tp
            LEFT JOIN (
                SELECT
                    dp.id_tipo_pago,
                    SUM(CASE WHEN dp.tipo_movimiento = 'PAGO' THEN 1 ELSE 0 END) AS cant_cobros,
                    SUM(CASE WHEN dp.tipo_movimiento = 'PAGO' THEN dp.monto ELSE 0 END) AS total_cobrado,
                    SUM(CASE WHEN dp.tipo_movimiento = 'DEVOLUCION' THEN 1 ELSE 0 END) AS cant_devoluciones,
                    SUM(CASE WHEN dp.tipo_movimiento = 'DEVOLUCION' THEN dp.monto ELSE 0 END) AS total_devoluciones
                FROM DETALLE_PAGO dp
                WHERE 1=1 {filtroFecha}
                GROUP BY dp.id_tipo_pago
            ) m ON m.id_tipo_pago = tp.id_tipo_pago
            ORDER BY (IFNULL(m.total_cobrado, 0) - IFNULL(m.total_devoluciones, 0)) DESC, tp.id_tipo_pago ASC";

        using var cmd = new MySqlCommand(sql, conn);
        if (desde.HasValue) cmd.Parameters.AddWithValue("@desde", desde.Value.Date);
        if (hasta.HasValue) cmd.Parameters.AddWithValue("@hasta", hasta.Value.Date);

        using var rd = cmd.ExecuteReader();
        while (rd.Read())
        {
            lista.Add(new CierreCajaMedioPagoDto
            {
                IdTipoPago = rd.GetInt32("id_tipo_pago"),
                MedioPago = rd.GetString("medio_pago"),
                CantidadCobros = rd.GetInt32("cant_cobros"),
                TotalCobrado = rd.GetDecimal("total_cobrado"),
                CantidadDevoluciones = rd.GetInt32("cant_devoluciones"),
                TotalDevoluciones = rd.GetDecimal("total_devoluciones")
            });
        }
        return lista;
    }

    public List<AlertaStockRotacionDto> ObtenerDatosBaseAlertasStock(DateTime? desde = null, DateTime? hasta = null)
    {
        var lista = new List<AlertaStockRotacionDto>();
        using var conn = _factory.CrearConexionAbierta();

        var filtroFecha = "";
        if (desde.HasValue) filtroFecha += " AND ped.fecha >= @desde";
        if (hasta.HasValue) filtroFecha += " AND ped.fecha <= @hasta";

        var sql = $@"
            SELECT
                p.id_producto,
                IFNULL(p.sku, '—') AS sku,
                TRIM(CONCAT(
                    p.marca, ' ', p.nombre,
                    IF(p.talle IS NOT NULL AND p.talle <> '', CONCAT(' T.', p.talle), ''),
                    IF(p.color IS NOT NULL AND p.color <> '', CONCAT(' (', p.color, ')'), '')
                )) AS producto,
                p.stock,
                IFNULL(c.cpp, 0) AS cpp,
                IFNULL(vp.vendidos_periodo, 0) AS vendidos_periodo,
                uv.ultima_venta
            FROM PRODUCTO p
            LEFT JOIN (
                SELECT id_producto, SUM(subtotal) / NULLIF(SUM(cantidad), 0) AS cpp
                FROM DETALLE_COMPRA
                GROUP BY id_producto
            ) c ON c.id_producto = p.id_producto
            LEFT JOIN (
                SELECT dp.id_producto, SUM(dp.cantidad) AS vendidos_periodo
                FROM DETALLE_PEDIDO dp
                JOIN PEDIDO ped ON ped.id_pedido = dp.id_pedido
                WHERE ped.estado = 'PAGADO' {filtroFecha}
                GROUP BY dp.id_producto
            ) vp ON vp.id_producto = p.id_producto
            LEFT JOIN (
                SELECT dp.id_producto, MAX(ped.fecha) AS ultima_venta
                FROM DETALLE_PEDIDO dp
                JOIN PEDIDO ped ON ped.id_pedido = dp.id_pedido
                WHERE ped.estado = 'PAGADO'
                GROUP BY dp.id_producto
            ) uv ON uv.id_producto = p.id_producto
            ORDER BY p.stock ASC, vendidos_periodo DESC";

        using var cmd = new MySqlCommand(sql, conn);
        if (desde.HasValue) cmd.Parameters.AddWithValue("@desde", desde.Value.Date);
        if (hasta.HasValue) cmd.Parameters.AddWithValue("@hasta", hasta.Value.Date);

        using var rd = cmd.ExecuteReader();
        while (rd.Read())
        {
            lista.Add(new AlertaStockRotacionDto
            {
                IdProducto = rd.GetInt32("id_producto"),
                Sku = rd.GetString("sku"),
                Producto = rd.GetString("producto"),
                StockActual = rd.GetInt32("stock"),
                CostoPromedioCpp = rd.GetDecimal("cpp"),
                VendidosPeriodo = rd.GetInt32("vendidos_periodo"),
                UltimaVenta = rd.IsDBNull(rd.GetOrdinal("ultima_venta")) ? null : rd.GetDateTime("ultima_venta")
            });
        }
        return lista;
    }

    public List<CompraProveedorLineaDto> ObtenerLineasComprasParaComparativa(DateTime? desde = null, DateTime? hasta = null)
    {
        var lista = new List<CompraProveedorLineaDto>();
        using var conn = _factory.CrearConexionAbierta();

        var filtroFecha = "";
        if (desde.HasValue) filtroFecha += " AND DATE(c.fecha) >= @desde";
        if (hasta.HasValue) filtroFecha += " AND DATE(c.fecha) <= @hasta";

        var sql = $@"
            SELECT
                c.id_compra,
                c.fecha,
                dc.id_producto,
                IFNULL(p.sku, '—') AS sku,
                TRIM(CONCAT(
                    p.marca, ' ', p.nombre,
                    IF(p.talle IS NOT NULL AND p.talle <> '', CONCAT(' T.', p.talle), ''),
                    IF(p.color IS NOT NULL AND p.color <> '', CONCAT(' (', p.color, ')'), '')
                )) AS producto,
                c.id_proveedor,
                pr.razon_social AS proveedor,
                dc.cantidad,
                dc.costo_unitario,
                dc.subtotal
            FROM DETALLE_COMPRA dc
            JOIN COMPRA c ON c.id_compra = dc.id_compra
            JOIN PROVEEDOR pr ON pr.id_proveedor = c.id_proveedor
            JOIN PRODUCTO p ON p.id_producto = dc.id_producto
            WHERE 1=1 {filtroFecha}
            ORDER BY c.fecha ASC, c.id_compra ASC, dc.id_detalle_compra ASC";

        using var cmd = new MySqlCommand(sql, conn);
        if (desde.HasValue) cmd.Parameters.AddWithValue("@desde", desde.Value.Date);
        if (hasta.HasValue) cmd.Parameters.AddWithValue("@hasta", hasta.Value.Date);

        using var rd = cmd.ExecuteReader();
        while (rd.Read())
        {
            lista.Add(new CompraProveedorLineaDto
            {
                IdCompra = rd.GetInt32("id_compra"),
                FechaCompra = rd.GetDateTime("fecha"),
                IdProducto = rd.GetInt32("id_producto"),
                Sku = rd.GetString("sku"),
                Producto = rd.GetString("producto"),
                IdProveedor = rd.GetInt32("id_proveedor"),
                Proveedor = rd.GetString("proveedor"),
                Cantidad = rd.GetInt32("cantidad"),
                CostoUnitario = rd.GetDecimal("costo_unitario"),
                Subtotal = rd.GetDecimal("subtotal")
            });
        }
        return lista;
    }
}
