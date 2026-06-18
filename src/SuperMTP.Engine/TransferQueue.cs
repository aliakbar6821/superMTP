namespace SuperMTP.Engine;

/// <summary>
/// Thread-safe queue. Processes files one by one
/// through a SINGLE MTP session.
/// This prevents the Android "device busy" error.
/// </summary>
public sealed class TransferQueue : IDisposable
{
    private readonly object _lock = new();
    private readonly List<TransferItem> _items = new();
    private readonly CancellationTokenSource _cts = new();
    private readonly SemaphoreSlim _signal = new(0);

    private MtpTransferSession? _session;
    private MtpDeviceManager?   _deviceManager;
    private string? _targetDeviceId;
    private string? _destinationFolderId;
    private Task?   _processingTask;
    private bool    _disposed;

    public bool IsEnabled { get; set; } = true;

    public event Action<TransferItem>? ItemAdded;
    public event Action<TransferItem>? TransferItemUpdated;
    public event Action?               QueueCompleted;
    public event Action<string>?       ErrorOccurred;

    public bool IsProcessing =>
        _processingTask != null && !_processingTask.IsCompleted;

    public IReadOnlyList<TransferItem> Items
    {
        get { lock (_lock) return _items.ToList().AsReadOnly(); }
    }

    public void SetTargetDevice(string deviceId)
    {
        lock (_lock)
        {
            if (_targetDeviceId != null && _targetDeviceId != deviceId)
                CloseSession();
            _targetDeviceId = deviceId;
        }
    }

    public void EnqueueFiles(IEnumerable<string> paths)
    {
        if (!IsEnabled) return;

        lock (_lock)
        {
            foreach (var p in paths)
            {
                if (!File.Exists(p)) continue;
                var item = new TransferItem
                {
                    SourceFilePath = p,
                    FileSizeBytes  = new FileInfo(p).Length
                };
                _items.Add(item);
                ItemAdded?.Invoke(item);
                _signal.Release();
            }
        }

        if (_processingTask == null || _processingTask.IsCompleted)
            _processingTask = Task.Run(ProcessLoopAsync);
    }

    public bool RemoveItem(string itemId)
    {
        lock (_lock)
        {
            var item = _items.FirstOrDefault(i => i.Id == itemId);
            if (item == null || item.Status == TransferStatus.Transferring)
                return false;
            item.Status = TransferStatus.Cancelled;
            return true;
        }
    }

    public void ClearFinished()
    {
        lock (_lock)
            _items.RemoveAll(i => i.Status is
                TransferStatus.Completed or
                TransferStatus.Failed or
                TransferStatus.Cancelled);
    }

    private async Task ProcessLoopAsync()
    {
        while (!_cts.IsCancellationRequested)
        {
            try
            {
                await _signal.WaitAsync(_cts.Token);
            }
            catch (OperationCanceledException) { break; }

            TransferItem? current;
            lock (_lock)
            {
                current = _items.FirstOrDefault(
                    i => i.Status == TransferStatus.Pending);
                if (current == null) continue;
                current.Status = TransferStatus.Transferring;
            }

            TransferItemUpdated?.Invoke(current);

            try
            {
                EnsureSession();

                _session!.TransferFile(
                    current.SourceFilePath,
                    _destinationFolderId!,
                    (written, total) =>
                    {
                        current.ProgressPercent =
                            (double)written / total * 100.0;
                        TransferItemUpdated?.Invoke(current);
                    },
                    _cts.Token);

                current.ProgressPercent = 100;
                current.Status = TransferStatus.Completed;
            }
            catch (OperationCanceledException)
            {
                current.Status = TransferStatus.Cancelled;
            }
            catch (Exception ex)
            {
                current.Status       = TransferStatus.Failed;
                current.ErrorMessage = ex.Message;
                ErrorOccurred?.Invoke(
                    $"Failed {current.FileName}: {ex.Message}");
                CloseSession();
            }

            TransferItemUpdated?.Invoke(current);

            bool allDone;
            lock (_lock)
                allDone = !_items.Any(i => i.Status == TransferStatus.Pending);

            if (allDone)
                QueueCompleted?.Invoke();
        }
    }

    private void EnsureSession()
    {
        if (_session != null) return;
        if (_targetDeviceId == null)
            throw new InvalidOperationException("No target device set.");

        _deviceManager ??= new MtpDeviceManager();
        _session = _deviceManager.OpenSession(_targetDeviceId);
        _destinationFolderId =
            _session.GetOrCreateDestinationFolder("Download");
    }

    private void CloseSession()
    {
        _session?.Dispose();
        _session              = null;
        _destinationFolderId  = null;
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
            _cts.Cancel();
            CloseSession();
            _deviceManager?.Dispose();
            _signal.Dispose();
            _cts.Dispose();
        }
    }
}
