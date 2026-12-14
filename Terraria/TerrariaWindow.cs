using System.Diagnostics;
using System.Runtime.InteropServices;

namespace TerrariaFishingBot;

public static class TerrariaWindow
{
    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    public static bool IsActive()
    {
        IntPtr window = GetForegroundWindow();

        if (window == IntPtr.Zero)
            return false;

        GetWindowThreadProcessId(window, out uint processId);

        try
        {
            using var process = Process.GetProcessById((int)processId);

            return string.Equals(process.ProcessName, "Terraria", StringComparison.OrdinalIgnoreCase);
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}