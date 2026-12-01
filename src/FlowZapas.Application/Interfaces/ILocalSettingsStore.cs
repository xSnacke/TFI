using FlowZapas.Application.DTOs;

namespace FlowZapas.Application.Interfaces;

public interface ILocalSettingsStore
{
    LocalSettingsDto CargarLocal();
    void GuardarLocal(LocalSettingsDto settings);
}
