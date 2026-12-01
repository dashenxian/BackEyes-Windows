namespace BackEyes.Models;

/// <summary>指示灯三级：绿 = 正常，黄 = 有情况，红 = 有人真在看。</summary>
public enum AlertLevel
{
    Green,
    Yellow,
    Red
}

/// <summary>一帧的检测结果（只传数量和人脸大小，不传图像）。</summary>
public record DetectionResult(
    int FaceCount,
    /// <summary>最大的一张“陌生人脸”宽度 / 画面宽度。没有陌生人时为 0。</summary>
    double LargestStrangerFaceRatio,
    /// <summary>检测耗时（毫秒），仅用于在设置页显示性能。</summary>
    double ElapsedMs
);
