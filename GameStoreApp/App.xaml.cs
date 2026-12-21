using System;
using System.IO;
using System.Windows;
using GameStoreApp.Data;
using GameStoreApp.Services;
using GameStoreApp.Views;

namespace GameStoreApp;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            AppConfig.Load();
            DbInitializer.EnsureInitialized();

            if (e.Args.Length >= 2 && string.Equals(e.Args[0], "--capture-docs", StringComparison.OrdinalIgnoreCase))
            {
                string outDir = e.Args[1];
                Directory.CreateDirectory(outDir);
                try
                {
                    AutomationHarness.RunAcceptanceAndCapture(outDir);
                    File.WriteAllText(Path.Combine(outDir, "capture_status.txt"), "SUCCESS");
                    Shutdown(0);
                }
                catch (Exception ex)
                {
                    File.WriteAllText(Path.Combine(outDir, "capture_error.log"), ex.ToString());
                    Shutdown(1);
                }
                return;
            }

            var login = new LoginWindow();
            login.Show();
        }
        catch (Exception ex)
        {
            File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "startup_error.log"), ex.ToString());
            Shutdown(1);
        }
    }
}
