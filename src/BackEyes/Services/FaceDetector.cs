using System.IO;
using BackEyes.Models;
using OpenCvSharp;

namespace BackEyes.Services;

/// <summary>
/// 离线人脸检测：Haar 级联分类器，模型文件在本地 Resources/ 里。
/// 只做“画面里有几张脸、每张脸多大”，不做人脸识别、不存任何人脸数据，
/// 帧处理完立即丢弃，不写盘、不联网。
///
/// 想换模型时只改这里：实现思路不变，换成 Windows.Media.FaceAnalysis
/// 或 ONNX 模型也可以，ProtectionEngine 只认 DetectionResult。
/// </summary>
public sealed class FaceDetector : IDisposable
{
    private readonly CascadeClassifier _classifier;
    private bool _disposed;

    public FaceDetector()
    {
        var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
            "Resources", "haarcascade_frontalface_default.xml");
        if (!File.Exists(path))
            throw new FileNotFoundException(
                "找不到人脸检测模型，请确认 Resources/haarcascade_frontalface_default.xml 已随程序输出。", path);

        _classifier = new CascadeClassifier(path);
    }

    /// <summary>
    /// 输入一帧彩色图，返回人脸数量和最大陌生人脸的相对宽度。
    /// 约定：画面里最大的一张脸就是使用者本人，其余的都是“多出来的人”。
    /// 这和 Mac 版逻辑一致：单人正常，多出一张脸才报警。
    /// </summary>
    public DetectionResult Detect(Mat frame)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();

        // 缩到 320 宽再检测：速度快 5~10 倍，精度对“数人头”完全够用。
        using var small = new Mat();
        var scale = 320.0 / Math.Max(1, frame.Width);
        // 全限定：Size 在 OpenCvSharp / System.Drawing / System.Windows 间不明确
        Cv2.Resize(frame, small, new OpenCvSharp.Size(320, (int)(frame.Height * scale)));

        using var gray = new Mat();
        Cv2.CvtColor(small, gray, ColorConversionCodes.BGR2GRAY);
        Cv2.EqualizeHist(gray, gray);

        var faces = _classifier.DetectMultiScale(
            gray,
            scaleFactor: 1.1,
            minNeighbors: 5,
            flags: HaarDetectionTypes.ScaleImage,
            minSize: new OpenCvSharp.Size(30, 30));

        if (faces.Length == 0)
            return new DetectionResult(0, 0, sw.Elapsed.TotalMilliseconds);

        // 最大的是本人；第二大的就是离得最近的陌生人。
        var sorted = faces.OrderByDescending(r => r.Width).ToArray();
        var largestStrangerRatio = faces.Length > 1
            ? (double)sorted[1].Width / small.Width
            : 0;

        return new DetectionResult(faces.Length, largestStrangerRatio, sw.Elapsed.TotalMilliseconds);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _classifier.Dispose();
    }
}
