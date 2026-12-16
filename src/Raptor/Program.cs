using System.Runtime.InteropServices;
using Velopack;

namespace Raptor;

public static class Program
{
    [DllImport("Microsoft.ui.xaml.dll", ExactSpelling = true)]
    private static extern void XamlCheckProcessRequirements();

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int MessageBoxW(IntPtr hWnd, string text, string caption, uint type);

    [STAThread]
    public static void Main(string[] args)
    {
        try
        {
            // Velopack must run before WinUI initializes so install/update hooks are handled.
            VelopackApp.Build()
                .OnBeforeUninstallFastCallback(_ =>
                {
                    try { PrivilegedServiceBootstrap.RemoveInstalledService(); }
                    catch (Exception uninstallError) { PrivilegedServiceBootstrap.LogFailure(uninstallError); }
                })
                .Run();

            // The app already requires an elevated token. Keep the service binary in
            // Program Files and refresh it only when the bundled payload changes.
            try { PrivilegedServiceBootstrap.EnsureInstalled(); }
            catch (Exception serviceError) { PrivilegedServiceBootstrap.LogFailure(serviceError); }

            XamlCheckProcessRequirements();
            WinRT.ComWrappersSupport.InitializeComWrappers();
            Microsoft.UI.Xaml.Application.Start(_ =>
            {
                var dispatcher = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();
                var context = new Microsoft.UI.Dispatching.DispatcherQueueSynchronizationContext(dispatcher);
                SynchronizationContext.SetSynchronizationContext(context);
                new App();
            });
        }
        catch (Exception ex)
        {
            var logDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Raptor",
                "Logs");
            var logPath = Path.Combine(logDirectory, "startup.log");

            try
            {
                Directory.CreateDirectory(logDirectory);
                File.AppendAllText(logPath,
                    $"[{DateTimeOffset.Now:O}] Raptor startup failed.{Environment.NewLine}{ex}{Environment.NewLine}{Environment.NewLine}");
            }
            catch
            {
                // Preserve the original startup failure even if the log cannot be written.
            }

            Environment.ExitCode = 1;
            if (Environment.GetEnvironmentVariable("RAPTOR_NO_ERROR_DIALOG") != "1")
            {
                MessageBoxW(IntPtr.Zero,
                    $"Raptor couldn't start. A diagnostic log was saved to:{Environment.NewLine}{logPath}{Environment.NewLine}{Environment.NewLine}{ex.Message}",
                    "Raptor startup error",
                    0x10);
            }
        }
    }
}
