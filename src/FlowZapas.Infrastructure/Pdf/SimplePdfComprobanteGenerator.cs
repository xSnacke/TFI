using System.Globalization;
using System.Text;
using FlowZapas.Application.Interfaces;
using FlowZapas.Domain.Entities;
using FlowZapas.Domain.Enums;

namespace FlowZapas.Infrastructure.Pdf;

/// <summary>
/// Generador nativo de PDF 1.4 sin dependencias externas para Comprobantes Comerciales Internos (RF-10 / RN-11 / RNF-06).
/// </summary>
public class SimplePdfComprobanteGenerator : IPdfComprobanteGenerator
{
    private readonly ILocalSettingsStore _localStore;

    public SimplePdfComprobanteGenerator(ILocalSettingsStore localStore)
    {
        _localStore = localStore;
    }

    public void GenerarPdf(Comprobante comprobante, string rutaDestino)
    {
        var pedido = comprobante.Pedido
            ?? throw new InvalidOperationException("El comprobante debe incluir los datos del pedido.");

        var local = _localStore.CargarLocal();
        string nombreLocal = string.IsNullOrWhiteSpace(local.NombreLocal) ? "FLOW ZAPAS" : local.NombreLocal.ToUpperInvariant();
        string direccion = string.IsNullOrWhiteSpace(local.Direccion) ? "San Miguel de Tucuman" : local.Direccion;
        string contacto = string.IsNullOrWhiteSpace(local.TelefonoContacto) ? "" : $" | {local.TelefonoContacto}";
        string pie = string.IsNullOrWhiteSpace(local.PieComprobante)
            ? "Conserve este comprobante interno para cambios o retiro en mostrador."
            : local.PieComprobante;

        var inv = CultureInfo.InvariantCulture;
        var streamSb = new StringBuilder();

        void AddText(float x, float y, string text, bool bold = false, int fontSize = 10)
        {
            string font = bold ? "/F2" : "/F1";
            string safe = EscapePdfText(text);
            streamSb.AppendLine(
                $"BT {font} {fontSize} Tf {x.ToString("0.##", inv)} {y.ToString("0.##", inv)} Td ({safe}) Tj ET");
        }

        void AddLine(float x1, float y1, float x2, float y2, float width = 0.8f)
        {
            streamSb.AppendLine(
                $"{width.ToString("0.##", inv)} w {x1.ToString("0.##", inv)} {y1.ToString("0.##", inv)} m {x2.ToString("0.##", inv)} {y2.ToString("0.##", inv)} l S");
        }

        void AddFilledRect(float x, float y, float w, float h, float r, float g, float b)
        {
            streamSb.AppendLine(
                $"{r.ToString("0.##", inv)} {g.ToString("0.##", inv)} {b.ToString("0.##", inv)} rg " +
                $"{x.ToString("0.##", inv)} {y.ToString("0.##", inv)} {w.ToString("0.##", inv)} {h.ToString("0.##", inv)} re f 0 0 0 rg");
        }

        // Encabezado superior (A4: 595 x 842 pt)
        AddFilledRect(40, 755, 515, 52, 0.12f, 0.17f, 0.25f);
        streamSb.AppendLine("1 1 1 rg");
        AddText(55, 785, $"{nombreLocal} - COMPROBANTE COMERCIAL INTERNO", bold: true, fontSize: 14);
        AddText(55, 767, "Documento de uso interno (No valido como factura fiscal ARCA/AFIP)", bold: false, fontSize: 9);
        streamSb.AppendLine("0 0 0 rg");

        float y = 730;
        string tipoTexto = comprobante.TipoComprobante switch
        {
            TipoComprobante.NOTA_VENTA => "NOTA DE VENTA INTERNA",
            TipoComprobante.REMITO_ENTREGA => "REMITO DE ENTREGA",
            TipoComprobante.RECIBO_INTERNO => "RECIBO INTERNO DE PAGO",
            _ => comprobante.TipoComprobante.ToString()
        };

        AddText(45, y, $"Tipo de Comprobante: {tipoTexto}", bold: true, fontSize: 11);
        AddText(370, y, $"Nro: {comprobante.NumeroComprobante}", bold: true, fontSize: 11);
        y -= 18;
        AddText(45, y, $"Fecha de Emision: {comprobante.FechaEmision:dd/MM/yyyy HH:mm}", fontSize: 10);
        AddText(370, y, $"Operacion Nro: #{pedido.IdPedido} ({pedido.Estado})", fontSize: 10);
        y -= 18;
        AddText(45, y, $"Cliente: {pedido.ClienteNombre}  |  DNI/CUIT: {pedido.ClienteDniCuit}", fontSize: 10);
        y -= 16;
        AddText(45, y, $"Vendedor: {pedido.UsuarioNombre}", fontSize: 10);

        y -= 12;
        AddLine(40, y, 555, y, 1.0f);
        y -= 20;

        AddFilledRect(40, y - 5, 515, 20, 0.90f, 0.92f, 0.95f);
        AddText(46, y, "SKU", bold: true, fontSize: 9);
        AddText(145, y, "Producto / Variante", bold: true, fontSize: 9);
        AddText(365, y, "Cant.", bold: true, fontSize: 9);
        AddText(410, y, "Precio Unit.", bold: true, fontSize: 9);
        AddText(485, y, "Subtotal", bold: true, fontSize: 9);
        y -= 20;

        foreach (var det in pedido.Detalles)
        {
            if (y < 160) break;
            string desc = Truncate(det.ProductoDescripcion ?? "", 38);
            AddText(46, y, Truncate(det.Sku ?? "", 18), fontSize: 9);
            AddText(145, y, desc, fontSize: 9);
            AddText(372, y, det.Cantidad.ToString(), fontSize: 9);
            AddText(410, y, $"$ {det.PrecioUnitarioPedido:N2}", fontSize: 9);
            AddText(485, y, $"$ {det.Subtotal:N2}", fontSize: 9);
            y -= 16;
        }

        y -= 6;
        AddLine(40, y, 555, y, 1.0f);
        y -= 18;

        decimal subtotalProductos = Math.Round(pedido.Detalles.Sum(d => d.Subtotal), 2);
        decimal ajustePago = Math.Round(pedido.TotalPedido - subtotalProductos, 2);

        if (ajustePago != 0m)
        {
            AddText(355, y, "Subtotal Productos:", bold: false, fontSize: 10);
            AddText(485, y, $"$ {subtotalProductos:N2}", bold: false, fontSize: 10);
            y -= 16;
            string lblAj = ajustePago > 0 ? "Recargo / Interes Tarjeta:" : "Descuento Medio de Pago:";
            AddText(355, y, lblAj, bold: false, fontSize: 10);
            AddText(485, y, $"{(ajustePago > 0 ? "+" : "")}$ {ajustePago:N2}", bold: false, fontSize: 10);
            y -= 18;
        }

        AddText(355, y, "TOTAL FINAL ABONADO:", bold: true, fontSize: 12);
        AddText(485, y, $"$ {pedido.TotalPedido:N2}", bold: true, fontSize: 12);
        y -= 26;

        AddText(45, y, "Detalle de Pagos / Movimientos Registrados:", bold: true, fontSize: 10);
        y -= 16;
        foreach (var mov in comprobante.MovimientosPago)
        {
            if (y < 72) break;
            AddText(55, y,
                $"- [{mov.TipoMovimiento}] {mov.NombreTipoPago}: $ {mov.Monto:N2}  ({mov.FechaPago:dd/MM/yyyy HH:mm})",
                fontSize: 9);
            y -= 14;
        }

        AddLine(40, 62, 555, 62, 0.5f);
        AddText(45, 48, $"{nombreLocal} | {direccion}{contacto}", fontSize: 8);
        AddText(45, 36, Truncate(pie, 105), fontSize: 8);

        byte[] contentBytes = Encoding.Latin1.GetBytes(streamSb.ToString());

        using var ms = new MemoryStream();
        var offsets = new List<long>();

        void WriteAscii(string s)
        {
            var b = Encoding.Latin1.GetBytes(s);
            ms.Write(b, 0, b.Length);
        }

        WriteAscii("%PDF-1.4\n%\xE2\xE3\xCF\xD3\n");
        offsets.Add(ms.Position);
        WriteAscii("1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
        offsets.Add(ms.Position);
        WriteAscii("2 0 obj\n<< /Type /Pages /Kids [3 0 R] /Count 1 >>\nendobj\n");
        offsets.Add(ms.Position);
        WriteAscii("3 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 4 0 R /F2 5 0 R >> >> /Contents 6 0 R >>\nendobj\n");
        offsets.Add(ms.Position);
        WriteAscii("4 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>\nendobj\n");
        offsets.Add(ms.Position);
        WriteAscii("5 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>\nendobj\n");
        offsets.Add(ms.Position);
        WriteAscii($"6 0 obj\n<< /Length {contentBytes.Length} >>\nstream\n");
        ms.Write(contentBytes, 0, contentBytes.Length);
        WriteAscii("\nendstream\nendobj\n");

        long xrefStart = ms.Position;
        WriteAscii($"xref\n0 {offsets.Count + 1}\n");
        WriteAscii("0000000000 65535 f \n");
        foreach (var off in offsets)
            WriteAscii($"{off:0000000000} 00000 n \n");

        WriteAscii($"trailer\n<< /Size {offsets.Count + 1} /Root 1 0 R >>\nstartxref\n{xrefStart}\n%%EOF\n");
        File.WriteAllBytes(rutaDestino, ms.ToArray());
    }

    private static string EscapePdfText(string input)
    {
        if (string.IsNullOrEmpty(input)) return string.Empty;
        var sb = new StringBuilder(input.Length);
        foreach (char c in input)
        {
            if (c == '\\') sb.Append("\\\\");
            else if (c == '(') sb.Append("\\(");
            else if (c == ')') sb.Append("\\)");
            else if (c <= 255) sb.Append(c);
            else sb.Append('?');
        }
        return sb.ToString();
    }

    private static string Truncate(string value, int maxLen)
        => value.Length <= maxLen ? value : value.Substring(0, maxLen - 3) + "...";
}
