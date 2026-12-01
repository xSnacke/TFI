using FlowZapas.Application.DTOs;
using FlowZapas.Application.Interfaces;
using FlowZapas.Application.Security;
using FlowZapas.Domain.Entities;
using FlowZapas.Domain.Exceptions;
using FlowZapas.Domain.Security;

namespace FlowZapas.Application.Services;

public class ConfiguracionService
{
    private readonly ITipoPagoRepository _tipoPagoRepo;
    private readonly ILocalSettingsStore _localStore;
    private readonly SesionActual _sesion;

    public ConfiguracionService(ITipoPagoRepository tipoPagoRepo, ILocalSettingsStore localStore, SesionActual sesion)
    {
        _tipoPagoRepo = tipoPagoRepo;
        _localStore = localStore;
        _sesion = sesion;
    }

    public List<TipoPago> ListarMediosPago()
    {
        _sesion.ObtenerUsuarioAutenticado();
        return _tipoPagoRepo.ListarTodos();
    }

    public int CrearMedioPago(string nombre, decimal recargoPorcentaje)
    {
        _sesion.ExigirPermiso(Permisos.ConfiguracionGestionar);
        ValidarMedioPago(nombre, recargoPorcentaje);

        nombre = nombre.Trim();
        if (_tipoPagoRepo.ExisteNombre(nombre))
            throw new DomainException($"Ya existe un medio de pago llamado '{nombre}'.");

        return _tipoPagoRepo.Crear(new TipoPago
        {
            NombrePago = nombre,
            RecargoPorcentaje = Math.Round(recargoPorcentaje, 2)
        });
    }

    public void ActualizarMedioPago(int idTipoPago, string nombre, decimal recargoPorcentaje)
    {
        _sesion.ExigirPermiso(Permisos.ConfiguracionGestionar);
        ValidarMedioPago(nombre, recargoPorcentaje);

        nombre = nombre.Trim();
        if (_tipoPagoRepo.ExisteNombre(nombre, idTipoPago))
            throw new DomainException($"Ya existe otro medio de pago llamado '{nombre}'.");

        _tipoPagoRepo.Actualizar(new TipoPago
        {
            IdTipoPago = idTipoPago,
            NombrePago = nombre,
            RecargoPorcentaje = Math.Round(recargoPorcentaje, 2)
        });
    }

    public void EliminarMedioPagoSinMovimientos(int idTipoPago)
    {
        _sesion.ExigirPermiso(Permisos.ConfiguracionGestionar);
        if (_tipoPagoRepo.TieneMovimientos(idTipoPago))
            throw new DomainException("No se puede borrar este medio de pago porque ya tiene cobros o devoluciones registradas.");

        _tipoPagoRepo.EliminarSinMovimientos(idTipoPago);
    }

    public LocalSettingsDto ObtenerDatosLocal()
    {
        return _localStore.CargarLocal();
    }

    public void GuardarDatosLocal(LocalSettingsDto dto)
    {
        _sesion.ExigirPermiso(Permisos.ConfiguracionGestionar);
        if (string.IsNullOrWhiteSpace(dto.NombreLocal))
            throw new DomainException("El nombre del local es obligatorio.");
        if (dto.UmbralStockBajo < 0 || dto.UmbralStockBajo > 500)
            throw new DomainException("El umbral de stock bajo debe estar entre 0 y 500.");

        dto.NombreLocal = dto.NombreLocal.Trim();
        dto.Direccion = (dto.Direccion ?? "").Trim();
        dto.TelefonoContacto = (dto.TelefonoContacto ?? "").Trim();
        dto.PieComprobante = (dto.PieComprobante ?? "").Trim();

        _localStore.GuardarLocal(dto);
    }

    private static void ValidarMedioPago(string nombre, decimal recargoPorcentaje)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new DomainException("El nombre del medio de pago es obligatorio.");
        if (recargoPorcentaje < -90m || recargoPorcentaje > 300m)
            throw new DomainException("El porcentaje debe estar entre -90% (descuento) y +300% (interés).");
    }
}
