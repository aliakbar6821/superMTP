using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using SuperMTP.Engine;

namespace SuperMTP.App.ViewModels;

public class TransferViewModel : INotifyPropertyChanged
{
    private readonly TransferQueue _queue;
    private string _deviceName    = "No device selected";
    private string _statusText    = "Ready — drop files or use Send To";
    private double _overallProgress;

    public TransferViewModel()
    {
        _queue = App.TransferQueue;
        Items  = new ObservableCollection<TransferItemViewModel>();

        _queue.ItemAdded           += OnItemAdded;
        _queue.TransferItemUpdated += OnItemUpdated;
        _queue.QueueCompleted      += OnQueueCompleted;
        _queue.ErrorOccurred       += msg => StatusText = msg;

        foreach (var item in _queue.Items)
            Items.Add(new TransferItemViewModel(item));

        ClearCompletedCommand = new RelayCommand(ClearCompleted);
        CancelAllCommand      = new RelayCommand(CancelAll);
    }

    public ObservableCollection<TransferItemViewModel> Items { get; }

    public string DeviceName
    {
        get => _deviceName;
        set { _deviceName = value; OnPC(); }
    }

    public string StatusText
    {
        get => _statusText;
        set { _statusText = value; OnPC(); }
    }

    public double OverallProgress
    {
        get => _overallProgress;
        set { _overallProgress = value; OnPC(); }
    }

    public ICommand ClearCompletedCommand { get; }
    public ICommand CancelAllCommand      { get; }

    public void HandleDroppedFiles(string[] paths)
    {
        var app = (App)Application.Current;
        app.HandleFiles(paths);
    }

    private void OnItemAdded(TransferItem item)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            Items.Add(new TransferItemViewModel(item));
            UpdateStatus();
        });
    }

    private void OnItemUpdated(TransferItem item)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            var vm = Items.FirstOrDefault(i => i.Id == item.Id);
            vm?.Refresh();
            UpdateOverallProgress();
            UpdateStatus();
        });
    }

    private void OnQueueCompleted()
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            StatusText      = "All transfers complete!";
            OverallProgress = 100;
        });
    }

    private void UpdateOverallProgress()
    {
        if (Items.Count == 0) { OverallProgress = 0; return; }
        var done    = Items.Count(i => i.Status is
            TransferStatus.Completed or
            TransferStatus.Failed or
            TransferStatus.Cancelled);
        var current = Items.FirstOrDefault(
            i => i.Status == TransferStatus.Transferring);
        var fraction = current?.ProgressPercent / 100.0 ?? 0;
        OverallProgress = (done + fraction) / Items.Count * 100.0;
    }

    private void UpdateStatus()
    {
        var pending     = Items.Count(i =>
            i.Status == TransferStatus.Pending);
        var transferring = Items.FirstOrDefault(i =>
            i.Status == TransferStatus.Transferring);

        if (transferring != null)
            StatusText =
                $"Sending: {transferring.FileName}  " +
                $"({pending} queued)";
        else if (pending > 0)
            StatusText = $"{pending} file(s) waiting...";
        else
        {
            var done   = Items.Count(i =>
                i.Status == TransferStatus.Completed);
            var failed = Items.Count(i =>
                i.Status == TransferStatus.Failed);
            StatusText = $"Done — {done} OK  {failed} failed";
        }
    }

    private void ClearCompleted()
    {
        _queue.ClearFinished();
        var remove = Items.Where(i => i.Status is
            TransferStatus.Completed or
            TransferStatus.Failed or
            TransferStatus.Cancelled).ToList();
        foreach (var v in remove) Items.Remove(v);
    }

    private void CancelAll()
    {
        foreach (var v in Items.Where(
            i => i.Status == TransferStatus.Pending))
            _queue.RemoveItem(v.Id);
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPC([CallerMemberName] string? n = null)
        => PropertyChanged?.Invoke(this,
               new PropertyChangedEventArgs(n));
}

public class TransferItemViewModel : INotifyPropertyChanged
{
    private readonly TransferItem _m;

    public TransferItemViewModel(TransferItem m)
    {
        _m = m;
        _m.PropertyChangedMini += name =>
        {
            OnPC(name);
            if (name == nameof(TransferItem.Status))
            {
                OnPC(nameof(StatusDisplay));
                OnPC(nameof(StatusColor));
            }
        };
    }

    public string          Id              => _m.Id;
    public string          FileName        => _m.FileName;
    public string          FileSizeDisplay => _m.FileSizeDisplay;
    public TransferStatus  Status          => _m.Status;
    public double          ProgressPercent => _m.ProgressPercent;
    public string?         ErrorMessage    => _m.ErrorMessage;

    public string StatusDisplay => Status switch
    {
        TransferStatus.Pending      => "Queued",
        TransferStatus.Transferring => $"{ProgressPercent:F0}%",
        TransferStatus.Completed    => "Done",
        TransferStatus.Failed       => "Failed",
        TransferStatus.Cancelled    => "Cancelled",
        _                           => ""
    };

    public Brush StatusColor => Status switch
    {
        TransferStatus.Completed    =>
            new SolidColorBrush(Color.FromRgb(0x4C, 0xAF, 0x50)),
        TransferStatus.Failed       =>
            new SolidColorBrush(Color.FromRgb(0xF4, 0x43, 0x36)),
        TransferStatus.Transferring =>
            new SolidColorBrush(Color.FromRgb(0x42, 0xA5, 0xF5)),
        TransferStatus.Cancelled    =>
            new SolidColorBrush(Color.FromRgb(0xFF, 0x98, 0x00)),
        _                           =>
            new SolidColorBrush(Color.FromRgb(0xB0, 0xB0, 0xB0))
    };

    public void Refresh()
    {
        OnPC(nameof(Status));
        OnPC(nameof(StatusDisplay));
        OnPC(nameof(StatusColor));
        OnPC(nameof(ProgressPercent));
        OnPC(nameof(ErrorMessage));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPC([CallerMemberName] string? n = null)
        => PropertyChanged?.Invoke(this,
               new PropertyChangedEventArgs(n));
}
