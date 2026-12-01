# BackEyes for Windows

Mac 版 BackEyes 的 Windows 复刻：离线防偷窥小工具。

有人从你背后凑过来看屏幕时，自动把你指定的 App 藏起来。
不用你动手切屏，也不用联网。

## 它干什么

- 用前置摄像头做**离线人脸检测**：画面里多出一张脸，小圆灯绿变黄，你指定的窗口立刻自己隐藏
- 那张脸离得很近了，小圆灯由黄变红
- 人走了，窗口自己恢复；你离座了（摄像头里没人），窗口自己藏起来（默认开，可关）
- 全程离线：识别模型在本地跑，**不联网、不采集、不存储任何人脸数据**，图像帧处理完立即丢弃

## 和 Mac 版的对应关系

| Mac 版 | Windows 版（本仓库） |
| --- | --- |
| 前置摄像头离线检测 | OpenCvSharp + Haar 级联分类器（`Resources/haarcascade_frontalface_default.xml`，已包含） |
| 勾选不想被看到的 App | 设置页勾选正在运行的 App（按进程名，如 `WeChat` / `QQ`），或手动输入进程名 |
| 小圆灯绿 / 黄 / 红 | 悬浮小圆灯，可拖到屏幕任意角落，单击打开设置 |
| 离座自动隐藏（默认开） | 同名开关，默认开，0 张脸持续 3 秒后隐藏（秒数可调） |
| 极轻量 1 MB | 见下方“体积说明” |

## 体积说明（实话）

Mac 版能做到 1 MB，是因为它用系统自带的人脸检测。
Windows 版用 OpenCvSharp 是为了让你**好改、好懂**：检测逻辑就一个 `FaceDetector.cs`，
换模型、调参数都在明处。代价是发布后约 30–40 MB（主要是 OpenCV 原生 DLL），
运行时 CPU 占用仍然很低（每 300 ms 检测一帧 320px 宽的小图）。

如果你以后想压到 1 MB 级别，换成 Windows 自带的
`Windows.Media.FaceAnalysis.FaceDetector` 即可，`ProtectionEngine`
只认 `DetectionResult`（几张脸、多大），换检测器不用动隐藏逻辑。

## 运行要求

- Windows 10 / 11，x64
- 前置摄像头（笔记本自带即可）
- Visual Studio 2022（装 .NET 8 SDK + .NET 桌面开发工作负载）
  或只装 [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

## 怎么跑起来

```powershell
# 1. 用 Visual Studio 打开 BackEyes.sln，选 x64 / Release，F5 运行
# 或命令行：
dotnet restore
dotnet build -c Release
dotnet run --project src\BackEyes\BackEyes.csproj -c Release
```

第一次运行 NuGet 会自动下载 `OpenCvSharp4` 和 `OpenCvSharp4.runtime.win`，
之后全程离线使用，不需要再联网。

## 怎么用

1. 启动后屏幕左上角出现一个绿色小圆灯，托盘里也有 BackEyes 图标
2. 点小圆灯（或托盘 → 打开设置），在“要保护的 App”里勾选微信、QQ、备忘录、财务表等
   - 列表是当前有窗口的进程；没开着的 App 也可以在下面手动输入进程名添加
   - 默认已勾 `WeChat / QQ / DingTalk / Feishu / WeCom`
3. 点“保存”。之后：
   - 只有你一个人 → 绿灯，什么都不做
   - 背后多出一张脸 → 黄灯，受保护窗口立即隐藏
   - 那张脸很近 → 红灯，同样隐藏，灯里显示人脸数
   - 人走了 → 窗口自动恢复
   - 你离座 → 3 秒后窗口自动隐藏（可在设置里关掉或改秒数）
4. 托盘右键可以“暂停保护 / 恢复保护 / 退出”；设置窗点 × 是藏到托盘，不是退出

## 调灵敏度

都在设置页，不用改代码：

- **判“很近”的阈值**（默认 0.22）：陌生人脸宽度 / 画面宽度 ≥ 这个值判红灯。
  值越小越敏感，稍远就判红；值越大要贴得很近才判红。
- **离座判定秒数**（默认 3 秒）
- **黄灯时也隐藏**（默认开；关掉则只在红灯时隐藏）
- **摄像头序号**（默认 0；有多个摄像头时改成 1、2 试试）

想改代码的话，核心就三处：

- `src/BackEyes/Services/FaceDetector.cs` — 检测（换模型只改这里）
- `src/BackEyes/Services/ProtectionEngine.cs` — 绿 / 黄 / 红状态机 + 去抖（触发连 2 帧，恢复连 8 帧）
- `src/BackEyes/Services/WindowHider.cs` — 藏 / 恢复窗口（`ShowWindow(SW_HIDE / SW_SHOW)`）

## 隐私

- 不联网：代码里没有任何网络请求
- 不存脸：不保存图像、不保存人脸特征、不写摄像头画面到磁盘
- 不读窗口内容：只枚举窗口标题和进程名来判断“这是不是要保护的 App”，不截图、不读聊天记录
- 设置只存在本机：`%APPDATA%\BackEyes\settings.json`（勾了哪些 App、灵敏度、开关）

## 项目结构

```text
BackEyes.sln
src/BackEyes/
  BackEyes.csproj            # .NET 8 / WPF / x64，引用 OpenCvSharp4
  App.xaml(.cs)              # 启动、托盘图标
  MainWindow.xaml(.cs)       # 设置窗
  FloatingIndicator.xaml(.cs)# 悬浮小圆灯
  Models/
    AppSettings.cs           # 设置模型
    DetectionState.cs        # AlertLevel（绿/黄/红）+ DetectionResult
  Services/
    CameraService.cs         # 抓帧循环，只把“几张脸”往上抛
    FaceDetector.cs          # Haar 离线检测
    ProtectionEngine.cs      # 状态机：藏 / 恢复的决策
    WindowHider.cs           # ShowWindow 隐藏 / 恢复
    ProcessListService.cs    # 列出有窗口的进程
    SettingsService.cs       # settings.json + 开机自启
  Native/
    User32.cs                # EnumWindows / ShowWindow 等 P/Invoke
  Resources/
    haarcascade_frontalface_default.xml   # OpenCV 自带的人脸检测模型
```

## 常见问题

**Q: 摄像头灯一直亮着，正常吗？**
正常。检测要一直开着摄像头，和 Mac 版一样。灯亮只说明摄像头在工作，
画面不出本机。

**Q: 我一个人也被判黄灯？**
可能是背后墙上有照片、屏幕反光里有人脸，或检测误报。
先调大“判很近的阈值”试试；持续误报可以把检测间隔调大、
或在 `FaceDetector.Detect` 里把 `minNeighbors` 从 5 调到 6。

**Q: 微信藏起来后消息还收得到吗？**
收得到。只是窗口隐藏（`SW_HIDE`），进程没关，消息、未保存文档都在，
人走了窗口恢复，原样回来。

**Q: 为什么不用 Windows 自带的人脸检测？**
为了让你好改。OpenCvSharp 的 Haar 方案是 C# 里最常见的入门做法，
代码短、依赖少。想换 Windows 原生检测时，按上面“体积说明”里说的，
只换 `FaceDetector` 一个文件。

## License

MIT（OpenCV 的 Haar 模型文件遵循其原有许可，随 OpenCV 分发）。
