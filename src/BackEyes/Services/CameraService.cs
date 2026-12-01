using BackEyes.Models;
using OpenCvSharp;

namespace BackEyes.Services;

/// <summary>
/// 摄像头抓帧服务：后台线程循环取帧，交给 FaceDetector，只把
/// DetectionResult（数量 + 大小）抛给上层。图像本身不出这个类。
/// </summary>
public sealed class CameraService : IDisposable
{
    private readonly int _cameraIndex;
    private readonly int _intervalMs;
    private readonly FaceDetector _detector = new();
    private CancellationTokenSource? _cts;
    private Task? _loopTask;

    /// <summary>每检测完一帧触发，参数只有数量和大小，没有图像。</summary>
    public event Action<DetectionResult>? OnDetection;

    /// <summary>摄像头打不开 / 掉线时触发，UI 显示“摄像头不可用”。</summary>
    public event Action<string>? OnError;

    public bool IsRunning => _loopTask is { IsCompleted: false };

    public CameraService(int cameraIndex, int intervalMs)
    {
        _cameraIndex = cameraIndex;
        _intervalMs = Math.Max(100, intervalMs);
    }

    public void Start()
    {
        if (IsRunning) return;
        _cts = new CancellationTokenSource();
        _loopTask = Task.Run(() => Loop(_cts.Token));
    }

    public void Stop()
    {
        try { _cts?.Cancel(); } catch { /* 退出时忽略 */ }
        try { _loopTask?.Wait(TimeSpan.FromSeconds(2)); } catch { /* 退出时忽略 */ }
    }

    private void Loop(CancellationToken token)
    {
        try
        {
            using var capture = new VideoCapture(_cameraIndex);
            if (!capture.IsOpened())
            {
                OnError?.Invoke($"打不开摄像头 #{_cameraIndex}，请检查摄像头是否被其他程序占用。");
                return;
            }

            using var frame = new Mat();
            while (!token.IsCancellationRequested)
            {
                // 抓不到帧（摄像头被拔掉）就等一会再试，不崩溃。
                if (!capture.Read(frame) || frame.Empty())
                {
                    Thread.Sleep(500);
                    continue;
                }

                DetectionResult result;
                try
                {
                    result = _detector.Detect(frame);
                }
                catch (Exception ex)
                {
                    OnError?.Invoke("检测出错：" + ex.Message);
                    Thread.Sleep(500);
                    continue;
                }

                OnDetection?.Invoke(result);
                Thread.Sleep(_intervalMs);
            }
        }
        catch (Exception ex)
        {
            OnError?.Invoke("摄像头出错：" + ex.Message);
        }
    }

    public void Dispose()
    {
        Stop();
        _detector.Dispose();
        _cts?.Dispose();
    }
}
