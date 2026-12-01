using FlowZapas.Application.Interfaces;
using FlowZapas.Domain.Entities;
using FlowZapas.Domain.Enums;
using FlowZapas.Infrastructure.Config;
using MySqlConnector;

namespace FlowZapas.Infrastructure.Repositories;

public class UsuarioRepository : IUsuarioRepository
{
    private readonly MySqlConnectionFactory _factory;

    public UsuarioRepository(MySqlConnectionFactory factory) => _factory = factory;

    private const string SelectBase = @"
        SELECT u.id_usuario, u.username, u.password_hash, u.nombre, u.dni_cuit, u.telefono, u.email,
               u.activo, u.fecha_alta, u.user_resp, ursp.nombre AS user_resp_nombre,
               d.id_domicilio, d.calle AS dom_calle, d.numero AS dom_numero, d.piso_depto AS dom_piso_depto,
               d.barrio AS dom_barrio, d.localidad AS dom_localidad, d.provincia AS dom_provincia,
               d.codigo_postal AS dom_cp, d.tipo_persona AS dom_tipo_persona, d.activo AS dom_activo
        FROM USUARIO u
        LEFT JOIN USUARIO ursp ON ursp.id_usuario = u.user_resp
        LEFT JOIN DOMICILIO d ON d.id_usuario = u.id_usuario AND d.tipo_persona = 'EMPLEADO' AND d.activo = 1";

    public Usuario? ObtenerPorUsername(string username)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var cmd = new MySqlCommand(SelectBase + " WHERE u.username = @u LIMIT 1", conn);
        cmd.Parameters.AddWithValue("@u", username);

        Usuario? user = null;
        using (var rd = cmd.ExecuteReader())
        {
            if (rd.Read()) user = MapUsuario(rd);
        }
        if (user != null) CargarRolesYPermisos(conn, user);
        return user;
    }

    public Usuario? ObtenerPorId(int idUsuario)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var cmd = new MySqlCommand(SelectBase + " WHERE u.id_usuario = @id LIMIT 1", conn);
        cmd.Parameters.AddWithValue("@id", idUsuario);

        Usuario? user = null;
        using (var rd = cmd.ExecuteReader())
        {
            if (rd.Read()) user = MapUsuario(rd);
        }
        if (user != null) CargarRolesYPermisos(conn, user);
        return user;
    }

    public List<Usuario> ListarTodos()
    {
        var lista = new List<Usuario>();
        using var conn = _factory.CrearConexionAbierta();
        using (var cmd = new MySqlCommand(SelectBase + " ORDER BY u.id_usuario ASC", conn))
        {
            using var rd = cmd.ExecuteReader();
            while (rd.Read()) lista.Add(MapUsuario(rd));
        }
        foreach (var u in lista) CargarRolesSoloNombres(conn, u);
        return lista;
    }

    public List<Usuario> ListarVendedoresActivos()
    {
        var lista = new List<Usuario>();
        using var conn = _factory.CrearConexionAbierta();
        using (var cmd = new MySqlCommand(SelectBase + " WHERE u.activo = 1 ORDER BY u.nombre ASC", conn))
        {
            using var rd = cmd.ExecuteReader();
            while (rd.Read()) lista.Add(MapUsuario(rd));
        }
        foreach (var u in lista) CargarRolesSoloNombres(conn, u);
        return lista;
    }

    public List<Rol> ListarRoles()
    {
        var roles = new List<Rol>();
        using var conn = _factory.CrearConexionAbierta();
        using var cmd = new MySqlCommand("SELECT id_rol, nombre_rol, descripcion FROM ROL ORDER BY id_rol ASC", conn);
        using var rd = cmd.ExecuteReader();
        while (rd.Read())
        {
            roles.Add(new Rol
            {
                IdRol = rd.GetInt32("id_rol"),
                NombreRol = rd.GetString("nombre_rol"),
                Descripcion = rd.IsDBNull(rd.GetOrdinal("descripcion")) ? null : rd.GetString("descripcion")
            });
        }
        return roles;
    }

    public Rol? ObtenerRolPorNombre(string nombreRol)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var cmd = new MySqlCommand("SELECT id_rol, nombre_rol, descripcion FROM ROL WHERE nombre_rol = @n LIMIT 1", conn);
        cmd.Parameters.AddWithValue("@n", nombreRol);
        using var rd = cmd.ExecuteReader();
        if (!rd.Read()) return null;
        return new Rol
        {
            IdRol = rd.GetInt32("id_rol"),
            NombreRol = rd.GetString("nombre_rol"),
            Descripcion = rd.IsDBNull(rd.GetOrdinal("descripcion")) ? null : rd.GetString("descripcion")
        };
    }

    public HashSet<string> ObtenerPermisosDeRol(string nombreRol)
    {
        var permisos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using var conn = _factory.CrearConexionAbierta();
        using var cmd = new MySqlCommand(@"
            SELECT DISTINCT p.nombre_permiso
            FROM ROL r
            JOIN ROL_PERMISO rp ON rp.id_rol = r.id_rol
            JOIN PERMISO p ON p.id_permiso = rp.id_permiso
            WHERE r.nombre_rol = @rol", conn);
        cmd.Parameters.AddWithValue("@rol", nombreRol);
        using var rd = cmd.ExecuteReader();
        while (rd.Read()) permisos.Add(rd.GetString("nombre_permiso"));
        return permisos;
    }

    public bool ExisteUsername(string username, int? excluirIdUsuario = null)
    {
        using var conn = _factory.CrearConexionAbierta();
        var sql = "SELECT COUNT(*) FROM USUARIO WHERE username = @u" + (excluirIdUsuario.HasValue ? " AND id_usuario <> @id" : "");
        using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@u", username);
        if (excluirIdUsuario.HasValue) cmd.Parameters.AddWithValue("@id", excluirIdUsuario.Value);
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    public bool ExisteEmail(string email, int? excluirIdUsuario = null)
    {
        using var conn = _factory.CrearConexionAbierta();
        var sql = "SELECT COUNT(*) FROM USUARIO WHERE email = @e" + (excluirIdUsuario.HasValue ? " AND id_usuario <> @id" : "");
        using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@e", email);
        if (excluirIdUsuario.HasValue) cmd.Parameters.AddWithValue("@id", excluirIdUsuario.Value);
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    public int CrearConRol(Usuario usuario, int idRol)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var tx = conn.BeginTransaction();
        try
        {
            using var cmdUser = new MySqlCommand(@"
                INSERT INTO USUARIO (username, password_hash, nombre, dni_cuit, telefono, email, activo, fecha_alta, user_resp)
                VALUES (@u, @p, @n, @dni, @tel, @e, @a, NOW(), @ur);
                SELECT LAST_INSERT_ID();", conn, tx);
            cmdUser.Parameters.AddWithValue("@u", usuario.Username);
            cmdUser.Parameters.AddWithValue("@p", usuario.PasswordHash);
            cmdUser.Parameters.AddWithValue("@n", usuario.Nombre);
            cmdUser.Parameters.AddWithValue("@dni", (object?)usuario.DniCuit ?? DBNull.Value);
            cmdUser.Parameters.AddWithValue("@tel", (object?)usuario.Telefono ?? DBNull.Value);
            cmdUser.Parameters.AddWithValue("@e", (object?)usuario.Email ?? DBNull.Value);
            cmdUser.Parameters.AddWithValue("@a", usuario.Activo ? 1 : 0);
            cmdUser.Parameters.AddWithValue("@ur", (object?)usuario.UserResp ?? DBNull.Value);
            int idNuevo = Convert.ToInt32(cmdUser.ExecuteScalar());

            using var cmdRol = new MySqlCommand(@"
                INSERT INTO USUARIO_ROL (id_usuario, id_rol, fecha_asignacion)
                VALUES (@uid, @rid, NOW())", conn, tx);
            cmdRol.Parameters.AddWithValue("@uid", idNuevo);
            cmdRol.Parameters.AddWithValue("@rid", idRol);
            cmdRol.ExecuteNonQuery();

            DomicilioHelper.GuardarOActualizar(conn, tx, usuario.Domicilio, TipoPersonaDomicilio.EMPLEADO, idNuevo);

            tx.Commit();
            return idNuevo;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public void ActualizarConRol(Usuario usuario, int idRol)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var tx = conn.BeginTransaction();
        try
        {
            using var cmdUser = new MySqlCommand(@"
                UPDATE USUARIO
                SET username = @u, nombre = @n, dni_cuit = @dni, telefono = @tel, email = @e
                WHERE id_usuario = @id", conn, tx);
            cmdUser.Parameters.AddWithValue("@u", usuario.Username);
            cmdUser.Parameters.AddWithValue("@n", usuario.Nombre);
            cmdUser.Parameters.AddWithValue("@dni", (object?)usuario.DniCuit ?? DBNull.Value);
            cmdUser.Parameters.AddWithValue("@tel", (object?)usuario.Telefono ?? DBNull.Value);
            cmdUser.Parameters.AddWithValue("@e", (object?)usuario.Email ?? DBNull.Value);
            cmdUser.Parameters.AddWithValue("@id", usuario.IdUsuario);
            cmdUser.ExecuteNonQuery();

            using var cmdDelRol = new MySqlCommand("DELETE FROM USUARIO_ROL WHERE id_usuario = @id", conn, tx);
            cmdDelRol.Parameters.AddWithValue("@id", usuario.IdUsuario);
            cmdDelRol.ExecuteNonQuery();

            using var cmdInsRol = new MySqlCommand(@"
                INSERT INTO USUARIO_ROL (id_usuario, id_rol, fecha_asignacion)
                VALUES (@uid, @rid, NOW())", conn, tx);
            cmdInsRol.Parameters.AddWithValue("@uid", usuario.IdUsuario);
            cmdInsRol.Parameters.AddWithValue("@rid", idRol);
            cmdInsRol.ExecuteNonQuery();

            DomicilioHelper.GuardarOActualizar(conn, tx, usuario.Domicilio, TipoPersonaDomicilio.EMPLEADO, usuario.IdUsuario);

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public void ActualizarPassword(int idUsuario, string nuevoPasswordHash)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var cmd = new MySqlCommand("UPDATE USUARIO SET password_hash = @p WHERE id_usuario = @id", conn);
        cmd.Parameters.AddWithValue("@p", nuevoPasswordHash);
        cmd.Parameters.AddWithValue("@id", idUsuario);
        cmd.ExecuteNonQuery();
    }

    public void CambiarEstadoActivo(int idUsuario, bool activo)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var cmd = new MySqlCommand("UPDATE USUARIO SET activo = @a WHERE id_usuario = @id", conn);
        cmd.Parameters.AddWithValue("@a", activo ? 1 : 0);
        cmd.Parameters.AddWithValue("@id", idUsuario);
        cmd.ExecuteNonQuery();
    }

    private static Usuario MapUsuario(MySqlDataReader rd) => new()
    {
        IdUsuario = rd.GetInt32("id_usuario"),
        Username = rd.IsDBNull(rd.GetOrdinal("username")) ? "" : rd.GetString("username"),
        PasswordHash = rd.IsDBNull(rd.GetOrdinal("password_hash")) ? "" : rd.GetString("password_hash"),
        Nombre = rd.GetString("nombre"),
        DniCuit = rd.IsDBNull(rd.GetOrdinal("dni_cuit")) ? null : rd.GetString("dni_cuit"),
        Telefono = rd.IsDBNull(rd.GetOrdinal("telefono")) ? null : rd.GetString("telefono"),
        Email = rd.IsDBNull(rd.GetOrdinal("email")) ? null : rd.GetString("email"),
        Activo = rd.GetBoolean("activo"),
        FechaAlta = rd.GetDateTime("fecha_alta"),
        UserResp = rd.IsDBNull(rd.GetOrdinal("user_resp")) ? null : rd.GetInt32("user_resp"),
        UserRespNombre = rd.IsDBNull(rd.GetOrdinal("user_resp_nombre")) ? null : rd.GetString("user_resp_nombre"),
        Domicilio = DomicilioHelper.LeerDesdeReader(rd)
    };

    private static void CargarRolesSoloNombres(MySqlConnection conn, Usuario user)
    {
        using var cmdR = new MySqlCommand(@"
            SELECT r.nombre_rol
            FROM USUARIO_ROL ur
            JOIN ROL r ON r.id_rol = ur.id_rol
            WHERE ur.id_usuario = @id", conn);
        cmdR.Parameters.AddWithValue("@id", user.IdUsuario);
        using var rd = cmdR.ExecuteReader();
        while (rd.Read()) user.Roles.Add(rd.GetString("nombre_rol"));
    }

    private static void CargarRolesYPermisos(MySqlConnection conn, Usuario user)
    {
        CargarRolesSoloNombres(conn, user);
        using var cmdP = new MySqlCommand(@"
            SELECT DISTINCT p.nombre_permiso
            FROM USUARIO_ROL ur
            JOIN ROL_PERMISO rp ON rp.id_rol = ur.id_rol
            JOIN PERMISO p ON p.id_permiso = rp.id_permiso
            WHERE ur.id_usuario = @id", conn);
        cmdP.Parameters.AddWithValue("@id", user.IdUsuario);
        using var rd = cmdP.ExecuteReader();
        while (rd.Read()) user.Permisos.Add(rd.GetString("nombre_permiso"));
    }
}
