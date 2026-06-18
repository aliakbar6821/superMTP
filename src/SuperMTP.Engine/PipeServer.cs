using System.IO.Pipes;
using System.Text;

namespace SuperMTP.Engine;

/// <summary>
/// Named pipe server.
/// Receives file paths from SendToProxy process.
/// Protocol: newline separated absolute file paths.
/// </summary>
public sealed class PipeServer : IDisposable
{
    public const string PIPE_NAME = "SuperMTP_SendTo_Pipe";

    private CancellationTokenSource? _cts;
    private Task? _listenTask;
    private bool _disposed;

    public event Action<string[]>? FilesReceived;
    public event Action<string>?   Error;

    public void Start()
    {
        _cts = new CancellationTokenSource();
        _listenTask = Task.Run(() => ListenLoopAsync(_cts.Token));
    }

    public void Stop()
    {
        _cts?.Cancel();
        _listenTask?.Wait(TimeSpan.FromSeconds(3));
    }

    private async Task ListenLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var pipe = new NamedPipeServerStream(
                    PIPE_NAME,
                    PipeDirection.In,
                    NamedPipeServerStream.MaxAllowedServerInstances,
                    PipeTransmissionMode.Message,
                    PipeOptions.Asynchronous);

                await pipe.WaitForConnectionAsync(ct);

                using var reader = new StreamReader(pipe, Encoding.UTF8);
                var content = await reader.ReadToEndAsync(ct);

                if (!string.IsNullOrWhiteSpace(content))
                {
                    var paths = content
                        .Split('\n', StringSplitOptions.RemoveEmptyEntries)
                        .Select(p => p.Trim())
                        .Where(p => p.Length > 0)
                        .ToArray();

                    if (paths.Length > 0)
                        FilesReceived?.Invoke(paths);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                Error?.Invoke($"Pipe error: {ex.Message}");
                await Task.Delay(1000, ct).ConfigureAwait(false);
            }
        }
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
            Stop();
            _cts?.Dispose();
        }
    }
}
