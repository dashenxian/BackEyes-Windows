using System.Windows;
using BackEyes.Models;
using BackEyes.Services;
using WinForms = System.Windows.Forms;

namespace BackEyes;

/// <summary>
/// 启动流程：读设置 → 启动保护引擎 → 显示悬浮小圆灯 → 常驻托盘。
/// 设置窗默认不弹，点小圆灯或托盘菜单才打开。
/// </summary>
public partial class App : System.Windows.Application  // 全限定：UseWPF + UseWindowsForms 时 Application 在 System.Windows / System.Windows.Forms 间不明确
{
    private AppSettings _settings = new();
    private ProtectionEngine? _engine;
    private FloatingIndicator? _indicator;
    private MainWindow? _settingsWindow;
    private WinForms.NotifyIcon? _trayIcon;

    protected override void OnStartup(System.Windows.StartupEventArgs e)
    {
        base.OnStartup(e);

        _settings = SettingsService.Load();

        _engine = new ProtectionEngine(_settings);
        _engine.OnStateChanged += (level, status) =>
            Dispatcher.Invoke(() => _indicator?.SetLevel(level, status));
        _engine.Start();

        _indicator = new FloatingIndicator(_engine);
        _indicator.OnOpenSettings += ShowSettings;
        _indicator.Show();

        _settingsWindow = new MainWindow(_settings, _engine);
        _settingsWindow.OnSettingsSaved += () =>
        {
            // 摄像头序号 / 检测间隔改了要重启引擎才生效。
            _engine.Stop();
            _engine.Start();
        };

        SetupTrayIcon();
    }

    private void SetupTrayIcon()
    {
        _trayIcon = new WinForms.NotifyIcon
        {
            Text = "BackEyes - 离线防偷窥",
            Icon = System.Drawing.SystemIcons.Shield,
            Visible = true
        };

        var menu = new WinForms.ContextMenuStrip();
        menu.Items.Add("打开设置", null, (_, _) => ShowSettings());
        var pauseItem = new WinForms.ToolStripMenuItem("暂停保护")
        {
            Checked = !_settings.ProtectionEnabled
        };
        pauseItem.Click += (_, _) =>
        {
            var enabled = !_settings.ProtectionEnabled;
            _settings.ProtectionEnabled = enabled;
            SettingsService.Save(_settings);
            _engine?.SetEnabled(enabled);
            pauseItem.Checked = !enabled;
            pauseItem.Text = enabled ? "暂停保护" : "恢复保护";
        };
        menu.Items.Add(pauseItem);
        menu.Items.Add(new WinForms.ToolStripSeparator());
        menu.Items.Add("退出", null, (_, _) => ShutdownApp());
        _trayIcon.ContextMenuStrip = menu;
        _trayIcon.DoubleClick += (_, _) => ShowSettings();
    }

    private void ShowSettings()
    {
        if (_settingsWindow == null) return;
        _settingsWindow.Show();
        _settingsWindow.Activate();
        if (_settingsWindow.WindowState == System.Windows.WindowState.Minimized)
            _settingsWindow.WindowState = System.Windows.WindowState.Normal;
    }

    private void ShutdownApp()
    {
        _trayIcon?.Dispose();
        _engine?.Dispose();
        Shutdown();
    }

    protected override void OnExit(System.Windows.ExitEventArgs e)
    {
        _trayIcon?.Dispose();
        _engine?.Dispose();
        base.OnExit(e);
    }
}
