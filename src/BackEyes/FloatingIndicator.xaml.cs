using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using BackEyes.Models;
using BackEyes.Services;

namespace BackEyes;

/// <summary>
/// 悬浮小圆灯：可拖到屏幕任意角落，单击打开设置。
/// 绿 = 正常，黄 = 背后有人，红 = 有人近处在看。
/// </summary>
public partial class FloatingIndicator : Window
{
    private readonly ProtectionEngine _engine;

    public event Action? OnOpenSettings;

    private System.Windows.Point _downPos;  // 全限定：Point 在 System.Drawing / System.Windows 间不明确

    public FloatingIndicator(ProtectionEngine engine)
    {
        InitializeComponent();
        _engine = engine;
        // 拖动和点击要区分：按下记位置，松开时移动 < 5px 才算点击打开设置，
        // 否则只是拖到屏幕另一角，不弹设置窗。
        MouseLeftButtonDown += (_, e) =>
        {
            _downPos = e.GetPosition(this);
            DragMove();
        };
        MouseLeftButtonUp += (_, e) =>
        {
            var pos = e.GetPosition(this);
            if (Math.Abs(pos.X - _downPos.X) < 5 && Math.Abs(pos.Y - _downPos.Y) < 5)
                OnOpenSettings?.Invoke();
        };
        ToolTip = "BackEyes：正常";
    }

    /// <summary>引擎回调（已在 UI 线程），更新灯色和提示。</summary>
    public void SetLevel(AlertLevel level, string status)
    {
        Light.Fill = level switch
        {
            AlertLevel.Green => new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x22, 0xC5, 0x5E)),
            AlertLevel.Yellow => new SolidColorBrush(System.Windows.Media.Color.FromRgb(0xF5, 0x9E, 0x0B)),
            AlertLevel.Red => new SolidColorBrush(System.Windows.Media.Color.FromRgb(0xEF, 0x44, 0x44)),
            _ => new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x22, 0xC5, 0x5E))
        };

        // 黄 / 红时在灯里显示人脸数，绿灯不显示数字，保持干净。
        FaceCountText.Text = level == AlertLevel.Green ? "" : _engine.LastFaceCount.ToString();
        ToolTip = $"BackEyes：{status}";
    }
}
