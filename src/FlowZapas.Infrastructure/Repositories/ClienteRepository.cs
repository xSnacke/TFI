using FlowZapas.Application.Interfaces;
using FlowZapas.Domain.Entities;
using FlowZapas.Domain.Enums;
using FlowZapas.Infrastructure.Config;
using MySqlConnector;

namespace FlowZapas.Infrastructure.Repositories;

public class ClienteRepository : IClienteRepository
{
    private readonly MySqlConnectionFactory _factory;

    public ClienteRepository(MySqlConnectionFactory factory) => _factory = factory;

    private const string SelectBase = @"
        SELECT c.id_cliente, c.nombre, c.apellido, c.dni_cuit, c.telefono, c.email,
               c.activo, c.fecha_alta, c.user_resp, u.nombre AS user_resp_nombre,
               d.id_domicilio, d.calle AS dom_calle, d.numero AS dom_numero, d.piso_depto AS dom_piso_depto,
               d.barrio AS dom_barrio, d.localidad AS dom_localidad, d.provincia AS dom_provincia,
               d.codigo_postal AS dom_cp, d.tipo_persona AS dom_tipo_persona, d.activo AS dom_activo
        FROM CLIENTE c
        LEFT JOIN USUARIO u ON u.id_usuario = c.user_resp
        LEFT JOIN DOMICILIO d ON d.id_cliente = c.id_cliente AND d.tipo_persona = 'CLIENTE' AND d.activo = 1";

    public List<Cliente> Listar(bool soloActivos = false, string? filtro = null)
    {
        var lista = new List<Cliente>();
        using var conn = _factory.CrearConexionAbierta();
        var sql = SelectBase + " WHERE 1=1";
        if (soloActivos) sql += " AND c.activo = 1";
        if (!string.IsNullOrWhiteSpace(filtro))
            sql += " AND (c.nombre LIKE @f OR c.apellido LIKE @f OR c.dni_cuit LIKE @f OR IFNULL(c.email,'') LIKE @f OR IFNULL(d.calle,'') LIKE @f)";
        sql += " ORDER BY CASE WHEN c.dni_cuit = '00000000' THEN 0 ELSE 1 END, c.apellido, c.nombre";

        using var cmd = new MySqlCommand(sql, conn);
        if (!string.IsNullOrWhiteSpace(filtro))
            cmd.Parameters.AddWithValue("@f", $"%{filtro.Trim()}%");

        using var rd = cmd.ExecuteReader();
        while (rd.Read()) lista.Add(MapCliente(rd));
        return lista;
    }

    public Cliente? ObtenerPorId(int idCliente)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var cmd = new MySqlCommand(SelectBase + " WHERE c.id_cliente = @id LIMIT 1", conn);
        cmd.Parameters.AddWithValue("@id", idCliente);
        using var rd = cmd.ExecuteReader();
        return rd.Read() ? MapCliente(rd) : null;
    }

    public Cliente ObtenerOCrearConsumidorFinal()
    {
        using var conn = _factory.CrearConexionAbierta();
        using (var cmd = new MySqlCommand(SelectBase + " WHERE c.dni_cuit = @dni LIMIT 1", conn))
        {
            cmd.Parameters.AddWithValue("@dni", Cliente.DniConsumidorFinal);
            using var rd = cmd.ExecuteReader();
            if (rd.Read()) return MapCliente(rd);
        }

        using var cmdIns = new MySqlCommand(@"
            INSERT INTO CLIENTE (nombre, apellido, dni_cuit, telefono, email, activo, fecha_alta)
            VALUES ('Consumidor', 'Final', @dni, NULL, NULL, 1, NOW());
            SELECT LAST_INSERT_ID();", conn);
        cmdIns.Parameters.AddWithValue("@dni", Cliente.DniConsumidorFinal);
        int idNuevo = Convert.ToInt32(cmdIns.ExecuteScalar());

        return new Cliente
        {
            IdCliente = idNuevo,
            Nombre = "Consumidor",
            Apellido = "Final",
            DniCuit = Cliente.DniConsumidorFinal,
            Activo = true,
            FechaAlta = DateTime.Now
        };
    }

    public bool ExisteDniCuit(string dniCuit, int? excluirId = null)
    {
        using var conn = _factory.CrearConexionAbierta();
        var sql = "SELECT COUNT(*) FROM CLIENTE WHERE dni_cuit = @d" + (excluirId.HasValue ? " AND id_cliente <> @id" : "");
        using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@d", dniCuit);
        if (excluirId.HasValue) cmd.Parameters.AddWithValue("@id", excluirId.Value);
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    public int Crear(Cliente c)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var tx = conn.BeginTransaction();
        try
        {
            using var cmd = new MySqlCommand(@"
                INSERT INTO CLIENTE (nombre, apellido, dni_cuit, telefono, email, activo, fecha_alta, user_resp)
                VALUES (@n, @a, @d, @t, @e, 1, NOW(), @ur);
                SELECT LAST_INSERT_ID();", conn, tx);
            cmd.Parameters.AddWithValue("@n", c.Nombre);
            cmd.Parameters.AddWithValue("@a", c.Apellido);
            cmd.Parameters.AddWithValue("@d", c.DniCuit);
            cmd.Parameters.AddWithValue("@t", (object?)c.Telefono ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@e", (object?)c.Email ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@ur", (object?)c.UserResp ?? DBNull.Value);
            int idNuevo = Convert.ToInt32(cmd.ExecuteScalar());

            DomicilioHelper.GuardarOActualizar(conn, tx, c.Domicilio, TipoPersonaDomicilio.CLIENTE, idNuevo);

            tx.Commit();
            return idNuevo;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public void Actualizar(Cliente c)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var tx = conn.BeginTransaction();
        try
        {
            using var cmd = new MySqlCommand(@"
                UPDATE CLIENTE SET nombre = @n, apellido = @a, dni_cuit = @d, telefono = @t, email = @e
                WHERE id_cliente = @id", conn, tx);
            cmd.Parameters.AddWithValue("@n", c.Nombre);
            cmd.Parameters.AddWithValue("@a", c.Apellido);
            cmd.Parameters.AddWithValue("@d", c.DniCuit);
            cmd.Parameters.AddWithValue("@t", (object?)c.Telefono ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@e", (object?)c.Email ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@id", c.IdCliente);
            cmd.ExecuteNonQuery();

            DomicilioHelper.GuardarOActualizar(conn, tx, c.Domicilio, TipoPersonaDomicilio.CLIENTE, c.IdCliente);

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public void CambiarEstadoActivo(int idCliente, bool activo)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var cmd = new MySqlCommand("UPDATE CLIENTE SET activo = @a WHERE id_cliente = @id", conn);
        cmd.Parameters.AddWithValue("@a", activo ? 1 : 0);
        cmd.Parameters.AddWithValue("@id", idCliente);
        cmd.ExecuteNonQuery();
    }

    private static Cliente MapCliente(MySqlDataReader rd) => new()
    {
        IdCliente = rd.GetInt32("id_cliente"),
        Nombre = rd.GetString("nombre"),
        Apellido = rd.GetString("apellido"),
        DniCuit = rd.GetString("dni_cuit"),
        Telefono = rd.IsDBNull(rd.GetOrdinal("telefono")) ? null : rd.GetString("telefono"),
        Email = rd.IsDBNull(rd.GetOrdinal("email")) ? null : rd.GetString("email"),
        Activo = rd.GetBoolean("activo"),
        FechaAlta = rd.GetDateTime("fecha_alta"),
        UserResp = rd.IsDBNull(rd.GetOrdinal("user_resp")) ? null : rd.GetInt32("user_resp"),
        UserRespNombre = rd.IsDBNull(rd.GetOrdinal("user_resp_nombre")) ? null : rd.GetString("user_resp_nombre"),
        Domicilio = DomicilioHelper.LeerDesdeReader(rd)
    };
}
