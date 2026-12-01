namespace BackEyes.Models;

/// <summary>
/// 全部用户设置，存为 JSON：%APPDATA%\BackEyes\settings.json
/// 不含任何人脸数据、不含任何图像。
/// </summary>
public class AppSettings
{
    /// <summary>要保护的进程名，如 WeChat、QQ。不含 .exe，后缀不敏感。</summary>
    public List<string> ProtectedProcesses { get; set; } = new()
    {
        "WeChat", "QQ", "DingTalk", "Feishu", "WeCom"
    };

    /// <summary>离座自动隐藏：摄像头里连续一段时间 0 张脸，就隐藏受保护窗口。默认开。</summary>
    public bool AutoHideOnLeave { get; set; } = true;

    /// <summary>无人脸多少秒后判定为离座。默认 3 秒。</summary>
    public double LeaveAfterSeconds { get; set; } = 3;

    /// <summary>黄灯时也隐藏（默认开）。关掉则只在红灯（很近）时隐藏。</summary>
    public bool HideOnYellow { get; set; } = true;

    /// <summary>
    /// 判定“很近”的阈值：陌生人脸宽度 / 画面宽度。
    /// &gt;= 0.22 判红灯。值越小越敏感（稍远就判红）。
    /// </summary>
    public double CloseFaceRatio { get; set; } = 0.22;

    /// <summary>摄像头序号，0 = 默认摄像头。</summary>
    public int CameraIndex { get; set; } = 0;

    /// <summary>检测间隔（毫秒）。300ms 约每秒 3 次，够用又省 CPU。</summary>
    public int DetectionIntervalMs { get; set; } = 300;

    /// <summary>开机自启。</summary>
    public bool StartWithWindows { get; set; } = false;

    /// <summary>是否启用检测。托盘菜单“暂停保护”就是改这个。</summary>
    public bool ProtectionEnabled { get; set; } = true;
}
