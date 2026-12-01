using System.Collections.ObjectModel;
using System.Windows;
using BackEyes.Models;
using BackEyes.Services;

namespace BackEyes;

/// <summary>设置窗：勾 App、调灵敏度、开关离座隐藏。改完点保存即生效。</summary>
public partial class MainWindow : Window
{
    private readonly AppSettings _settings;
    private readonly ProtectionEngine _engine;

    public event Action? OnSettingsSaved;

    public ObservableCollection<ProtectedAppItem> Apps { get; } = new();

    public MainWindow(AppSettings settings, ProtectionEngine engine)
    {
        InitializeComponent();
        _settings = settings;
        _engine = engine;

        AppList.ItemsSource = Apps;
        _engine.OnStateChanged += (level, status) =>
            Dispatcher.Invoke(() => StatusText.Text = $"状态：{status}（已隐藏 {_engine.HiddenCount} 个窗口）");

        LoadFromSettings();
        RefreshAppList();

        LeaveSlider.ValueChanged += (_, _) => LeaveLabel.Text = $"{LeaveSlider.Value:0} 秒";
        CloseSlider.ValueChanged += (_, _) => CloseLabel.Text = $"{CloseSlider.Value:0.00}（越小越敏感）";
    }

    public sealed class ProtectedAppItem
    {
        public required string ProcessName { get; set; }
        public string Title { get; set; } = "";
        public bool IsProtected { get; set; }
        public string Display => string.IsNullOrWhiteSpace(Title)
            ? ProcessName
            : $"{ProcessName}  —  {Title}";
    }

    private void LoadFromSettings()
    {
        HideOnYellowBox.IsChecked = _settings.HideOnYellow;
        AutoHideOnLeaveBox.IsChecked = _settings.AutoHideOnLeave;
        LeaveSlider.Value = _settings.LeaveAfterSeconds;
        CloseSlider.Value = _settings.CloseFaceRatio;
        CameraIndexBox.Text = _settings.CameraIndex.ToString();
        StartWithWindowsBox.IsChecked = _settings.StartWithWindows;
    }

    private void RefreshAppList()
    {
        var running = ProcessListService.GetAppsWithWindows();
        var protectedSet = new HashSet<string>(_settings.ProtectedProcesses, StringComparer.OrdinalIgnoreCase);

        Apps.Clear();
        // 先放正在运行的 App（能看到窗口标题，好认），再补已保存但当前没开的。
        foreach (var app in running)
        {
            Apps.Add(new ProtectedAppItem
            {
                ProcessName = app.ProcessName,
                Title = app.Title,
                IsProtected = protectedSet.Contains(app.ProcessName)
            });
        }
        foreach (var name in _settings.ProtectedProcesses)
        {
            if (Apps.Any(a => a.ProcessName.Equals(name, StringComparison.OrdinalIgnoreCase))) continue;
            Apps.Add(new ProtectedAppItem { ProcessName = name, IsProtected = true });
        }
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e) => RefreshAppList();

    private void AddButton_Click(object sender, RoutedEventArgs e)
    {
        var raw = ManualProcessBox.Text.Trim();
        var name = raw.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? raw[..^4] : raw;
        if (string.IsNullOrWhiteSpace(name)) return;
        if (Apps.Any(a => a.ProcessName.Equals(name, StringComparison.OrdinalIgnoreCase))) return;
        Apps.Add(new ProtectedAppItem { ProcessName = name, IsProtected = true });
        ManualProcessBox.Clear();
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        _settings.ProtectedProcesses = Apps.Where(a => a.IsProtected)
            .Select(a => a.ProcessName).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        _settings.HideOnYellow = HideOnYellowBox.IsChecked == true;
        _settings.AutoHideOnLeave = AutoHideOnLeaveBox.IsChecked == true;
        _settings.LeaveAfterSeconds = LeaveSlider.Value;
        _settings.CloseFaceRatio = CloseSlider.Value;
        _settings.StartWithWindows = StartWithWindowsBox.IsChecked == true;
        if (int.TryParse(CameraIndexBox.Text, out var cam)) _settings.CameraIndex = Math.Max(0, cam);

        SettingsService.Save(_settings);
        SavedHint.Text = $"已保存（{DateTime.Now:HH:mm:ss}）。摄像头序号改了会在下次启动引擎时生效。";
        OnSettingsSaved?.Invoke();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Hide();

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        // 点右上角 × 也是藏到托盘，不退出程序（退出走托盘菜单）。
        e.Cancel = true;
        Hide();
    }
}
