using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using WpfApplication = System.Windows.Application;

namespace BluetoothTray;

public partial class App : WpfApplication
{
#if DEBUG
    private const string InstanceName = "Local\\BluetoothTray.Debug";
#else
    private const string InstanceName = "Local\\BluetoothTray";
#endif
    private const string OpenMenuSignalName = InstanceName + ".OpenMenu";
    private const int AllowAnyProcess = -1;

    private Mutex? _instanceMutex;
    private bool _ownsInstanceMutex;
    private EventWaitHandle? _openMenuSignal;
    private RegisteredWaitHandle? _openMenuWait;

    protected override void OnStartup(StartupEventArgs e)
    {
        _instanceMutex = new Mutex(initiallyOwned: true, InstanceName, out bool isFirstInstance);
        if (!isFirstInstance)
        {
            _instanceMutex.Dispose();
            _instanceMutex = null;
            OpenRunningInstanceMenu();
            Shutdown();
            return;
        }

        _ownsInstanceMutex = true;
        _openMenuSignal = new EventWaitHandle(false, EventResetMode.AutoReset, OpenMenuSignalName);
        base.OnStartup(e);
        var window = new MainWindow();
        MainWindow = window;
#if DEBUG
        window.Show();
#endif
        _openMenuWait = ThreadPool.RegisterWaitForSingleObject(
            _openMenuSignal,
            (_, _) => Dispatcher.BeginInvoke(window.OpenPopup),
            null,
            Timeout.Infinite,
            executeOnlyOnce: false);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _openMenuWait?.Unregister(null);
        _openMenuSignal?.Dispose();
        if (_ownsInstanceMutex)
        {
            _instanceMutex?.ReleaseMutex();
        }

        _instanceMutex?.Dispose();
        base.OnExit(e);
    }

    // Launching the app again opens the running instance's menu, which also helps
    // when Windows hides a new tray icon in the notification-area overflow.
    private static void OpenRunningInstanceMenu()
    {
        if (!EventWaitHandle.TryOpenExisting(OpenMenuSignalName, out var signal))
        {
            return;
        }

        using (signal)
        {
            AllowSetForegroundWindow(AllowAnyProcess);
            signal.Set();
        }
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AllowSetForegroundWindow(int processId);
}
