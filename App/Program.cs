using Win10BottomMenu.Infrastructure;

namespace Win10BottomMenu.App;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        if (!SingleInstanceGuard.TryAcquire("Win10BottomMenu", out var instanceGuard))
        {
            MessageBox.Show("Win10BottomMenu läuft bereits.", "Win10BottomMenu",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using (instanceGuard)
        {
            var logger = new FileAppLogger();
            ConfigureGlobalExceptionHandling(logger);
            using var context = AppBootstrapper.Create(logger);
            Application.Run(context);
        }
    }

    private static void ConfigureGlobalExceptionHandling(FileAppLogger logger)
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, args) =>
        {
            logger.LogError("Unbehandelter Fehler im UI-Thread.", args.Exception);
            MessageBox.Show("Ein unerwarteter Fehler ist aufgetreten. Details wurden protokolliert.",
                "Win10BottomMenu", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Application.Exit();
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception exception)
            {
                logger.LogError("Unbehandelter schwerwiegender Fehler.", exception);
            }
        };
    }
}
