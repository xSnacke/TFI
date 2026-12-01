using FlowZapas.Domain.Entities;
using FlowZapas.WinForms.UI;

namespace FlowZapas.WinForms.Forms;

public class FrmHistorialPrecios : Form
{
    public FrmHistorialPrecios(CompositionRoot app, Producto producto)
    {
        SuspendLayout();

        string tituloProd = !string.IsNullOrWhiteSpace(producto.Sku)
            ? $"{producto.Sku} – {producto.NombreDescriptivo}"
            : producto.NombreDescriptivo;

        Text = $"Historial de Precios (PRODUCTO_H) – {tituloProd}";
        ClientSize = new Size(720, 440);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = UiTheme.CanvasBg;
        Font = UiTheme.FontBody;

        var header = UiTheme.CrearHeaderModulo(
            $"Historial de Precios – {producto.NombreDescriptivo}",
            $"SKU: {producto.SkuTexto} | Precio Vigente: ${producto.PrecioActual:N2}");

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16), BackColor = UiTheme.CanvasBg };
        var dgv = new DataGridView { Dock = DockStyle.Fill };
        UiTheme.EstilizarGrid(dgv);
        body.Controls.Add(dgv);

        Controls.Add(body);
        Controls.Add(header);

        UiTheme.FinalizarLayoutDpi(this);

        try
        {
            var hist = app.ProductoService.ListarHistorialPrecios(producto.IdProducto);
            dgv.DataSource = hist.Select(h => new
            {
                ID = h.IdProductoH,
                PrecioHistorico = h.PrecioHistorico,
                FechaDesde = h.FechaDesde.ToString("dd/MM/yyyy HH:mm:ss"),
                FechaHasta = h.FechaHasta.HasValue ? h.FechaHasta.Value.ToString("dd/MM/yyyy HH:mm:ss") : "VIGENTE (NULL)",
                Estado = h.EsVigente ? "VIGENTE" : "CERRADO"
            }).ToList();

            if (dgv.Columns["PrecioHistorico"] != null)
            {
                dgv.Columns["PrecioHistorico"]!.HeaderText = "Precio ($)";
                dgv.Columns["PrecioHistorico"]!.DefaultCellStyle.Format = "N2";
            }
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }
}
