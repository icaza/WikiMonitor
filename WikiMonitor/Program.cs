using System.Globalization;
using WikiMonitor.Core;

namespace WikiMonitor;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // A single instance: avoids duplicate connections to Wikimedia and concurrent settings writes.
        using var mutex = new Mutex(initiallyOwned: true, @"Local\WikiMonitor.SingleInstance", out bool first);
        if (!first)
        {
            MessageBox.Show("WikiMonitor is already running.", AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        // The interface and every generated report use en-US.
        CultureInfo culture = CultureInfo.GetCultureInfo("en-US");
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
        {
            ErrorLog.Write("Unhandled UI exception", e.Exception);
            MessageBox.Show("An unexpected error occurred. It was written to the error log.\n\n" + e.Exception.Message,
                AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
        };
        AppDomain.CurrentDomain.UnhandledException += (_, e) => ErrorLog.Write("Fatal exception", e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            ErrorLog.Write("Unobserved task exception", e.Exception);
            e.SetObserved();
        };

        ApplicationConfiguration.Initialize();
        Application.SetColorMode(SystemColorMode.Dark);
        Application.Run(new MainForm());
    }
}
