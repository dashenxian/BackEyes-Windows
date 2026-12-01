using System.Diagnostics;
using BackEyes.Native;

namespace BackEyes.Services;

/// <summary>
/// 隐藏 / 恢复窗口：只对用户勾选的进程名下手。
/// 隐藏用 ShowWindow(SW_HIDE)，恢复用 SW_SHOW，不杀进程、不关窗口，
/// 聊天记录、未保存的文档都在，只是暂时看不见。
/// </summary>
public sealed class WindowHider
{
    // 本次被我们藏起来的窗口句柄。只恢复这些，不动用户自己最小化的窗口。
    private readonly HashSet<IntPtr> _hiddenWindows = new();
    private readonly uint _ownProcessId = (uint)Environment.ProcessId;

    /// <summary>当前被藏起来的窗口数（用于状态栏显示）。</summary>
    public int HiddenCount
    {
        get { lock (_hiddenWindows) return _hiddenWindows.Count; }
    }

    /// <summary>把受保护进程的所有可见顶层窗口藏起来。</summary>
    public void HideProtected(IReadOnlyCollection<string> protectedProcesses)
    {
        var wanted = new HashSet<string>(
            protectedProcesses.Select(StripExeSuffix),
            StringComparer.OrdinalIgnoreCase);

        static string StripExeSuffix(string p)
        {
            var s = p.Trim();
            return s.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? s[..^4] : s;
        }
        if (wanted.Count == 0) return;

        var shell = User32.GetShellWindow();

        User32.EnumWindows((hWnd, _) =>
        {
            if (hWnd == shell || !User32.IsWindowVisible(hWnd)) return true;

            User32.GetWindowThreadProcessId(hWnd, out var pid);
            if (pid == _ownProcessId) return true; // 不藏自己（指示灯和设置窗）

            string processName;
            try { processName = Process.GetProcessById((int)pid).ProcessName; }
            catch { return true; } // 进程已退出

            if (!wanted.Contains(processName)) return true;
            if (string.IsNullOrWhiteSpace(User32.GetWindowTitle(hWnd))) return true;

            if (User32.ShowWindow(hWnd, User32.SW_HIDE))
            {
                lock (_hiddenWindows) _hiddenWindows.Add(hWnd);
            }
            return true;
        }, IntPtr.Zero);
    }

    /// <summary>恢复本次被藏起来的窗口。</summary>
    public void RestoreHidden()
    {
        List<IntPtr> toRestore;
        lock (_hiddenWindows)
        {
            toRestore = _hiddenWindows.ToList();
            _hiddenWindows.Clear();
        }

        foreach (var hWnd in toRestore)
        {
            try { User32.ShowWindow(hWnd, User32.SW_SHOW); }
            catch { /* 窗口已关闭就跳过 */ }
        }
    }
}
