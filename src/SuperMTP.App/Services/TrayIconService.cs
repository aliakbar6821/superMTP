using System.Drawing;
using System.Windows.Forms;

namespace SuperMTP.App.Services;

public sealed class TrayIconService : IDisposable
{
    private NotifyIcon? _icon;

    public event Action? ShowRequested;
    public event Action? ExitRequested;
    public event Action<bool>? ToggleEnabled;

    public void Initialize()
    {
        _icon = new NotifyIcon
        {
            Icon    = SystemIcons.Application,
            Text    = "SuperMTP",
            Visible = true
        };

        _icon.DoubleClick += (_, _) => ShowRequested?.Invoke();

        var menu = new ContextMenuStrip();

        var show = new ToolStripMenuItem("Open SuperMTP");
        show.Font = new Font(show.Font, FontStyle.Bold);
        show.Click += (_, _) => ShowRequested?.Invoke();
        menu.Items.Add(show);

        menu.Items.Add(new ToolStripSeparator());

        var enabled = new ToolStripMenuItem("Enabled")
        { Checked = true, CheckOnClick = true };
        enabled.CheckedChanged += (_, _) =>
        {
            ToggleEnabled?.Invoke(enabled.Checked);
            _icon.Text = enabled.Checked
                ? "SuperMTP — Active"
                : "SuperMTP — Disabled";
        };
        menu.Items.Add(enabled);

        menu.Items.Add(new ToolStripSeparator());

        var exit = new ToolStripMenuItem("Exit");
        exit.Click += (_, _) => ExitRequested?.Invoke();
        menu.Items.Add(exit);

        _icon.ContextMenuStrip = menu;
    }

    public void Dispose()
    {
        if (_icon != null)
        {
            _icon.Visible = false;
            _icon.Dispose();
        }
    }
}
