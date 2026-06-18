namespace SuperMTP.App.Services;

public static class SendToInstaller
{
    private const string SHORTCUT = "SuperMTP.lnk";

    public static void EnsureInstalled()
    {
        var sendTo = Environment.GetFolderPath(
            Environment.SpecialFolder.SendTo);
        var lnk = Path.Combine(sendTo, SHORTCUT);
        if (File.Exists(lnk)) return;
        try { CreateShortcut(lnk); } catch { }
    }

    public static void Uninstall()
    {
        var sendTo = Environment.GetFolderPath(
            Environment.SpecialFolder.SendTo);
        var lnk = Path.Combine(sendTo, SHORTCUT);
        if (File.Exists(lnk)) File.Delete(lnk);
    }

    private static void CreateShortcut(string lnkPath)
    {
        var base_dir = AppContext.BaseDirectory;
        var proxy    = Path.Combine(base_dir,
            "SuperMTP.SendToProxy.exe");

        if (!File.Exists(proxy))
            proxy = Environment.ProcessPath ?? "";

        var shellType = Type.GetTypeFromProgID("WScript.Shell");
        if (shellType == null) return;

        dynamic shell = Activator.CreateInstance(shellType)!;
        try
        {
            var sc = shell.CreateShortcut(lnkPath);
            sc.TargetPath       = proxy;
            sc.WorkingDirectory =
                Path.GetDirectoryName(proxy);
            sc.Description      =
                "Send files to phone via SuperMTP";
            sc.WindowStyle      = 7;
            sc.Save();
        }
        finally
        {
            System.Runtime.InteropServices.Marshal
                  .ReleaseComObject(shell);
        }
    }
}
