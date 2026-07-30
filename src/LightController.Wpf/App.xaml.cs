using System.Windows;
using LightController.Core.Networking;
using LightController.Core.Protocols;
using LightController.Wpf.ViewModels;

namespace LightController.Wpf;

public partial class App : Application
{
    private TcpLightControllerClient? _client;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _client = new TcpLightControllerClient(new AsciiLightProtocol());
        var window = new MainWindow
        {
            DataContext = new MainViewModel(_client)
        };

        MainWindow = window;
        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _client?.DisposeAsync().AsTask().GetAwaiter().GetResult();
        base.OnExit(e);
    }
}

