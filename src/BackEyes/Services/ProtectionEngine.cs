using BackEyes.Models;

namespace BackEyes.Services;

/// <summary>
/// 核心状态机：把“几张脸”翻译成绿 / 黄 / 红，并决定藏不藏窗口。
/// 规则（和 Mac 版一致）：
///   1 张脸及以下 = 绿灯，正常；人回来了就恢复窗口。
///   &gt;= 2 张脸    = 黄灯，有情况，立即隐藏受保护窗口。
///   陌生人脸很大   = 红灯，有人真在看，立即隐藏。
///   0 张脸持续 N 秒 = 离座，AutoHideOnLeave 开着时隐藏。
///
/// 加了去抖：触发要连续 2 帧、恢复要连续 8 帧正常，避免一个人
/// 侧个头、检测抖一下就反复藏 / 恢复。
/// </summary>
public sealed class ProtectionEngine : IDisposable
{
    private readonly AppSettings _settings;
    private readonly WindowHider _hider = new();
    private CameraService? _camera;

    private int _strangerFrames;
    private int _normalFrames;
    private int _noFaceFrames;
    private bool _isHidden;

    public AlertLevel Level { get; private set; } = AlertLevel.Green;
    public string StatusText { get; private set; } = "正常";
    public int LastFaceCount { get; private set; }
    public int HiddenCount => _hider.HiddenCount;

    /// <summary>状态变化时触发，UI 更新指示灯颜色和文字。</summary>
    public event Action<AlertLevel, string>? OnStateChanged;

    public ProtectionEngine(AppSettings settings) => _settings = settings;

    public void Start()
    {
        if (!_settings.ProtectionEnabled) return;
        _camera = new CameraService(_settings.CameraIndex, _settings.DetectionIntervalMs);
        _camera.OnDetection += HandleDetection;
        _camera.OnError += msg => UpdateState(Level, msg);
        _camera.Start();
    }

    public void Stop()
    {
        _camera?.Dispose();
        _camera = null;
    }

    /// <summary>暂停 / 恢复保护（托盘菜单用）。恢复时会把窗口还回来。</summary>
    public void SetEnabled(bool enabled)
    {
        _settings.ProtectionEnabled = enabled;
        if (!enabled)
        {
            Stop();
            Restore();
            UpdateState(AlertLevel.Green, "保护已暂停");
        }
        else
        {
            Start();
            UpdateState(AlertLevel.Green, "正常");
        }
    }

    private void HandleDetection(DetectionResult result)
    {
        LastFaceCount = result.FaceCount;

        // --- 0 张脸：可能是离座 ---
        if (result.FaceCount == 0)
        {
            _strangerFrames = 0;
            _normalFrames = 0;
            _noFaceFrames++;

            var leaveFrames = (int)(_settings.LeaveAfterSeconds * 1000 / Math.Max(1, _settings.DetectionIntervalMs));
            if (_settings.AutoHideOnLeave && _noFaceFrames >= leaveFrames && !_isHidden)
            {
                Hide("已离座，已自动隐藏");
            }
            else if (!_isHidden)
            {
                UpdateState(AlertLevel.Green, "正常（无人）");
            }
            return;
        }

        _noFaceFrames = 0;

        // --- 1 张脸：只有自己 ---
        if (result.FaceCount == 1)
        {
            _strangerFrames = 0;
            _normalFrames++;
            // 连续 8 帧正常才恢复，防止检测抖动导致闪烁。
            if (_normalFrames >= 8 && _isHidden)
            {
                Restore();
                UpdateState(AlertLevel.Green, "正常");
            }
            else if (!_isHidden)
            {
                UpdateState(AlertLevel.Green, "正常");
            }
            return;
        }

        // --- >= 2 张脸：多出来的人 ---
        _normalFrames = 0;
        _strangerFrames++;

        var level = result.LargestStrangerFaceRatio >= _settings.CloseFaceRatio
            ? AlertLevel.Red
            : AlertLevel.Yellow;

        // 连续 2 帧都看到陌生人才触发，避免单帧误报。
        if (_strangerFrames < 2)
        {
            UpdateState(level, level == AlertLevel.Red ? "有人靠近…" : "发现多余人脸…");
            return;
        }

        var shouldHide = level == AlertLevel.Red || _settings.HideOnYellow;
        if (shouldHide && !_isHidden)
        {
            Hide(level == AlertLevel.Red ? "有人在近处看屏幕，已隐藏" : "背后有人，已隐藏");
        }

        UpdateState(level, level == AlertLevel.Red ? "有人在近处看屏幕" : "背后有人");
    }

    private void Hide(string status)
    {
        _hider.HideProtected(_settings.ProtectedProcesses);
        _isHidden = true;
        UpdateState(Level, status);
    }

    private void Restore()
    {
        _hider.RestoreHidden();
        _isHidden = false;
    }

    private void UpdateState(AlertLevel level, string status)
    {
        var changed = level != Level || status != StatusText;
        Level = level;
        StatusText = status;
        if (changed) OnStateChanged?.Invoke(level, status);
    }

    public void Dispose()
    {
        Stop();
        Restore();
    }
}
