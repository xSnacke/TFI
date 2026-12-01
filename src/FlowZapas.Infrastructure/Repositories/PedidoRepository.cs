using FlowZapas.Application.Interfaces;
using FlowZapas.Domain.Entities;
using FlowZapas.Domain.Enums;
using FlowZapas.Domain.Exceptions;
using FlowZapas.Infrastructure.Config;
using MySqlConnector;

namespace FlowZapas.Infrastructure.Repositories;

public class PedidoRepository : IPedidoRepository
{
    private readonly MySqlConnectionFactory _factory;

    public PedidoRepository(MySqlConnectionFactory factory) => _factory = factory;

    public List<Pedido> Listar(EstadoPedido? estado = null, string? filtroCliente = null, DateTime? fechaDesde = null, DateTime? fechaHasta = null)
    {
        var lista = new List<Pedido>();
        using var conn = _factory.CrearConexionAbierta();
        var sql = @"
            SELECT p.id_pedido, p.fecha, p.hora, p.estado, p.total_pedido, p.id_cliente, p.id_usuario, p.user_resp,
                   CASE WHEN c.dni_cuit = '00000000' THEN 'Consumidor Final' ELSE CONCAT(c.apellido, ', ', c.nombre) END AS cliente_nombre,
                   c.dni_cuit,
                   u.nombre AS usuario_nombre,
                   ur.nombre AS user_resp_nombre,
                   comp.numero_comprobante
            FROM PEDIDO p
            JOIN CLIENTE c ON c.id_cliente = p.id_cliente
            JOIN USUARIO u ON u.id_usuario = p.id_usuario
            LEFT JOIN USUARIO ur ON ur.id_usuario = p.user_resp
            LEFT JOIN COMPROBANTE comp ON comp.id_pedido = p.id_pedido
            WHERE 1=1";
        if (estado.HasValue) sql += " AND p.estado = @est";
        if (!string.IsNullOrWhiteSpace(filtroCliente))
            sql += " AND (c.nombre LIKE @f OR c.apellido LIKE @f OR c.dni_cuit LIKE @f OR u.nombre LIKE @f OR CAST(p.id_pedido AS CHAR) LIKE @f)";
        if (fechaDesde.HasValue) sql += " AND p.fecha >= @desde";
        if (fechaHasta.HasValue) sql += " AND p.fecha <= @hasta";
        sql += " ORDER BY p.id_pedido DESC";

        using var cmd = new MySqlCommand(sql, conn);
        if (estado.HasValue) cmd.Parameters.AddWithValue("@est", estado.Value.ToString());
        if (!string.IsNullOrWhiteSpace(filtroCliente))
            cmd.Parameters.AddWithValue("@f", $"%{filtroCliente.Trim()}%");
        if (fechaDesde.HasValue) cmd.Parameters.AddWithValue("@desde", fechaDesde.Value.Date);
        if (fechaHasta.HasValue) cmd.Parameters.AddWithValue("@hasta", fechaHasta.Value.Date);

        using var rd = cmd.ExecuteReader();
        while (rd.Read())
            lista.Add(MapPedidoHeader(rd));
        return lista;
    }

    public Pedido? ObtenerPorIdConDetalles(int idPedido)
    {
        using var conn = _factory.CrearConexionAbierta();
        Pedido? pedido = null;

        using (var cmd = new MySqlCommand(@"
            SELECT p.id_pedido, p.fecha, p.hora, p.estado, p.total_pedido, p.id_cliente, p.id_usuario, p.user_resp,
                   CASE WHEN c.dni_cuit = '00000000' THEN 'Consumidor Final' ELSE CONCAT(c.apellido, ', ', c.nombre) END AS cliente_nombre,
                   c.dni_cuit,
                   u.nombre AS usuario_nombre,
                   ur.nombre AS user_resp_nombre,
                   comp.numero_comprobante
            FROM PEDIDO p
            JOIN CLIENTE c ON c.id_cliente = p.id_cliente
            JOIN USUARIO u ON u.id_usuario = p.id_usuario
            LEFT JOIN USUARIO ur ON ur.id_usuario = p.user_resp
            LEFT JOIN COMPROBANTE comp ON comp.id_pedido = p.id_pedido
            WHERE p.id_pedido = @id", conn))
        {
            cmd.Parameters.AddWithValue("@id", idPedido);
            using var rd = cmd.ExecuteReader();
            if (rd.Read()) pedido = MapPedidoHeader(rd);
        }

        if (pedido == null) return null;

        using (var cmdDet = new MySqlCommand(@"
            SELECT dp.id_detalle, dp.id_pedido, dp.id_producto, dp.cantidad, dp.precio_unitario_pedido, dp.subtotal,
                   IFNULL(pr.sku, '—') AS sku,
                   TRIM(CONCAT(
                       pr.marca, ' ', pr.nombre,
                       IF(pr.talle IS NOT NULL AND pr.talle <> '', CONCAT(' T.', pr.talle), ''),
                       IF(pr.color IS NOT NULL AND pr.color <> '', CONCAT(' (', pr.color, ')'), '')
                   )) AS prod_desc
            FROM DETALLE_PEDIDO dp
            JOIN PRODUCTO pr ON pr.id_producto = dp.id_producto
            WHERE dp.id_pedido = @id
            ORDER BY dp.id_detalle ASC", conn))
        {
            cmdDet.Parameters.AddWithValue("@id", idPedido);
            using var rd = cmdDet.ExecuteReader();
            while (rd.Read())
            {
                var d = new DetallePedido
                {
                    IdDetalle = rd.GetInt32("id_detalle"),
                    IdPedido = rd.GetInt32("id_pedido"),
                    IdProducto = rd.GetInt32("id_producto"),
                    Sku = rd.GetString("sku"),
                    ProductoDescripcion = rd.GetString("prod_desc"),
                    Cantidad = rd.GetInt32("cantidad"),
                    PrecioUnitarioPedido = rd.GetDecimal("precio_unitario_pedido")
                };
                d.SetSubtotalDesdeDb(rd.GetDecimal("subtotal"));
                pedido.Detalles.Add(d);
            }
        }

        return pedido;
    }

    public List<TipoPago> ListarTiposPago()
    {
        var lista = new List<TipoPago>();
        using var conn = _factory.CrearConexionAbierta();
        using var cmd = new MySqlCommand("SELECT id_tipo_pago, nombre_pago, recargo_porcentaje FROM TIPO_PAGO ORDER BY id_tipo_pago", conn);
        using var rd = cmd.ExecuteReader();
        while (rd.Read())
        {
            lista.Add(new TipoPago
            {
                IdTipoPago = rd.GetInt32("id_tipo_pago"),
                NombrePago = rd.GetString("nombre_pago"),
                RecargoPorcentaje = rd.GetDecimal("recargo_porcentaje")
            });
        }
        return lista;
    }

    public int CrearBorrador(Pedido pedido)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var tx = conn.BeginTransaction();
        try
        {
            using var cmdP = new MySqlCommand(@"
                INSERT INTO PEDIDO (fecha, hora, estado, total_pedido, id_cliente, id_usuario)
                VALUES (CURDATE(), CURTIME(), 'BORRADOR', @tot, @cid, @uid);
                SELECT LAST_INSERT_ID();", conn, tx);
            cmdP.Parameters.AddWithValue("@tot", pedido.TotalPedido);
            cmdP.Parameters.AddWithValue("@cid", pedido.IdCliente);
            cmdP.Parameters.AddWithValue("@uid", pedido.IdUsuario);
            cmdP.Parameters.AddWithValue("@ur", (object?)pedido.UserResp ?? pedido.IdUsuario);
            int idPedido = Convert.ToInt32(cmdP.ExecuteScalar());

            foreach (var d in pedido.Detalles)
            {
                using var cmdD = new MySqlCommand(@"
                    INSERT INTO DETALLE_PEDIDO (id_pedido, id_producto, cantidad, precio_unitario_pedido, subtotal)
                    VALUES (@pid, @prod, @cant, @pr, @sub)", conn, tx);
                cmdD.Parameters.AddWithValue("@pid", idPedido);
                cmdD.Parameters.AddWithValue("@prod", d.IdProducto);
                cmdD.Parameters.AddWithValue("@cant", d.Cantidad);
                cmdD.Parameters.AddWithValue("@pr", d.PrecioUnitarioPedido);
                cmdD.Parameters.AddWithValue("@sub", d.Subtotal);
                cmdD.ExecuteNonQuery();
            }

            tx.Commit();
            return idPedido;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public void ActualizarBorrador(Pedido pedido)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var tx = conn.BeginTransaction();
        try
        {
            using (var cmdLock = new MySqlCommand("SELECT estado FROM PEDIDO WHERE id_pedido = @id FOR UPDATE", conn, tx))
            {
                cmdLock.Parameters.AddWithValue("@id", pedido.IdPedido);
                var est = Convert.ToString(cmdLock.ExecuteScalar());
                if (est != nameof(EstadoPedido.BORRADOR))
                    throw new DomainException("Solo se pueden modificar pedidos en estado BORRADOR.");
            }

            using (var cmdUpd = new MySqlCommand(@"
                UPDATE PEDIDO SET id_cliente = @cid, id_usuario = @uid, user_resp = @ur, total_pedido = @tot WHERE id_pedido = @id", conn, tx))
            {
                cmdUpd.Parameters.AddWithValue("@cid", pedido.IdCliente);
                cmdUpd.Parameters.AddWithValue("@uid", pedido.IdUsuario);
                cmdUpd.Parameters.AddWithValue("@ur", (object?)pedido.UserResp ?? pedido.IdUsuario);
                cmdUpd.Parameters.AddWithValue("@tot", pedido.TotalPedido);
                cmdUpd.Parameters.AddWithValue("@id", pedido.IdPedido);
                cmdUpd.ExecuteNonQuery();
            }

            using (var cmdDel = new MySqlCommand("DELETE FROM DETALLE_PEDIDO WHERE id_pedido = @id", conn, tx))
            {
                cmdDel.Parameters.AddWithValue("@id", pedido.IdPedido);
                cmdDel.ExecuteNonQuery();
            }

            foreach (var d in pedido.Detalles)
            {
                using var cmdD = new MySqlCommand(@"
                    INSERT INTO DETALLE_PEDIDO (id_pedido, id_producto, cantidad, precio_unitario_pedido, subtotal)
                    VALUES (@pid, @prod, @cant, @pr, @sub)", conn, tx);
                cmdD.Parameters.AddWithValue("@pid", pedido.IdPedido);
                cmdD.Parameters.AddWithValue("@prod", d.IdProducto);
                cmdD.Parameters.AddWithValue("@cant", d.Cantidad);
                cmdD.Parameters.AddWithValue("@pr", d.PrecioUnitarioPedido);
                cmdD.Parameters.AddWithValue("@sub", d.Subtotal);
                cmdD.ExecuteNonQuery();
            }

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    // RN-05, RN-06: Transacción ACID + bloqueo pesimista FOR UPDATE permitiendo saldo de stock negativo
    public void ConfirmarConBloqueoPesimista(int idPedido)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var tx = conn.BeginTransaction();
        try
        {
            using (var cmdLock = new MySqlCommand("SELECT estado FROM PEDIDO WHERE id_pedido = @id FOR UPDATE", conn, tx))
            {
                cmdLock.Parameters.AddWithValue("@id", idPedido);
                var est = Convert.ToString(cmdLock.ExecuteScalar())
                    ?? throw new DomainException("El pedido no existe.");
                if (est != nameof(EstadoPedido.BORRADOR))
                    throw new DomainException($"Solo se pueden confirmar pedidos en estado BORRADOR (estado actual: {est}).");
            }

            var lineas = new List<(int IdProducto, int Cantidad)>();
            using (var cmdLines = new MySqlCommand(@"
                SELECT id_producto, SUM(cantidad) AS cant
                FROM DETALLE_PEDIDO
                WHERE id_pedido = @id
                GROUP BY id_producto
                ORDER BY id_producto ASC", conn, tx))
            {
                cmdLines.Parameters.AddWithValue("@id", idPedido);
                using var rd = cmdLines.ExecuteReader();
                while (rd.Read())
                    lineas.Add((rd.GetInt32("id_producto"), rd.GetInt32("cant")));
            }

            if (lineas.Count == 0)
                throw new DomainException("RN-04: El pedido no tiene ítems asociados para confirmar.");

            foreach (var (idProd, cantSolicitada) in lineas)
            {
                using (var cmdProd = new MySqlCommand(
                    "SELECT stock FROM PRODUCTO WHERE id_producto = @pid FOR UPDATE", conn, tx))
                {
                    cmdProd.Parameters.AddWithValue("@pid", idProd);
                    var res = cmdProd.ExecuteScalar();
                    if (res == null || res == DBNull.Value)
                        throw new DomainException($"Producto #{idProd} no encontrado.");
                }

                using var cmdDesc = new MySqlCommand(
                    "UPDATE PRODUCTO SET stock = stock - @cant WHERE id_producto = @pid", conn, tx);
                cmdDesc.Parameters.AddWithValue("@cant", cantSolicitada);
                cmdDesc.Parameters.AddWithValue("@pid", idProd);
                cmdDesc.ExecuteNonQuery();
            }

            using (var cmdEst = new MySqlCommand(@"
                UPDATE PEDIDO
                SET estado = 'CONFIRMADO', fecha = CURDATE(), hora = CURTIME()
                WHERE id_pedido = @id", conn, tx))
            {
                cmdEst.Parameters.AddWithValue("@id", idPedido);
                cmdEst.ExecuteNonQuery();
            }

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public Comprobante RegistrarPagoTotalAtomico(
        int idPedido,
        TipoComprobante tipoComprobante,
        List<(int IdTipoPago, decimal Monto)> pagos)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var tx = conn.BeginTransaction();
        try
        {
            decimal totalPedido;
            using (var cmdLock = new MySqlCommand(
                "SELECT estado, total_pedido FROM PEDIDO WHERE id_pedido = @id FOR UPDATE", conn, tx))
            {
                cmdLock.Parameters.AddWithValue("@id", idPedido);
                using var rd = cmdLock.ExecuteReader();
                if (!rd.Read())
                    throw new DomainException("El pedido no existe.");
                var estado = rd.GetString("estado");
                if (estado != nameof(EstadoPedido.CONFIRMADO))
                    throw new DomainException($"Solo se pueden cobrar pedidos en estado CONFIRMADO (actual: {estado}).");
                totalPedido = rd.GetDecimal("total_pedido");
            }

            decimal totalFinalCobrado = Math.Round(pagos.Sum(p => p.Monto), 2);
            if (totalFinalCobrado <= 0)
                throw new DomainException("El total final cobrado debe ser mayor a cero.");

            using (var cmdUpd = new MySqlCommand("UPDATE PEDIDO SET estado = 'PAGADO', total_pedido = @tot WHERE id_pedido = @id", conn, tx))
            {
                cmdUpd.Parameters.AddWithValue("@tot", totalFinalCobrado);
                cmdUpd.Parameters.AddWithValue("@id", idPedido);
                cmdUpd.ExecuteNonQuery();
            }

            var comp = InsertarComprobanteYPagosEnTx(conn, tx, idPedido, tipoComprobante, pagos);
            tx.Commit();
            return comp;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    // Venta Minorista Rápida: Bloqueo pesimista FOR UPDATE permitiendo stock negativo + PEDIDO PAGADO + COMPROBANTE + DETALLE_PAGO
    public Comprobante RegistrarVentaMinoristaAtomica(
        Pedido pedido,
        TipoComprobante tipoComprobante,
        List<(int IdTipoPago, decimal Monto)> pagos)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var tx = conn.BeginTransaction();
        try
        {
            foreach (var det in pedido.Detalles.OrderBy(d => d.IdProducto))
            {
                using (var cmdProd = new MySqlCommand(
                    "SELECT stock FROM PRODUCTO WHERE id_producto = @pid FOR UPDATE", conn, tx))
                {
                    cmdProd.Parameters.AddWithValue("@pid", det.IdProducto);
                    var res = cmdProd.ExecuteScalar();
                    if (res == null || res == DBNull.Value)
                        throw new DomainException($"Producto #{det.IdProducto} no encontrado.");
                }

                using var cmdDesc = new MySqlCommand(
                    "UPDATE PRODUCTO SET stock = stock - @cant WHERE id_producto = @pid", conn, tx);
                cmdDesc.Parameters.AddWithValue("@cant", det.Cantidad);
                cmdDesc.Parameters.AddWithValue("@pid", det.IdProducto);
                cmdDesc.ExecuteNonQuery();
            }

            int idPedido;
            using (var cmdP = new MySqlCommand(@"
                INSERT INTO PEDIDO (fecha, hora, estado, total_pedido, id_cliente, id_usuario)
                VALUES (CURDATE(), CURTIME(), 'PAGADO', @tot, @cid, @uid);
                SELECT LAST_INSERT_ID();", conn, tx))
            {
                cmdP.Parameters.AddWithValue("@tot", pedido.TotalPedido);
                cmdP.Parameters.AddWithValue("@cid", pedido.IdCliente);
                cmdP.Parameters.AddWithValue("@uid", pedido.IdUsuario);
            cmdP.Parameters.AddWithValue("@ur", (object?)pedido.UserResp ?? pedido.IdUsuario);
                idPedido = Convert.ToInt32(cmdP.ExecuteScalar());
            }

            foreach (var det in pedido.Detalles)
            {
                using var cmdD = new MySqlCommand(@"
                    INSERT INTO DETALLE_PEDIDO (id_pedido, id_producto, cantidad, precio_unitario_pedido, subtotal)
                    VALUES (@pid, @prod, @cant, @pr, @sub)", conn, tx);
                cmdD.Parameters.AddWithValue("@pid", idPedido);
                cmdD.Parameters.AddWithValue("@prod", det.IdProducto);
                cmdD.Parameters.AddWithValue("@cant", det.Cantidad);
                cmdD.Parameters.AddWithValue("@pr", det.PrecioUnitarioPedido);
                cmdD.Parameters.AddWithValue("@sub", det.Subtotal);
                cmdD.ExecuteNonQuery();
            }

            var comp = InsertarComprobanteYPagosEnTx(conn, tx, idPedido, tipoComprobante, pagos);
            tx.Commit();
            return comp;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public void CancelarBorrador(int idPedido)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var tx = conn.BeginTransaction();
        try
        {
            using (var cmdLock = new MySqlCommand("SELECT estado FROM PEDIDO WHERE id_pedido = @id FOR UPDATE", conn, tx))
            {
                cmdLock.Parameters.AddWithValue("@id", idPedido);
                var est = Convert.ToString(cmdLock.ExecuteScalar());
                if (est != nameof(EstadoPedido.BORRADOR))
                    throw new DomainException("El pedido ya no se encuentra en estado BORRADOR.");
            }

            using (var cmdUpd = new MySqlCommand("UPDATE PEDIDO SET estado = 'CANCELADO' WHERE id_pedido = @id", conn, tx))
            {
                cmdUpd.Parameters.AddWithValue("@id", idPedido);
                cmdUpd.ExecuteNonQuery();
            }

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public void CancelarConfirmadoRestituyendoStock(int idPedido)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var tx = conn.BeginTransaction();
        try
        {
            using (var cmdLock = new MySqlCommand("SELECT estado FROM PEDIDO WHERE id_pedido = @id FOR UPDATE", conn, tx))
            {
                cmdLock.Parameters.AddWithValue("@id", idPedido);
                var est = Convert.ToString(cmdLock.ExecuteScalar());
                if (est != nameof(EstadoPedido.CONFIRMADO))
                    throw new DomainException("El pedido ya no se encuentra en estado CONFIRMADO.");
            }

            RestituirStockEnTransaccion(conn, tx, idPedido);

            using (var cmdUpd = new MySqlCommand("UPDATE PEDIDO SET estado = 'CANCELADO' WHERE id_pedido = @id", conn, tx))
            {
                cmdUpd.Parameters.AddWithValue("@id", idPedido);
                cmdUpd.ExecuteNonQuery();
            }

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public void CancelarPagadoConDevolucion(int idPedido)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var tx = conn.BeginTransaction();
        try
        {
            using (var cmdLock = new MySqlCommand("SELECT estado FROM PEDIDO WHERE id_pedido = @id FOR UPDATE", conn, tx))
            {
                cmdLock.Parameters.AddWithValue("@id", idPedido);
                var est = Convert.ToString(cmdLock.ExecuteScalar());
                if (est != nameof(EstadoPedido.PAGADO))
                    throw new DomainException("El pedido ya no se encuentra en estado PAGADO.");
            }

            int idComprobante;
            using (var cmdComp = new MySqlCommand("SELECT id_comprobante FROM COMPROBANTE WHERE id_pedido = @id FOR UPDATE", conn, tx))
            {
                cmdComp.Parameters.AddWithValue("@id", idPedido);
                var res = cmdComp.ExecuteScalar();
                if (res == null || res == DBNull.Value)
                    throw new DomainException("No se encontró el comprobante de respaldo financiero del pedido pagado.");
                idComprobante = Convert.ToInt32(res);
            }

            var pagosOriginales = new List<(int IdTipoPago, decimal Monto)>();
            using (var cmdPagos = new MySqlCommand(@"
                SELECT id_tipo_pago, monto
                FROM DETALLE_PAGO
                WHERE id_comprobante = @cid AND tipo_movimiento = 'PAGO'", conn, tx))
            {
                cmdPagos.Parameters.AddWithValue("@cid", idComprobante);
                using var rd = cmdPagos.ExecuteReader();
                while (rd.Read())
                    pagosOriginales.Add((rd.GetInt32("id_tipo_pago"), rd.GetDecimal("monto")));
            }

            foreach (var (idTipoPago, monto) in pagosOriginales)
            {
                using var cmdDev = new MySqlCommand(@"
                    INSERT INTO DETALLE_PAGO (id_comprobante, id_tipo_pago, tipo_movimiento, monto, fecha_pago)
                    VALUES (@cid, @tp, 'DEVOLUCION', @m, NOW())", conn, tx);
                cmdDev.Parameters.AddWithValue("@cid", idComprobante);
                cmdDev.Parameters.AddWithValue("@tp", idTipoPago);
                cmdDev.Parameters.AddWithValue("@m", monto);
                cmdDev.ExecuteNonQuery();
            }

            RestituirStockEnTransaccion(conn, tx, idPedido);

            using (var cmdUpd = new MySqlCommand("UPDATE PEDIDO SET estado = 'CANCELADO' WHERE id_pedido = @id", conn, tx))
            {
                cmdUpd.Parameters.AddWithValue("@id", idPedido);
                cmdUpd.ExecuteNonQuery();
            }

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    // RNF-05: Permite borrar del historial un pedido CANCELADO únicamente si NO tiene devolución ni comprobante/pagos
    public void EliminarCanceladoSinDevolucion(int idPedido)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var tx = conn.BeginTransaction();
        try
        {
            using (var cmdLock = new MySqlCommand("SELECT estado FROM PEDIDO WHERE id_pedido = @id FOR UPDATE", conn, tx))
            {
                cmdLock.Parameters.AddWithValue("@id", idPedido);
                var est = Convert.ToString(cmdLock.ExecuteScalar())
                    ?? throw new DomainException("El pedido seleccionado no existe.");
                if (est != nameof(EstadoPedido.CANCELADO))
                    throw new DomainException("Solo se pueden eliminar pedidos que se encuentren en estado CANCELADO.");
            }

            // Verificar que NO exista ningún comprobante ni movimiento financiero / devolución asociado
            using (var cmdCheckFin = new MySqlCommand(@"
                SELECT
                    (SELECT COUNT(*) FROM COMPROBANTE WHERE id_pedido = @id) +
                    (SELECT COUNT(*) FROM DETALLE_PAGO dp
                     JOIN COMPROBANTE c ON c.id_comprobante = dp.id_comprobante
                     WHERE c.id_pedido = @id)", conn, tx))
            {
                cmdCheckFin.Parameters.AddWithValue("@id", idPedido);
                if (Convert.ToInt32(cmdCheckFin.ExecuteScalar()) > 0)
                    throw new DomainException("No se puede eliminar este pedido porque posee comprobante y/o devolución registrada. Por trazabilidad financiera (RNF-05), solo se pueden eliminar cancelaciones sin devolución.");
            }

            using (var cmdDelDet = new MySqlCommand("DELETE FROM DETALLE_PEDIDO WHERE id_pedido = @id", conn, tx))
            {
                cmdDelDet.Parameters.AddWithValue("@id", idPedido);
                cmdDelDet.ExecuteNonQuery();
            }

            using (var cmdDelPed = new MySqlCommand("DELETE FROM PEDIDO WHERE id_pedido = @id", conn, tx))
            {
                cmdDelPed.Parameters.AddWithValue("@id", idPedido);
                cmdDelPed.ExecuteNonQuery();
            }

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    private static Comprobante InsertarComprobanteYPagosEnTx(
        MySqlConnection conn,
        MySqlTransaction tx,
        int idPedido,
        TipoComprobante tipoComprobante,
        List<(int IdTipoPago, decimal Monto)> pagos)
    {
        int nextNum;
        using (var cmdSeq = new MySqlCommand("SELECT IFNULL(MAX(id_comprobante), 0) + 1 FROM COMPROBANTE FOR UPDATE", conn, tx))
        {
            nextNum = Convert.ToInt32(cmdSeq.ExecuteScalar());
        }

        string numeroCorrelativo = $"0001-{nextNum:D8}";
        int idComprobante;
        using (var cmdComp = new MySqlCommand(@"
            INSERT INTO COMPROBANTE (numero_comprobante, tipo_comprobante, fecha_emision, id_pedido)
            VALUES (@num, @tipo, NOW(), @pid);
            SELECT LAST_INSERT_ID();", conn, tx))
        {
            cmdComp.Parameters.AddWithValue("@num", numeroCorrelativo);
            cmdComp.Parameters.AddWithValue("@tipo", tipoComprobante.ToString());
            cmdComp.Parameters.AddWithValue("@pid", idPedido);
            idComprobante = Convert.ToInt32(cmdComp.ExecuteScalar());
        }

        foreach (var (idTipoPago, monto) in pagos)
        {
            using var cmdPago = new MySqlCommand(@"
                INSERT INTO DETALLE_PAGO (id_comprobante, id_tipo_pago, tipo_movimiento, monto, fecha_pago)
                VALUES (@cid, @tp, 'PAGO', @m, NOW())", conn, tx);
            cmdPago.Parameters.AddWithValue("@cid", idComprobante);
            cmdPago.Parameters.AddWithValue("@tp", idTipoPago);
            cmdPago.Parameters.AddWithValue("@m", monto);
            cmdPago.ExecuteNonQuery();
        }

        return new Comprobante
        {
            IdComprobante = idComprobante,
            NumeroComprobante = numeroCorrelativo,
            TipoComprobante = tipoComprobante,
            FechaEmision = DateTime.Now,
            IdPedido = idPedido
        };
    }

    private static void RestituirStockEnTransaccion(MySqlConnection conn, MySqlTransaction tx, int idPedido)
    {
        var lineas = new List<(int IdProducto, int Cantidad)>();
        using (var cmd = new MySqlCommand(@"
            SELECT id_producto, SUM(cantidad) AS cant
            FROM DETALLE_PEDIDO
            WHERE id_pedido = @id
            GROUP BY id_producto
            ORDER BY id_producto ASC", conn, tx))
        {
            cmd.Parameters.AddWithValue("@id", idPedido);
            using var rd = cmd.ExecuteReader();
            while (rd.Read())
                lineas.Add((rd.GetInt32("id_producto"), rd.GetInt32("cant")));
        }

        foreach (var (idProd, cant) in lineas)
        {
            using (var cmdLock = new MySqlCommand("SELECT stock FROM PRODUCTO WHERE id_producto = @pid FOR UPDATE", conn, tx))
            {
                cmdLock.Parameters.AddWithValue("@pid", idProd);
                cmdLock.ExecuteScalar();
            }

            using var cmdAdd = new MySqlCommand("UPDATE PRODUCTO SET stock = stock + @cant WHERE id_producto = @pid", conn, tx);
            cmdAdd.Parameters.AddWithValue("@cant", cant);
            cmdAdd.Parameters.AddWithValue("@pid", idProd);
            cmdAdd.ExecuteNonQuery();
        }
    }

    private static Pedido MapPedidoHeader(MySqlDataReader rd)
    {
        var p = new Pedido
        {
            IdPedido = rd.GetInt32("id_pedido"),
            Fecha = rd.GetDateTime("fecha"),
            Hora = rd.GetTimeSpan("hora"),
            Estado = Enum.Parse<EstadoPedido>(rd.GetString("estado"), ignoreCase: true),
            IdCliente = rd.GetInt32("id_cliente"),
            ClienteNombre = rd.GetString("cliente_nombre"),
            ClienteDniCuit = rd.GetString("dni_cuit"),
            IdUsuario = rd.GetInt32("id_usuario"),
            UsuarioNombre = rd.GetString("usuario_nombre"),
            UserResp = rd.IsDBNull(rd.GetOrdinal("user_resp")) ? null : rd.GetInt32("user_resp"),
            UserRespNombre = rd.IsDBNull(rd.GetOrdinal("user_resp_nombre")) ? null : rd.GetString("user_resp_nombre"),
            NumeroComprobante = rd.IsDBNull(rd.GetOrdinal("numero_comprobante")) ? null : rd.GetString("numero_comprobante")
        };
        p.TieneComprobante = !string.IsNullOrEmpty(p.NumeroComprobante);
        p.SetTotalDesdeDb(rd.GetDecimal("total_pedido"));
        return p;
    }
}
