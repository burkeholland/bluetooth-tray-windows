using System.Drawing;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using BluetoothTray.Models;
using BluetoothTray.Services;
using Forms = System.Windows.Forms;

namespace BluetoothTray;

public partial class MainWindow : Window
{
    private readonly BluetoothDeviceCatalog _catalog;
    private readonly BluetoothAudioSelectionService _selection;
    private readonly Forms.NotifyIcon _trayIcon;
    private readonly DispatcherTimer _refreshTimer;
    private bool _refreshInProgress;
    private System.Drawing.Point? _popupAnchor;

    public MainWindow()
    {
        InitializeComponent();

        var audio = new WindowsAudioEndpointSource();
        _catalog = new BluetoothDeviceCatalog(audio, new WindowsBluetoothDeviceSource());
        _selection = new BluetoothAudioSelectionService(audio);
        _trayIcon = CreateTrayIcon();
        _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        _refreshTimer.Tick += async (_, _) => await RefreshDevicesAsync();

        // Create the native window without showing it, so Release builds start only
        // in the tray. Hiding during Loaded could leave an empty window on screen.
        new WindowInteropHelper(this).EnsureHandle();
        Dispatcher.BeginInvoke(async () =>
        {
            await RefreshDevicesAsync();
            _refreshTimer.Start();
        });
        SizeChanged += (_, _) =>
        {
            if (IsVisible)
            {
                PlacePopup();
            }
        };
        Closed += (_, _) => _trayIcon.Dispose();
    }

    private Forms.NotifyIcon CreateTrayIcon()
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Open Bluetooth", null, (_, _) => OpenPopup());
        menu.Items.Add("Refresh", null, async (_, _) => await RefreshDevicesAsync());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => Exit_Click(this, new RoutedEventArgs()));

        var icon = new Forms.NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "Bluetooth Tray",
            ContextMenuStrip = menu,
            Visible = true
        };
        icon.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left)
            {
                TogglePopup();
            }
        };
        return icon;
    }

    private async Task RefreshDevicesAsync()
    {
        if (_refreshInProgress)
        {
            return;
        }

        _refreshInProgress = true;
        try
        {
            var devices = await Task.Run(_catalog.GetDevicesAsync);
            DeviceList.ItemsSource = devices.Select(device => new DeviceRow(device)).ToArray();
            EmptyMessage.Visibility = devices.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            ErrorBanner.Visibility = Visibility.Collapsed;
        }
        catch (Exception exception)
        {
            ShowError($"Could not refresh devices: {exception.Message}");
        }
        finally
        {
            _refreshInProgress = false;
        }
    }

    private async void SelectDevice_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not DeviceRow row)
        {
            return;
        }

        await RunDeviceActionAsync(row, () => _selection.Select(row.Device), "Connecting...");
    }

    private async void DisconnectDevice_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not DeviceRow row)
        {
            return;
        }

        await RunDeviceActionAsync(row, () => _selection.Disconnect(row.Device), "Disconnecting...");
    }

    private async Task RunDeviceActionAsync(DeviceRow row, Action action, string status)
    {
        row.Status = status;
        ErrorBanner.Visibility = Visibility.Collapsed;
        try
        {
            await Task.Run(action);
            await RefreshDevicesAsync();
        }
        catch (Exception exception)
        {
            await RefreshDevicesAsync();
            ShowError($"{row.Name}: {exception.Message}");
        }
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e) =>
        await RefreshDevicesAsync();

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        var settings = new SettingsWindow { Owner = this };
        settings.ShowDialog();
    }

    private void About_Click(object sender, RoutedEventArgs e)
    {
        System.Windows.MessageBox.Show(
            "Bluetooth Tray\nPaired Bluetooth devices and quick audio switching.",
            "About Bluetooth Tray",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        _refreshTimer.Stop();
        _trayIcon.Visible = false;
        System.Windows.Application.Current.Shutdown();
    }

    private void TogglePopup()
    {
        if (IsVisible)
        {
            Hide();
            return;
        }

        OpenPopup();
    }

    public void OpenPopup()
    {
        _popupAnchor = Forms.Cursor.Position;
        PlacePopup();
        Show();
        PlacePopup();
        Activate();
    }

    // WinForms cursor and screen values are physical pixels, while WPF Left/Top are
    // scaled units. Positioning the native window in pixels avoids off-screen popups.
    private void PlacePopup()
    {
        if (_popupAnchor is not { } anchor)
        {
            return;
        }

        var handle = new WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero || !NativeMethods.GetWindowRect(handle, out var bounds))
        {
            return;
        }

        var location = TrayPopupPlacement.GetLocation(
            anchor,
            Forms.Screen.FromPoint(anchor).WorkingArea,
            new System.Drawing.Size(bounds.Right - bounds.Left, bounds.Bottom - bounds.Top));
        NativeMethods.SetWindowPos(
            handle,
            IntPtr.Zero,
            location.X,
            location.Y,
            0,
            0,
            NativeMethods.SwpNoSize | NativeMethods.SwpNoZOrder | NativeMethods.SwpNoActivate);
    }

    private void ShowError(string message)
    {
        ErrorBanner.Text = message;
        ErrorBanner.Visibility = Visibility.Visible;
    }

    private static class NativeMethods
    {
        public const uint SwpNoSize = 0x0001;
        public const uint SwpNoZOrder = 0x0004;
        public const uint SwpNoActivate = 0x0010;

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetWindowRect(IntPtr hWnd, out Rect rect);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetWindowPos(
            IntPtr hWnd,
            IntPtr hWndInsertAfter,
            int x,
            int y,
            int width,
            int height,
            uint flags);

        [StructLayout(LayoutKind.Sequential)]
        public struct Rect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }
    }

    private sealed class DeviceRow : INotifyPropertyChanged
    {
        private string _status;

        public DeviceRow(BluetoothDevice device)
        {
            Device = device;
            Name = device.Name;
            IsDefaultOutput = device.IsDefaultOutput;
            CanSelect = device.CanSelect;
            CanDisconnect = device.CanDisconnect;
            _status = $"{device.TypeLabel} - {device.ConnectionStatus}";
            ControlHint = device.CanSelect ? string.Empty :
                device.Kind == BluetoothDeviceKind.Audio ? "No usable audio output" : "Status only";
            ActionHint = device.CanSelect ? "Connect audio and set as output" :
                "Manage this device in Windows Bluetooth settings.";
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        public BluetoothDevice Device { get; }
        public string Name { get; }
        public bool CanSelect { get; }
        public bool CanDisconnect { get; }
        public string ControlHint { get; }
        public string ActionHint { get; }
        public bool IsDefaultOutput { get; }

        public string Status
        {
            get => _status;
            set
            {
                if (_status == value)
                {
                    return;
                }

                _status = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Status)));
            }
        }
    }
}
