using FlowZapas.Application.Interfaces;
using FlowZapas.Domain.Entities;
using FlowZapas.Infrastructure.Config;
using MySqlConnector;

namespace FlowZapas.Infrastructure.Repositories;

public class CompraRepository : ICompraRepository
{
    private readonly MySqlConnectionFactory _factory;

    public CompraRepository(MySqlConnectionFactory factory) => _factory = factory;

    public List<Compra> Listar(DateTime? desde = null, DateTime? hasta = null)
    {
        var lista = new List<Compra>();
        using var conn = _factory.CrearConexionAbierta();
        var sql = @"
            SELECT c.id_compra, c.fecha, c.numero_remito, c.total, c.id_usuario, c.user_resp, c.id_proveedor,
                   u.nombre AS usuario_nombre, ur.nombre AS user_resp_nombre, p.razon_social AS proveedor_nombre
            FROM COMPRA c
            JOIN USUARIO u ON u.id_usuario = c.id_usuario
            LEFT JOIN USUARIO ur ON ur.id_usuario = c.user_resp
            JOIN PROVEEDOR p ON p.id_proveedor = c.id_proveedor
            WHERE 1=1";
        if (desde.HasValue) sql += " AND DATE(c.fecha) >= @desde";
        if (hasta.HasValue) sql += " AND DATE(c.fecha) <= @hasta";
        sql += " ORDER BY c.fecha DESC, c.id_compra DESC";

        using var cmd = new MySqlCommand(sql, conn);
        if (desde.HasValue) cmd.Parameters.AddWithValue("@desde", desde.Value.Date);
        if (hasta.HasValue) cmd.Parameters.AddWithValue("@hasta", hasta.Value.Date);

        using var rd = cmd.ExecuteReader();
        while (rd.Read())
        {
            var c = new Compra
            {
                IdCompra = rd.GetInt32("id_compra"),
                Fecha = rd.GetDateTime("fecha"),
                NumeroRemito = rd.GetString("numero_remito"),
                IdUsuario = rd.GetInt32("id_usuario"),
                UsuarioNombre = rd.GetString("usuario_nombre"),
                UserResp = rd.IsDBNull(rd.GetOrdinal("user_resp")) ? null : rd.GetInt32("user_resp"),
                UserRespNombre = rd.IsDBNull(rd.GetOrdinal("user_resp_nombre")) ? null : rd.GetString("user_resp_nombre"),
                IdProveedor = rd.GetInt32("id_proveedor"),
                ProveedorRazonSocial = rd.GetString("proveedor_nombre")
            };
            c.SetTotalDesdeDb(rd.GetDecimal("total"));
            lista.Add(c);
        }
        return lista;
    }

    public Compra? ObtenerPorIdConDetalles(int idCompra)
    {
        using var conn = _factory.CrearConexionAbierta();
        Compra? compra = null;

        using (var cmd = new MySqlCommand(@"
            SELECT c.id_compra, c.fecha, c.numero_remito, c.total, c.id_usuario, c.user_resp, c.id_proveedor,
                   u.nombre AS usuario_nombre, ur.nombre AS user_resp_nombre, p.razon_social AS proveedor_nombre
            FROM COMPRA c
            JOIN USUARIO u ON u.id_usuario = c.id_usuario
            LEFT JOIN USUARIO ur ON ur.id_usuario = c.user_resp
            JOIN PROVEEDOR p ON p.id_proveedor = c.id_proveedor
            WHERE c.id_compra = @id", conn))
        {
            cmd.Parameters.AddWithValue("@id", idCompra);
            using var rd = cmd.ExecuteReader();
            if (rd.Read())
            {
                compra = new Compra
                {
                    IdCompra = rd.GetInt32("id_compra"),
                    Fecha = rd.GetDateTime("fecha"),
                    NumeroRemito = rd.GetString("numero_remito"),
                    IdUsuario = rd.GetInt32("id_usuario"),
                    UsuarioNombre = rd.GetString("usuario_nombre"),
                    UserResp = rd.IsDBNull(rd.GetOrdinal("user_resp")) ? null : rd.GetInt32("user_resp"),
                    UserRespNombre = rd.IsDBNull(rd.GetOrdinal("user_resp_nombre")) ? null : rd.GetString("user_resp_nombre"),
                    IdProveedor = rd.GetInt32("id_proveedor"),
                    ProveedorRazonSocial = rd.GetString("proveedor_nombre")
                };
                compra.SetTotalDesdeDb(rd.GetDecimal("total"));
            }
        }

        if (compra == null) return null;

        using (var cmdDet = new MySqlCommand(@"
            SELECT dc.id_detalle_compra, dc.id_compra, dc.id_producto, dc.cantidad, dc.costo_unitario, dc.subtotal,
                   IFNULL(pr.sku, '—') AS sku,
                   TRIM(CONCAT(
                       pr.marca, ' ', pr.nombre,
                       IF(pr.talle IS NOT NULL AND pr.talle <> '', CONCAT(' T.', pr.talle), ''),
                       IF(pr.color IS NOT NULL AND pr.color <> '', CONCAT(' (', pr.color, ')'), '')
                   )) AS prod_desc
            FROM DETALLE_COMPRA dc
            JOIN PRODUCTO pr ON pr.id_producto = dc.id_producto
            WHERE dc.id_compra = @id
            ORDER BY dc.id_detalle_compra ASC", conn))
        {
            cmdDet.Parameters.AddWithValue("@id", idCompra);
            using var rd = cmdDet.ExecuteReader();
            while (rd.Read())
            {
                var d = new DetalleCompra
                {
                    IdDetalleCompra = rd.GetInt32("id_detalle_compra"),
                    IdCompra = rd.GetInt32("id_compra"),
                    IdProducto = rd.GetInt32("id_producto"),
                    Sku = rd.GetString("sku"),
                    ProductoDescripcion = rd.GetString("prod_desc"),
                    Cantidad = rd.GetInt32("cantidad"),
                    CostoUnitario = rd.GetDecimal("costo_unitario")
                };
                d.SetSubtotalDesdeDb(rd.GetDecimal("subtotal"));
                compra.Detalles.Add(d);
            }
        }

        return compra;
    }

    public int RegistrarCompraAtomica(Compra compra)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var tx = conn.BeginTransaction();
        try
        {
            using var cmdC = new MySqlCommand(@"
                INSERT INTO COMPRA (fecha, numero_remito, total, id_usuario, user_resp, id_proveedor)
                VALUES (NOW(), @rem, @tot, @uid, @ur, @pid);
                SELECT LAST_INSERT_ID();", conn, tx);
            cmdC.Parameters.AddWithValue("@rem", compra.NumeroRemito);
            cmdC.Parameters.AddWithValue("@tot", compra.Total);
            cmdC.Parameters.AddWithValue("@uid", compra.IdUsuario);
            cmdC.Parameters.AddWithValue("@ur", (object?)compra.UserResp ?? compra.IdUsuario);
            cmdC.Parameters.AddWithValue("@pid", compra.IdProveedor);
            int idCompra = Convert.ToInt32(cmdC.ExecuteScalar());

            foreach (var det in compra.Detalles.OrderBy(d => d.IdProducto))
            {
                using (var cmdLock = new MySqlCommand(
                    "SELECT stock FROM PRODUCTO WHERE id_producto = @prod FOR UPDATE", conn, tx))
                {
                    cmdLock.Parameters.AddWithValue("@prod", det.IdProducto);
                    cmdLock.ExecuteScalar();
                }

                using (var cmdDet = new MySqlCommand(@"
                    INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
                    VALUES (@cid, @prod, @cant, @costo, @sub)", conn, tx))
                {
                    cmdDet.Parameters.AddWithValue("@cid", idCompra);
                    cmdDet.Parameters.AddWithValue("@prod", det.IdProducto);
                    cmdDet.Parameters.AddWithValue("@cant", det.Cantidad);
                    cmdDet.Parameters.AddWithValue("@costo", det.CostoUnitario);
                    cmdDet.Parameters.AddWithValue("@sub", det.Subtotal);
                    cmdDet.ExecuteNonQuery();
                }

                using (var cmdStock = new MySqlCommand(@"
                    UPDATE PRODUCTO SET stock = stock + @cant WHERE id_producto = @prod", conn, tx))
                {
                    cmdStock.Parameters.AddWithValue("@cant", det.Cantidad);
                    cmdStock.Parameters.AddWithValue("@prod", det.IdProducto);
                    cmdStock.ExecuteNonQuery();
                }
            }

            tx.Commit();
            return idCompra;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }
}
