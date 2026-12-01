using FlowZapas.Application.Interfaces;
using FlowZapas.Domain.Entities;
using FlowZapas.Infrastructure.Config;
using MySqlConnector;

namespace FlowZapas.Infrastructure.Repositories;

public class TipoPagoRepository : ITipoPagoRepository
{
    private readonly MySqlConnectionFactory _factory;

    public TipoPagoRepository(MySqlConnectionFactory factory) => _factory = factory;

    public List<TipoPago> ListarTodos()
    {
        var lista = new List<TipoPago>();
        using var conn = _factory.CrearConexionAbierta();
        using var cmd = new MySqlCommand(
            "SELECT id_tipo_pago, nombre_pago, recargo_porcentaje FROM TIPO_PAGO ORDER BY id_tipo_pago ASC", conn);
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

    public TipoPago? ObtenerPorId(int idTipoPago)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var cmd = new MySqlCommand(
            "SELECT id_tipo_pago, nombre_pago, recargo_porcentaje FROM TIPO_PAGO WHERE id_tipo_pago = @id", conn);
        cmd.Parameters.AddWithValue("@id", idTipoPago);
        using var rd = cmd.ExecuteReader();
        if (!rd.Read()) return null;
        return new TipoPago
        {
            IdTipoPago = rd.GetInt32("id_tipo_pago"),
            NombrePago = rd.GetString("nombre_pago"),
            RecargoPorcentaje = rd.GetDecimal("recargo_porcentaje")
        };
    }

    public bool ExisteNombre(string nombrePago, int? excluirId = null)
    {
        using var conn = _factory.CrearConexionAbierta();
        var sql = "SELECT COUNT(*) FROM TIPO_PAGO WHERE nombre_pago = @n" + (excluirId.HasValue ? " AND id_tipo_pago <> @id" : "");
        using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@n", nombrePago);
        if (excluirId.HasValue) cmd.Parameters.AddWithValue("@id", excluirId.Value);
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    public int Crear(TipoPago tipoPago)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var cmd = new MySqlCommand(@"
            INSERT INTO TIPO_PAGO (nombre_pago, recargo_porcentaje)
            VALUES (@n, @r);
            SELECT LAST_INSERT_ID();", conn);
        cmd.Parameters.AddWithValue("@n", tipoPago.NombrePago);
        cmd.Parameters.AddWithValue("@r", tipoPago.RecargoPorcentaje);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public void Actualizar(TipoPago tipoPago)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var cmd = new MySqlCommand(@"
            UPDATE TIPO_PAGO SET nombre_pago = @n, recargo_porcentaje = @r
            WHERE id_tipo_pago = @id", conn);
        cmd.Parameters.AddWithValue("@n", tipoPago.NombrePago);
        cmd.Parameters.AddWithValue("@r", tipoPago.RecargoPorcentaje);
        cmd.Parameters.AddWithValue("@id", tipoPago.IdTipoPago);
        cmd.ExecuteNonQuery();
    }

    public bool TieneMovimientos(int idTipoPago)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var cmd = new MySqlCommand("SELECT COUNT(*) FROM DETALLE_PAGO WHERE id_tipo_pago = @id", conn);
        cmd.Parameters.AddWithValue("@id", idTipoPago);
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    public void EliminarSinMovimientos(int idTipoPago)
    {
        using var conn = _factory.CrearConexionAbierta();
        using var cmd = new MySqlCommand("DELETE FROM TIPO_PAGO WHERE id_tipo_pago = @id", conn);
        cmd.Parameters.AddWithValue("@id", idTipoPago);
        cmd.ExecuteNonQuery();
    }
}
