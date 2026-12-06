using System.Windows;
using Forms = System.Windows.Forms;

namespace PedalCalibrator3Axis.Services;

public sealed class TrayService : IDisposable
{
    private readonly Forms.NotifyIcon _icon;
    private readonly Action _open, _settings, _exit;
    private bool _disposed;
    public TrayService(Action open, Action settings, Action exit)
    {
        _open = open; _settings = settings; _exit = exit;
        using var stream = Application.GetResourceStream(new Uri("pack://application:,,,/SRC_X1F_ESPORTS;component/Assets/src-pedals.ico"))!.Stream;
        using var sourceIcon = new System.Drawing.Icon(stream);
        _icon = new Forms.NotifyIcon { Icon = (System.Drawing.Icon)sourceIcon.Clone(), Text = "SRC-X1F Unificato", Visible = true };
        _icon.DoubleClick += (_, _) => _open();
        L.Changed += UpdateMenu;
        UpdateMenu();
    }
    private void UpdateMenu()
    {
        var previous = _icon.ContextMenuStrip;
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add(L.T("Apri SRC-X1F Pedals"), null, (_, _) => _open());
        menu.Items.Add(L.T("Impostazioni"), null, (_, _) => _settings());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(L.T("Esci"), null, (_, _) => _exit());
        _icon.ContextMenuStrip = menu; previous?.Dispose();
    }
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        L.Changed -= UpdateMenu;
        _icon.Visible = false;
        _icon.ContextMenuStrip?.Dispose();
        _icon.Icon?.Dispose();
        _icon.Dispose();
    }
}
