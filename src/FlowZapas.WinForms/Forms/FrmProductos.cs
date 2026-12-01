using FlowZapas.Domain.Entities;
using FlowZapas.Domain.Security;
using FlowZapas.WinForms.UI;

namespace FlowZapas.WinForms.Forms;

public class FrmProductos : Form
{
    private readonly CompositionRoot _app;
    private readonly DataGridView _dgv = new();
    private readonly TextBox _txtBuscar = new();
    private readonly CheckBox _chkVerInactivos = new();
    private readonly TextBox _txtSku = new();
    private readonly TextBox _txtNombre = new();
    private readonly TextBox _txtMarca = new();
    private readonly TextBox _txtTalle = new();
    private readonly TextBox _txtColor = new();
    private readonly NumericUpDown _numPrecio = new();
    private readonly Button _btnGuardar = UiTheme.CrearBoton("Guardar Producto", UiTheme.Primary, 0, 34);
    private readonly Button _btnBajaLogica = UiTheme.CrearBoton("Dar de Baja / Reactivar", UiTheme.Warning, 0, 34);
    private List<Producto> _productosCache = new();
    private int? _idSeleccionado;

    private class FilaProductoGrid
    {
        public int IdProducto { get; set; }
        public string SKU { get; set; } = string.Empty;
        public string Marca { get; set; } = string.Empty;
        public string Modelo { get; set; } = string.Empty;
        public string Talle { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public int Stock { get; set; }
        public decimal PrecioVigente { get; set; }
        public string Estado { get; set; } = string.Empty;
        public string FechaAlta { get; set; } = string.Empty;
        public string Responsable { get; set; } = string.Empty;
    }

    public FrmProductos(CompositionRoot app)
    {
        _app = app;
        SuspendLayout();

        BackColor = UiTheme.CanvasBg;
        Font = UiTheme.FontBody;

        bool puedeGestionar = _app.Sesion.TienePermiso(Permisos.ProductoGestionar);
        ConstruirUI(puedeGestionar);
        UiTheme.FinalizarLayoutDpi(this);
        CargarDatos();
    }

    private void ConstruirUI(bool puedeGestionar)
    {
        string sub = puedeGestionar
            ? "Dueño / Encargado: alta, edición de precios (historial PRODUCTO_H), auditoría (fecha de alta y responsable) y baja lógica (activo/inactivo)."
            : "Modo consulta (Vendedor): verificación de catálogo activo, stock actual y precios vigentes.";

        var header = UiTheme.CrearHeaderModulo("Catálogo de Productos (RF-02 / RF-03)", sub);

        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(16)
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 340));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var panelForm = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.CardBg,
            Padding = new Padding(16),
            AutoScroll = true,
            Margin = new Padding(0, 0, 14, 0)
        };

        var tlp = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1 };
        tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        void AddCtrl(Control c, int bottom = 8)
        {
            c.Margin = new Padding(0, 0, 0, bottom);
            tlp.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlp.Controls.Add(c);
        }

        AddCtrl(new Label { Text = "Ficha de Producto", Font = UiTheme.FontSubtitle, ForeColor = UiTheme.TextDark, AutoSize = true }, 10);

        void AddField(string lbl, Control ctrl)
        {
            AddCtrl(new Label { Text = lbl, AutoSize = true, Font = UiTheme.FontBold }, 3);
            ctrl.Dock = DockStyle.Fill;
            AddCtrl(ctrl, 8);
        }

        _txtSku.PlaceholderText = "Opcional (único si se completa)";
        _txtTalle.PlaceholderText = "Opcional (ej: 42, R29 o vacío)";
        _txtColor.PlaceholderText = "Opcional";

        _numPrecio.Maximum = 99999999;
        _numPrecio.DecimalPlaces = 2;
        _numPrecio.ThousandsSeparator = true;

        AddField("Nombre / Modelo (Obligatorio):", _txtNombre);
        AddField("Marca (Obligatorio):", _txtMarca);
        AddField("Talle / Rodado (Opcional):", _txtTalle);
        AddField("Color (Opcional):", _txtColor);
        AddField("Código SKU (Opcional):", _txtSku);
        AddField("Precio de Venta ($):", _numPrecio);

        var rowBtns = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
        _btnGuardar.Margin = new Padding(0, 0, 8, 6);
        _btnGuardar.Click += (_, _) => GuardarProducto();
        _btnGuardar.Enabled = puedeGestionar;
        rowBtns.Controls.Add(_btnGuardar);

        var btnNuevo = UiTheme.CrearBoton("Nuevo / Limpiar", UiTheme.Secondary, 0, 34);
        btnNuevo.Margin = new Padding(0, 0, 0, 6);
        btnNuevo.Click += (_, _) => Limpiar();
        btnNuevo.Enabled = puedeGestionar;
        rowBtns.Controls.Add(btnNuevo);
        AddCtrl(rowBtns, 8);

        var btnHistorial = UiTheme.CrearBoton("Ver Historial de Precios (PRODUCTO_H)", UiTheme.SidebarBg, 0, 34);
        btnHistorial.Dock = DockStyle.Fill;
        btnHistorial.Click += (_, _) => VerHistorial();
        AddCtrl(btnHistorial, 8);

        _btnBajaLogica.Dock = DockStyle.Fill;
        _btnBajaLogica.Click += (_, _) => CambiarEstadoActivo();
        _btnBajaLogica.Enabled = puedeGestionar;
        _btnBajaLogica.Visible = puedeGestionar;
        AddCtrl(_btnBajaLogica, 10);

        AddCtrl(new Label
        {
            Text = "Nota: Para eliminar un producto del catálogo se aplica baja lógica (pasa a INACTIVO) conservando toda su trazabilidad, fecha de alta y usuario responsable.",
            Font = UiTheme.FontSmall,
            ForeColor = UiTheme.TextMuted,
            AutoSize = true,
            MaximumSize = new Size(295, 0)
        }, 4);

        if (!puedeGestionar)
        {
            _txtSku.ReadOnly = _txtNombre.ReadOnly = _txtMarca.ReadOnly = _txtTalle.ReadOnly = _txtColor.ReadOnly = true;
            _numPrecio.Enabled = false;
        }

        panelForm.Controls.Add(tlp);

        var panelGrid = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.CardBg, Padding = new Padding(12) };
        var topBar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(0, 0, 0, 8) };
        _txtBuscar.PlaceholderText = "Buscar por nombre, marca, SKU, talle o color...";
        _txtBuscar.Width = 340;
        _txtBuscar.Margin = new Padding(0, 0, 14, 0);
        _txtBuscar.TextChanged += (_, _) => CargarDatos();
        topBar.Controls.Add(_txtBuscar);

        _chkVerInactivos.Text = "Mostrar productos inactivos (bajas lógicas)";
        _chkVerInactivos.AutoSize = true;
        _chkVerInactivos.Checked = puedeGestionar;
        _chkVerInactivos.Visible = puedeGestionar;
        _chkVerInactivos.Margin = new Padding(0, 4, 0, 0);
        _chkVerInactivos.CheckedChanged += (_, _) => CargarDatos();
        topBar.Controls.Add(_chkVerInactivos);

        UiTheme.EstilizarGrid(_dgv);
        _dgv.Dock = DockStyle.Fill;
        _dgv.SelectionChanged += (_, _) => SeleccionarFila();

        panelGrid.Controls.Add(_dgv);
        panelGrid.Controls.Add(topBar);

        body.Controls.Add(panelForm, 0, 0);
        body.Controls.Add(panelGrid, 1, 0);

        Controls.Add(body);
        Controls.Add(header);
    }

    private void CargarDatos()
    {
        try
        {
            bool soloActivos = !_chkVerInactivos.Checked;
            _productosCache = _app.ProductoService.Listar(_txtBuscar.Text, soloActivos);
            var filas = _productosCache.Select(p => new FilaProductoGrid
            {
                IdProducto = p.IdProducto,
                SKU = p.SkuTexto,
                Marca = p.Marca,
                Modelo = p.Nombre,
                Talle = p.TalleTexto,
                Color = p.ColorTexto,
                Stock = p.Stock,
                PrecioVigente = p.PrecioActual,
                Estado = p.Activo ? "ACTIVO" : "INACTIVO",
                FechaAlta = p.FechaAlta.ToString("dd/MM/yyyy"),
                Responsable = p.UserRespNombre ?? "—"
            });

            _dgv.DataSource = new SortableBindingList<FilaProductoGrid>(filas);

            if (_dgv.Columns["IdProducto"] != null) _dgv.Columns["IdProducto"]!.HeaderText = "ID";
            if (_dgv.Columns["PrecioVigente"] != null)
            {
                _dgv.Columns["PrecioVigente"]!.HeaderText = "Precio ($)";
                _dgv.Columns["PrecioVigente"]!.DefaultCellStyle.Format = "N2";
            }
            if (_dgv.Columns["FechaAlta"] != null) _dgv.Columns["FechaAlta"]!.HeaderText = "Fecha Alta";
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }

    private void SeleccionarFila()
    {
        try
        {
            if (_dgv.CurrentRow == null) return;
            _idSeleccionado = Convert.ToInt32(_dgv.CurrentRow.Cells["IdProducto"].Value);
            var p = _productosCache.FirstOrDefault(x => x.IdProducto == _idSeleccionado);
            if (p == null) return;

            _txtSku.Text = p.Sku ?? "";
            _txtNombre.Text = p.Nombre;
            _txtMarca.Text = p.Marca;
            _txtTalle.Text = p.Talle ?? "";
            _txtColor.Text = p.Color ?? "";
            _numPrecio.Value = Math.Min(_numPrecio.Maximum, Math.Max(_numPrecio.Minimum, p.PrecioActual));
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }

    private void Limpiar()
    {
        try
        {
            _idSeleccionado = null;
            _txtSku.Clear();
            _txtNombre.Clear();
            _txtMarca.Clear();
            _txtTalle.Clear();
            _txtColor.Clear();
            _numPrecio.Value = 0;
            _dgv.ClearSelection();
            _txtNombre.Focus();
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }

    private void GuardarProducto()
    {
        try
        {
            if (_idSeleccionado == null)
            {
                _app.ProductoService.Crear(_txtSku.Text, _txtNombre.Text, _txtMarca.Text, _txtTalle.Text, _txtColor.Text, _numPrecio.Value);
                MessageBox.Show(this, "Producto creado con fecha de alta, usuario responsable y vigencia inicial en PRODUCTO_H.", "Producto Creado", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                bool cambioPrecio = _app.ProductoService.Actualizar(
                    _idSeleccionado.Value, _txtSku.Text, _txtNombre.Text, _txtMarca.Text, _txtTalle.Text, _txtColor.Text, _numPrecio.Value);

                string msg = cambioPrecio
                    ? "Producto y precio actualizados correctamente.\nSe cerró la vigencia anterior en PRODUCTO_H y se abrió la nueva (RN-02)."
                    : "Datos del producto actualizados correctamente.";
                MessageBox.Show(this, msg, "Producto Actualizado", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            CargarDatos();
            Limpiar();
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }

    private void CambiarEstadoActivo()
    {
        try
        {
            if (_idSeleccionado == null)
            {
                MessageBox.Show(this, "Seleccione un producto de la grilla.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var p = _productosCache.FirstOrDefault(x => x.IdProducto == _idSeleccionado);
            if (p == null) return;

            string accion = p.Activo ? "dar de baja (INACTIVAR)" : "REACTIVAR";
            if (MessageBox.Show(this,
                    $"¿Desea {accion} el producto '{p.NombreDescriptivo}'?",
                    "Baja Lógica / Reactivación", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            _app.ProductoService.CambiarEstadoActivo(p.IdProducto, !p.Activo);
            MessageBox.Show(this,
                p.Activo ? "Producto pasado a INACTIVO (baja lógica)." : "Producto reactivado correctamente.",
                "Estado Actualizado", MessageBoxButtons.OK, MessageBoxIcon.Information);
            CargarDatos();
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }

    private void VerHistorial()
    {
        try
        {
            if (_idSeleccionado == null) return;
            var p = _productosCache.FirstOrDefault(x => x.IdProducto == _idSeleccionado);
            if (p == null) return;
            using var frm = new FrmHistorialPrecios(_app, p);
            frm.ShowDialog(this);
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }
}
