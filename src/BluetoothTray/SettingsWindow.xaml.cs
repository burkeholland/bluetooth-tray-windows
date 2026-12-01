using System.Windows;
using System.Windows.Controls;
using BluetoothTray.Services;

namespace BluetoothTray;

public partial class SettingsWindow : Window
{
    public SettingsWindow()
    {
        InitializeComponent();
        StartupCheckBox.IsChecked = StartupRegistration.IsEnabled();
    }

    private void StartupCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        if (IsLoaded && sender is System.Windows.Controls.CheckBox checkBox)
        {
            try
            {
                StartupRegistration.SetEnabled(checkBox.IsChecked == true);
            }
            catch (Exception exception)
            {
                System.Windows.MessageBox.Show(
                    $"Could not update the sign-in setting: {exception.Message}",
                    "Bluetooth Tray",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                checkBox.IsChecked = !checkBox.IsChecked;
            }
        }
    }

    private void Done_Click(object sender, RoutedEventArgs e) => Close();
}
