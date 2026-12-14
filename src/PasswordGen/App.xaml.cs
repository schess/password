using System;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace PasswordGen;

public partial class App : System.Windows.Application
{
    private const string DefaultTip = "PasswordGen — Ctrl+Alt+P";

    /// <summary>
    /// Тестовый хост (tests/ClickTest) выставляет этот флаг до создания окна:
    /// тогда OnStartup не поднимает трей, не проверяет мьютекс единственного экземпляра
    /// и не вызывает Shutdown при занятом мьютексе — окну доступны только ресурсы App.xaml.
    /// </summary>
    public static bool SuppressStartupForTests { get; set; }

    private static Mutex? _mutex;
    private MainWindow? _main;
    private Forms.NotifyIcon? _tray;
    private DispatcherTimer? _tipTimer;

    protected override void OnStartup(StartupEventArgs e)
    {
        if (SuppressStartupForTests)
        {
            base.OnStartup(e);
            return;
        }

        // Разрешаем только один экземпляр приложения.
        _mutex = new Mutex(true, @"Local\PasswordGen.SingleInstance", out bool isFirstInstance);
        if (!isFirstInstance)
        {
            Shutdown();
            return;
        }

        DispatcherUnhandledException += (_, args) =>
        {
            try
            {
                File.WriteAllText(
                    Path.Combine(Path.GetTempPath(), "PasswordGen-error.log"),
                    args.Exception.ToString());
            }
            catch
            {
                // лог не критичен
            }
            args.Handled = true;
        };

        base.OnStartup(e);

        var main = new MainWindow();
        _main = main;

        var tray = new Forms.NotifyIcon
        {
            Icon = IconFactory.CreateTrayIcon(),
            Text = DefaultTip,
            Visible = true,
        };
        _tray = tray;

        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Показать / скрыть", null, (_, _) => main.ToggleWindow());
        menu.Items.Add("Создать и скопировать пароль", null, (_, _) => QuickGenerateAndCopy());
        menu.Items.Add(new Forms.ToolStripSeparator());

        var hideOnBlur = new Forms.ToolStripMenuItem("Прятать при потере фокуса")
        {
            CheckOnClick = true,
            Checked = AppSettingsStore.Settings.HideOnBlur,
        };
        hideOnBlur.CheckedChanged += (_, _) =>
        {
            AppSettingsStore.Settings.HideOnBlur = hideOnBlur.Checked;
            AppSettingsStore.Save();
        };
        menu.Items.Add(hideOnBlur);

        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Выход", null, (_, _) => ExitApp());

        tray.ContextMenuStrip = menu;
        tray.MouseDown += (_, ev) =>
        {
            if (ev.Button == Forms.MouseButtons.Left) main.ToggleWindow();
        };

        main.Show();
    }

    /// <summary>Генерирует пароль и кладёт его в буфер, даже когда окно скрыто.</summary>
    private void QuickGenerateAndCopy()
    {
        if (_main == null || _tray == null) return;

        _tray.Text = _main.GenerateAndCopyLatest()
            ? "Пароль скопирован ✓"
            : "Выберите наборы символов";

        _tipTimer ??= new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _tipTimer.Stop();
        _tipTimer.Tick -= RestoreTip;
        _tipTimer.Tick += RestoreTip;
        _tipTimer.Start();
    }

    private void RestoreTip(object? sender, EventArgs e)
    {
        _tipTimer?.Stop();
        if (_tray != null) _tray.Text = DefaultTip;
    }

    private void ExitApp()
    {
        if (_main != null) _main.AllowClose = true;
        if (_tray != null) _tray.Visible = false;
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        base.OnExit(e);
    }
}
