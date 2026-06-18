namespace SuperMTP.Engine;

public enum TransferStatus
{
    Pending,
    Transferring,
    Completed,
    Failed,
    Cancelled
}

/// <summary>
/// One file in the transfer queue.
/// </summary>
public sealed class TransferItem
{
    private TransferStatus _status = TransferStatus.Pending;
    private double _progressPercent;
    private string? _errorMessage;

    public string Id { get; } = Guid.NewGuid().ToString("N");
    public required string SourceFilePath { get; init; }
    public long FileSizeBytes { get; init; }

    public string FileName => Path.GetFileName(SourceFilePath);

    public string FileSizeDisplay
    {
        get
        {
            if (FileSizeBytes < 1024)
                return $"{FileSizeBytes} B";
            if (FileSizeBytes < 1024 * 1024)
                return $"{FileSizeBytes / 1024.0:F1} KB";
            if (FileSizeBytes < 1024L * 1024 * 1024)
                return $"{FileSizeBytes / (1024.0 * 1024):F1} MB";
            return $"{FileSizeBytes / (1024.0 * 1024 * 1024):F2} GB";
        }
    }

    public TransferStatus Status
    {
        get => _status;
        set { _status = value; PropertyChangedMini?.Invoke(nameof(Status)); }
    }

    public double ProgressPercent
    {
        get => _progressPercent;
        set
        {
            _progressPercent = value;
            PropertyChangedMini?.Invoke(nameof(ProgressPercent));
        }
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        set
        {
            _errorMessage = value;
            PropertyChangedMini?.Invoke(nameof(ErrorMessage));
        }
    }

    public event Action<string>? PropertyChangedMini;
}
