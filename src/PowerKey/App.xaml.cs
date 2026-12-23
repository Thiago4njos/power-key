using System.Windows;
using PowerKey.Settings;
using PowerKey.Tray;

namespace PowerKey;

public partial class App : Application
{
    private Mutex? _single;
    private ConfigStore? _config;
    private AppController? _controller;
    private TrayIcon? _tray;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _single = new Mutex(true, @"Local\PowerKey.SingleInstance", out bool first);
        if (!first)
        {
            MessageBox.Show("O POWER KEY já está aberto. Procure o ícone ao lado do relógio.", "POWER KEY");
            Shutdown();
            return;
        }

        // "--config <arquivo>" usa outra configuração (para testes).
        int i = Array.IndexOf(e.Args, "--config");
        _config = new ConfigStore(i >= 0 && i + 1 < e.Args.Length ? e.Args[i + 1] : StorePackage.ConfigFile());
        bool firstRun = !System.IO.File.Exists(_config.FilePath);
        _controller = new AppController(_config);
        _tray = new TrayIcon(_controller, _config, Shutdown);
        _config.Failed += m => Dispatcher.BeginInvoke(() =>
            _tray.Warn($"O config.json tem um erro e foi ignorado; continua valendo a configuração anterior. {m}"));
        _config.Start();
        if (!_controller.HookInstalled) _tray.Warn("O Windows não permitiu acompanhar o teclado. Feche e abra o app de novo.");
        // Pela loja não há instalador explicando: a primeira abertura mostra a janela, para não parecer que nada aconteceu.
        if (e.Args.Contains("--settings") || (firstRun && StorePackage.Active)) _tray.ShowSettings();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        _controller?.Dispose();
        _config?.Dispose();
        base.OnExit(e);
    }
}
