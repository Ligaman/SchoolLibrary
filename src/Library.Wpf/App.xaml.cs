using System;
using System.Windows;
using System.Windows.Threading;
using Library.Core;
using Library.Core.Domain;
using Library.Core.Services;

namespace Library.Wpf;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnUnhandledException;

        // Данните са в папката на потребителя: %LOCALAPPDATA%\SchoolLibrary\library.json
        var folder = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SchoolLibrary");
        var dataPath = System.IO.Path.Combine(folder, "library.json");

        LibraryService service;
        try
        {
            service = LibraryFactory.OpenFile(dataPath);
        }
        catch (LibraryException error)
        {
            MessageBox.Show(error.Message, "Училищна библиотека", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
            return;
        }

        var window = new MainWindow(service, dataPath);
        MainWindow = window;
        window.Show();
    }

    /// <summary>Последна защита: неочаквана грешка се показва като съобщение, а не затваря програмата.</summary>
    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show("Възникна неочаквана грешка:\n" + e.Exception.Message, "Училищна библиотека",
            MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
