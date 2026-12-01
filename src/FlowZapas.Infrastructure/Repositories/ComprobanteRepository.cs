using FlowZapas.Application.Interfaces;
using FlowZapas.Domain.Entities;
using FlowZapas.Domain.Enums;
using FlowZapas.Domain.Exceptions;
using FlowZapas.Infrastructure.Config;
using MySqlConnector;

namespace FlowZapas.Infrastructure.Repositories;

public class ComprobanteRepository : IComprobanteRepository
{
    private readonly MySqlConnectionFactory _factory;

    public ComprobanteRepository(MySqlConnectionFactory factory) => _factory = factory;

    public Comprobante? ObtenerPorPedidoId(int idPedido)
    {
        using var conn = _factory.CrearConexionAbierta();
        Comprobante? comp = null;

        using (var cmd = new MySqlCommand(@"
            SELECT id_comprobante, numero_comprobante, tipo_comprobante, fecha_emision, id_pedido
            FROM COMPROBANTE
            WHERE id_pedido = @pid
            LIMIT 1", conn))
        {
            cmd.Parameters.AddWithValue("@pid", idPedido);
            using var rd = cmd.ExecuteReader();
            if (rd.Read())
            {
                comp = new Comprobante
                {
                    IdComprobante = rd.GetInt32("id_comprobante"),
                    NumeroComprobante = rd.GetString("numero_comprobante"),
                    TipoComprobante = Enum.Parse<TipoComprobante>(rd.GetString("tipo_comprobante"), true),
                    FechaEmision = rd.GetDateTime("fecha_emision"),
                    IdPedido = rd.GetInt32("id_pedido")
                };
            }
        }

        if (comp == null) return null;

        using (var cmdPagos = new MySqlCommand(@"
            SELECT dp.id_detalle_pago, dp.id_comprobante, dp.id_tipo_pago, dp.tipo_movimiento, dp.monto, dp.fecha_pago,
                   tp.nombre_pago
            FROM DETALLE_PAGO dp
            JOIN TIPO_PAGO tp ON tp.id_tipo_pago = dp.id_tipo_pago
            WHERE dp.id_comprobante = @cid
            ORDER BY dp.fecha_pago ASC, dp.id_detalle_pago ASC", conn))
        {
            cmdPagos.Parameters.AddWithValue("@cid", comp.IdComprobante);
            using var rd = cmdPagos.ExecuteReader();
            while (rd.Read())
            {
                comp.MovimientosPago.Add(new DetallePago
                {
                    IdDetallePago = rd.GetInt32("id_detalle_pago"),
                    IdComprobante = rd.GetInt32("id_comprobante"),
                    IdTipoPago = rd.GetInt32("id_tipo_pago"),
                    NombreTipoPago = rd.GetString("nombre_pago"),
                    TipoMovimiento = Enum.Parse<TipoMovimientoPago>(rd.GetString("tipo_movimiento"), true),
                    Monto = rd.GetDecimal("monto"),
                    FechaPago = rd.GetDateTime("fecha_pago")
                });
            }
        }

        return comp;
    }

    public Comprobante CrearSiNoExisteParaPedidoPagado(int idPedido, TipoComprobante tipoComprobante)
    {
        var existente = ObtenerPorPedidoId(idPedido);
        if (existente != null)
            return existente;

        using var conn = _factory.CrearConexionAbierta();
        using var tx = conn.BeginTransaction();
        try
        {
            using (var cmdCheck = new MySqlCommand("SELECT estado FROM PEDIDO WHERE id_pedido = @id FOR UPDATE", conn, tx))
            {
                cmdCheck.Parameters.AddWithValue("@id", idPedido);
                var est = Convert.ToString(cmdCheck.ExecuteScalar());
                if (est != nameof(EstadoPedido.PAGADO))
                    throw new DomainException("Solo se pueden emitir comprobantes internos para pedidos en estado PAGADO.");
            }

            int nextNum;
            using (var cmdSeq = new MySqlCommand("SELECT IFNULL(MAX(id_comprobante), 0) + 1 FROM COMPROBANTE FOR UPDATE", conn, tx))
            {
                nextNum = Convert.ToInt32(cmdSeq.ExecuteScalar());
            }

            string num = $"0001-{nextNum:D8}";
            using (var cmdIns = new MySqlCommand(@"
                INSERT INTO COMPROBANTE (numero_comprobante, tipo_comprobante, fecha_emision, id_pedido)
                VALUES (@num, @tipo, NOW(), @pid)", conn, tx))
            {
                cmdIns.Parameters.AddWithValue("@num", num);
                cmdIns.Parameters.AddWithValue("@tipo", tipoComprobante.ToString());
                cmdIns.Parameters.AddWithValue("@pid", idPedido);
                cmdIns.ExecuteNonQuery();
            }

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }

        return ObtenerPorPedidoId(idPedido)!;
    }
}
