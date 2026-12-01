namespace FlowZapas.Application.DTOs;

public class LocalSettingsDto
{
    public string NombreLocal { get; set; } = "FLOW ZAPAS";
    public string Direccion { get; set; } = "San Miguel de Tucumán";
    public string TelefonoContacto { get; set; } = "";
    public string PieComprobante { get; set; } = "Conserve este comprobante interno para cambios o retiro en mostrador.";
    public int UmbralStockBajo { get; set; } = 3;
}
