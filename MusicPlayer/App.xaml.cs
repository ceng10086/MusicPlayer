using System.Configuration;
using System.Data;
using System.Windows;
using MusicPlayer.Services;

namespace MusicPlayer;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        
        // Initialize dependency injection
        ServiceLocator.Initialize();
        
        // Handle unhandled exceptions
        this.DispatcherUnhandledException += (sender, args) =>
        {
            MessageBox.Show($"Error: {args.Exception.Message}\n\nStack Trace:\n{args.Exception.StackTrace}", 
                          "Application Error", 
                          MessageBoxButton.OK, 
                          MessageBoxImage.Error);
            args.Handled = true;
        };
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // Clean up dependency injection
        ServiceLocator.Dispose();
        base.OnExit(e);
    }
}

