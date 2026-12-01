using FlowZapas.Domain.Entities;
using FlowZapas.Domain.Enums;
using FlowZapas.WinForms.UI;

namespace FlowZapas.WinForms.Forms;

public class FrmUsuarios : Form
{
    private readonly CompositionRoot _app;
    private readonly DataGridView _dgv = new();
    private readonly ComboBox _cboRol = new();
    private readonly TextBox _txtNombre = new();
    private readonly TextBox _txtDniCuit = new();
    private readonly TextBox _txtTel = new();
    private readonly TextBox _txtEmail = new();
    private readonly TextBox _txtUsername = new();
    private readonly TextBox _txtPassword = new();

    private readonly TextBox _txtCalle = new();
    private readonly TextBox _txtNumero = new();
    private readonly TextBox _txtPisoDepto = new();
    private readonly TextBox _txtBarrio = new();
    private readonly TextBox _txtLocalidad = new();
    private readonly TextBox _txtProvincia = new();
    private readonly TextBox _txtCp = new();

    private List<Usuario> _cache = new();
    private int? _idSeleccionado;

    public FrmUsuarios(CompositionRoot app)
    {
        _app = app;
        SuspendLayout();

        BackColor = UiTheme.CanvasBg;
        Font = UiTheme.FontBody;

        ConstruirUI();
        UiTheme.FinalizarLayoutDpi(this);

        CargarRoles();
        CargarUsuarios();
    }

    private void ConstruirUI()
    {
        var header = UiTheme.CrearHeaderModulo(
            "Gestión de Empleados y Cuentas de Usuario (RF-01)",
            "Exclusivo Dueño: alta de empleados con usuario/contraseña (PBKDF2), asignación de roles (DUENO, ENCARGADO, VENDEDOR), domicilio y baja lógica.");

        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(16)
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 360));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var panelForm = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.CardBg,
            Padding = new Padding(14),
            AutoScroll = true,
            Margin = new Padding(0, 0, 14, 0)
        };

        var tlp = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1 };
        tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        void AddControl(Control c, int bottomMargin = 6)
        {
            c.Margin = new Padding(0, 0, 0, bottomMargin);
            tlp.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlp.Controls.Add(c);
        }

        AddControl(new Label { Text = "Datos del Empleado y Cuenta", Font = UiTheme.FontSubtitle, ForeColor = UiTheme.Primary, AutoSize = true }, 8);

        void AddField(string lbl, Control ctrl, string ph = "")
        {
            AddControl(new Label { Text = lbl, AutoSize = true, Font = UiTheme.FontBold, ForeColor = UiTheme.TextDark }, 2);
            ctrl.Dock = DockStyle.Fill;
            if (ctrl is TextBox tb) tb.PlaceholderText = ph;
            AddControl(ctrl, 6);
        }

        _txtPassword.UseSystemPasswordChar = true;
        _cboRol.DropDownStyle = ComboBoxStyle.DropDownList;

        AddField("Rol del Empleado (*):", _cboRol);
        AddField("Nombre completo (*):", _txtNombre, "Ej: Lucas Gómez");
        AddField("DNI o CUIT:", _txtDniCuit, "Ej: 39123456 o 20-39123456-4");
        AddField("Teléfono:", _txtTel, "Ej: 381-5223344");
        AddField("Correo electrónico:", _txtEmail, "Ej: empleado@flowzapas.com");
        AddField("Usuario de acceso (*):", _txtUsername, "Sin espacios (mín. 3 car.)");
        AddField("Contraseña (alta o restablecer):", _txtPassword, "Mínimo 6 caracteres");

        AddControl(new Label { Text = "Domicilio del Empleado (DOMICILIO)", Font = UiTheme.FontSubtitle, ForeColor = UiTheme.Primary, AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 6);
        AddField("Calle:", _txtCalle, "Ej: 25 de Mayo");
        AddField("Número:", _txtNumero, "Ej: 640");
        AddField("Piso / Depto:", _txtPisoDepto, "Opcional");
        AddField("Barrio:", _txtBarrio, "Opcional");
        AddField("Localidad:", _txtLocalidad, "Ej: San Miguel de Tucumán");
        AddField("Provincia:", _txtProvincia, "Ej: Tucumán");
        AddField("Código Postal:", _txtCp, "Ej: 4000");

        var rowBtns = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
        var btnGuardar = UiTheme.CrearBoton("Guardar", UiTheme.Primary, 0, 34);
        btnGuardar.Margin = new Padding(0, 4, 8, 6);
        btnGuardar.Click += (_, _) => Guardar();
        rowBtns.Controls.Add(btnGuardar);

        var btnLimpiar = UiTheme.CrearBoton("Nuevo / Limpiar", UiTheme.Secondary, 0, 34);
        btnLimpiar.Margin = new Padding(0, 4, 0, 6);
        btnLimpiar.Click += (_, _) => Limpiar();
        rowBtns.Controls.Add(btnLimpiar);
        AddControl(rowBtns, 6);

        var btnResetPass = UiTheme.CrearBoton("Restablecer Contraseña", UiTheme.Warning, 0, 34);
        btnResetPass.Dock = DockStyle.Fill;
        btnResetPass.Click += (_, _) => RestablecerPassword();
        AddControl(btnResetPass, 6);

        var btnToggle = UiTheme.CrearBoton("Activar / Baja Lógica", UiTheme.Danger, 0, 34);
        btnToggle.Dock = DockStyle.Fill;
        btnToggle.Click += (_, _) => CambiarActivo();
        AddControl(btnToggle, 4);

        panelForm.Controls.Add(tlp);

        var panelGrid = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.CardBg,
            Padding = new Padding(12)
        };
        UiTheme.EstilizarGrid(_dgv);
        _dgv.Dock = DockStyle.Fill;
        _dgv.SelectionChanged += (_, _) => SeleccionarFila();
        panelGrid.Controls.Add(_dgv);

        body.Controls.Add(panelForm, 0, 0);
        body.Controls.Add(panelGrid, 1, 0);

        Controls.Add(body);
        Controls.Add(header);
    }

    private void CargarRoles()
    {
        try
        {
            var roles = _app.UsuarioService.ListarRoles();
            _cboRol.DataSource = roles;
            _cboRol.DisplayMember = nameof(Rol.NombreRol);
            _cboRol.ValueMember = nameof(Rol.IdRol);
            var vend = roles.FirstOrDefault(r => r.NombreRol == "VENDEDOR");
            if (vend != null) _cboRol.SelectedValue = vend.IdRol;
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }

    private void CargarUsuarios()
    {
        try
        {
            _cache = _app.UsuarioService.ListarTodos();
            _dgv.DataSource = _cache.Select(u => new
            {
                ID = u.IdUsuario,
                u.Nombre,
                Rol = u.RolesTexto,
                Usuario = u.Username,
                DniCuit = u.DniCuit ?? "—",
                Telefono = u.Telefono ?? "—",
                Domicilio = u.DomicilioTexto,
                FechaAlta = u.FechaAlta.ToString("dd/MM/yyyy"),
                Estado = u.Activo ? "ACTIVO" : "INACTIVO"
            }).ToList();
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }

    private void SeleccionarFila()
    {
        try
        {
            if (_dgv.CurrentRow == null) return;
            _idSeleccionado = Convert.ToInt32(_dgv.CurrentRow.Cells["ID"].Value);
            var u = _cache.FirstOrDefault(x => x.IdUsuario == _idSeleccionado);
            if (u == null) return;

            for (int i = 0; i < _cboRol.Items.Count; i++)
            {
                if (_cboRol.Items[i] is Rol r && u.RolesTexto.Contains(r.NombreRol, StringComparison.OrdinalIgnoreCase))
                {
                    _cboRol.SelectedIndex = i;
                    break;
                }
            }

            _txtNombre.Text = u.Nombre;
            _txtDniCuit.Text = u.DniCuit ?? "";
            _txtTel.Text = u.Telefono ?? "";
            _txtEmail.Text = u.Email ?? "";
            _txtUsername.Text = u.Username;
            _txtPassword.Clear();

            _txtCalle.Text = u.Domicilio?.Calle ?? "";
            _txtNumero.Text = u.Domicilio?.Numero ?? "";
            _txtPisoDepto.Text = u.Domicilio?.PisoDepto ?? "";
            _txtBarrio.Text = u.Domicilio?.Barrio ?? "";
            _txtLocalidad.Text = u.Domicilio?.Localidad ?? "";
            _txtProvincia.Text = u.Domicilio?.Provincia ?? "";
            _txtCp.Text = u.Domicilio?.CodigoPostal ?? "";
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }

    private void Limpiar()
    {
        try
        {
            _idSeleccionado = null;
            _txtNombre.Clear();
            _txtDniCuit.Clear();
            _txtTel.Clear();
            _txtEmail.Clear();
            _txtUsername.Clear();
            _txtPassword.Clear();
            _txtCalle.Clear();
            _txtNumero.Clear();
            _txtPisoDepto.Clear();
            _txtBarrio.Clear();
            _txtLocalidad.Clear();
            _txtProvincia.Clear();
            _txtCp.Clear();
            _dgv.ClearSelection();
            _txtNombre.Focus();
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }

    private Domicilio ConstruirDomicilio() => new()
    {
        Calle = _txtCalle.Text,
        Numero = _txtNumero.Text,
        PisoDepto = _txtPisoDepto.Text,
        Barrio = _txtBarrio.Text,
        Localidad = _txtLocalidad.Text,
        Provincia = _txtProvincia.Text,
        CodigoPostal = _txtCp.Text,
        TipoPersona = TipoPersonaDomicilio.EMPLEADO
    };

    private void Guardar()
    {
        try
        {
            if (_cboRol.SelectedValue == null) return;
            int idRol = Convert.ToInt32(_cboRol.SelectedValue);
            var dom = ConstruirDomicilio();

            if (_idSeleccionado == null)
            {
                _app.UsuarioService.CrearEmpleado(
                    _txtUsername.Text, _txtPassword.Text, _txtNombre.Text,
                    _txtDniCuit.Text, _txtTel.Text, _txtEmail.Text, idRol, dom);
                MessageBox.Show(this, "Empleado creado correctamente con contraseña hasheada (PBKDF2) y domicilio.", "Guardado", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                _app.UsuarioService.ActualizarEmpleado(
                    _idSeleccionado.Value, _txtUsername.Text, _txtNombre.Text,
                    _txtDniCuit.Text, _txtTel.Text, _txtEmail.Text, idRol, dom);
                MessageBox.Show(this, "Datos del empleado actualizados correctamente.", "Actualizado", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            CargarUsuarios();
            Limpiar();
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }

    private void RestablecerPassword()
    {
        try
        {
            if (_idSeleccionado == null)
            {
                MessageBox.Show(this, "Seleccione un empleado de la grilla.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            _app.UsuarioService.RestablecerPassword(_idSeleccionado.Value, _txtPassword.Text);
            _txtPassword.Clear();
            MessageBox.Show(this, "Contraseña actualizada con hash salado (PBKDF2).", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }

    private void CambiarActivo()
    {
        try
        {
            if (_idSeleccionado == null || _dgv.CurrentRow == null) return;
            bool esActivo = Convert.ToString(_dgv.CurrentRow.Cells["Estado"].Value) == "ACTIVO";
            _app.UsuarioService.CambiarEstadoActivo(_idSeleccionado.Value, !esActivo);
            CargarUsuarios();
        }
        catch (Exception ex) { UiTheme.MostrarError(this, ex); }
    }
}
