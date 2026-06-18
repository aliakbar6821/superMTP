using System.IO.Pipes;
using System.Text;

const string PIPE    = "SuperMTP_SendTo_Pipe";
const int    TIMEOUT = 5000;

if (args.Length == 0) return 1;

var files = args
    .Where(File.Exists)
    .Select(Path.GetFullPath)
    .ToArray();

if (files.Length == 0) return 1;

var message = string.Join('\n', files);

try
{
    using var pipe = new NamedPipeClientStream(
        ".", PIPE, PipeDirection.Out);

    try
    {
        pipe.Connect(TIMEOUT);
    }
    catch (TimeoutException)
    {
        // SuperMTP not running — try to launch it
        var exe = FindApp();
        if (exe != null)
        {
            System.Diagnostics.Process.Start(
                new System.Diagnostics.ProcessStartInfo
                {
                    FileName        = exe,
                    UseShellExecute = true
                });

            Thread.Sleep(3000);

            using var retry = new NamedPipeClientStream(
                ".", PIPE, PipeDirection.Out);
            retry.Connect(TIMEOUT);
            Send(retry, message);
            return 0;
        }
        return 2;
    }

    Send(pipe, message);
    return 0;
}
catch
{
    return 3;
}

static void Send(NamedPipeClientStream p, string msg)
{
    using var w = new StreamWriter(p, Encoding.UTF8,
        leaveOpen: true);
    w.Write(msg);
    w.Flush();
}

static string? FindApp()
{
    var dir = AppContext.BaseDirectory;
    var exe = Path.Combine(dir, "SuperMTP.App.exe");
    if (File.Exists(exe)) return exe;
    var parent = Path.GetDirectoryName(dir);
    if (parent != null)
    {
        exe = Path.Combine(parent, "SuperMTP.App.exe");
        if (File.Exists(exe)) return exe;
    }
    return null;
}
