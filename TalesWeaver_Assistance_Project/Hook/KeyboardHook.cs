using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Hook
{
    /// <summary>
    /// 전역 저수준 키보드 후크(<c>WH_KEYBOARD_LL</c>)에서 수신한 키 입력 이벤트를 전달하는 콜백 대리자입니다.
    /// </summary>
    /// <param name="msgType">키보드 윈도우 메시지 코드(<c>WM_KEYDOWN</c>, <c>WM_KEYUP</c>, <c>WM_SYSKEYDOWN</c>, <c>WM_SYSKEYUP</c>)입니다.</param>
    /// <param name="keyCode">입력된 가상 키 코드(<see cref="Keys"/>)입니다.</param>
    /// <param name="flags"><c>KBDLLHOOKSTRUCT</c>에서 전달된 저수준 키보드 이벤트 플래그 값입니다.</param>
    /// <returns>
    /// 이벤트를 다음 후크 체인 및 대상 윈도우로 통과시키려면 <c>true</c>,
    /// 현재 입력 이벤트를 차단(소비)하려면 <c>false</c>를 반환합니다.
    /// </returns>
    public delegate bool KeyboardEventCallback(int msgType, Keys keyCode, int flags);

    /// <summary>
    /// Windows 저수준 전역 키보드 후크(<c>WH_KEYBOARD_LL</c>)의 설치, 콜백 전달 및 해제를 관리하는 클래스입니다.
    /// </summary>
    public sealed class KeyboardHook : IDisposable
    {
        /// <summary>저수준 전역 키보드 후크 식별자(<c>WH_KEYBOARD_LL</c>)입니다.</summary>
        private const int WH_KEYBOARD_LL = 13;

        /// <summary>일반 키 누름 윈도우 메시지(<c>WM_KEYDOWN</c>)입니다.</summary>
        public const int WM_KEYDOWN = 0x0100;

        /// <summary>일반 키 뗌 윈도우 메시지(<c>WM_KEYUP</c>)입니다.</summary>
        public const int WM_KEYUP = 0x0101;

        /// <summary>시스템 키 누름(<c>Alt</c> 조합 등, <c>WM_SYSKEYDOWN</c>) 윈도우 메시지입니다.</summary>
        public const int WM_SYSKEYDOWN = 0x0104;

        /// <summary>시스템 키 뗌(<c>Alt</c> 조합 등, <c>WM_SYSKEYUP</c>) 윈도우 메시지입니다.</summary>
        public const int WM_SYSKEYUP = 0x0105;

        #region 가상 키 코드 (Virtual-Key Codes)
        /// <summary>Enter 키 가상 키 코드(VK_RETURN)</summary>
        public const byte VK_RETURN = 0x0D;
        /// <summary>공통 Alt 키 가상 키 코드(VK_MENU)</summary>
        public const byte VK_MENU = 0x12;
        /// <summary>Space 키 가상 키 코드(VK_SPACE)</summary>
        public const byte VK_SPACE = 0x20;
        /// <summary>F1 키 가상 키 코드(VK_F1)</summary>
        public const byte VK_F1 = 0x70;
        /// <summary>F4 키 가상 키 코드(VK_F4)</summary>
        public const byte VK_F4 = 0x73;
        /// <summary>왼쪽 Alt 키 가상 키 코드(VK_LMENU)</summary>
        public const byte VK_LMENU = 0xA4;
        /// <summary>오른쪽 Alt 키 가상 키 코드(VK_RMENU)</summary>
        public const byte VK_RMENU = 0xA5;
        #endregion

        /// <summary>저수준 키보드 후크 프로시저를 나타내는 Win32 콜백 대리자입니다.</summary>
        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        /// <summary>애플리케이션 정의 후크 프로시저를 시스템 후크 체인에 등록합니다.</summary>
        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        /// <summary>설치된 전역 키보드 후크 핸들을 해제합니다.</summary>
        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        /// <summary>후크 정보를 체인의 다음 후크 프로시저로 전달합니다.</summary>
        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        /// <summary>지정된 모듈 이름에 해당하는 핸들을 가져옵니다.</summary>
        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        /// <summary>저수준 키보드 후크 이벤트의 상세 입력 정보를 담는 Win32 구조체입니다.</summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct KBDLLHOOKSTRUCT
        {
            /// <summary>가상 키 코드입니다.</summary>
            public uint vkCode;

            /// <summary>하드웨어 스캔 코드입니다.</summary>
            public uint scanCode;

            /// <summary>확장 키, 주입 여부(<c>LLKHF_INJECTED</c>), Alt 상태 등을 나타내는 플래그입니다.</summary>
            public uint flags;

            /// <summary>이벤트 발생 타임스탬프입니다.</summary>
            public uint time;

            /// <summary>이벤트와 연결된 추가 정보입니다.</summary>
            public IntPtr dwExtraInfo;
        }

        /// <summary>수신된 키보드 이벤트를 처리할 외부 콜백 대리자입니다.</summary>
        private readonly KeyboardEventCallback _callback;

        /// <summary>가비지 컬렉터(GC) 수거 방지를 위해 인스턴스 참조를 유지하는 후크 콜백 대리자입니다.</summary>
        private readonly LowLevelKeyboardProc _proc;

        /// <summary>활성화된 전역 키보드 후크 핸들입니다.</summary>
        private IntPtr _hookId = IntPtr.Zero;

        /// <summary>인스턴스가 폐기(<c>Dispose</c>)되었는지 여부입니다.</summary>
        private bool _disposed;

        /// <summary>
        /// 지정된 키보드 이벤트 콜백을 사용하는 <see cref="KeyboardHook"/> 인스턴스를 초기화합니다.
        /// </summary>
        /// <param name="callback">키보드 이벤트를 수신할 콜백 대리자입니다.</param>
        /// <exception cref="ArgumentNullException"><paramref name="callback"/>이 <c>null</c>인 경우 발생합니다.</exception>
        public KeyboardHook(KeyboardEventCallback callback)
        {
            _callback = callback ?? throw new ArgumentNullException(nameof(callback));
            _proc = HookCallback;
        }

        /// <summary>현재 전역 키보드 후크가 설치되어 활성 상태인지 여부를 가져옵니다.</summary>
        public bool IsInstalled => _hookId != IntPtr.Zero;

        /// <summary>
        /// 전역 저수준 키보드 후크(<c>WH_KEYBOARD_LL</c>)를 설치하고 감시를 시작합니다.
        /// </summary>
        /// <returns>후크 설치에 성공하거나 이미 설치된 상태이면 <c>true</c>, 실패하면 <c>false</c>를 반환합니다.</returns>
        /// <exception cref="ObjectDisposedException">이미 폐기된 인스턴스에서 호출한 경우 발생합니다.</exception>
        public bool Start()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(KeyboardHook));
            if (_hookId != IntPtr.Zero) return true;

            using (Process currentProcess = Process.GetCurrentProcess())
            using (ProcessModule mainModule = currentProcess.MainModule)
            {
                IntPtr moduleHandle = mainModule != null
                    ? GetModuleHandle(mainModule.ModuleName)
                    : GetModuleHandle("user32");

                _hookId = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, moduleHandle, 0U);
            }

            return _hookId != IntPtr.Zero;
        }

        /// <summary>
        /// 설치된 전역 키보드 후크를 해제하고 핸들을 초기화합니다.
        /// </summary>
        public void Stop()
        {
            if (_hookId == IntPtr.Zero) return;

            UnhookWindowsHookEx(_hookId);
            _hookId = IntPtr.Zero;
        }

        /// <summary>
        /// Windows 후크 체인에서 호출되는 저수준 키보드 콜백 프로시저입니다.
        /// </summary>
        /// <param name="nCode">후크 프로시저가 메시지를 처리하는 방식을 결정하는 코드입니다.</param>
        /// <param name="wParam">키보드 윈도우 메시지 식별자입니다.</param>
        /// <param name="lParam"><see cref="KBDLLHOOKSTRUCT"/> 구조체를 가리키는 포인터입니다.</param>
        /// <returns>입력 차단 시 <c>(IntPtr)1</c>, 그 외에는 다음 후크의 반환값을 반환합니다.</returns>
        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                if (msg == WM_KEYDOWN || msg == WM_KEYUP || msg == WM_SYSKEYDOWN || msg == WM_SYSKEYUP)
                {
                    KBDLLHOOKSTRUCT hookStruct = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
                    Keys key = (Keys)hookStruct.vkCode;
                    bool passThrough = _callback(msg, key, unchecked((int)hookStruct.flags));
                    if (!passThrough)
                    {
                        return (IntPtr)1;
                    }
                }
            }

            return CallNextHookEx(_hookId, nCode, wParam, lParam);
        }

        /// <summary>
        /// 전역 키보드 후크 리소스를 해제하고 인스턴스를 폐기 상태로 표시합니다.
        /// </summary>
        public void Dispose()
        {
            if (_disposed) return;
            Stop();
            _disposed = true;
        }
    }
}