using FlowZapas.Application.DTOs;
using FlowZapas.Domain.Entities;
using FlowZapas.WinForms.UI;

namespace FlowZapas.WinForms.Forms;

public class FrmPedidoEditor : Form
{
    private readonly CompositionRoot _app;
    private readonly int? _idPedidoEditar;
    private readonly ComboBox _cboVendedor = new();
    private readonly CheckBox _chkConsumidorFinal = new();
    private readonly ComboBox _cboCliente = new();

    private readonly TextBox _txtBuscarProducto = new();
    private readonly Label _lblProductoElegido = new();
    private readonly NumericUpDown _numCantidad = new();
    private Producto? _productoSeleccionado;

    private readonly DataGridView _dgvLineas = new();
    private readonly Label _lblTotal = new();

    private class LineaGrid
    {
        public int IdProducto { get; set; }
        public string Sku { get; set; } = string.Empty;
        public string Producto { get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal Subtotal => Cantidad * PrecioUnitario;
    }

    private readonly List<LineaGrid> _lineas = new();

    public FrmPedidoEditor(CompositionRoot app, int? idPedidoEditar = null)
    {
        _app = app;
        _idPedidoEditar = idPedidoEditar;
        SuspendLayout();

        Text = idPedidoEditar.HasValue ? $"Editar Pedido Borrador #{idPedidoEditar}" : "Nuevo Pedido en Borrador (RN-04)";
        ClientSize = new Size(920, 640);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = UiTheme.CanvasBg;
        Font = UiTheme.FontBody;

        ConstruirUI();
        UiTheme.FinalizarLayoutDpi(this);
        CargarCombosYExistente();
    }

    private void ConstruirUI()
    {
        var header = UiTheme.CrearHeaderModulo(
            _idPedidoEditar.HasValue ? $"Editar Borrador #{_idPedidoEditar}" : "Nuevo Pedido en Borrador",
            "RN-03/RN-04/RN-05: Seleccione el vendedor, cliente (o Consumidor Final) y busque productos en el catálogo. El stock se descuenta al confirmar.");

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16), BackColor = UiTheme.CanvasBg };

        var cardCli = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 2,
            RowCount = 2,
            BackColor = UiTheme.CardBg,
            Padding = new Padding(14, 10, 14, 12)
        };
        cardCli.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        cardCli.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));

        cardCli.Controls.Add(new Label { Text = "Vendedor responsable (Obligatorio):", AutoSize = true, Font = UiTheme.FontBold, Margin = new Padding(0, 0, 12, 4) }, 0, 0);

        _chkConsumidorFinal.Text = "Consumidor Final (sin datos de cliente)";
        _chkConsumidorFinal.AutoSize = true;
        _chkConsumidorFinal.Font = UiTheme.FontBold;
        _chkConsumidorFinal.ForeColor = UiTheme.Primary;
        _chkConsumidorFinal.Margin = new Padding(0, 0, 0, 4);
        _chkConsumidorFinal.CheckedChanged += (_, _) => _cboCliente.Enabled = !_chkConsumidorFinal.Checked;
        cardCli.Controls.Add(_chkConsumidorFinal, 1, 0);

        _cboVendedor.Dock = DockStyle.Fill;
        _cboVendedor.DropDownStyle = ComboBoxStyle.DropDownList;
        _cboVendedor.Margin = new Padding(0, 0, 12, 0);
        cardCli.Controls.Add(_cboVendedor, 0, 1);

        _cboCliente.Dock = DockStyle.Fill;
        _cboCliente.DropDownStyle = ComboBoxStyle.DropDownList;
        cardCli.Controls.Add(_cboCliente, 1, 1);

        var sep1 = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.CanvasBg };

        var cardProd = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 4,
            RowCount = 3,
            BackColor = UiTheme.CardBg,
            Padding = new Padding(14, 10, 14, 10)
        };
        cardProd.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        cardProd.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        cardProd.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 95));
        cardProd.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        cardProd.Controls.Add(new Label { Text = "Buscar Producto (escriba y presione Enter o toque 'Buscar en Catálogo'):", AutoSize = true, Font = UiTheme.FontBold, Margin = new Padding(0, 0, 10, 4) }, 0, 0);
        cardProd.Controls.Add(new Label { Text = "Cantidad:", AutoSize = true, Font = UiTheme.FontBold, Margin = new Padding(0, 0, 10, 4) }, 2, 0);

        _txtBuscarProducto.Dock = DockStyle.Fill;
        _txtBuscarProducto.PlaceholderText = "Ej: Nike, Khamrah, R29, Venzo...";
        _txtBuscarProducto.Margin = new Padding(0, 2, 8, 4);
        _txtBuscarProducto.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                AbrirSelectorProducto();
            }
        };
        cardProd.Controls.Add(_txtBuscarProducto, 0, 1);

        var btnBuscarCatalogo = UiTheme.CrearBoton("Buscar en Catálogo...", UiTheme.SidebarBg, 0, 30);
        btnBuscarCatalogo.Margin = new Padding(0, 0, 10, 4);
        btnBuscarCatalogo.Click += (_, _) => AbrirSelectorProducto();
        cardProd.Controls.Add(btnBuscarCatalogo, 1, 1);

        _numCantidad.Dock = DockStyle.Fill;
        _numCantidad.Minimum = 1;
        _numCantidad.Maximum = 1000;
        _numCantidad.Margin = new Padding(0, 2, 10, 4);
        cardProd.Controls.Add(_numCantidad, 2, 1);

        var btnAdd = UiTheme.CrearBoton("+ Agregar", UiTheme.Primary, 0, 30);
        btnAdd.Margin = new Padding(0, 0, 0, 4);
        btnAdd.Click += (_, _) => AgregarLinea();
        cardProd.Controls.Add(btnAdd, 3, 1);

        _lblProductoElegido.Text = "Producto seleccionado: Ninguno (busque en el catálogo para elegir)";
        _lblProductoElegido.Font = UiTheme.FontSmall;
        _lblProductoElegido.ForeColor = UiTheme.TextMuted;
        _lblProductoElegido.AutoSize = true;
        _lblProductoElegido.Margin = new Padding(0, 4, 0, 0);
        cardProd.SetColumnSpan(_lblProductoElegido, 4);
        cardProd.Controls.Add(_lblProductoElegido, 0, 2);

        var sep2 = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.CanvasBg };

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 54, Padding = new Padding(0, 10, 0, 0), BackColor = UiTheme.CanvasBg };
        var btnQuitar = UiTheme.CrearBoton("Quitar Línea", UiTheme.Danger, 0, 36);
        btnQuitar.Dock = DockStyle.Left;
        btnQuitar.Click += (_, _) => QuitarLinea();

        var btnGuardar = UiTheme.CrearBoton("Guardar Borrador", UiTheme.Success, 0, 36);
        btnGuardar.Dock = DockStyle.Right;
        btnGuardar.Click += (_, _) => Guardar();

        _lblTotal.Text = "Total Pedido: $ 0,00";
        _lblTotal.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        _lblTotal.Dock = DockStyle.Fill;
        _lblTotal.TextAlign = ContentAlignment.MiddleCenter;

        footer.Controls.Add(_lblTotal);
        footer.Controls.Add(btnQuitar);
        footer.Controls.Add(btnGuardar);

        UiTheme.EstilizarGrid(_dgvLineas);
        _dgvLineas.Dock = DockStyle.Fill;

        body.Controls.Add(_dgvLineas);
        body.Controls.Add(footer);
        body.Controls.Add(sep2);
        body.Controls.Add(cardProd);
        body.Controls.Add(sep1);
        body.Controls.Add(cardCli);

        Controls.Add(body);
        Controls.Add(header);
    }

    private void CargarCombosYExistente()
    {
        try
        {
            var vendedores = _app.UsuarioService.ListarVendedoresActivos();
            _cboVendedor.DataSource = vendedores;
            _cboVendedor.DisplayMember = nameof(Usuario.DisplayCombo);
            _cboVendedor.ValueMember = nameof(Usuario.IdUsuario);
            var actual = _app.Sesion.ObtenerUsuarioAutenticado();
            if (vendedores.Any(v => v.IdUsuario == actual.IdUsuario))
                _cboVendedor.SelectedValue = actual.IdUsuario;
            _cboVendedor.Enabled = actual.EsDueno || actual.EsEncargado;

            var clientes = _app.ClienteService.Listar(soloActivos: true)
                .Where(c => !c.EsConsumidorFinal)
                .ToList();
            _cboCliente.DataSource = clientes;
            _cboCliente.DisplayMember = nameof(Cliente.NombreCompleto);
            _cboCliente.ValueMember = nameof(Cliente.IdCliente);

            if (clientes.Count == 0)
                _chkConsumidorFinal.Checked = true;

            if (_idPedidoEditar.HasValue)
            {
                var ped = _app.PedidoService.ObtenerConDetalles(_idPedidoEditar.Value);
                if (ped != null)
                {
                    _cboVendedor.SelectedValue = ped.IdUsuario;
                    if (ped.ClienteDniCuit == Cliente.DniConsumidorFinal)
                    {
                        _chkConsumidorFinal.Checked = true;
                    }
                    else
                    {
                        _chkConsumidorFinal.Checked = false;
                        _cboCliente.SelectedValue = ped.IdCliente;
                    }

                    foreach (var d in ped.Detalles)
                    {
                        _lineas.Add(new LineaGrid
                        {
                            IdProducto = d.IdProducto,
                            Sku = d.Sku ?? "",
                            Producto = d.ProductoDescripcion ?? "",
                            Cantidad = d.Cantidad,
                            PrecioUnitario = d.PrecioUnitarioPedido
                        });
                    }
                    RefrescarGrilla();
                }
            }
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

    private void AgregarLinea()
    {
        if (_productoSeleccionado == null)
        {
            AbrirSelectorProducto();
            if (_productoSeleccionado == null) return;
        }

        var prod = _productoSeleccionado;
        int cant = (int)_numCantidad.Value;

        var existente = _lineas.FirstOrDefault(l => l.IdProducto == prod.IdProducto);
        if (existente != null)
        {
            existente.Cantidad += cant;
        }
        else
        {
            _lineas.Add(new LineaGrid
            {
                IdProducto = prod.IdProducto,
                Sku = prod.SkuTexto,
                Producto = prod.NombreDescriptivo,
                Cantidad = cant,
                PrecioUnitario = prod.PrecioActual
            });
        }

        _productoSeleccionado = null;
        _txtBuscarProducto.Clear();
        _numCantidad.Value = 1;
        _lblProductoElegido.ForeColor = UiTheme.TextMuted;
        _lblProductoElegido.Font = UiTheme.FontSmall;
        _lblProductoElegido.Text = "Producto agregado. Busque otro producto o guarde el borrador.";
        RefrescarGrilla();
    }

    private void QuitarLinea()
    {
        if (_dgvLineas.CurrentRow == null) return;
        int idx = _dgvLineas.CurrentRow.Index;
        if (idx >= 0 && idx < _lineas.Count)
        {
            _lineas.RemoveAt(idx);
            RefrescarGrilla();
        }
    }

    private void RefrescarGrilla()
    {
        _dgvLineas.DataSource = null;
        _dgvLineas.DataSource = _lineas.Select(l => new
        {
            l.Sku,
            l.Producto,
            l.Cantidad,
            PrecioUnitario = l.PrecioUnitario,
            l.Subtotal
        }).ToList();

        if (_dgvLineas.Columns["PrecioUnitario"] != null) _dgvLineas.Columns["PrecioUnitario"]!.DefaultCellStyle.Format = "N2";
        if (_dgvLineas.Columns["Subtotal"] != null) _dgvLineas.Columns["Subtotal"]!.DefaultCellStyle.Format = "N2";

        _lblTotal.Text = $"Total Pedido: $ {_lineas.Sum(l => l.Subtotal):N2}";
    }

    private void Guardar()
    {
        try
        {
            if (_cboVendedor.SelectedValue == null)
            {
                MessageBox.Show(this, "RN-14: Debe seleccionar el vendedor responsable.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            int idVendedor = Convert.ToInt32(_cboVendedor.SelectedValue);

            int? idCliente = null;
            if (!_chkConsumidorFinal.Checked)
            {
                if (_cboCliente.SelectedValue == null)
                {
                    MessageBox.Show(this, "Seleccione un cliente registrado o marque 'Consumidor Final'.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                idCliente = Convert.ToInt32(_cboCliente.SelectedValue);
            }

            var inputs = _lineas.Select(l => new ItemPedidoInputDto
            {
                IdProducto = l.IdProducto,
                Cantidad = l.Cantidad,
                PrecioCongeladoExistente = l.PrecioUnitario
            }).ToList();

            if (_idPedidoEditar.HasValue)
            {
                _app.PedidoService.ActualizarBorrador(_idPedidoEditar.Value, idCliente, idVendedor, inputs);
                MessageBox.Show(this, $"Borrador #{_idPedidoEditar} actualizado correctamente.", "Guardado", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                int idNuevo = _app.PedidoService.CrearBorrador(idCliente, idVendedor, inputs);
                MessageBox.Show(this, $"Pedido #{idNuevo} guardado en estado BORRADOR (sin descontar stock todavía).", "Borrador Creado", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }
}
