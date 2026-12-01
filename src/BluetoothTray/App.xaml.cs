using System.Threading;
using System.Windows;
using WpfApplication = System.Windows.Application;

namespace BluetoothTray;

public partial class App : WpfApplication
{
    private Mutex? _instanceMutex;
    private bool _ownsInstanceMutex;

    protected override void OnStartup(StartupEventArgs e)
    {
#if DEBUG
        const string mutexName = "Local\\BluetoothTray.Debug";
#else
        const string mutexName = "Local\\BluetoothTray";
#endif
        _instanceMutex = new Mutex(initiallyOwned: true, mutexName, out bool isFirstInstance);
        if (!isFirstInstance)
        {
            _instanceMutex.Dispose();
            _instanceMutex = null;
            Shutdown();
            return;
        }

        _ownsInstanceMutex = true;
        base.OnStartup(e);
        MainWindow = new MainWindow();
        MainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_ownsInstanceMutex)
        {
            _instanceMutex?.ReleaseMutex();
        }

        _instanceMutex?.Dispose();
        base.OnExit(e);
    }
}
