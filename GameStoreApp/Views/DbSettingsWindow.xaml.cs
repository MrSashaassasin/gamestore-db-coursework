using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GameStoreApp.Data;
using Npgsql;

namespace GameStoreApp.Views;

public partial class DbSettingsWindow : Window
{
    public DbSettingsWindow()
    {
        InitializeComponent();
        LoadFromConfig();
    }

    private void LoadFromConfig()
    {
        string prov = AppConfig.Current.Provider;
        CmbProvider.SelectedIndex = prov.Equals("PostgreSQL", StringComparison.OrdinalIgnoreCase) ? 1
            : (prov.Equals("Sqlite", StringComparison.OrdinalIgnoreCase) ? 2 : 0);

        try
        {
            var b = new NpgsqlConnectionStringBuilder(AppConfig.Current.PostgreSqlConnection);
            TxtHost.Text = b.Host ?? "localhost";
            TxtPort.Text = b.Port.ToString();
            TxtDatabase.Text = b.Database ?? "gamestore_db";
            TxtUser.Text = b.Username ?? "postgres";
            TxtPass.Password = b.Password ?? "";
        }
        catch
        {
            // Keep defaults
        }

        TxtStatus.Text = $"Активный режим: {AppConfig.ActiveProviderDescription}";
    }

    private string BuildConnString()
    {
        int port = int.TryParse(TxtPort.Text.Trim(), out int p) ? p : 5432;
        var b = new NpgsqlConnectionStringBuilder
        {
            Host = TxtHost.Text.Trim(),
            Port = port,
            Database = TxtDatabase.Text.Trim(),
            Username = TxtUser.Text.Trim(),
            Password = TxtPass.Password
        };
        return b.ConnectionString;
    }

    private void BtnTest_Click(object sender, RoutedEventArgs e)
    {
        string cs = BuildConnString();
        if (AppConfig.CanConnectPostgreSql(cs, out string err))
        {
            StatusBanner.Background = new SolidColorBrush(Color.FromRgb(236, 253, 245));
            TxtStatus.Foreground = new SolidColorBrush(Color.FromRgb(6, 95, 70));
            TxtStatus.Text = "Соединение с сервером PostgreSQL успешно установлено!";
        }
        else
        {
            StatusBanner.Background = new SolidColorBrush(Color.FromRgb(254, 242, 242));
            TxtStatus.Foreground = new SolidColorBrush(Color.FromRgb(153, 27, 27));
            TxtStatus.Text = $"Не удалось подключиться: {err}";
        }
    }

    private void BtnDeploy_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            string cs = BuildConnString();
            DbInitializer.DeployAndSeedPostgreSql(cs);
            StatusBanner.Background = new SolidColorBrush(Color.FromRgb(236, 253, 245));
            TxtStatus.Foreground = new SolidColorBrush(Color.FromRgb(6, 95, 70));
            TxtStatus.Text = $"База данных «{TxtDatabase.Text.Trim()}» и все 14 таблиц успешно развернуты в PostgreSQL!";
        }
        catch (Exception ex)
        {
            StatusBanner.Background = new SolidColorBrush(Color.FromRgb(254, 242, 242));
            TxtStatus.Foreground = new SolidColorBrush(Color.FromRgb(153, 27, 27));
            TxtStatus.Text = $"Ошибка развертывания: {ex.Message}";
        }
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        string tag = (CmbProvider.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "Auto";
        var settings = new DatabaseSettings
        {
            Provider = tag,
            PostgreSqlConnection = BuildConnString(),
            SqliteFile = AppConfig.Current.SqliteFile
        };
        AppConfig.Save(settings);
        DbInitializer.EnsureInitialized();
        DialogResult = true;
        Close();
    }
}
