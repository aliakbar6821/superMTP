using System.Windows;
using System.Windows.Input;
using SuperMTP.Engine;

namespace SuperMTP.App;

public partial class DevicePickerWindow : Window
{
    public DeviceInfo? SelectedDevice { get; private set; }

    public DevicePickerWindow(List<DeviceInfo> devices)
    {
        InitializeComponent();
        DeviceList.ItemsSource = devices;
        if (devices.Count > 0)
            DeviceList.SelectedIndex = 0;
    }

    private void Select_Click(object s, RoutedEventArgs e)
    {
        SelectedDevice = DeviceList.SelectedItem as DeviceInfo;
        if (SelectedDevice != null)
        { DialogResult = true; Close(); }
    }

    private void Cancel_Click(object s, RoutedEventArgs e)
    { DialogResult = false; Close(); }

    private void DeviceList_MouseDoubleClick(
        object s, MouseButtonEventArgs e)
        => Select_Click(s, e);
}
