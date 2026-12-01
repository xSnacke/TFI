using FlowZapas.Domain.Exceptions;
using MySqlConnector;

namespace FlowZapas.WinForms.UI;

public static class UiTheme
{
    public static readonly Color SidebarBg = Color.FromArgb(30, 41, 59);
    public static readonly Color SidebarHover = Color.FromArgb(51, 65, 85);
    public static readonly Color SidebarActive = Color.FromArgb(37, 99, 235);
    public static readonly Color CanvasBg = Color.FromArgb(241, 245, 249);
    public static readonly Color CardBg = Color.White;
    public static readonly Color Primary = Color.FromArgb(37, 99, 235);
    public static readonly Color Success = Color.FromArgb(22, 163, 74);
    public static readonly Color Warning = Color.FromArgb(217, 119, 6);
    public static readonly Color Danger = Color.FromArgb(220, 38, 38);
    public static readonly Color Secondary = Color.FromArgb(100, 116, 139);
    public static readonly Color TextDark = Color.FromArgb(15, 23, 42);
    public static readonly Color TextMuted = Color.FromArgb(100, 116, 139);

    public static readonly Font FontTitle = new("Segoe UI", 13.5F, FontStyle.Bold);
    public static readonly Font FontSubtitle = new("Segoe UI", 10.5F, FontStyle.Bold);
    public static readonly Font FontBody = new("Segoe UI", 9F, FontStyle.Regular);
    public static readonly Font FontBold = new("Segoe UI", 9F, FontStyle.Bold);
    public static readonly Font FontSmall = new("Segoe UI", 8.25F, FontStyle.Regular);

    public static void FinalizarLayoutDpi(Form form)
    {
        form.AutoScaleDimensions = new SizeF(96F, 96F);
        form.AutoScaleMode = AutoScaleMode.Dpi;
        form.ResumeLayout(false);
        form.PerformLayout();
    }

    public static int Escalar(Control ctrl, int px)
    {
        float factor = ctrl.DeviceDpi > 0 ? ctrl.DeviceDpi / 96f : 1f;
        return (int)Math.Round(px * factor);
    }

    public static Button CrearBoton(string texto, Color color, int width = 0, int height = 34)
    {
        var btn = new Button
        {
            Text = texto,
            BackColor = color,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = FontBold,
            Cursor = Cursors.Hand,
            Padding = new Padding(10, 4, 10, 4),
            TextAlign = ContentAlignment.MiddleCenter
        };
        btn.FlatAppearance.BorderSize = 0;

        if (width > 0)
        {
            btn.Size = new Size(width, height);
            btn.AutoSize = false;
        }
        else
        {
            btn.AutoSize = true;
            btn.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            btn.MinimumSize = new Size(90, height);
        }

        return btn;
    }

    public static void EstilizarGrid(DataGridView dgv)
    {
        dgv.BackgroundColor = Color.White;
        dgv.BorderStyle = BorderStyle.None;
        dgv.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        dgv.GridColor = Color.FromArgb(226, 232, 240);
        dgv.EnableHeadersVisualStyles = false;
        dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        dgv.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(30, 41, 59);
        dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        dgv.ColumnHeadersDefaultCellStyle.Font = FontBold;
        dgv.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 6, 6, 6);
        dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        dgv.DefaultCellStyle.Font = FontBody;
        dgv.DefaultCellStyle.ForeColor = TextDark;
        dgv.DefaultCellStyle.Padding = new Padding(6, 4, 6, 4);
        dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
        dgv.DefaultCellStyle.SelectionForeColor = TextDark;
        dgv.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
        dgv.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        dgv.RowHeadersVisible = false;
        dgv.AllowUserToAddRows = false;
        dgv.AllowUserToDeleteRows = false;
        dgv.ReadOnly = true;
        dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgv.MultiSelect = false;
        dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
    }

    public static Panel CrearHeaderModulo(string titulo, string subtitulo)
    {
        var panel = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = CardBg,
            Padding = new Padding(18, 10, 18, 10)
        };

        var lblSub = new Label
        {
            Text = subtitulo,
            Font = FontSmall,
            ForeColor = TextMuted,
            AutoSize = true,
            Dock = DockStyle.Top,
            Padding = new Padding(0, 2, 0, 0)
        };

        var lblTit = new Label
        {
            Text = titulo,
            Font = FontTitle,
            ForeColor = TextDark,
            AutoSize = true,
            Dock = DockStyle.Top
        };

        panel.Controls.Add(lblSub);
        panel.Controls.Add(lblTit);
        return panel;
    }

    public static void RegistrarErrorLog(Exception ex)
    {
        try
        {
            string rutaLog = Path.Combine(AppContext.BaseDirectory, "error_log.txt");
            string entrada = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex.GetType().Name}: {ex.Message}\r\n{ex.StackTrace}\r\n{new string('-', 70)}\r\n";
            File.AppendAllText(rutaLog, entrada);
        }
        catch { }
    }

    public static void MostrarError(IWin32Window owner, Exception ex)
    {
        if (ex is AuthorizationException)
        {
            MessageBox.Show(owner, ex.Message, "Acceso Denegado (RBAC)", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        else if (ex is DomainException)
        {
            MessageBox.Show(owner, ex.Message, "Validación de Regla de Negocio", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        else if (ex is MySqlException mysqlEx)
        {
            RegistrarErrorLog(mysqlEx);
            MessageBox.Show(owner,
                $"Error de base de datos MySQL ({mysqlEx.Number}):\n{mysqlEx.Message}\n\nVerifique que el servicio MySQL esté iniciado y que los parámetros en appsettings.json sean correctos.",
                "Error de Base de Datos", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        else
        {
            RegistrarErrorLog(ex);
            MessageBox.Show(owner, $"Ocurrió un error inesperado:\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
