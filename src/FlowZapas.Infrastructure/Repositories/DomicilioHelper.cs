using FlowZapas.Domain.Entities;
using FlowZapas.Domain.Enums;
using MySqlConnector;

namespace FlowZapas.Infrastructure.Repositories;

internal static class DomicilioHelper
{
    public static Domicilio? LeerDesdeReader(MySqlDataReader rd)
    {
        int ordId = rd.GetOrdinal("id_domicilio");
        if (rd.IsDBNull(ordId)) return null;

        return new Domicilio
        {
            IdDomicilio = rd.GetInt32(ordId),
            Calle = rd.IsDBNull(rd.GetOrdinal("dom_calle")) ? "" : rd.GetString("dom_calle"),
            Numero = rd.IsDBNull(rd.GetOrdinal("dom_numero")) ? "" : rd.GetString("dom_numero"),
            PisoDepto = rd.IsDBNull(rd.GetOrdinal("dom_piso_depto")) ? null : rd.GetString("dom_piso_depto"),
            Barrio = rd.IsDBNull(rd.GetOrdinal("dom_barrio")) ? null : rd.GetString("dom_barrio"),
            Localidad = rd.IsDBNull(rd.GetOrdinal("dom_localidad")) ? "" : rd.GetString("dom_localidad"),
            Provincia = rd.IsDBNull(rd.GetOrdinal("dom_provincia")) ? "Tucumán" : rd.GetString("dom_provincia"),
            CodigoPostal = rd.IsDBNull(rd.GetOrdinal("dom_cp")) ? null : rd.GetString("dom_cp"),
            TipoPersona = Enum.Parse<TipoPersonaDomicilio>(rd.GetString("dom_tipo_persona")),
            Activo = rd.GetBoolean("dom_activo")
        };
    }

    public static void GuardarOActualizar(
        MySqlConnection conn,
        MySqlTransaction tx,
        Domicilio? dom,
        TipoPersonaDomicilio tipo,
        int idEntidad)
    {
        string colFk = tipo switch
        {
            TipoPersonaDomicilio.CLIENTE => "id_cliente",
            TipoPersonaDomicilio.PROVEEDOR => "id_proveedor",
            TipoPersonaDomicilio.EMPLEADO => "id_usuario",
            _ => throw new ArgumentOutOfRangeException(nameof(tipo))
        };

        int? idExistente = null;
        using (var cmdFind = new MySqlCommand(
            $"SELECT id_domicilio FROM DOMICILIO WHERE tipo_persona = @tp AND {colFk} = @eid AND activo = 1 ORDER BY id_domicilio DESC LIMIT 1",
            conn, tx))
        {
            cmdFind.Parameters.AddWithValue("@tp", tipo.ToString());
            cmdFind.Parameters.AddWithValue("@eid", idEntidad);
            var res = cmdFind.ExecuteScalar();
            if (res != null && res != DBNull.Value)
                idExistente = Convert.ToInt32(res);
        }

        if (dom == null || dom.EstaVacio)
        {
            if (idExistente.HasValue)
            {
                using var cmdDeact = new MySqlCommand("UPDATE DOMICILIO SET activo = 0 WHERE id_domicilio = @did", conn, tx);
                cmdDeact.Parameters.AddWithValue("@did", idExistente.Value);
                cmdDeact.ExecuteNonQuery();
            }
            return;
        }

        if (idExistente.HasValue)
        {
            using var cmdUpd = new MySqlCommand(@"
                UPDATE DOMICILIO
                SET calle = @calle, numero = @num, piso_depto = @piso, barrio = @barrio,
                    localidad = @loc, provincia = @prov, codigo_postal = @cp, activo = 1
                WHERE id_domicilio = @did", conn, tx);
            cmdUpd.Parameters.AddWithValue("@calle", dom.Calle);
            cmdUpd.Parameters.AddWithValue("@num", dom.Numero);
            cmdUpd.Parameters.AddWithValue("@piso", (object?)dom.PisoDepto ?? DBNull.Value);
            cmdUpd.Parameters.AddWithValue("@barrio", (object?)dom.Barrio ?? DBNull.Value);
            cmdUpd.Parameters.AddWithValue("@loc", dom.Localidad);
            cmdUpd.Parameters.AddWithValue("@prov", dom.Provincia);
            cmdUpd.Parameters.AddWithValue("@cp", (object?)dom.CodigoPostal ?? DBNull.Value);
            cmdUpd.Parameters.AddWithValue("@did", idExistente.Value);
            cmdUpd.ExecuteNonQuery();
        }
        else
        {
            using var cmdIns = new MySqlCommand($@"
                INSERT INTO DOMICILIO
                    (calle, numero, piso_depto, barrio, localidad, provincia, codigo_postal, tipo_persona, {colFk}, activo, fecha_alta)
                VALUES
                    (@calle, @num, @piso, @barrio, @loc, @prov, @cp, @tp, @eid, 1, NOW())", conn, tx);
            cmdIns.Parameters.AddWithValue("@calle", dom.Calle);
            cmdIns.Parameters.AddWithValue("@num", dom.Numero);
            cmdIns.Parameters.AddWithValue("@piso", (object?)dom.PisoDepto ?? DBNull.Value);
            cmdIns.Parameters.AddWithValue("@barrio", (object?)dom.Barrio ?? DBNull.Value);
            cmdIns.Parameters.AddWithValue("@loc", dom.Localidad);
            cmdIns.Parameters.AddWithValue("@prov", dom.Provincia);
            cmdIns.Parameters.AddWithValue("@cp", (object?)dom.CodigoPostal ?? DBNull.Value);
            cmdIns.Parameters.AddWithValue("@tp", tipo.ToString());
            cmdIns.Parameters.AddWithValue("@eid", idEntidad);
            cmdIns.ExecuteNonQuery();
        }
    }
}
