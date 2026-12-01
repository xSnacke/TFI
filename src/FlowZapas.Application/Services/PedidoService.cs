using FlowZapas.Application.DTOs;
using FlowZapas.Application.Interfaces;
using FlowZapas.Application.Security;
using FlowZapas.Domain.Entities;
using FlowZapas.Domain.Enums;
using FlowZapas.Domain.Exceptions;
using FlowZapas.Domain.Security;
using FlowZapas.Domain.Validation;

namespace FlowZapas.Application.Services;

public class PedidoService
{
    private readonly IPedidoRepository _pedidoRepo;
    private readonly IClienteRepository _clienteRepo;
    private readonly IProductoRepository _productoRepo;
    private readonly IUsuarioRepository _usuarioRepo;
    private readonly SesionActual _sesion;

    public PedidoService(
        IPedidoRepository pedidoRepo,
        IClienteRepository clienteRepo,
        IProductoRepository productoRepo,
        IUsuarioRepository usuarioRepo,
        SesionActual sesion)
    {
        _pedidoRepo = pedidoRepo;
        _clienteRepo = clienteRepo;
        _productoRepo = productoRepo;
        _usuarioRepo = usuarioRepo;
        _sesion = sesion;
    }

    public List<Pedido> Listar(EstadoPedido? estado = null, string? filtroCliente = null, DateTime? fechaDesde = null, DateTime? fechaHasta = null)
    {
        _sesion.ObtenerUsuarioAutenticado();
        ValidadorNegocio.ValidarRangoFechas(fechaDesde, fechaHasta);
        return _pedidoRepo.Listar(estado, filtroCliente, fechaDesde, fechaHasta);
    }

    public Pedido? ObtenerConDetalles(int idPedido)
    {
        _sesion.ObtenerUsuarioAutenticado();
        return _pedidoRepo.ObtenerPorIdConDetalles(idPedido);
    }

    public List<TipoPago> ListarTiposPago()
    {
        _sesion.ObtenerUsuarioAutenticado();
        return _pedidoRepo.ListarTiposPago();
    }

    public int CrearBorrador(int? idClienteOpcional, int idVendedor, List<ItemPedidoInputDto> items)
    {
        _sesion.ExigirPermiso(Permisos.PedidoCrearConfirmar);
        var vendedor = ValidarVendedorActivo(idVendedor);
        var cliente = ResolverClienteOConsumidorFinal(idClienteOpcional);

        var detalles = ConstruirDetallesConPrecioVigente(items, congeladosPorProducto: null);
        var ahora = DateTime.Now;

        var pedido = new Pedido
        {
            Fecha = ahora.Date,
            Hora = ahora.TimeOfDay,
            Estado = EstadoPedido.BORRADOR,
            IdCliente = cliente.IdCliente,
            IdUsuario = vendedor.IdUsuario,
            UserResp = _sesion.ObtenerUsuarioAutenticado().IdUsuario,
            Detalles = detalles
        };

        pedido.RecalcularTotal();
        return _pedidoRepo.CrearBorrador(pedido);
    }

    public void ActualizarBorrador(int idPedido, int? idClienteOpcional, int idVendedor, List<ItemPedidoInputDto> items)
    {
        _sesion.ExigirPermiso(Permisos.PedidoCrearConfirmar);
        var vendedor = ValidarVendedorActivo(idVendedor);
        var cliente = ResolverClienteOConsumidorFinal(idClienteOpcional);

        var existente = _pedidoRepo.ObtenerPorIdConDetalles(idPedido)
            ?? throw new DomainException("El pedido no existe.");
        if (existente.Estado != EstadoPedido.BORRADOR)
            throw new DomainException("Solo se pueden modificar pedidos en estado BORRADOR.");

        var congelados = existente.Detalles
            .GroupBy(d => d.IdProducto)
            .ToDictionary(g => g.Key, g => g.First().PrecioUnitarioPedido);

        existente.IdCliente = cliente.IdCliente;
        existente.IdUsuario = vendedor.IdUsuario;
        existente.UserResp = _sesion.ObtenerUsuarioAutenticado().IdUsuario;
        existente.Detalles = ConstruirDetallesConPrecioVigente(items, congelados);
        existente.RecalcularTotal();

        _pedidoRepo.ActualizarBorrador(existente);
    }

    public void ConfirmarPedido(int idPedido)
    {
        _sesion.ExigirPermiso(Permisos.PedidoCrearConfirmar);
        _pedidoRepo.ConfirmarConBloqueoPesimista(idPedido);
    }

    // RN-07: Valida que la suma de MontoBase cubra 100% del pedido y calcula MontoFinal con recargo/descuento de cada TIPO_PAGO
    public Comprobante RegistrarPagoTotal(int idPedido, TipoComprobante tipoComprobante, List<PagoInputDto> pagos)
    {
        _sesion.ExigirPermiso(Permisos.PedidoCobrar);

        if (pagos == null || pagos.Count == 0)
            throw new DomainException("Debe ingresar al menos un medio de pago.");
        if (pagos.Any(p => p.Monto <= 0))
            throw new DomainException("Todos los montos de pago deben ser mayores a cero.");

        var pedido = _pedidoRepo.ObtenerPorIdConDetalles(idPedido)
            ?? throw new DomainException("El pedido no existe.");

        var sumaBase = Math.Round(pagos.Sum(p => p.Monto), 2);
        pedido.ValidarPagoTotal(sumaBase);

        var pagosFinales = CalcularPagosFinalesDesdeDb(pagos);
        return _pedidoRepo.RegistrarPagoTotalAtomico(idPedido, tipoComprobante, pagosFinales);
    }

    public Comprobante RegistrarVentaMinorista(
        int? idClienteOpcional,
        int idVendedor,
        TipoComprobante tipoComprobante,
        List<ItemPedidoInputDto> items,
        List<PagoInputDto> pagos)
    {
        _sesion.ExigirPermiso(Permisos.PedidoCrearConfirmar);
        _sesion.ExigirPermiso(Permisos.PedidoCobrar);

        var vendedor = ValidarVendedorActivo(idVendedor);
        var cliente = ResolverClienteOConsumidorFinal(idClienteOpcional);

        if (pagos == null || pagos.Count == 0)
            throw new DomainException("Debe ingresar al menos un medio de pago.");
        if (pagos.Any(p => p.Monto <= 0))
            throw new DomainException("Todos los montos de pago deben ser mayores a cero.");

        var detalles = ConstruirDetallesConPrecioVigente(items, congeladosPorProducto: null);
        var ahora = DateTime.Now;

        var pedido = new Pedido
        {
            Fecha = ahora.Date,
            Hora = ahora.TimeOfDay,
            Estado = EstadoPedido.PAGADO,
            IdCliente = cliente.IdCliente,
            IdUsuario = vendedor.IdUsuario,
            UserResp = _sesion.ObtenerUsuarioAutenticado().IdUsuario,
            Detalles = detalles
        };

        pedido.RecalcularTotal();

        var sumaBase = Math.Round(pagos.Sum(p => p.Monto), 2);
        if (sumaBase != Math.Round(pedido.TotalPedido, 2))
            throw new DomainException($"RN-07: El monto base cubierto (${sumaBase:N2}) debe ser exactamente igual al subtotal de la venta (${pedido.TotalPedido:N2}).");

        var pagosFinales = CalcularPagosFinalesDesdeDb(pagos);
        // Actualizar total_pedido al importe final real cobrado (con intereses/descuentos aplicados)
        pedido.SetTotalDesdeDb(Math.Round(pagosFinales.Sum(p => p.Monto), 2));

        return _pedidoRepo.RegistrarVentaMinoristaAtomica(pedido, tipoComprobante, pagosFinales);
    }

    public void CancelarPedido(int idPedido)
    {
        var pedido = _pedidoRepo.ObtenerPorIdConDetalles(idPedido)
            ?? throw new DomainException("El pedido no existe.");

        switch (pedido.Estado)
        {
            case EstadoPedido.CANCELADO:
                throw new DomainException("El pedido ya se encuentra en estado CANCELADO.");

            case EstadoPedido.BORRADOR:
                _sesion.ExigirPermiso(Permisos.PedidoCancelarImpago);
                _pedidoRepo.CancelarBorrador(idPedido);
                break;

            case EstadoPedido.CONFIRMADO:
                _sesion.ExigirPermiso(Permisos.PedidoCancelarImpago);
                _pedidoRepo.CancelarConfirmadoRestituyendoStock(idPedido);
                break;

            case EstadoPedido.PAGADO:
                _sesion.ExigirPermiso(Permisos.PedidoCancelarConPago);
                _pedidoRepo.CancelarPagadoConDevolucion(idPedido);
                break;
        }
    }

    public void EliminarCanceladoSinDevolucion(int idPedido)
    {
        _sesion.ExigirPermiso(Permisos.PedidoCancelarConPago);
        _pedidoRepo.EliminarCanceladoSinDevolucion(idPedido);
    }

    private List<(int IdTipoPago, decimal Monto)> CalcularPagosFinalesDesdeDb(List<PagoInputDto> pagos)
    {
        var tiposPorId = _pedidoRepo.ListarTiposPago().ToDictionary(t => t.IdTipoPago);
        var resultado = new List<(int IdTipoPago, decimal Monto)>();

        foreach (var p in pagos)
        {
            if (!tiposPorId.TryGetValue(p.IdTipoPago, out var tipo))
                throw new DomainException($"El medio de pago #{p.IdTipoPago} no existe.");

            decimal montoFinal = tipo.CalcularMontoFinal(p.Monto);
            if (montoFinal <= 0)
                throw new DomainException($"El monto final calculado para '{tipo.NombrePago}' debe ser mayor a cero.");

            resultado.Add((tipo.IdTipoPago, montoFinal));
        }

        return resultado;
    }

    private Usuario ValidarVendedorActivo(int idVendedor)
    {
        if (idVendedor <= 0)
            throw new DomainException("RN-14: Debe seleccionar el vendedor responsable de la operación.");
        var vendedor = _usuarioRepo.ObtenerPorId(idVendedor)
            ?? throw new DomainException("El vendedor seleccionado no existe.");
        if (!vendedor.Activo)
            throw new DomainException("El vendedor seleccionado se encuentra inactivo.");
        return vendedor;
    }

    private Cliente ResolverClienteOConsumidorFinal(int? idClienteOpcional)
    {
        if (!idClienteOpcional.HasValue || idClienteOpcional.Value <= 0)
            return _clienteRepo.ObtenerOCrearConsumidorFinal();

        var cliente = _clienteRepo.ObtenerPorId(idClienteOpcional.Value)
            ?? throw new DomainException("El cliente seleccionado no existe.");
        if (!cliente.Activo)
            throw new DomainException("El cliente seleccionado está inactivo.");
        return cliente;
    }

    private List<DetallePedido> ConstruirDetallesConPrecioVigente(
        List<ItemPedidoInputDto> items,
        Dictionary<int, decimal>? congeladosPorProducto)
    {
        if (items == null || items.Count == 0)
            throw new DomainException("RN-04: Debe agregar al menos un producto.");

        var agrupados = items
            .GroupBy(i => i.IdProducto)
            .Select(g => new { IdProducto = g.Key, Cantidad = g.Sum(x => x.Cantidad) })
            .ToList();

        var resultado = new List<DetallePedido>();
        foreach (var item in agrupados)
        {
            if (item.Cantidad <= 0)
                throw new DomainException("La cantidad de cada ítem debe ser mayor a cero.");

            var prod = _productoRepo.ObtenerPorId(item.IdProducto)
                ?? throw new DomainException($"El producto #{item.IdProducto} no existe en el catálogo.");
            if (!prod.Activo)
                throw new DomainException($"El producto '{prod.NombreDescriptivo}' se encuentra inactivo (baja lógica).");

            decimal precioUnitario = (congeladosPorProducto != null && congeladosPorProducto.TryGetValue(item.IdProducto, out var congelado))
                ? congelado
                : prod.PrecioActual;

            var det = new DetallePedido
            {
                IdProducto = prod.IdProducto,
                Sku = prod.SkuTexto,
                ProductoDescripcion = prod.NombreDescriptivo,
                Cantidad = item.Cantidad,
                PrecioUnitarioPedido = precioUnitario
            };
            det.CalcularSubtotal();
            resultado.Add(det);
        }

        return resultado;
    }
}
