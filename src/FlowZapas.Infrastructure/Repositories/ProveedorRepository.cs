using FlowZapas.Application.Interfaces;
using FlowZapas.Domain.Entities;
using FlowZapas.Domain.Enums;
using FlowZapas.Infrastructure.Config;
using MySqlConnector;

namespace FlowZapas.Infrastructure.Repositories;

public class ProveedorRepository : IProveedorRepository
{
    private readonly MySqlConnectionFactory _factory;

    public ProveedorRepository(MySqlConnectionFactory factory) => _factory = factory;

    private const string SelectBase = @"
        SELECT p.id_proveedor, p.razon_social, p.cuit, p.telefono,
               p.activo, p.fecha_alta, p.user_resp, u.nombre AS user_resp_nombre,
               d.id_domicilio, d.calle AS dom_calle, d.numero AS dom_numero, d.piso_depto AS dom_piso_depto,
               d.barrio AS dom_barrio, d.localidad AS dom_localidad, d.provincia AS dom_provincia,
               d.codigo_postal AS dom_cp, d.tipo_persona AS dom_tipo_persona, d.activo AS dom_activo
        FROM PROVEEDOR p
        LEFT JOIN USUARIO u ON u.id_usuario = p.user_resp
        LEFT JOIN DOMICILIO d ON d.id_proveedor = p.id_proveedor AND d.tipo_persona = 'PROVEEDOR' AND d.activo = 1";

    public List<Proveedor> Listar(bool soloActivos = false, string? filtro = null)
    {
        var lista = new List<Proveedor>();
        using var conn = _factory.CrearConexionAbierta();
        var sql = SelectBase + " WHERE 1=1";
        if (soloActivos) sql += " AND p.activo = 1";
        if (!string.IsNullOrWhiteSpace(filtro))
            sql += " AND (p.razon_social LIKE @f OR p.cuit LIKE @f OR IFNULL(d.calle,'') LIKE @f)";
        sql += " ORDER BY p.razon_social";

        using var cmd = new MySqlCommand(sql, conn);
        if (!string.IsNullOrWhiteSpace(filtro))
            cmd.Parameters.AddWithValue("@f", $"%{filtro.Trim()}%");

        using var rd = cmd.ExecuteReader();
        while (rd.Read()) lista.Add(MapProveedor(rd));
        return lista;
    }

    public Proveedor? ObtenerPorId(int idProveedor)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var cmd = new MySqlCommand(SelectBase + " WHERE p.id_proveedor = @id LIMIT 1", conn);
        cmd.Parameters.AddWithValue("@id", idProveedor);
        using var rd = cmd.ExecuteReader();
        return rd.Read() ? MapProveedor(rd) : null;
    }

    public bool ExisteCuit(string cuit, int? excluirId = null)
    {
        using var conn = _factory.CrearConexionAbierta();
        var sql = "SELECT COUNT(*) FROM PROVEEDOR WHERE cuit = @c" + (excluirId.HasValue ? " AND id_proveedor <> @id" : "");
        using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@c", cuit);
        if (excluirId.HasValue) cmd.Parameters.AddWithValue("@id", excluirId.Value);
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    public int Crear(Proveedor p)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var tx = conn.BeginTransaction();
        try
        {
            using var cmd = new MySqlCommand(@"
                INSERT INTO PROVEEDOR (razon_social, cuit, telefono, activo, fecha_alta, user_resp)
                VALUES (@r, @c, @t, 1, NOW(), @ur);
                SELECT LAST_INSERT_ID();", conn, tx);
            cmd.Parameters.AddWithValue("@r", p.RazonSocial);
            cmd.Parameters.AddWithValue("@c", p.Cuit);
            cmd.Parameters.AddWithValue("@t", (object?)p.Telefono ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@ur", (object?)p.UserResp ?? DBNull.Value);
            int idNuevo = Convert.ToInt32(cmd.ExecuteScalar());

            DomicilioHelper.GuardarOActualizar(conn, tx, p.Domicilio, TipoPersonaDomicilio.PROVEEDOR, idNuevo);

            tx.Commit();
            return idNuevo;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public void Actualizar(Proveedor p)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var tx = conn.BeginTransaction();
        try
        {
            using var cmd = new MySqlCommand(@"
                UPDATE PROVEEDOR SET razon_social = @r, cuit = @c, telefono = @t
                WHERE id_proveedor = @id", conn, tx);
            cmd.Parameters.AddWithValue("@r", p.RazonSocial);
            cmd.Parameters.AddWithValue("@c", p.Cuit);
            cmd.Parameters.AddWithValue("@t", (object?)p.Telefono ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@id", p.IdProveedor);
            cmd.ExecuteNonQuery();

            DomicilioHelper.GuardarOActualizar(conn, tx, p.Domicilio, TipoPersonaDomicilio.PROVEEDOR, p.IdProveedor);

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public void CambiarEstadoActivo(int idProveedor, bool activo)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var cmd = new MySqlCommand("UPDATE PROVEEDOR SET activo = @a WHERE id_proveedor = @id", conn);
        cmd.Parameters.AddWithValue("@a", activo ? 1 : 0);
        cmd.Parameters.AddWithValue("@id", idProveedor);
        cmd.ExecuteNonQuery();
    }

    private static Proveedor MapProveedor(MySqlDataReader rd) => new()
    {
        IdProveedor = rd.GetInt32("id_proveedor"),
        RazonSocial = rd.GetString("razon_social"),
        Cuit = rd.GetString("cuit"),
        Telefono = rd.IsDBNull(rd.GetOrdinal("telefono")) ? null : rd.GetString("telefono"),
        Activo = rd.GetBoolean("activo"),
        FechaAlta = rd.GetDateTime("fecha_alta"),
        UserResp = rd.IsDBNull(rd.GetOrdinal("user_resp")) ? null : rd.GetInt32("user_resp"),
        UserRespNombre = rd.IsDBNull(rd.GetOrdinal("user_resp_nombre")) ? null : rd.GetString("user_resp_nombre"),
        Domicilio = DomicilioHelper.LeerDesdeReader(rd)
    };
}
