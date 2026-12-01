using System.Diagnostics;
using BackEyes.Native;

namespace BackEyes.Services;

/// <summary>列出当前有可见窗口的进程，供设置页勾选“要保护的 App”。</summary>
public static class ProcessListService
{
    public record RunningApp(string ProcessName, string Title);

    public static List<RunningApp> GetAppsWithWindows()
    {
        var result = new Dictionary<string, RunningApp>(StringComparer.OrdinalIgnoreCase);
        var ownId = Environment.ProcessId;
        var shell = User32.GetShellWindow();

        User32.EnumWindows((hWnd, _) =>
        {
            if (hWnd == shell || !User32.IsWindowVisible(hWnd)) return true;
            User32.GetWindowThreadProcessId(hWnd, out var pid);
            if (pid == ownId) return true;

            var title = User32.GetWindowTitle(hWnd);
            if (string.IsNullOrWhiteSpace(title)) return true;

            try
            {
                var name = Process.GetProcessById((int)pid).ProcessName;
                // 同一进程多个窗口只留一个，标题取最长的那个。
                if (!result.TryGetValue(name, out var existing) || title.Length > existing.Title.Length)
                    result[name] = new RunningApp(name, title);
            }
            catch { /* 进程已退出 */ }
            return true;
        }, IntPtr.Zero);

        return result.Values.OrderBy(a => a.ProcessName).ToList();
    }
}
