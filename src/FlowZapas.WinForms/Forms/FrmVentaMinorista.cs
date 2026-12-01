using System.Diagnostics;
using FlowZapas.Application.DTOs;
using FlowZapas.Domain.Entities;
using FlowZapas.Domain.Enums;
using FlowZapas.WinForms.UI;

namespace FlowZapas.WinForms.Forms;

public class FrmVentaMinorista : Form
{
    private readonly CompositionRoot _app;
    private readonly ComboBox _cboVendedor = new();
    private readonly CheckBox _chkConsumidorFinal = new();
    private readonly ComboBox _cboCliente = new();

    private readonly TextBox _txtBuscarProducto = new();
    private readonly Label _lblProductoElegido = new();
    private readonly NumericUpDown _numCantidad = new();
    private Producto? _productoSeleccionado;

    private readonly DataGridView _dgvItems = new();
    private readonly Label _lblTotal = new();

    private readonly ComboBox _cboTipoComprobante = new();
    private readonly ComboBox _cboTipoPago = new();
    private readonly NumericUpDown _numMontoPago = new();
    private readonly DataGridView _dgvPagos = new();
    private readonly Label _lblEstadoPago = new();

    private class LineaVenta
    {
        public int IdProducto { get; set; }
        public string Sku { get; set; } = string.Empty;
        public string Producto { get; set; } = string.Empty;
        public int StockActual { get; set; }
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal Subtotal => Cantidad * PrecioUnitario;
    }

    private readonly List<LineaVenta> _items = new();
    private readonly List<PagoInputDto> _pagos = new();

    public FrmVentaMinorista(CompositionRoot app)
    {
        _app = app;
        SuspendLayout();

        BackColor = UiTheme.CanvasBg;
        Font = UiTheme.FontBody;

        ConstruirUI();
        UiTheme.FinalizarLayoutDpi(this);
        CargarDatosIniciales();
    }

    private void ConstruirUI()
    {
        var header = UiTheme.CrearHeaderModulo(
            "VENTA Rápida",
            "Elija el vendedor responsable; cliente opcional (Consumidor Final). Descuenta stock al confirmar (admite stock negativo).");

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
        cardCab.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44));
        cardCab.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56));

        cardCab.Controls.Add(new Label
        {
            Text = "Vendedor que realiza la venta (Obligatorio):",
            AutoSize = true,
            Font = UiTheme.FontBold,
            ForeColor = UiTheme.TextDark,
            Margin = new Padding(0, 0, 14, 4)
        }, 0, 0);

        _chkConsumidorFinal.Text = "Consumidor Final (sin cargar datos del cliente)";
        _chkConsumidorFinal.AutoSize = true;
        _chkConsumidorFinal.Font = UiTheme.FontBold;
        _chkConsumidorFinal.ForeColor = UiTheme.Primary;
        _chkConsumidorFinal.Checked = true;
        _chkConsumidorFinal.Margin = new Padding(0, 0, 0, 4);
        _chkConsumidorFinal.CheckedChanged += (_, _) => _cboCliente.Enabled = !_chkConsumidorFinal.Checked;
        cardCab.Controls.Add(_chkConsumidorFinal, 1, 0);

        _cboVendedor.Dock = DockStyle.Fill;
        _cboVendedor.DropDownStyle = ComboBoxStyle.DropDownList;
        _cboVendedor.Margin = new Padding(0, 0, 14, 0);
        cardCab.Controls.Add(_cboVendedor, 0, 1);

        _cboCliente.Dock = DockStyle.Fill;
        _cboCliente.DropDownStyle = ComboBoxStyle.DropDownList;
        _cboCliente.Enabled = false;
        cardCab.Controls.Add(_cboCliente, 1, 1);

        var sep1 = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.CanvasBg };

        // Selector de producto tipo catálogo (sin ComboBox)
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
        _numCantidad.Maximum = 500;
        _numCantidad.Margin = new Padding(0, 2, 10, 4);
        cardProd.Controls.Add(_numCantidad, 2, 1);

        var btnAddProd = UiTheme.CrearBoton("+ Agregar", UiTheme.Primary, 0, 30);
        btnAddProd.Margin = new Padding(0, 0, 0, 4);
        btnAddProd.Click += (_, _) => AgregarProducto();
        cardProd.Controls.Add(btnAddProd, 3, 1);

        _lblProductoElegido.Text = "Producto seleccionado: Ninguno (busque en el catálogo para elegir)";
        _lblProductoElegido.Font = UiTheme.FontSmall;
        _lblProductoElegido.ForeColor = UiTheme.TextMuted;
        _lblProductoElegido.AutoSize = true;
        _lblProductoElegido.Margin = new Padding(0, 4, 0, 0);
        cardProd.SetColumnSpan(_lblProductoElegido, 4);
        cardProd.Controls.Add(_lblProductoElegido, 0, 2);

        var sep2 = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UiTheme.CanvasBg };

        var mainGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        mainGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var pnlCarrito = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.CardBg,
            Padding = new Padding(12),
            Margin = new Padding(0, 0, 12, 0)
        };
        var lblCarrito = new Label { Text = "Productos en esta Venta", Font = UiTheme.FontSubtitle, ForeColor = UiTheme.TextDark, Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(0, 0, 0, 8) };

        var pnlCarritoFoot = new Panel { Dock = DockStyle.Bottom, Height = 48, Padding = new Padding(0, 8, 0, 0) };
        var btnQuitar = UiTheme.CrearBoton("Quitar Ítem", UiTheme.Danger, 0, 34);
        btnQuitar.Click += (_, _) => QuitarItem();

        var btnLimpiar = UiTheme.CrearBoton("Vaciar Venta", UiTheme.Secondary, 0, 34);
        btnLimpiar.Click += (_, _) => LimpiarTodo();

        _lblTotal.Text = "TOTAL: $ 0,00";
        _lblTotal.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
        _lblTotal.ForeColor = UiTheme.Success;
        _lblTotal.Dock = DockStyle.Right;
        _lblTotal.AutoSize = true;
        _lblTotal.TextAlign = ContentAlignment.MiddleRight;

        var flowCarBtns = new FlowLayoutPanel { Dock = DockStyle.Left, AutoSize = true, WrapContents = false };
        btnQuitar.Margin = new Padding(0, 0, 8, 0);
        flowCarBtns.Controls.Add(btnQuitar);
        flowCarBtns.Controls.Add(btnLimpiar);

        pnlCarritoFoot.Controls.Add(_lblTotal);
        pnlCarritoFoot.Controls.Add(flowCarBtns);

        UiTheme.EstilizarGrid(_dgvItems);
        _dgvItems.Dock = DockStyle.Fill;

        pnlCarrito.Controls.Add(_dgvItems);
        pnlCarrito.Controls.Add(pnlCarritoFoot);
        pnlCarrito.Controls.Add(lblCarrito);

        var pnlCobro = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.CardBg,
            Padding = new Padding(14)
        };
        var lblCobroTit = new Label { Text = "Cobro Inmediato (100% - RN-07)", Font = UiTheme.FontSubtitle, ForeColor = UiTheme.TextDark, Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(0, 0, 0, 8) };

        var tlpCobro = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 2
        };
        tlpCobro.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        tlpCobro.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));

        void AddRowCobro(Control c1, Control? c2 = null, bool span = false)
        {
            tlpCobro.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            int r = tlpCobro.RowStyles.Count - 1;
            if (span)
            {
                tlpCobro.SetColumnSpan(c1, 2);
                tlpCobro.Controls.Add(c1, 0, r);
            }
            else
            {
                tlpCobro.Controls.Add(c1, 0, r);
                if (c2 != null) tlpCobro.Controls.Add(c2, 1, r);
            }
        }

        AddRowCobro(new Label { Text = "Tipo de Comprobante Interno:", AutoSize = true, Font = UiTheme.FontBold, Margin = new Padding(0, 0, 0, 3) }, span: true);
        _cboTipoComprobante.Dock = DockStyle.Fill;
        _cboTipoComprobante.DropDownStyle = ComboBoxStyle.DropDownList;
        _cboTipoComprobante.DataSource = Enum.GetValues(typeof(TipoComprobante));
        _cboTipoComprobante.Margin = new Padding(0, 0, 0, 8);
        AddRowCobro(_cboTipoComprobante, span: true);

        AddRowCobro(
            new Label { Text = "Medio de Pago:", AutoSize = true, Font = UiTheme.FontBold, Margin = new Padding(0, 0, 8, 3) },
            new Label { Text = "Monto ($):", AutoSize = true, Font = UiTheme.FontBold, Margin = new Padding(0, 0, 0, 3) });

        _cboTipoPago.Dock = DockStyle.Fill;
        _cboTipoPago.DropDownStyle = ComboBoxStyle.DropDownList;
        _cboTipoPago.Margin = new Padding(0, 0, 8, 6);
        _cboTipoPago.SelectedIndexChanged += (_, _) => ActualizarEstadoPago();

        _numMontoPago.Dock = DockStyle.Fill;
        _numMontoPago.Maximum = 99999999;
        _numMontoPago.DecimalPlaces = 2;
        _numMontoPago.ThousandsSeparator = true;
        _numMontoPago.Margin = new Padding(0, 0, 0, 6);
        AddRowCobro(_cboTipoPago, _numMontoPago);

        var flowPagoBtns = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Margin = new Padding(0, 0, 0, 6) };
        var btnAddPago = UiTheme.CrearBoton("+ Combinar Pago", UiTheme.Primary, 0, 30);
        btnAddPago.Margin = new Padding(0, 0, 6, 4);
        btnAddPago.Click += (_, _) => AgregarPago();
        flowPagoBtns.Controls.Add(btnAddPago);

        var btnQuitarPago = UiTheme.CrearBoton("Quitar Pago", UiTheme.Secondary, 0, 30);
        btnQuitarPago.Margin = new Padding(0, 0, 0, 4);
        btnQuitarPago.Click += (_, _) => QuitarPago();
        flowPagoBtns.Controls.Add(btnQuitarPago);
        AddRowCobro(flowPagoBtns, span: true);

        var lblTip = new Label
        {
            Text = "Tip: Si paga todo con un solo medio, elija el medio arriba y toque directamente 'Confirmar Venta'.",
            Font = UiTheme.FontSmall,
            ForeColor = UiTheme.TextMuted,
            AutoSize = true,
            MaximumSize = new Size(340, 0),
            Margin = new Padding(0, 0, 0, 8)
        };
        AddRowCobro(lblTip, span: true);

        var pnlCobroFoot = new Panel { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(0, 8, 0, 0) };
        var btnConfirmar = UiTheme.CrearBoton("Confirmar Venta y Descontar Stock", UiTheme.Success, 0, 42);
        btnConfirmar.Dock = DockStyle.Top;
        btnConfirmar.Click += (_, _) => ConfirmarVenta();

        _lblEstadoPago.Dock = DockStyle.Top;
        _lblEstadoPago.AutoSize = true;
        _lblEstadoPago.Font = UiTheme.FontBold;
        _lblEstadoPago.Padding = new Padding(0, 0, 0, 8);

        pnlCobroFoot.Controls.Add(btnConfirmar);
        pnlCobroFoot.Controls.Add(_lblEstadoPago);

        UiTheme.EstilizarGrid(_dgvPagos);
        _dgvPagos.Dock = DockStyle.Fill;

        pnlCobro.Controls.Add(_dgvPagos);
        pnlCobro.Controls.Add(pnlCobroFoot);
        pnlCobro.Controls.Add(tlpCobro);
        pnlCobro.Controls.Add(lblCobroTit);

        mainGrid.Controls.Add(pnlCarrito, 0, 0);
        mainGrid.Controls.Add(pnlCobro, 1, 0);

        body.Controls.Add(mainGrid);
        body.Controls.Add(sep2);
        body.Controls.Add(cardProd);
        body.Controls.Add(sep1);
        body.Controls.Add(cardCab);

        Controls.Add(body);
        Controls.Add(header);
    }

    private void CargarDatosIniciales()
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
            // Si es VENDEDOR puro, queda fijado su propio usuario logueado; DUENO y ENCARGADO pueden asignar otro vendedor si lo necesitan
            _cboVendedor.Enabled = actual.EsDueno || actual.EsEncargado;

            var clientes = _app.ClienteService.Listar(soloActivos: true)
                .Where(c => !c.EsConsumidorFinal)
                .ToList();
            _cboCliente.DataSource = clientes;
            _cboCliente.DisplayMember = nameof(Cliente.NombreCompleto);
            _cboCliente.ValueMember = nameof(Cliente.IdCliente);

            _cboTipoPago.DataSource = _app.PedidoService.ListarTiposPago();
            _cboTipoPago.DisplayMember = nameof(TipoPago.DescripcionCombo);
            _cboTipoPago.ValueMember = nameof(TipoPago.IdTipoPago);

            ActualizarEstadoPago();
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

    private void AgregarProducto()
    {
        if (_productoSeleccionado == null)
        {
            AbrirSelectorProducto();
            if (_productoSeleccionado == null) return;
        }

        var prod = _productoSeleccionado;
        int cant = (int)_numCantidad.Value;
        var existente = _items.FirstOrDefault(i => i.IdProducto == prod.IdProducto);
        if (existente != null)
            existente.Cantidad += cant;
        else
            _items.Add(new LineaVenta
            {
                IdProducto = prod.IdProducto,
                Sku = prod.SkuTexto,
                Producto = prod.NombreDescriptivo,
                StockActual = prod.Stock,
                Cantidad = cant,
                PrecioUnitario = prod.PrecioActual
            });

        _productoSeleccionado = null;
        _txtBuscarProducto.Clear();
        _numCantidad.Value = 1;
        _lblProductoElegido.ForeColor = UiTheme.TextMuted;
        _lblProductoElegido.Font = UiTheme.FontSmall;
        _lblProductoElegido.Text = "Producto agregado. Busque otro producto o confirme la venta.";
        RefrescarItems();
    }

    private void QuitarItem()
    {
        if (_dgvItems.CurrentRow == null) return;
        int idx = _dgvItems.CurrentRow.Index;
        if (idx >= 0 && idx < _items.Count)
        {
            _items.RemoveAt(idx);
            RefrescarItems();
        }
    }

    private void RefrescarItems()
    {
        _dgvItems.DataSource = null;
        _dgvItems.DataSource = _items.Select(i => new
        {
            i.Sku,
            i.Producto,
            Stock = i.StockActual,
            Cant = i.Cantidad,
            PrecioUnit = i.PrecioUnitario,
            i.Subtotal
        }).ToList();

        if (_dgvItems.Columns["PrecioUnit"] != null) _dgvItems.Columns["PrecioUnit"]!.DefaultCellStyle.Format = "N2";
        if (_dgvItems.Columns["Subtotal"] != null) _dgvItems.Columns["Subtotal"]!.DefaultCellStyle.Format = "N2";

        decimal total = _items.Sum(i => i.Subtotal);
        _lblTotal.Text = $"TOTAL: $ {total:N2}";
        decimal rest = Math.Max(0, total - _pagos.Sum(p => p.Monto));
        _numMontoPago.Value = Math.Min(_numMontoPago.Maximum, rest);
        ActualizarEstadoPago();
    }

    private void AgregarPago()
    {
        if (_cboTipoPago.SelectedItem is not TipoPago tp) return;
        if (_numMontoPago.Value <= 0)
        {
            MessageBox.Show(this, "Ingrese un monto mayor a cero.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _pagos.Add(new PagoInputDto
        {
            IdTipoPago = tp.IdTipoPago,
            NombreTipoPago = tp.NombrePago,
            Monto = _numMontoPago.Value,
            RecargoPorcentaje = tp.RecargoPorcentaje
        });
        RefrescarPagos();
    }

    private void QuitarPago()
    {
        if (_dgvPagos.CurrentRow == null) return;
        int idx = _dgvPagos.CurrentRow.Index;
        if (idx >= 0 && idx < _pagos.Count)
        {
            _pagos.RemoveAt(idx);
            RefrescarPagos();
        }
    }

    private void RefrescarPagos()
    {
        _dgvPagos.DataSource = null;
        _dgvPagos.DataSource = _pagos.Select(p => new
        {
            Medio = p.NombreTipoPago,
            Base = p.Monto,
            TasaPct = p.RecargoPorcentaje,
            ACobrar = p.MontoFinal
        }).ToList();
        if (_dgvPagos.Columns["Base"] != null) _dgvPagos.Columns["Base"]!.DefaultCellStyle.Format = "N2";
        if (_dgvPagos.Columns["TasaPct"] != null)
        {
            _dgvPagos.Columns["TasaPct"]!.HeaderText = "Tasa %";
            _dgvPagos.Columns["TasaPct"]!.DefaultCellStyle.Format = "+0.##'%';-0.##'%';0'%'";
        }
        if (_dgvPagos.Columns["ACobrar"] != null)
        {
            _dgvPagos.Columns["ACobrar"]!.HeaderText = "A Cobrar ($)";
            _dgvPagos.Columns["ACobrar"]!.DefaultCellStyle.Format = "N2";
        }

        decimal total = _items.Sum(i => i.Subtotal);
        decimal rest = Math.Max(0, total - _pagos.Sum(p => p.Monto));
        _numMontoPago.Value = Math.Min(_numMontoPago.Maximum, rest);
        ActualizarEstadoPago();
    }

    private void ActualizarEstadoPago()
    {
        decimal subtotal = _items.Sum(i => i.Subtotal);
        if (_pagos.Count == 0)
        {
            var tp = _cboTipoPago.SelectedItem as TipoPago;
            string medio = tp?.NombrePago ?? "seleccionado";
            decimal final = tp != null ? tp.CalcularMontoFinal(subtotal) : subtotal;
            decimal ajuste = final - subtotal;
            _lblEstadoPago.ForeColor = subtotal > 0 ? UiTheme.Primary : UiTheme.TextMuted;
            if (subtotal <= 0)
                _lblEstadoPago.Text = "Agregue productos para iniciar la venta.";
            else if (ajuste != 0)
                _lblEstadoPago.Text = $"Subtotal: $ {subtotal:N2} | {(ajuste > 0 ? "Interés" : "Desc.")}: {(ajuste > 0 ? "+" : "")}$ {ajuste:N2} -> TOTAL: $ {final:N2}";
            else
                _lblEstadoPago.Text = $"Cobro directo (100%): $ {final:N2} en {medio}";
        }
        else
        {
            decimal baseCubierta = _pagos.Sum(p => p.Monto);
            decimal totalFinal = _pagos.Sum(p => p.MontoFinal);
            decimal dif = subtotal - baseCubierta;
            _lblEstadoPago.ForeColor = dif == 0 ? UiTheme.Success : UiTheme.Danger;
            _lblEstadoPago.Text = $"Base cubierta: $ {baseCubierta:N2} (Falta: $ {dif:N2}) | TOTAL A COBRAR: $ {totalFinal:N2}";
        }
    }

    private void LimpiarTodo()
    {
        _items.Clear();
        _pagos.Clear();
        _productoSeleccionado = null;
        _txtBuscarProducto.Clear();
        _lblProductoElegido.ForeColor = UiTheme.TextMuted;
        _lblProductoElegido.Font = UiTheme.FontSmall;
        _lblProductoElegido.Text = "Producto seleccionado: Ninguno (busque en el catálogo para elegir)";
        RefrescarItems();
        RefrescarPagos();
    }

    private void ConfirmarVenta()
    {
        try
        {
            if (_cboVendedor.SelectedValue == null)
            {
                MessageBox.Show(this, "Debe seleccionar el vendedor que realiza la venta.", "Vendedor Obligatorio", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (_items.Count == 0)
            {
                MessageBox.Show(this, "Agregue al menos un producto a la venta.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int idVendedor = Convert.ToInt32(_cboVendedor.SelectedValue);
            int? idCliente = null;
            if (!_chkConsumidorFinal.Checked)
            {
                if (_cboCliente.SelectedValue == null)
                {
                    MessageBox.Show(this, "Seleccione un cliente registrado o marque 'Consumidor Final'.", "Cliente", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                idCliente = Convert.ToInt32(_cboCliente.SelectedValue);
            }

            var itemInputs = _items.Select(i => new ItemPedidoInputDto
            {
                IdProducto = i.IdProducto,
                Cantidad = i.Cantidad
            }).ToList();

            decimal total = _items.Sum(i => i.Subtotal);
            List<PagoInputDto> pagosAEnviar;

            if (_pagos.Count == 0)
            {
                if (_cboTipoPago.SelectedItem is not TipoPago tp)
                {
                    MessageBox.Show(this, "Seleccione un medio de pago.", "Pago", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                pagosAEnviar = new List<PagoInputDto>
                {
                    new() { IdTipoPago = tp.IdTipoPago, NombreTipoPago = tp.NombrePago, Monto = total, RecargoPorcentaje = tp.RecargoPorcentaje }
                };
            }
            else
            {
                pagosAEnviar = _pagos.ToList();
            }

            var tipoComp = (TipoComprobante)_cboTipoComprobante.SelectedItem!;
            var comp = _app.PedidoService.RegistrarVentaMinorista(idCliente, idVendedor, tipoComp, itemInputs, pagosAEnviar);

            var resp = MessageBox.Show(this,
                $"¡Venta registrada con éxito!\nOperación #{comp.IdPedido} – Comprobante N° {comp.NumeroComprobante}\nStock descontado automáticamente.\n\n¿Desea guardar y abrir el comprobante en PDF?",
                "VENTA Rápida Completada",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Information);

            if (resp == DialogResult.Yes)
            {
                using var sfd = new SaveFileDialog
                {
                    Filter = "Archivo PDF (*.pdf)|*.pdf",
                    FileName = $"Comprobante_Venta_{comp.IdPedido}.pdf",
                    Title = "Guardar Comprobante Comercial Interno (PDF)"
                };
                if (sfd.ShowDialog(this) == DialogResult.OK)
                {
                    _app.ComprobanteService.EmitirYExportarPdf(comp.IdPedido, tipoComp, sfd.FileName);
                    Process.Start(new ProcessStartInfo(sfd.FileName) { UseShellExecute = true });
                }
            }

            LimpiarTodo();
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }
}
