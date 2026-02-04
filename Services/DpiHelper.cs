using System;
using System.Runtime.InteropServices;
namespace CursorTrackerPro.Services
{
    public class DpiHelper
    {
        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X; public int Y; }
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromPoint(POINT pt, uint dwFlags);
        [DllImport("Shcore.dll")] private static extern int GetDpiForMonitor(IntPtr hmonitor, int dpiType, out uint dpiX, out uint dpiY);
        public double GetScaleFactor(int x, int y)
        {
            try
            {
                POINT pt = new POINT { X = x, Y = y };
                IntPtr hMon = MonitorFromPoint(pt, 2);
                if (GetDpiForMonitor(hMon, 0, out uint dx, out uint dy) == 0) return dx / 96.0;
            }
            catch { }
            return 1.0;
        }
    }
}