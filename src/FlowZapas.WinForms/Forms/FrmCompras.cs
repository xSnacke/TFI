using FlowZapas.WinForms.UI;

namespace FlowZapas.WinForms.Forms;

public class FrmCompras : Form
{
    private readonly CompositionRoot _app;
    private readonly CheckBox _chkFiltrarFecha = new();
    private readonly DateTimePicker _dtpDesde = new();
    private readonly DateTimePicker _dtpHasta = new();
    private readonly DataGridView _dgvCompras = new();
    private readonly DataGridView _dgvDetalle = new();

    public FrmCompras(CompositionRoot app)
    {
        _app = app;
        SuspendLayout();

        BackColor = UiTheme.CanvasBg;
        Font = UiTheme.FontBody;

        ConstruirUI();
        UiTheme.FinalizarLayoutDpi(this);
        CargarCompras();
    }

    private void ConstruirUI()
    {
        var header = UiTheme.CrearHeaderModulo(
            "Compras a Proveedores e Ingreso de Mercadería (RF-05 / RN-12)",
            "Dueño / Encargado: historial inmutable de compras con filtro por fecha, auditoría de responsable e incremento automático de stock.");

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16), BackColor = UiTheme.CanvasBg };

        var bar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            BackColor = UiTheme.CardBg,
            Padding = new Padding(12, 8, 12, 8)
        };
        var btnNueva = UiTheme.CrearBoton("+ Nueva Compra", UiTheme.Success, 0, 34);
        btnNueva.Margin = new Padding(0, 0, 12, 4);
        btnNueva.Click += (_, _) =>
        {
            try
            {
                using var frm = new FrmNuevaCompra(_app);
                if (frm.ShowDialog(this) == DialogResult.OK) CargarCompras();
            }
            catch (Exception ex) { UiTheme.MostrarError(this, ex); }
        };
        bar.Controls.Add(btnNueva);

        _chkFiltrarFecha.Text = "Filtrar fecha:";
        _chkFiltrarFecha.AutoSize = true;
        _chkFiltrarFecha.Font = UiTheme.FontBold;
        _chkFiltrarFecha.Margin = new Padding(4, 7, 6, 4);
        _chkFiltrarFecha.CheckedChanged += (_, _) =>
        {
            _dtpDesde.Enabled = _dtpHasta.Enabled = _chkFiltrarFecha.Checked;
            CargarCompras();
        };
        bar.Controls.Add(_chkFiltrarFecha);

        _dtpDesde.Width = 115;
        _dtpDesde.Format = DateTimePickerFormat.Short;
        _dtpDesde.Value = DateTime.Today.AddMonths(-1);
        _dtpDesde.Enabled = false;
        _dtpDesde.Margin = new Padding(0, 4, 6, 4);
        _dtpDesde.ValueChanged += (_, _) => { if (_chkFiltrarFecha.Checked) CargarCompras(); };
        bar.Controls.Add(_dtpDesde);

        bar.Controls.Add(new Label { Text = "a", AutoSize = true, Margin = new Padding(0, 7, 6, 4) });

        _dtpHasta.Width = 115;
        _dtpHasta.Format = DateTimePickerFormat.Short;
        _dtpHasta.Value = DateTime.Today;
        _dtpHasta.Enabled = false;
        _dtpHasta.Margin = new Padding(0, 4, 12, 4);
        _dtpHasta.ValueChanged += (_, _) => { if (_chkFiltrarFecha.Checked) CargarCompras(); };
        bar.Controls.Add(_dtpHasta);

        var btnRefrescar = UiTheme.CrearBoton("Actualizar", UiTheme.Secondary, 0, 34);
        btnRefrescar.Margin = new Padding(0, 0, 0, 4);
        btnRefrescar.Click += (_, _) => CargarCompras();
        bar.Controls.Add(btnRefrescar);

        var sep = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.CanvasBg };

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 260
        };

        UiTheme.EstilizarGrid(_dgvCompras);
        _dgvCompras.Dock = DockStyle.Fill;
        _dgvCompras.SelectionChanged += (_, _) => CargarDetalleCompra();
        split.Panel1.Controls.Add(_dgvCompras);

        var lblDet = new Label
        {
            Text = "Detalle de ítems ingresados (costo histórico por lote):",
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = UiTheme.FontBold,
            BackColor = UiTheme.CardBg,
            Padding = new Padding(8, 6, 8, 6)
        };
        UiTheme.EstilizarGrid(_dgvDetalle);
        _dgvDetalle.Dock = DockStyle.Fill;
        split.Panel2.Controls.Add(_dgvDetalle);
        split.Panel2.Controls.Add(lblDet);

        body.Controls.Add(split);
        body.Controls.Add(sep);
        body.Controls.Add(bar);

        Controls.Add(body);
        Controls.Add(header);
    }

    private void CargarCompras()
    {
        try
        {
            DateTime? desde = _chkFiltrarFecha.Checked ? _dtpDesde.Value.Date : null;
            DateTime? hasta = _chkFiltrarFecha.Checked ? _dtpHasta.Value.Date : null;

            var compras = _app.CompraService.Listar(desde, hasta);
            _dgvCompras.DataSource = compras.Select(c => new
            {
                c.IdCompra,
                Fecha = c.Fecha.ToString("dd/MM/yyyy HH:mm"),
                Remito = c.NumeroRemito,
                Proveedor = c.ProveedorRazonSocial,
                Total = c.Total,
                Responsable = c.UserRespNombre ?? c.UsuarioNombre
            }).ToList();

            if (_dgvCompras.Columns["Total"] != null) _dgvCompras.Columns["Total"]!.DefaultCellStyle.Format = "N2";
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }

    private void CargarDetalleCompra()
    {
        if (_dgvCompras.CurrentRow == null) return;
        try
        {
            int idCompra = Convert.ToInt32(_dgvCompras.CurrentRow.Cells["IdCompra"].Value);
            var compra = _app.CompraService.ObtenerConDetalles(idCompra);
            if (compra == null) return;

            _dgvDetalle.DataSource = compra.Detalles.Select(d => new
            {
                d.Sku,
                Producto = d.ProductoDescripcion,
                d.Cantidad,
                CostoUnitario = d.CostoUnitario,
                d.Subtotal
            }).ToList();

            if (_dgvDetalle.Columns["CostoUnitario"] != null) _dgvDetalle.Columns["CostoUnitario"]!.DefaultCellStyle.Format = "N2";
            if (_dgvDetalle.Columns["Subtotal"] != null) _dgvDetalle.Columns["Subtotal"]!.DefaultCellStyle.Format = "N2";
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }
}
