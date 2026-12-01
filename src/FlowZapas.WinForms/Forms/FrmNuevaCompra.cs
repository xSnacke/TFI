using FlowZapas.Application.DTOs;
using FlowZapas.Domain.Entities;
using FlowZapas.WinForms.UI;

namespace FlowZapas.WinForms.Forms;

public class FrmNuevaCompra : Form
{
    private readonly CompositionRoot _app;
    private readonly ComboBox _cboProveedor = new();
    private readonly TextBox _txtRemito = new();

    private readonly TextBox _txtBuscarProducto = new();
    private readonly Label _lblProductoElegido = new();
    private readonly NumericUpDown _numCantidad = new();
    private readonly NumericUpDown _numCosto = new();
    private Producto? _productoSeleccionado;

    private readonly DataGridView _dgvItems = new();
    private readonly Label _lblTotal = new();
    private readonly List<ItemCompraInputDto> _items = new();

    public FrmNuevaCompra(CompositionRoot app)
    {
        _app = app;
        SuspendLayout();

        Text = "Registrar Compra a Proveedor (RN-12)";
        ClientSize = new Size(940, 630);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = UiTheme.CanvasBg;
        Font = UiTheme.FontBody;

        ConstruirUI();
        UiTheme.FinalizarLayoutDpi(this);
        CargarCombos();
    }

    private void ConstruirUI()
    {
        var header = UiTheme.CrearHeaderModulo("Nueva Compra a Proveedor", "Busque productos en el catálogo. El ingreso incrementa PRODUCTO.stock atómicamente y conserva costo_unitario histórico.");

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16), BackColor = UiTheme.CanvasBg };

        var cardCab = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 2,
            RowCount = 2,
            BackColor = UiTheme.CardBg,
            Padding = new Padding(14, 10, 14, 12)
        };
        cardCab.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        cardCab.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        cardCab.Controls.Add(new Label { Text = "Proveedor Activo:", AutoSize = true, Font = UiTheme.FontBold, Margin = new Padding(0, 0, 12, 4) }, 0, 0);
        cardCab.Controls.Add(new Label { Text = "Número de Remito:", AutoSize = true, Font = UiTheme.FontBold, Margin = new Padding(0, 0, 0, 4) }, 1, 0);

        _cboProveedor.Dock = DockStyle.Fill;
        _cboProveedor.DropDownStyle = ComboBoxStyle.DropDownList;
        _cboProveedor.Margin = new Padding(0, 0, 12, 0);
        cardCab.Controls.Add(_cboProveedor, 0, 1);

        _txtRemito.Dock = DockStyle.Fill;
        _txtRemito.PlaceholderText = "Ej: R-0001-000123";
        cardCab.Controls.Add(_txtRemito, 1, 1);

        var sep1 = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.CanvasBg };

        var cardAdd = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 5,
            RowCount = 3,
            BackColor = UiTheme.CardBg,
            Padding = new Padding(14, 10, 14, 10)
        };
        cardAdd.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        cardAdd.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        cardAdd.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88));
        cardAdd.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145));
        cardAdd.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        cardAdd.Controls.Add(new Label { Text = "Buscar Producto (Enter o 'Buscar en Catálogo'):", AutoSize = true, Font = UiTheme.FontBold, Margin = new Padding(0, 0, 8, 4) }, 0, 0);
        cardAdd.Controls.Add(new Label { Text = "Cantidad:", AutoSize = true, Font = UiTheme.FontBold, Margin = new Padding(0, 0, 8, 4) }, 2, 0);
        cardAdd.Controls.Add(new Label { Text = "Costo Unitario ($):", AutoSize = true, Font = UiTheme.FontBold, Margin = new Padding(0, 0, 8, 4) }, 3, 0);

        _txtBuscarProducto.Dock = DockStyle.Fill;
        _txtBuscarProducto.PlaceholderText = "Ej: Nike, Khamrah, R29...";
        _txtBuscarProducto.Margin = new Padding(0, 2, 8, 4);
        _txtBuscarProducto.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                AbrirSelectorProducto();
            }
        };
        cardAdd.Controls.Add(_txtBuscarProducto, 0, 1);

        var btnBuscar = UiTheme.CrearBoton("Buscar en Catálogo...", UiTheme.SidebarBg, 0, 30);
        btnBuscar.Margin = new Padding(0, 0, 8, 4);
        btnBuscar.Click += (_, _) => AbrirSelectorProducto();
        cardAdd.Controls.Add(btnBuscar, 1, 1);

        _numCantidad.Dock = DockStyle.Fill;
        _numCantidad.Minimum = 1;
        _numCantidad.Maximum = 10000;
        _numCantidad.Margin = new Padding(0, 2, 8, 4);
        cardAdd.Controls.Add(_numCantidad, 2, 1);

        _numCosto.Dock = DockStyle.Fill;
        _numCosto.Maximum = 99999999;
        _numCosto.DecimalPlaces = 2;
        _numCosto.ThousandsSeparator = true;
        _numCosto.Margin = new Padding(0, 2, 8, 4);
        cardAdd.Controls.Add(_numCosto, 3, 1);

        var btnAdd = UiTheme.CrearBoton("+ Agregar", UiTheme.Primary, 0, 30);
        btnAdd.Margin = new Padding(0, 0, 0, 4);
        btnAdd.Click += (_, _) => AgregarItem();
        cardAdd.Controls.Add(btnAdd, 4, 1);

        _lblProductoElegido.Text = "Producto seleccionado: Ninguno (busque en el catálogo para elegir)";
        _lblProductoElegido.Font = UiTheme.FontSmall;
        _lblProductoElegido.ForeColor = UiTheme.TextMuted;
        _lblProductoElegido.AutoSize = true;
        _lblProductoElegido.Margin = new Padding(0, 4, 0, 0);
        cardAdd.SetColumnSpan(_lblProductoElegido, 5);
        cardAdd.Controls.Add(_lblProductoElegido, 0, 2);

        var sep2 = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.CanvasBg };

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 54, Padding = new Padding(0, 10, 0, 0), BackColor = UiTheme.CanvasBg };
        var btnQuitar = UiTheme.CrearBoton("Quitar Ítem", UiTheme.Danger, 0, 36);
        btnQuitar.Dock = DockStyle.Left;
        btnQuitar.Click += (_, _) => QuitarItem();

        var btnConfirmar = UiTheme.CrearBoton("Registrar Compra", UiTheme.Success, 0, 36);
        btnConfirmar.Dock = DockStyle.Right;
        btnConfirmar.Click += (_, _) => Registrar();

        _lblTotal.Text = "Total Estimado: $ 0,00";
        _lblTotal.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        _lblTotal.ForeColor = UiTheme.TextDark;
        _lblTotal.Dock = DockStyle.Fill;
        _lblTotal.TextAlign = ContentAlignment.MiddleCenter;

        footer.Controls.Add(_lblTotal);
        footer.Controls.Add(btnQuitar);
        footer.Controls.Add(btnConfirmar);

        UiTheme.EstilizarGrid(_dgvItems);
        _dgvItems.Dock = DockStyle.Fill;

        body.Controls.Add(_dgvItems);
        body.Controls.Add(footer);
        body.Controls.Add(sep2);
        body.Controls.Add(cardAdd);
        body.Controls.Add(sep1);
        body.Controls.Add(cardCab);

        Controls.Add(body);
        Controls.Add(header);
    }

    private void CargarCombos()
    {
        try
        {
            _cboProveedor.DataSource = _app.ProveedorService.Listar(soloActivos: true);
            _cboProveedor.DisplayMember = nameof(Proveedor.DescripcionCombo);
            _cboProveedor.ValueMember = nameof(Proveedor.IdProveedor);
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }

    private void AbrirSelectorProducto()
    {
        using var picker = new FrmSeleccionarProducto(_app, _txtBuscarProducto.Text);
        if (picker.ShowDialog(this) == DialogResult.OK && picker.ProductoSeleccionado != null)
        {
            _productoSeleccionado = picker.ProductoSeleccionado;
            _txtBuscarProducto.Text = _productoSeleccionado.NombreDescriptivo;
            _lblProductoElegido.ForeColor = UiTheme.Primary;
            _lblProductoElegido.Font = UiTheme.FontBold;
            _lblProductoElegido.Text = $"Seleccionado: {_productoSeleccionado.DescripcionCompleta}";
            _numCantidad.Focus();
        }
    }

    private void AgregarItem()
    {
        if (_productoSeleccionado == null)
        {
            AbrirSelectorProducto();
            if (_productoSeleccionado == null) return;
        }
        if (_numCosto.Value <= 0)
        {
            MessageBox.Show(this, "Ingrese un costo unitario mayor a cero.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var prod = _productoSeleccionado;
        _items.Add(new ItemCompraInputDto
        {
            IdProducto = prod.IdProducto,
            Sku = prod.SkuTexto,
            ProductoDescripcion = prod.NombreDescriptivo,
            Cantidad = (int)_numCantidad.Value,
            CostoUnitario = _numCosto.Value
        });

        _productoSeleccionado = null;
        _txtBuscarProducto.Clear();
        _numCantidad.Value = 1;
        _numCosto.Value = 0;
        _lblProductoElegido.ForeColor = UiTheme.TextMuted;
        _lblProductoElegido.Font = UiTheme.FontSmall;
        _lblProductoElegido.Text = "Ítem agregado. Busque otro producto o registre la compra.";
        RefrescarGrilla();
    }

    private void QuitarItem()
    {
        if (_dgvItems.CurrentRow == null) return;
        int idx = _dgvItems.CurrentRow.Index;
        if (idx >= 0 && idx < _items.Count)
        {
            _items.RemoveAt(idx);
            RefrescarGrilla();
        }
    }

    private void RefrescarGrilla()
    {
        _dgvItems.DataSource = null;
        _dgvItems.DataSource = _items.Select(i => new
        {
            i.Sku,
            Producto = i.ProductoDescripcion,
            i.Cantidad,
            CostoUnitario = i.CostoUnitario,
            Subtotal = i.Cantidad * i.CostoUnitario
        }).ToList();

        if (_dgvItems.Columns["CostoUnitario"] != null) _dgvItems.Columns["CostoUnitario"]!.DefaultCellStyle.Format = "N2";
        if (_dgvItems.Columns["Subtotal"] != null) _dgvItems.Columns["Subtotal"]!.DefaultCellStyle.Format = "N2";

        var total = _items.Sum(i => i.Cantidad * i.CostoUnitario);
        _lblTotal.Text = $"Total Estimado: $ {total:N2}";
    }

    private void Registrar()
    {
        try
        {
            if (_cboProveedor.SelectedValue == null)
            {
                MessageBox.Show(this, "Debe seleccionar un proveedor activo.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            int idProv = Convert.ToInt32(_cboProveedor.SelectedValue);
            int idCompra = _app.CompraService.RegistrarCompra(idProv, _txtRemito.Text, _items);
            MessageBox.Show(this, $"Compra #{idCompra} registrada con éxito.\nEl stock de cada producto fue incrementado atómicamente.",
                "Compra Registrada", MessageBoxButtons.OK, MessageBoxIcon.Information);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }
}
