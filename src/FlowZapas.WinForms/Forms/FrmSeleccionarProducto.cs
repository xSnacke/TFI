using FlowZapas.Domain.Entities;
using FlowZapas.WinForms.UI;

namespace FlowZapas.WinForms.Forms;

public class FrmSeleccionarProducto : Form
{
    private readonly CompositionRoot _app;
    private readonly TextBox _txtBuscar = new();
    private readonly DataGridView _dgv = new();
    private List<Producto> _cache = new();

    public Producto? ProductoSeleccionado { get; private set; }

    private class FilaProductoPicker
    {
        public int IdProducto { get; set; }
        public string SKU { get; set; } = string.Empty;
        public string Marca { get; set; } = string.Empty;
        public string Modelo { get; set; } = string.Empty;
        public string Talle { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public int Stock { get; set; }
        public decimal PrecioVigente { get; set; }
    }

    public FrmSeleccionarProducto(CompositionRoot app, string? textoInicial = null)
    {
        _app = app;
        SuspendLayout();

        Text = "Seleccionar Producto del Catálogo";
        ClientSize = new Size(920, 560);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = UiTheme.CanvasBg;
        Font = UiTheme.FontBody;

        ConstruirUI(textoInicial);
        UiTheme.FinalizarLayoutDpi(this);
        CargarProductos();
    }

    private void ConstruirUI(string? textoInicial)
    {
        var header = UiTheme.CrearHeaderModulo(
            "Buscar Producto en el Catálogo",
            "Escriba nombre, marca, SKU, talle o color. Haga clic en cualquier columna para ordenar y doble clic para elegir.");

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16), BackColor = UiTheme.CanvasBg };

        var topBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 46,
            BackColor = UiTheme.CardBg,
            Padding = new Padding(10, 8, 10, 8)
        };
        _txtBuscar.Dock = DockStyle.Fill;
        _txtBuscar.PlaceholderText = "Buscar por nombre, marca, SKU, talle o color...";
        _txtBuscar.Font = new Font("Segoe UI", 10F);
        _txtBuscar.Text = textoInicial?.Trim() ?? "";
        _txtBuscar.TextChanged += (_, _) => CargarProductos();
        _txtBuscar.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter && _dgv.Rows.Count > 0)
            {
                e.SuppressKeyPress = true;
                ConfirmarSeleccion();
            }
            else if (e.KeyCode == Keys.Down && _dgv.Rows.Count > 0)
            {
                _dgv.Focus();
            }
        };
        topBar.Controls.Add(_txtBuscar);

        var sep = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.CanvasBg };

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 52, Padding = new Padding(0, 10, 0, 0), BackColor = UiTheme.CanvasBg };
        var btnCancelar = UiTheme.CrearBoton("Cancelar", UiTheme.Secondary, 0, 36);
        btnCancelar.Dock = DockStyle.Left;
        btnCancelar.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

        var btnElegir = UiTheme.CrearBoton("Seleccionar Producto", UiTheme.Success, 0, 36);
        btnElegir.Dock = DockStyle.Right;
        btnElegir.Click += (_, _) => ConfirmarSeleccion();

        footer.Controls.Add(btnCancelar);
        footer.Controls.Add(btnElegir);

        UiTheme.EstilizarGrid(_dgv);
        _dgv.Dock = DockStyle.Fill;
        _dgv.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0) ConfirmarSeleccion();
        };
        _dgv.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                ConfirmarSeleccion();
            }
        };

        body.Controls.Add(_dgv);
        body.Controls.Add(footer);
        body.Controls.Add(sep);
        body.Controls.Add(topBar);

        Controls.Add(body);
        Controls.Add(header);

        CancelButton = btnCancelar;
        Shown += (_, _) =>
        {
            _txtBuscar.Focus();
            _txtBuscar.SelectionStart = _txtBuscar.Text.Length;
        };
    }

    private void CargarProductos()
    {
        try
        {
            _cache = _app.ProductoService.Listar(_txtBuscar.Text, soloActivos: true);
            var filas = _cache.Select(p => new FilaProductoPicker
            {
                IdProducto = p.IdProducto,
                SKU = p.SkuTexto,
                Marca = p.Marca,
                Modelo = p.Nombre,
                Talle = p.TalleTexto,
                Color = p.ColorTexto,
                Stock = p.Stock,
                PrecioVigente = p.PrecioActual
            });

            _dgv.DataSource = new SortableBindingList<FilaProductoPicker>(filas);
            if (_dgv.Columns["IdProducto"] != null) _dgv.Columns["IdProducto"]!.HeaderText = "ID";
            if (_dgv.Columns["PrecioVigente"] != null)
            {
                _dgv.Columns["PrecioVigente"]!.HeaderText = "Precio Vigente ($)";
                _dgv.Columns["PrecioVigente"]!.DefaultCellStyle.Format = "N2";
            }
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }

    private void ConfirmarSeleccion()
    {
        if (_dgv.CurrentRow == null)
        {
            MessageBox.Show(this, "Seleccione un producto de la lista.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        int id = Convert.ToInt32(_dgv.CurrentRow.Cells["IdProducto"].Value);
        ProductoSeleccionado = _cache.FirstOrDefault(p => p.IdProducto == id);
        if (ProductoSeleccionado != null)
        {
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
