using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace DBC.Parser.Gui;

public partial class App : Application
{
    public App()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
    }

    private static void OnDispatcherUnhandledException(
        object sender,
        DispatcherUnhandledExceptionEventArgs e)
    {
        var logPath = Path.Combine(AppContext.BaseDirectory, "gui-error.log");
        try
        {
            File.WriteAllText(logPath, e.Exception.ToString());
        }
        catch
        {
        }

        MessageBox.Show(
            $"{e.Exception.Message}{Environment.NewLine}{Environment.NewLine}详细信息已写入:{Environment.NewLine}{logPath}",
            "DBC 编辑器错误",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }
}
