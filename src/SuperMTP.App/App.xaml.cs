using System.Threading;
using System.Windows;
using SuperMTP.App.Services;
using SuperMTP.Engine;

namespace SuperMTP.App;

public partial class App : Application
{
    private Mutex?          _mutex;
    private TrayIconService? _tray;
    private PipeServer?     _pipe;
    private TransferQueue?  _queue;
    private MtpDeviceManager? _devices;
    private MainWindow?     _mainWindow;

    public static TransferQueue    TransferQueue =>
        ((App)Current)._queue!;
    public static MtpDeviceManager DeviceManager =>
        ((App)Current)._devices!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _mutex = new Mutex(true,
            "SuperMTP_SingleInstance", out bool isNew);

        if (!isNew)
        {
            if (e.Args.Length > 0)
                ForwardToPipe(e.Args);
            Shutdown();
            return;
        }

        _devices = new MtpDeviceManager();
        _queue   = new TransferQueue();
        _pipe    = new PipeServer();

        _pipe.FilesReceived += paths =>
            Dispatcher.Invoke(() =>
            {
                ShowMain();
                HandleFiles(paths);
            });

        _pipe.Start();

        _tray = new TrayIconService();
        _tray.ShowRequested  += ShowMain;
        _tray.ExitRequested  += Shutdown;
        _tray.ToggleEnabled  += on => _queue.IsEnabled = on;
        _tray.Initialize();

        SendToInstaller.EnsureInstalled();
        StartupManager.EnsureRegistered();

        if (e.Args.Length > 0)
        {
            var files = e.Args.Where(File.Exists).ToArray();
            if (files.Length > 0)
            { ShowMain(); HandleFiles(files); }
        }
    }

    public void HandleFiles(string[] paths)
    {
        if (_queue!.IsProcessing)
        {
            _queue.EnqueueFiles(paths);
            return;
        }

        var devList = _devices!.GetConnectedDevices();
        if (devList.Count == 0)
        {
            MessageBox.Show(
                "No phone found. Connect your Android phone " +
                "and make sure MTP mode is selected.",
                "SuperMTP", MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        DeviceInfo chosen;
        if (devList.Count == 1)
        {
            chosen = devList[0];
        }
        else
        {
            var picker = new DevicePickerWindow(devList);
            if (picker.ShowDialog() != true ||
                picker.SelectedDevice == null) return;
            chosen = picker.SelectedDevice;
        }

        _queue.SetTargetDevice(chosen.DeviceId);
        _queue.EnqueueFiles(paths);

        if (_mainWindow?.DataContext is
            ViewModels.TransferViewModel vm)
            vm.DeviceName = chosen.FriendlyName;
    }

    public void ShowMain()
    {
        if (_mainWindow == null || !_mainWindow.IsLoaded)
        {
            _mainWindow = new MainWindow();
            _mainWindow.Closed += (_, _) => _mainWindow = null;
        }
        _mainWindow.Show();
        _mainWindow.Activate();
        if (_mainWindow.WindowState == WindowState.Minimized)
            _mainWindow.WindowState = WindowState.Normal;
    }

    private void ForwardToPipe(string[] args)
    {
        try
        {
            var files = args.Where(File.Exists)
                            .Select(Path.GetFullPath)
                            .ToArray();
            if (files.Length == 0) return;
            using var pipe =
                new System.IO.Pipes.NamedPipeClientStream(
                    ".", PipeServer.PIPE_NAME,
                    System.IO.Pipes.PipeDirection.Out);
            pipe.Connect(3000);
            using var w = new System.IO.StreamWriter(pipe,
                System.Text.Encoding.UTF8);
            w.Write(string.Join('\n', files));
        }
        catch { }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        _pipe?.Dispose();
        _queue?.Dispose();
        _devices?.Dispose();
        _mutex?.ReleaseMutex();
        _mutex?.Dispose();
        base.OnExit(e);
    }
}
