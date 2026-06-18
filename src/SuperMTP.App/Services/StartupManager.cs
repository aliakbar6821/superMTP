using Microsoft.Win32;

namespace SuperMTP.App.Services;

public static class StartupManager
{
    private const string APP_NAME = "SuperMTP";
    private const string RUN_KEY  =
        @"Software\Microsoft\Windows\CurrentVersion\Run";

    public static void EnsureRegistered()
    {
        using var key = Registry.CurrentUser
                                .OpenSubKey(RUN_KEY, false);
        if (key?.GetValue(APP_NAME) != null) return;
        Register();
    }

    public static void Register()
    {
        var exe = Environment.ProcessPath;
        if (string.IsNullOrEmpty(exe)) return;
        using var key = Registry.CurrentUser
                                .OpenSubKey(RUN_KEY, true);
        key?.SetValue(APP_NAME, $"\"{exe}\" --background");
    }

    public static void Unregister()
    {
        using var key = Registry.CurrentUser
                                .OpenSubKey(RUN_KEY, true);
        key?.DeleteValue(APP_NAME, false);
    }
}
