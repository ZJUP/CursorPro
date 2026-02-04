using System.Runtime.InteropServices;
using System.Drawing; // 引用 System.Drawing.Primitives (Point结构体)

namespace CursorTrackerPro.Services
{
    public class CursorLocator
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int X; public int Y; }

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out POINT lpPoint);

        /// <summary>
        /// 极速获取鼠标位置
        /// </summary>
        public Point GetMousePosition()
        {
            if (GetCursorPos(out POINT p))
            {
                return new Point(p.X, p.Y);
            }
            return new Point(0, 0);
        }
    }
}