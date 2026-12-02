namespace DcsChatAssistant;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var instance = new System.Threading.Mutex(true, @"Local\DcsChatAssistant.SingleInstance", out bool firstInstance);
        if (!firstInstance)
        {
            using var current = System.Diagnostics.Process.GetCurrentProcess();
            foreach (var process in System.Diagnostics.Process.GetProcessesByName(current.ProcessName))
            {
                using (process)
                {
                    if (process.Id == current.Id || process.SessionId != current.SessionId) continue;
                    var handle = process.MainWindowHandle;
                    if (handle == IntPtr.Zero) continue;
                    if (IsIconic(handle)) ShowWindowAsync(handle, 9);
                    SetForegroundWindow(handle);
                    break;
                }
            }
            return;
        }
        // Lua timestamps have local-time, whole-second precision.
        var now = DateTime.Now;
        var startedAt = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerSecond));
        ApplicationConfiguration.Initialize();
        Services.DiagnosticLog.Cleanup(now);
        Services.DiagnosticLog.Write($"Application started v{typeof(Program).Assembly.GetName().Version?.ToString(3)}");
        Application.ThreadException += (_, e) => Services.DiagnosticLog.Error("UI exception", e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => { if (e.ExceptionObject is Exception ex) Services.DiagnosticLog.Error("Unhandled exception", ex); };
        try { Application.Run(new MainForm(startedAt)); }
        catch (Exception ex) { Services.DiagnosticLog.Error("Application failure", ex); throw; }
        finally { Services.DiagnosticLog.Write("Application ended"); }
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr hWnd);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool ShowWindowAsync(IntPtr hWnd, int nCmdShow);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);
}
