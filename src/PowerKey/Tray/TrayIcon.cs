using System.Windows.Forms;
using PowerKey.Settings;

namespace PowerKey.Tray;

/// <summary>Ícone e menu ao lado do relógio.</summary>
internal sealed class TrayIcon : IDisposable
{
    private readonly NotifyIcon _icon;
    private readonly ConfigStore _config;
    private SettingsWindow? _settings;

    public TrayIcon(AppController app, ConfigStore config, Action exit)
    {
        _config = config;
        using var stream = System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/Tray/PowerKey.ico")).Stream;
        _icon = new NotifyIcon { Icon = new System.Drawing.Icon(stream, SystemInformation.SmallIconSize), Text = "POWER KEY", Visible = true };

        var pause = new ToolStripMenuItem("Pausar") { CheckOnClick = true };
        pause.CheckedChanged += (_, _) =>
        {
            app.Paused = pause.Checked;
            _icon.Text = pause.Checked ? "POWER KEY (pausado)" : "POWER KEY";
        };
        var start = new ToolStripMenuItem("Iniciar com o Windows");
        start.Click += (_, _) => Autostart.Enabled = !Autostart.Enabled;
        var menu = new ContextMenuStrip();
        menu.Opening += (_, _) => start.Checked = Autostart.Enabled;
        menu.Items.AddRange([pause, start, new ToolStripSeparator(),
            new ToolStripMenuItem("Configurações…", null, (_, _) => ShowSettings()),
            new ToolStripSeparator(), new ToolStripMenuItem("Sair", null, (_, _) => exit())]);
        _icon.ContextMenuStrip = menu;
        _icon.DoubleClick += (_, _) => ShowSettings();
    }

    public void ShowSettings()
    {
        if (_settings is null)
        {
            _settings = new SettingsWindow(_config);
            _settings.Closed += (_, _) => _settings = null;
            _settings.Show();
        }
        _settings.Activate();
    }

    public void Warn(string text) => _icon.ShowBalloonTip(6000, "POWER KEY", text, ToolTipIcon.Warning);

    public void Dispose() { _icon.Visible = false; _icon.Dispose(); }
}
