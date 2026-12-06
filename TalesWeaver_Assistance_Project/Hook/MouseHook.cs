using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Hook
{
    public enum MouseEventType
    {
        NONE,
        LEFT,
        RIGHT,
        WHEEL
    }

    public delegate bool MouseEventCallback(MouseEventType type, int x, int y);

    public class MouseHook
    {
        [DllImport("user32.dll")]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll")]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        public static event MouseEventCallback MouseDown;
        public static event MouseEventCallback MouseMove;

        private static IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            int num = (int)wParam;
            if ((nCode >= 0 && num == 512) || num == 513 || num == 516)
            {
                MSLLHOOKSTRUCT msllhookstruct = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);
                int x = msllhookstruct.pt.x;
                int y = msllhookstruct.pt.y;
                bool flag = true;
                switch ((int)wParam)
                {
                    case 512:
                    {
                        MouseEventCallback mouseMove = MouseMove;
                        flag = (mouseMove == null || mouseMove(MouseEventType.NONE, x, y));
                        break;
                    }
                    case 513:
                    {
                        MouseEventCallback mouseDown = MouseDown;
                        flag = (mouseDown == null || mouseDown(MouseEventType.LEFT, x, y));
                        break;
                    }
                    case 516:
                    {
                        MouseEventCallback mouseDown2 = MouseDown;
                        flag = (mouseDown2 == null || mouseDown2(MouseEventType.RIGHT, x, y));
                        break;
                    }
                }
                if (!flag)
                {
                    return (IntPtr)1;
                }
            }
            return CallNextHookEx(_hookID, nCode, wParam, lParam);
        }

        public static bool HookStart()
        {
            bool result;
            using (Process currentProcess = Process.GetCurrentProcess())
            {
                using (currentProcess.MainModule)
                {
                    IntPtr moduleHandle = GetModuleHandle("user32");
                    _proc = new LowLevelProc(HookCallback);
                    _hookID = SetWindowsHookEx(14, _proc, moduleHandle, 0U);
                    result = (_hookID != IntPtr.Zero);
                }
            }
            return result;
        }

        public static void HookClose()
        {
            UnhookWindowsHookEx(_hookID);
        }

        internal const int WH_MOUSE_LL = 14;
        internal const int WM_LBUTTONDOWN = 513;
        internal const int WM_MOUSEMOVE = 512;
        internal const int WM_RBUTTONDOWN = 516;

        private static IntPtr _hookID = IntPtr.Zero;
        private static LowLevelProc _proc;

        public struct POINT
        {
            public int x;
            public int y;
        }

        public struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        private delegate IntPtr LowLevelProc(int nCode, IntPtr wParam, IntPtr lParam);
    }
}