using FlowZapas.Application.Interfaces;
using FlowZapas.Domain.Entities;
using FlowZapas.Domain.Exceptions;
using FlowZapas.Infrastructure.Config;
using MySqlConnector;

namespace FlowZapas.Infrastructure.Repositories;

public class ProductoRepository : IProductoRepository
{
    private readonly MySqlConnectionFactory _factory;

    public ProductoRepository(MySqlConnectionFactory factory) => _factory = factory;

    private const string SelectBase = @"
        SELECT p.id_producto, p.sku, p.nombre, p.marca, p.talle, p.color, p.stock, p.precio_actual,
               p.activo, p.fecha_alta, p.user_resp, u.nombre AS user_resp_nombre
        FROM PRODUCTO p
        LEFT JOIN USUARIO u ON u.id_usuario = p.user_resp";

    public List<Producto> Listar(string? filtro = null, bool soloActivos = false)
    {
        var lista = new List<Producto>();
        using var conn = _factory.CrearConexionAbierta();
        var sql = SelectBase + " WHERE 1=1";
        if (soloActivos) sql += " AND p.activo = 1";
        if (!string.IsNullOrWhiteSpace(filtro))
            sql += " AND (IFNULL(p.sku,'') LIKE @f OR p.nombre LIKE @f OR p.marca LIKE @f OR IFNULL(p.color,'') LIKE @f OR IFNULL(p.talle,'') LIKE @f)";
        sql += " ORDER BY p.activo DESC, p.marca, p.nombre, IFNULL(p.talle,'')";

        using var cmd = new MySqlCommand(sql, conn);
        if (!string.IsNullOrWhiteSpace(filtro))
            cmd.Parameters.AddWithValue("@f", $"%{filtro.Trim()}%");

        using var rd = cmd.ExecuteReader();
        while (rd.Read()) lista.Add(MapProducto(rd));
        return lista;
    }

    public Producto? ObtenerPorId(int idProducto)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var cmd = new MySqlCommand(SelectBase + " WHERE p.id_producto = @id", conn);
        cmd.Parameters.AddWithValue("@id", idProducto);
        using var rd = cmd.ExecuteReader();
        return rd.Read() ? MapProducto(rd) : null;
    }

    public bool ExisteSku(string sku, int? excluirId = null)
    {
        using var conn = _factory.CrearConexionAbierta();
        var sql = "SELECT COUNT(*) FROM PRODUCTO WHERE sku = @s" + (excluirId.HasValue ? " AND id_producto <> @id" : "");
        using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@s", sku);
        if (excluirId.HasValue) cmd.Parameters.AddWithValue("@id", excluirId.Value);
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    public bool TieneMovimientos(int idProducto)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var cmd = new MySqlCommand(@"
            SELECT
                (SELECT COUNT(*) FROM DETALLE_COMPRA WHERE id_producto = @id) +
                (SELECT COUNT(*) FROM DETALLE_PEDIDO WHERE id_producto = @id)", conn);
        cmd.Parameters.AddWithValue("@id", idProducto);
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    public int CrearConPrecioInicial(Producto p)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var tx = conn.BeginTransaction();
        try
        {
            using var cmd = new MySqlCommand(@"
                INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
                VALUES (@sku, @n, @m, @t, @c, @st, @pr, 1, NOW(), @ur);
                SELECT LAST_INSERT_ID();", conn, tx);
            cmd.Parameters.AddWithValue("@sku", (object?)p.Sku ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@n", p.Nombre);
            cmd.Parameters.AddWithValue("@m", p.Marca);
            cmd.Parameters.AddWithValue("@t", (object?)p.Talle ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@c", (object?)p.Color ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@st", p.Stock);
            cmd.Parameters.AddWithValue("@pr", p.PrecioActual);
            cmd.Parameters.AddWithValue("@ur", (object?)p.UserResp ?? DBNull.Value);
            int idNuevo = Convert.ToInt32(cmd.ExecuteScalar());

            using var cmdH = new MySqlCommand(@"
                INSERT INTO PRODUCTO_H (id_producto, precio_historico, fecha_desde, fecha_hasta)
                VALUES (@id, @pr, NOW(), NULL)", conn, tx);
            cmdH.Parameters.AddWithValue("@id", idNuevo);
            cmdH.Parameters.AddWithValue("@pr", p.PrecioActual);
            cmdH.ExecuteNonQuery();

            tx.Commit();
            return idNuevo;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public void ActualizarDatosDescriptivos(Producto p)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var cmd = new MySqlCommand(@"
            UPDATE PRODUCTO SET sku = @sku, nombre = @n, marca = @m, talle = @t, color = @c
            WHERE id_producto = @id", conn);
        cmd.Parameters.AddWithValue("@sku", (object?)p.Sku ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@n", p.Nombre);
        cmd.Parameters.AddWithValue("@m", p.Marca);
        cmd.Parameters.AddWithValue("@t", (object?)p.Talle ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@c", (object?)p.Color ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@id", p.IdProducto);
        cmd.ExecuteNonQuery();
    }

    public void ActualizarProductoConPrecio(Producto p, bool actualizarPrecio)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var tx = conn.BeginTransaction();
        try
        {
            using (var cmdLock = new MySqlCommand("SELECT id_producto FROM PRODUCTO WHERE id_producto = @id FOR UPDATE", conn, tx))
            {
                cmdLock.Parameters.AddWithValue("@id", p.IdProducto);
                var exists = cmdLock.ExecuteScalar();
                if (exists == null || exists == DBNull.Value)
                    throw new DomainException("El producto ya no existe.");
            }

            if (actualizarPrecio)
            {
                using (var cmdClose = new MySqlCommand(
                    "UPDATE PRODUCTO_H SET fecha_hasta = NOW() WHERE id_producto = @id AND fecha_hasta IS NULL", conn, tx))
                {
                    cmdClose.Parameters.AddWithValue("@id", p.IdProducto);
                    cmdClose.ExecuteNonQuery();
                }

                using (var cmdNew = new MySqlCommand(
                    "INSERT INTO PRODUCTO_H (id_producto, precio_historico, fecha_desde, fecha_hasta) VALUES (@id, @pr, NOW(), NULL)", conn, tx))
                {
                    cmdNew.Parameters.AddWithValue("@id", p.IdProducto);
                    cmdNew.Parameters.AddWithValue("@pr", p.PrecioActual);
                    cmdNew.ExecuteNonQuery();
                }

                using (var cmdUpd = new MySqlCommand(@"
                    UPDATE PRODUCTO
                    SET sku = @sku, nombre = @n, marca = @m, talle = @t, color = @c, precio_actual = @pr
                    WHERE id_producto = @id", conn, tx))
                {
                    cmdUpd.Parameters.AddWithValue("@sku", (object?)p.Sku ?? DBNull.Value);
                    cmdUpd.Parameters.AddWithValue("@n", p.Nombre);
                    cmdUpd.Parameters.AddWithValue("@m", p.Marca);
                    cmdUpd.Parameters.AddWithValue("@t", (object?)p.Talle ?? DBNull.Value);
                    cmdUpd.Parameters.AddWithValue("@c", (object?)p.Color ?? DBNull.Value);
                    cmdUpd.Parameters.AddWithValue("@pr", p.PrecioActual);
                    cmdUpd.Parameters.AddWithValue("@id", p.IdProducto);
                    cmdUpd.ExecuteNonQuery();
                }
            }
            else
            {
                using (var cmdUpd = new MySqlCommand(@"
                    UPDATE PRODUCTO
                    SET sku = @sku, nombre = @n, marca = @m, talle = @t, color = @c
                    WHERE id_producto = @id", conn, tx))
                {
                    cmdUpd.Parameters.AddWithValue("@sku", (object?)p.Sku ?? DBNull.Value);
                    cmdUpd.Parameters.AddWithValue("@n", p.Nombre);
                    cmdUpd.Parameters.AddWithValue("@m", p.Marca);
                    cmdUpd.Parameters.AddWithValue("@t", (object?)p.Talle ?? DBNull.Value);
                    cmdUpd.Parameters.AddWithValue("@c", (object?)p.Color ?? DBNull.Value);
                    cmdUpd.Parameters.AddWithValue("@id", p.IdProducto);
                    cmdUpd.ExecuteNonQuery();
                }
            }

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public void ActualizarPrecioConHistorial(int idProducto, decimal nuevoPrecio)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var tx = conn.BeginTransaction();
        try
        {
            using (var cmdLock = new MySqlCommand("SELECT id_producto FROM PRODUCTO WHERE id_producto = @id FOR UPDATE", conn, tx))
            {
                cmdLock.Parameters.AddWithValue("@id", idProducto);
                cmdLock.ExecuteScalar();
            }

            using (var cmdClose = new MySqlCommand(
                "UPDATE PRODUCTO_H SET fecha_hasta = NOW() WHERE id_producto = @id AND fecha_hasta IS NULL", conn, tx))
            {
                cmdClose.Parameters.AddWithValue("@id", idProducto);
                cmdClose.ExecuteNonQuery();
            }

            using (var cmdNew = new MySqlCommand(
                "INSERT INTO PRODUCTO_H (id_producto, precio_historico, fecha_desde, fecha_hasta) VALUES (@id, @pr, NOW(), NULL)", conn, tx))
            {
                cmdNew.Parameters.AddWithValue("@id", idProducto);
                cmdNew.Parameters.AddWithValue("@pr", nuevoPrecio);
                cmdNew.ExecuteNonQuery();
            }

            using (var cmdUpd = new MySqlCommand("UPDATE PRODUCTO SET precio_actual = @pr WHERE id_producto = @id", conn, tx))
            {
                cmdUpd.Parameters.AddWithValue("@pr", nuevoPrecio);
                cmdUpd.Parameters.AddWithValue("@id", idProducto);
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

    public void CambiarEstadoActivo(int idProducto, bool activo)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var cmd = new MySqlCommand("UPDATE PRODUCTO SET activo = @a WHERE id_producto = @id", conn);
        cmd.Parameters.AddWithValue("@a", activo ? 1 : 0);
        cmd.Parameters.AddWithValue("@id", idProducto);
        cmd.ExecuteNonQuery();
    }

    public void EliminarSinMovimientos(int idProducto)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var tx = conn.BeginTransaction();
        try
        {
            using (var cmdLock = new MySqlCommand("SELECT id_producto FROM PRODUCTO WHERE id_producto = @id FOR UPDATE", conn, tx))
            {
                cmdLock.Parameters.AddWithValue("@id", idProducto);
                var exists = cmdLock.ExecuteScalar();
                if (exists == null || exists == DBNull.Value)
                    throw new DomainException("El producto ya no existe.");
            }

            using (var cmdCheck = new MySqlCommand(@"
                SELECT
                    (SELECT COUNT(*) FROM DETALLE_COMPRA WHERE id_producto = @id) +
                    (SELECT COUNT(*) FROM DETALLE_PEDIDO WHERE id_producto = @id)", conn, tx))
            {
                cmdCheck.Parameters.AddWithValue("@id", idProducto);
                if (Convert.ToInt32(cmdCheck.ExecuteScalar()) > 0)
                    throw new DomainException("No se puede borrar físicamente este producto porque posee historial. Use baja lógica.");
            }

            using (var cmdDelH = new MySqlCommand("DELETE FROM PRODUCTO_H WHERE id_producto = @id", conn, tx))
            {
                cmdDelH.Parameters.AddWithValue("@id", idProducto);
                cmdDelH.ExecuteNonQuery();
            }

            using (var cmdDelP = new MySqlCommand("DELETE FROM PRODUCTO WHERE id_producto = @id", conn, tx))
            {
                cmdDelP.Parameters.AddWithValue("@id", idProducto);
                cmdDelP.ExecuteNonQuery();
            }

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public List<ProductoH> ListarHistorialPrecios(int idProducto)
    {
        var lista = new List<ProductoH>();
        using var conn = _factory.CrearConexionAbierta();
        using var cmd = new MySqlCommand(@"
            SELECT id_producto_h, id_producto, precio_historico, fecha_desde, fecha_hasta
            FROM PRODUCTO_H
            WHERE id_producto = @id
            ORDER BY fecha_desde DESC, id_producto_h DESC", conn);
        cmd.Parameters.AddWithValue("@id", idProducto);

        using var rd = cmd.ExecuteReader();
        while (rd.Read())
        {
            lista.Add(new ProductoH
            {
                IdProductoH = rd.GetInt32("id_producto_h"),
                IdProducto = rd.GetInt32("id_producto"),
                PrecioHistorico = rd.GetDecimal("precio_historico"),
                FechaDesde = rd.GetDateTime("fecha_desde"),
                FechaHasta = rd.IsDBNull(rd.GetOrdinal("fecha_hasta")) ? null : rd.GetDateTime("fecha_hasta")
            });
        }
        return lista;
    }

    private static Producto MapProducto(MySqlDataReader rd) => new()
    {
        IdProducto = rd.GetInt32("id_producto"),
        Sku = rd.IsDBNull(rd.GetOrdinal("sku")) ? null : rd.GetString("sku"),
        Nombre = rd.GetString("nombre"),
        Marca = rd.GetString("marca"),
        Talle = rd.IsDBNull(rd.GetOrdinal("talle")) ? null : rd.GetString("talle"),
        Color = rd.IsDBNull(rd.GetOrdinal("color")) ? null : rd.GetString("color"),
        Stock = rd.GetInt32("stock"),
        PrecioActual = rd.GetDecimal("precio_actual"),
        Activo = rd.GetBoolean("activo"),
        FechaAlta = rd.GetDateTime("fecha_alta"),
        UserResp = rd.IsDBNull(rd.GetOrdinal("user_resp")) ? null : rd.GetInt32("user_resp"),
        UserRespNombre = rd.IsDBNull(rd.GetOrdinal("user_resp_nombre")) ? null : rd.GetString("user_resp_nombre")
    };
}
