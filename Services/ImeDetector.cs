using System;
using System.Runtime.InteropServices;

namespace CursorTrackerPro.Services
{
    public class ImeDetector
    {
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("imm32.dll")] private static extern IntPtr ImmGetDefaultIMEWnd(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] private static extern short GetKeyState(int nVirtKey);

        // 检测中文输入法状态
        public bool IsChinese()
        {
            try
            {
                IntPtr hWnd = GetForegroundWindow();
                if (hWnd == IntPtr.Zero) return false;
                IntPtr hIme = ImmGetDefaultIMEWnd(hWnd);
                if (hIme == IntPtr.Zero) return false;
                return SendMessage(hIme, 0x0283, (IntPtr)0x0005, IntPtr.Zero).ToInt32() != 0;
            }
            catch { return false; }
        }

        // 检测大写锁定状态 (0x14 是 VK_CAPITAL)
        public bool IsCapsLock()
        {
            try
            {
                return (GetKeyState(0x14) & 0x0001) != 0;
            }
            catch { return false; }
        }
    }
}