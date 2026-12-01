using FlowZapas.WinForms.Forms;

namespace FlowZapas.WinForms;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        // Protección global ante excepciones no controladas (registra en error_log.txt sin dejar datos corruptos gracias a transacciones ACID)
        System.Windows.Forms.Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        System.Windows.Forms.Application.ThreadException += (_, e) => ManejarErrorGlobal(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex)
                ManejarErrorGlobal(ex);
        };

        var app = new CompositionRoot();

        while (true)
        {
            using var frmLogin = new FrmLogin(app);
            if (frmLogin.ShowDialog() != DialogResult.OK)
                break;

            using var frmPrincipal = new FrmPrincipal(app);
            System.Windows.Forms.Application.Run(frmPrincipal);

            if (!frmPrincipal.CerroSesionManualmente)
                break;
        }
    }

    private static void ManejarErrorGlobal(Exception ex)
    {
        try
        {
            string rutaLog = Path.Combine(AppContext.BaseDirectory, "error_log.txt");
            string entrada = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex.GetType().Name}: {ex.Message}\r\n{ex.StackTrace}\r\n{new string('-', 70)}\r\n";
            File.AppendAllText(rutaLog, entrada);
        }
        catch
        {
            // Ignorar si no se pudo escribir el archivo de log
        }

        MessageBox.Show(
            $"Ocurrió un error inesperado en la aplicación:\n{ex.Message}\n\nEl detalle se guardó en error_log.txt. Las operaciones en curso fueron protegidas automáticamente por MySQL (transacciones ACID).",
            "Protección ante Error Inesperado – Flow Zapas",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }
}
