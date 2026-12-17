using Hook;
using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TalesWeaver_Assistance
{
    /// <summary>
    /// 애플리케이션의 메인 설정 폼이자 커서·스킬 범위·편의 기능·퀵슬롯 모듈의 수명 주기,
    /// 대상 프로세스 포커스 감시, 트레이 제어 및 INI 설정 입출력을 총괄하는 부분 클래스입니다.
    /// </summary>
    public partial class Form1 : Form
    {
        #region [1. 상수 및 P/Invoke 선언 (Constants & Native Imports)]

        #region [1-1. 앱 및 타겟 프로세스 상수]
        /// <summary>기능 동작을 제한할 대상 클라이언트 프로세스 이름(확장자 제외)</summary>
        private const string TARGET_PROCESS_NAME = "InphaseNXD";
        /// <summary>포그라운드 프로세스 변경 감시 주기(ms)</summary>
        private const int FOCUS_POLL_INTERVAL_MS = 100;
        /// <summary>Space → Enter 치환 유지 시간 최대값(ms)</summary>
        private const int MAX_SPACE_TO_ENTER_DURATION_MS = 2000;
        /// <summary>직선 범위 내 사거리 오버레이 기본값</summary>
        private const int DEFAULT_SKILL_ATTACK_RANGE = 30;
        /// <summary>Windows 시작 프로그램 등록용 레지스트리(HKCU) 경로</summary>
        private const string STARTUP_REGISTRY_KEY_PATH = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
        /// <summary>Windows 시작 프로그램 레지스트리 값 이름</summary>
        private const string STARTUP_APP_NAME = "TalesWeaver_Assistance";
        #endregion

        #region [1-2. Win32 API 상수 및 가상 키 코드]
        /// <summary>창을 활성화하지 않고 표시하기 위한 ShowWindow 명령 상수(SW_SHOWNOACTIVATE)</summary>
        private const int SW_SHOWNOACTIVATE = 4;

        /// <summary>키 업(Key Up) 이벤트 플래그(KEYEVENTF_KEYUP)</summary>
        private const uint KEYEVENTF_KEYUP = 0x0002;
        #endregion

        #region [1-3. 커서 프리셋 상수]
        /// <summary>기본 커서 리소스 프리셋 식별자</summary>
        private const string PRESET_DEFAULT = "Preset:Default";
        /// <summary>옐로 커서 리소스 프리셋 식별자</summary>
        private const string PRESET_YELLOW = "Preset:Yellow";
        /// <summary>레드 커서 리소스 프리셋 식별자</summary>
        private const string PRESET_RED = "Preset:Red";
        #endregion

        #region [1-4. Win32 API 메서드 및 대리자]
        /// <summary>스레드 소속 최상위 창 열거 콜백 대리자</summary>
        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        /// <summary>지정된 창의 표시 상태를 설정합니다.</summary>
        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        /// <summary>가상 키 입력 이벤트를 합성하여 시스템 입력 스트림에 전달합니다.</summary>
        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        /// <summary>현재 사용자가 작업 중인 포그라운드 창의 핸들을 반환합니다.</summary>
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        /// <summary>지정된 창을 만든 스레드 ID와 선택적으로 프로세스 ID를 조회합니다.</summary>
        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        /// <summary>지정된 스레드와 연결된 모든 최상위 창을 콜백으로 열거합니다.</summary>
        [DllImport("user32.dll")]
        private static extern bool EnumThreadWindows(uint dwThreadId, EnumWindowsProc lpEnumFunc, IntPtr lParam);

        /// <summary>지정된 창의 표시 상태(가시성)를 확인합니다.</summary>
        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        /// <summary>창 클라이언트 영역의 좌표(왼쪽 상단은 0,0)를 조회합니다.</summary>
        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr hWnd, out RECT lpRect);

        /// <summary>지정된 창 기준 클라이언트 좌표를 화면 좌표로 변환합니다.</summary>
        [DllImport("user32.dll")]
        private static extern bool ClientToScreen(IntPtr hWnd, ref Point lpPoint);

        /// <summary>Win32 API 좌표 사각형을 나타내는 구조체입니다.</summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            /// <summary>사각형 왼쪽 X 좌표</summary>
            public int Left;
            /// <summary>사각형 위쪽 Y 좌표</summary>
            public int Top;
            /// <summary>사각형 오른쪽 X 좌표</summary>
            public int Right;
            /// <summary>사각형 아래쪽 Y 좌표</summary>
            public int Bottom;
        }

        /// <summary>창을 항상 위(TopMost) Z-순서 위치에 배치하기 위한 핸들 상수(HWND_TOPMOST)</summary>
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        /// <summary>SetWindowPos에서 현재 크기를 유지하는 플래그(SWP_NOSIZE)</summary>
        private const uint SWP_NOSIZE = 0x0001;
        /// <summary>SetWindowPos에서 현재 위치를 유지하는 플래그(SWP_NOMOVE)</summary>
        private const uint SWP_NOMOVE = 0x0002;
        /// <summary>SetWindowPos에서 창을 활성화하지 않는 플래그(SWP_NOACTIVATE)</summary>
        private const uint SWP_NOACTIVATE = 0x0010;

        /// <summary>창의 크기, 위치 및 Z-순서를 변경합니다.</summary>
        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetWindowPos(
            IntPtr hWnd,
            IntPtr hWndInsertAfter,
            int X,
            int Y,
            int cx,
            int cy,
            uint uFlags);

        /// <summary>지정된 가상 키의 현재 눌림 상태 및 직전 호출 이후 눌림 여부를 조회합니다.</summary>
        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);
        #endregion

        #region [1-5. 테마 상수]
        /// <summary>Stormy morning 팔레트의 폼 배경색입니다.</summary>
        private static readonly Color StormySurfaceBg = Color.FromArgb(244, 248, 252);
        /// <summary>Stormy morning 팔레트의 비활성 버튼 및 카드 배경색입니다.</summary>
        private static readonly Color StormyCardBg = Color.FromArgb(236, 244, 252);
        /// <summary>Stormy morning 팔레트의 아이스 블루(#BDDDFC) 틴트 색상입니다.</summary>
        private static readonly Color StormyIceTint = Color.FromArgb(189, 221, 252);
        /// <summary>Stormy morning 팔레트의 스카이 블루(#88BDF2) 강조 색상입니다.</summary>
        private static readonly Color StormySkyAccent = Color.FromArgb(136, 189, 242);
        /// <summary>Stormy morning 팔레트의 스틸 블루(#6A89A7) 보조 색상입니다.</summary>
        private static readonly Color StormySteel = Color.FromArgb(106, 137, 167);
        /// <summary>Stormy morning 팔레트의 다크 슬레이트 네이비(#384959) 주 텍스트 및 강조 색상입니다.</summary>
        private static readonly Color StormyDarkNavy = Color.FromArgb(56, 73, 89);
        #endregion

        #endregion

        #region [2. 공통 필드 및 상태 변수 (Common Fields & State)]
        /// <summary>폼 초기 로드 및 UI 동기화 완료 여부 플래그</summary>
        private bool mIsLoadForm;
        /// <summary>대상 게임(TalesWeaver)이 실행·포커스 중일 때만 기능을 활성화할지 여부(기본값: true)</summary>
        private bool _onlyWhenTalesWeaverRunning = true;
        /// <summary>포커스 제한 옵션을 반영한 현재 기능 활성 상태 캐시</summary>
        private bool _isFeatureActiveCached;
        /// <summary>대상 프로세스의 포그라운드 활성 상태 및 마우스 눌림 상태를 주기적으로 확인하는 타이머</summary>
        private Timer _focusCheckTimer;
        /// <summary>INI 설정 파일의 전체 경로</summary>
        private readonly string configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "TalesWeaver_Assistance_config.ini");
        /// <summary>프로그램 시작 시 시스템 트레이로 최소화할지 여부</summary>
        private bool _startMinimizedToTray;
        /// <summary>Form1_FormClosing에서 리소스 해제를 1회만 수행하기 위한 플래그</summary>
        private bool _resourcesDisposed;
        private const uint TH32CS_SNAPPROCESS = 0x00000002;
        private static readonly IntPtr INVALID_HANDLE_VALUE = new IntPtr(-1);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct PROCESSENTRY32
        {
            public uint dwSize;
            public uint cntUsage;
            public uint th32ProcessID;
            public IntPtr th32DefaultHeapID;
            public uint th32ModuleID;
            public uint cntThreads;
            public uint th32ParentProcessID;
            public int pcPriClassBase;
            public uint dwFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szExeFile;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr CreateToolhelp32Snapshot(uint dwFlags, uint th32ProcessID);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern bool Process32First(IntPtr hSnapshot, ref PROCESSENTRY32 lppe);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern bool Process32Next(IntPtr hSnapshot, ref PROCESSENTRY32 lppe);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(IntPtr hObject);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyIcon(IntPtr hIcon);
        #endregion

        #region [3. 생성자 및 폼 생명주기, 테마 (Constructor & Lifecycle, Theme)]
        /// <summary>
        /// <see cref="Form1"/>의 새 인스턴스를 초기화하고 커서·스킬·편의·퀵슬롯 모듈과 디자이너 컨트롤을 구성합니다.
        /// </summary>
        public Form1()
        {
            this.InitializeCursorModule();
            this.InitializeSkillModule();
            this.InitializeConvenienceModule();

            this.InitializeComponent();
            this.InitializeQuickSlotModule();

            this.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        }

        /// <summary>
        /// Stormy morning 색상을 폼, 그룹박스, 라벨, 버튼, 링크 및 구분선에 적용하고 상태 UI를 동기화합니다.
        /// </summary>
        private void ApplyStormyMorningTheme()
        {
            this.BackColor = StormySurfaceBg;
            this.ForeColor = StormyDarkNavy;

            GroupBox[] groups =
            {
                this.groupBox_Skill,
                this.groupBox_CustomCursor,
                this.groupBox_Convenience,
                this.groupBox_QuickSlot
            };

            foreach (GroupBox gb in groups)
            {
                if (gb == null) continue;
                gb.BackColor = StormySurfaceBg;
                gb.ForeColor = StormyDarkNavy;
            }

            Label[] mutedLabels =
            {
                this.label1,
                this.label2,
                this.label_Mouse_Speed,
                this.label_Skill_Range,
                this.label_Skill_AttackRange,
                this.label_Skill_RangeOpacity,
                this.label_SpaceToEnter_Duration,
                this.label_Convenience_Opacity,
                this.label_QuickSlot_Delay
            };

            foreach (Label lbl in mutedLabels)
            {
                if (lbl != null)
                {
                    lbl.ForeColor = StormyDarkNavy;
                }
            }

            Button[] flatButtons =
            {
                this.button_OnlyWhenTalesWeaverRunning,
                this.button_SkillOverlay_Enable,
                this.button_CursorOverlay_Enable,
                this.button_CursorClip_Enable,
                this.button_QuickSlot_Enable,
                this.button_BrowseCursorImage,
                this.button_Skill_RangeColor,
                this.button_Skill_AttackRangeColor
            };

            foreach (Button btn in flatButtons)
            {
                if (btn == null) continue;
                btn.FlatStyle = FlatStyle.Flat;
                btn.FlatAppearance.BorderColor = StormySteel;
                btn.FlatAppearance.BorderSize = 1;
                btn.FlatAppearance.MouseOverBackColor = StormyIceTint;
            }

            if (this.buttons_QuickSlot_FKeys != null)
            {
                foreach (Button fBtn in this.buttons_QuickSlot_FKeys)
                {
                    if (fBtn == null) continue;
                    fBtn.FlatStyle = FlatStyle.Flat;
                    fBtn.FlatAppearance.BorderColor = StormySteel;
                    fBtn.FlatAppearance.BorderSize = 1;
                    fBtn.FlatAppearance.MouseOverBackColor = StormyIceTint;
                }
            }

            if (this.button_Apply != null)
            {
                this.button_Apply.FlatStyle = FlatStyle.Flat;
                this.button_Apply.FlatAppearance.BorderSize = 0;
                this.button_Apply.FlatAppearance.MouseOverBackColor = StormySteel;
                this.button_Apply.BackColor = StormyDarkNavy;
                this.button_Apply.ForeColor = Color.White;
            }

            if (this.linkLabel_GitHub != null)
            {
                this.linkLabel_GitHub.LinkColor = StormySteel;
                this.linkLabel_GitHub.ActiveLinkColor = StormyDarkNavy;
            }

            if (this.panel_SkillSeparator != null)
            {
                this.panel_SkillSeparator.BackColor = StormyIceTint;
            }
            if (this.panel_ConvenienceSeparator1 != null)
            {
                this.panel_ConvenienceSeparator1.BackColor = StormyIceTint;
            }

            this.SyncOnlyWhenTalesWeaverRunningUi();
            this.SyncSkillOverlayEnableUi();
            this.SyncCursorOverlayEnableUi();
            this.SyncQuickSlotEnableButtonUi();
            this.SyncQuickSlotButtonsUi();
            this.SyncCursorClipEnableUi();
        }

        /// <summary>
        /// 폼 로드 시 마우스 후크와 포커스 감시 타이머를 시작하고, INI 설정 및 각 모듈 UI·오버레이·키보드 후크를 초기화합니다.
        /// </summary>
        /// <param name="sender">이벤트를 발생시킨 폼 인스턴스입니다.</param>
        /// <param name="e">이벤트 인자입니다.</param>
        private void Form1_Load(object sender, EventArgs e)
        {
            try
            {
                MouseHook.MouseMove -= this.MouseHook_MouseMove;
                MouseHook.MouseMove += this.MouseHook_MouseMove;
                if (!MouseHook.HookStart())
                {
                    MessageBox.Show("Mouse hook failed");
                }

                this.LoadSettings();
                this.SyncOnlyWhenTalesWeaverRunningUi();
                this.InitStartupOptionsUiOnLoad();

                this.InitCursorUiOnLoad();
                this.InitSkillUiOnLoad();
                this.InitConvenienceUiOnLoad();
                this.InitQuickSlotUiOnLoad();

                if (this.notifyIcon1 != null && this.Icon != null)
                {
                    this.notifyIcon1.Icon = this.Icon;
                    this.notifyIcon1.Visible = true;
                }

                this.mIsLoadForm = true;
                this.SetSkillShape();
                this.EnsureKeyboardHookStarted();
                this.StartFocusMonitor();
                this.UpdateOverlayVisibilityByFocus(forceRefresh: true);
                this.ApplyStormyMorningTheme();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Initialization failed. - " + ex.Message);
            }
        }

        /// <summary>
        /// 메인 폼의 보류된 레이아웃 계산과 컨트롤 배치를 즉시 갱신합니다.
        /// </summary>
        private void EnsureFormLayoutSynced()
        {
            if (this.IsDisposed) return;

            this.PerformLayout();
            this.Update();
        }

        /// <summary>
        /// 폼이 화면에 처음 표시될 때 초기화 누락 여부를 재확인하고, 시작 시 트레이 최소화 옵션 또는 일반 활성화를 수행합니다.
        /// </summary>
        /// <param name="sender">이벤트를 발생시킨 폼 인스턴스입니다.</param>
        /// <param name="e">이벤트 인자입니다.</param>
        private void Form1_Shown(object sender, EventArgs e)
        {
            if (!this.mIsLoadForm)
            {
                this.SyncOnlyWhenTalesWeaverRunningUi();
                this.InitStartupOptionsUiOnLoad();
                this.InitCursorUiOnShown();
                this.InitSkillUiOnShown();
                this.SyncQuickSlotHotkeyUi();
                this.UpdateOverlayVisibilityByFocus(forceRefresh: true);
                this.ApplyStormyMorningTheme();
            }
            this.mIsLoadForm = true;
            this.EnsureFormLayoutSynced();

            if (this._startMinimizedToTray)
            {
                this.BeginInvoke(new Action(() =>
                {
                    if (this.IsDisposed) return;
                    this.MinimizeToTray();
                }));
                return;
            }

            this.Activate();
            this.Focus();
        }

        /// <summary>
        /// 폼이 닫힐 때 트레이 아이콘을 숨기고 감시 타이머, 마우스 후크 및 각 기능 모듈 리소스를 해제합니다.
        /// </summary>
        /// <param name="sender">이벤트를 발생시킨 폼 인스턴스입니다.</param>
        /// <param name="e">폼 종료 이벤트 인자입니다.</param>
        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (this._resourcesDisposed) return;
            this._resourcesDisposed = true;

            try
            {
                if (this.notifyIcon1 != null)
                {
                    this.notifyIcon1.Visible = false;
                }

                this.StopFocusMonitor();
                MouseHook.MouseMove -= this.MouseHook_MouseMove;
                MouseHook.HookClose();

                this.DisposeConvenienceModule();
                this.DisposeCursorModule();
                this.DisposeSkillModule();
                this.StopQuickSlotWorker();
            }
            catch (Exception)
            {
                // 종료 단계 예외는 앱 종료 흐름을 막지 않도록 무시
            }
        }
        #endregion

        #region [4. 대상 프로세스 포커스 감시 및 오버레이 제어 (Target Focus & Overlay Visibility)]
        /// <summary>
        /// 현재 포그라운드 창이 대상 프로세스(<see cref="TARGET_PROCESS_NAME"/>.exe)에 속하는지 확인합니다.
        /// </summary>
        /// <returns>대상 프로세스 창이 포그라운드 상태이면 <c>true</c>, 그렇지 않으면 <c>false</c>를 반환합니다.</returns>
        private bool IsTargetProcessFocused()
        {
            try
            {
                IntPtr fgWindow = GetForegroundWindow();
                if (fgWindow == IntPtr.Zero) return false;

                GetWindowThreadProcessId(fgWindow, out uint fgPid);
                if (fgPid == 0) return false;

                using (Process proc = Process.GetProcessById((int)fgPid))
                {
                    return string.Equals(proc.ProcessName, TARGET_PROCESS_NAME, StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 대상 프로세스(<see cref="TARGET_PROCESS_NAME"/>.exe)의 활성 창 또는 표시 중인 최상위 창 핸들을 조회합니다.
        /// </summary>
        /// <returns>유효한 창 핸들을 찾으면 해당 <see cref="IntPtr"/>을 반환하고, 찾지 못하면 <see cref="IntPtr.Zero"/>를 반환합니다.</returns>
        private IntPtr GetTargetProcessWindowHandle()
        {
            try
            {
                IntPtr fgWindow = GetForegroundWindow();
                if (fgWindow != IntPtr.Zero)
                {
                    GetWindowThreadProcessId(fgWindow, out uint fgPid);
                    if (fgPid != 0)
                    {
                        try
                        {
                            using (Process fgProc = Process.GetProcessById((int)fgPid))
                            {
                                if (string.Equals(fgProc.ProcessName, TARGET_PROCESS_NAME, StringComparison.OrdinalIgnoreCase) && IsWindowVisible(fgWindow))
                                {
                                    return fgWindow;
                                }
                            }
                        }
                        catch
                        {
                        }
                    }
                }

                Process[] procs = Process.GetProcessesByName(TARGET_PROCESS_NAME);
                try
                {
                    for (int i = 0; i < procs.Length; i++)
                    {
                        Process p = procs[i];
                        try
                        {
                            if (p.MainWindowHandle != IntPtr.Zero && IsWindowVisible(p.MainWindowHandle))
                            {
                                return p.MainWindowHandle;
                            }
                        }
                        catch
                        {
                        }

                        IntPtr found = IntPtr.Zero;
                        try
                        {
                            foreach (ProcessThread t in p.Threads)
                            {
                                EnumThreadWindows((uint)t.Id, (hWnd, lParam) =>
                                {
                                    if (IsWindowVisible(hWnd))
                                    {
                                        found = hWnd;
                                        return false;
                                    }
                                    return true;
                                }, IntPtr.Zero);

                                if (found != IntPtr.Zero)
                                {
                                    return found;
                                }
                            }
                        }
                        catch
                        {
                        }
                    }
                }
                finally
                {
                    for (int i = 0; i < procs.Length; i++)
                    {
                        procs[i].Dispose();
                    }
                }
            }
            catch
            {
            }

            return IntPtr.Zero;
        }

        /// <summary>
        /// "TalesWeaver 실행 중에만 활성화" 옵션과 현재 포커스 상태를 기준으로 기능 동작 허용 여부를 반환합니다.
        /// </summary>
        /// <returns>기능을 동작시킬 수 있으면 <c>true</c>, 제한 상태이면 <c>false</c>를 반환합니다.</returns>
        private bool IsFeatureActiveNow()
        {
            if (!this._onlyWhenTalesWeaverRunning)
            {
                return true;
            }

            return this.IsTargetProcessFocused();
        }

        /// <summary>
        /// "TalesWeaver 실행 중에만 활성화" 토글 버튼의 텍스트와 색상을 현재 상태에 맞게 동기화합니다.
        /// </summary>
        private void SyncOnlyWhenTalesWeaverRunningUi()
        {
            if (this.button_OnlyWhenTalesWeaverRunning == null) return;

            this.button_OnlyWhenTalesWeaverRunning.UseVisualStyleBackColor = false;
            if (this._onlyWhenTalesWeaverRunning)
            {
                this.button_OnlyWhenTalesWeaverRunning.Text = "TalesWeaver 실행 중에만 활성화: ON";
                this.button_OnlyWhenTalesWeaverRunning.BackColor = StormyIceTint;
                this.button_OnlyWhenTalesWeaverRunning.ForeColor = StormyDarkNavy;
            }
            else
            {
                this.button_OnlyWhenTalesWeaverRunning.Text = "TalesWeaver 실행 중에만 활성화: OFF";
                this.button_OnlyWhenTalesWeaverRunning.BackColor = StormyCardBg;
                this.button_OnlyWhenTalesWeaverRunning.ForeColor = StormySteel;
            }
        }

        /// <summary>
        /// 대상 프로세스 포커스 상태를 주기적으로 감시하는 타이머를 시작합니다.
        /// </summary>
        private void StartFocusMonitor()
        {
            if (this._focusCheckTimer != null) return;

            this._focusCheckTimer = new Timer
            {
                Interval = FOCUS_POLL_INTERVAL_MS
            };
            this._focusCheckTimer.Tick += FocusCheckTimer_Tick;
            this._focusCheckTimer.Start();
        }

        /// <summary>
        /// 포커스 감시 타이머를 중지하고 리소스를 해제합니다.
        /// </summary>
        private void StopFocusMonitor()
        {
            if (this._focusCheckTimer == null) return;

            this._focusCheckTimer.Stop();
            this._focusCheckTimer.Tick -= FocusCheckTimer_Tick;
            this._focusCheckTimer.Dispose();
            this._focusCheckTimer = null;
        }

        /// <summary>
        /// 포커스 감시 타이머 틱마다 마우스 클릭 상태와 대상 프로세스 포커스에 따른 오버레이 표시를 갱신합니다.
        /// </summary>
        /// <param name="sender">이벤트를 발생시킨 타이머입니다.</param>
        /// <param name="e">이벤트 인자입니다.</param>
        private void FocusCheckTimer_Tick(object sender, EventArgs e)
        {
            this.SyncMousePressStateIfChanged();
            this.UpdateOverlayVisibilityByFocus(forceRefresh: false);
            this.SyncCursorClipState();
        }

        /// <summary>
        /// 현재 기능 활성 상태에 따라 커서, 스킬 범위 및 현재시간 오버레이의 표시·숨김 상태를 동기화합니다.
        /// </summary>
        /// <param name="forceRefresh">활성 상태 캐시가 동일하더라도 오버레이 표시 상태를 강제로 재적용할지 여부입니다.</param>
        private void UpdateOverlayVisibilityByFocus(bool forceRefresh)
        {
            bool isActive = this.IsFeatureActiveNow();
            if (!forceRefresh && isActive == this._isFeatureActiveCached)
            {
                return;
            }

            this._isFeatureActiveCached = isActive;

            if (!isActive)
            {
                this.HideCursorOverlay();
                this.SyncSystemMouseSettingsByActiveState();
                this.SyncCursorClipState();
                this.HideSkillOverlay();
                this.HideClockOverlay();
                return;
            }

            this.SyncSystemMouseSettingsByActiveState();
            this.SyncCursorClipState();
            this.ShowCursorOverlay();
            this.ShowSkillOverlayIfEnabled();
            this.EnsureCursorOverlayAboveOverlay();
            this.SyncClockOverlayState(forceRedraw: false);
        }

        /// <summary>
        /// 커서 오버레이(<see cref="mCursorForm"/>)가 스킬 범위 및 현재시간 오버레이보다 항상 최상단 Z-순서에 놓이도록 정렬합니다.
        /// </summary>
        private void EnsureCursorOverlayAboveOverlay()
        {
            if (this.mCursorForm == null || this.mCursorForm.IsDisposed || !this.mCursorForm.Visible)
            {
                return;
            }

            if (!this.mCursorForm.IsHandleCreated)
            {
                IntPtr _ = this.mCursorForm.Handle;
            }

            if (this.mSkillForm != null && !this.mSkillForm.IsDisposed && this.mSkillForm.Visible)
            {
                if (!this.mSkillForm.IsHandleCreated)
                {
                    IntPtr _ = this.mSkillForm.Handle;
                }

                SetWindowPos(
                    this.mSkillForm.Handle,
                    HWND_TOPMOST,
                    0, 0, 0, 0,
                    SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
            }

            if (this._clockOverlayForm != null && !this._clockOverlayForm.IsDisposed && this._clockOverlayForm.Visible)
            {
                if (!this._clockOverlayForm.IsHandleCreated)
                {
                    IntPtr _ = this._clockOverlayForm.Handle;
                }

                SetWindowPos(
                    this._clockOverlayForm.Handle,
                    HWND_TOPMOST,
                    0, 0, 0, 0,
                    SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
            }

            if (this._ngsxxOverlayForm != null && !this._ngsxxOverlayForm.IsDisposed && this._ngsxxOverlayForm.Visible)
            {
                if (!this._ngsxxOverlayForm.IsHandleCreated)
                {
                    IntPtr _ = this._ngsxxOverlayForm.Handle;
                }

                SetWindowPos(
                    this._ngsxxOverlayForm.Handle,
                    HWND_TOPMOST,
                    0, 0, 0, 0,
                    SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
            }

            SetWindowPos(
                this.mCursorForm.Handle,
                HWND_TOPMOST,
                0, 0, 0, 0,
                SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        }
        #endregion

        #region [5. 마우스 후크 이벤트 분배 (Mouse Hook Dispatch)]
        /// <summary>
        /// 전역 마우스 이동 이벤트 발생 시 활성 상태를 확인하고 커서 및 지정 범위 스킬 오버레이 좌표를 갱신합니다.
        /// </summary>
        /// <param name="type">발생한 마우스 이벤트 종류입니다.</param>
        /// <param name="x">화면 기준 마우스 X 좌표입니다.</param>
        /// <param name="y">화면 기준 마우스 Y 좌표입니다.</param>
        /// <returns>후크 체인의 다음 핸들러로 이벤트를 전달하려면 <c>true</c>를 반환합니다.</returns>
        private bool MouseHook_MouseMove(MouseEventType type, int x, int y)
        {
            try
            {
                this.SyncMousePressStateIfChanged();
                this.UpdateOverlayVisibilityByFocus(forceRefresh: false);
                if (!this._isFeatureActiveCached)
                {
                    return true;
                }

                this.UpdateCursorPosition(x, y);
                this.UpdateCustomSkillPosition(x, y);
            }
            catch (Exception)
            {
            }
            return true;
        }
        #endregion

        #region [6. 공통 설정 검증 및 INI 입출력 (Settings Apply & INI I/O)]
        /// <summary>
        /// UI 컨트롤에 입력된 커서, 스킬 범위, 편의 기능 및 시작 옵션 설정값을 검증하고 즉시 반영합니다.
        /// </summary>
        private void SettingApply_Save()
        {
            try
            {
                this.ApplyCursorSettingsFromUi();
                this.ApplySkillSettingsFromUi();
                this.ApplyConvenienceSettingsFromUi();
                this.ApplyStartupOptionsFromUi();
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// INI 키-값이 시작 시 트레이 최소화(<c>StartMinimizedToTray</c>) 항목이면 파싱해 반영합니다.
        /// </summary>
        /// <param name="key">INI 설정 키 이름입니다.</param>
        /// <param name="value">INI 설정 값 문자열입니다.</param>
        /// <returns>해당 키를 처리했으면 <c>true</c>, 아니면 <c>false</c>를 반환합니다.</returns>
        private bool TryLoadStartMinimizedSetting(string key, string value)
        {
            if (key == "StartMinimizedToTray" && bool.TryParse(value, out bool parsedStartMinimized))
            {
                this._startMinimizedToTray = parsedStartMinimized;
                return true;
            }
            return false;
        }

        /// <summary>
        /// INI 설정 파일에서 저장된 값을 읽어 각 기능 필드에 반영하고 유효 범위를 보정합니다.
        /// </summary>
        private void LoadSettings()
        {
            try
            {
                if (File.Exists(this.configPath))
                {
                    string[] lines = File.ReadAllLines(this.configPath);
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string line = lines[i].Trim();
                        if (string.IsNullOrEmpty(line)) continue;

                        int sepIndex = line.IndexOf('=');
                        if (sepIndex <= 0) continue;

                        string key = line.Substring(0, sepIndex).Trim();
                        string value = line.Substring(sepIndex + 1).Trim();

                        if (key == "OnlyWhenTalesWeaverRunning" && bool.TryParse(value, out bool parsedOnlyTw))
                        {
                            this._onlyWhenTalesWeaverRunning = parsedOnlyTw;
                        }
                        else if (!this.TryLoadCursorSetting(key, value)
                              && !this.TryLoadSkillSetting(key, value)
                              && !this.TryLoadConvenienceSetting(key, value)
                              && !this.TryLoadQuickSlotSetting(key, value))
                        {
                            this.TryLoadStartMinimizedSetting(key, value);
                        }
                    }
                }
            }
            catch (Exception)
            {
            }

            this.NormalizeCursorSettings();
            this.NormalizeSkillSettings();
            this.NormalizeConvenienceSettings();
            this.NormalizeQuickSlotSettings();
        }

        /// <summary>
        /// 현재 각 기능 모듈의 설정값을 INI 설정 파일에 저장합니다.
        /// </summary>
        private void SaveSettings()
        {
            try
            {
                string cleanCursorPath = string.IsNullOrWhiteSpace(this.CursorImagePath)
                    ? PRESET_DEFAULT
                    : this.CursorImagePath.Replace("\r", "").Replace("\n", "").Trim();

                string colorValue = this.Skill_CustomColor.HasValue
                    ? ColorTranslator.ToHtml(this.Skill_CustomColor.Value)
                    : "Default";

                string attackColorValue = ColorTranslator.ToHtml(this.Skill_AttackRangeColor);

                string nl = Environment.NewLine;
                string contents = string.Format(
                    "OnlyWhenTalesWeaverRunning={0}{29}" +
                    "Size={1}{29}" +
                    "Opacity={2}{29}" +
                    "Cursor={3}{29}" +
                    "SkillEnable_UserRange={4}{29}" +
                    "SkillEnable_StraightRange={5}{29}" +
                    "SkillEnable_CustomRange={6}{29}" +
                    "Skill_RangeColor={7}{29}" +
                    "Skill_AttackRangeColor={8}{29}" +
                    "Skill_RangeExtension={9}{29}" +
                    "Skill_RangeExtensionItem={10}{29}" +
                    "Skill_Range={11}{29}" +
                    "Skill_AttackRange={12}{29}" +
                    "Skill_RangeOpacity={13}{29}" +
                    "SpaceToEnter_Enable={14}{29}" +
                    "SpaceToEnter_DurationMs={15}{29}" +
                    "StartMinimizedToTray={16}{29}" +
                    "SkillOverlay_Enable={17}{29}" +
                    "SkillOverlay_Hotkey={18}{29}" +
                    "ClockOverlay_Enable={19}{29}" +
                    "ClockOverlay_Opacity={20}{29}" +
                    "QuickSlot_Enable={21}{29}" +
                    "QuickSlot_DelayMs={22}{29}" +
                    "QuickSlot_Hotkey={23}{29}" +
                    "QuickSlot_Keys={24}{29}" +
                    "CursorOverlay_Enable={25}{29}" +
                    "ClockOverlay_FontSize={26}{29}" +
                    "CursorClip_Enable={27}{29}" +
                    "NgsxOverlay_Enable={28}",
                    new object[]
                    {
                        this._onlyWhenTalesWeaverRunning,
                        this.CursorSize,
                        this.CursorOpacity,
                        cleanCursorPath,
                        this.SkillEnable_UserRange,
                        this.SkillEnable_StraightRange,
                        this.SkillEnable_CustomRange,
                        colorValue,
                        attackColorValue,
                        this.Skill_RangeExtension,
                        this.Skill_RangeExtensionItem,
                        this.Skill_Range,
                        this.Skill_AttackRange,
                        this.Skill_RangeOpacity,
                        this._spaceToEnterEnabled,
                        this._spaceToEnterDurationMs,
                        this._startMinimizedToTray,
                        this._skillOverlayEnabled,
                        (int)this._skillOverlayHotkey,
                        this._clockOverlayEnabled,
                        this._convenienceOverlayOpacity,
                        this._quickSlotEnabled,
                        this._quickSlotDelayMs,
                        (int)this._quickSlotHotkey,
                        this.GetQuickSlotKeysConfigString(),
                        this._cursorOverlayEnabled,
                        this._convenienceOverlayFontSizePx,
                        this._cursorClipEnabled,
                        this._ngsxxOverlayEnabled,
                        nl
                    });
                File.WriteAllText(this.configPath, contents);
            }
            catch (Exception)
            {
            }
        }
        #endregion

        #region [7. 공통 UI 이벤트 핸들러 및 트레이 제어 (Common UI & Tray Handlers)]
        /// <summary>
        /// 상단 "TalesWeaver 실행 중에만 활성화" 버튼 클릭 시 포커스 제한 모드를 토글하고 오버레이 표시를 갱신합니다.
        /// </summary>
        /// <param name="sender">이벤트를 발생시킨 버튼입니다.</param>
        /// <param name="e">이벤트 인자입니다.</param>
        private void button_OnlyWhenTalesWeaverRunning_Click(object sender, EventArgs e)
        {
            try
            {
                this._onlyWhenTalesWeaverRunning = !this._onlyWhenTalesWeaverRunning;
                this.SyncOnlyWhenTalesWeaverRunningUi();

                if (!this._onlyWhenTalesWeaverRunning)
                {
                    this.ResetSpaceToEnterTimer();
                }

                this.UpdateOverlayVisibilityByFocus(forceRefresh: true);
            }
            catch (Exception ex)
            {
                MessageBox.Show("실행 제한 모드 변경 실패: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Hand);
            }
        }

        /// <summary>
        /// 시스템 트레이 또는 숨김 상태의 메인 폼을 화면에 복원하고 최상위로 활성화합니다.
        /// </summary>
        public void RestoreFromTray()
        {
            if (this.IsDisposed) return;

            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(this.RestoreFromTray));
                return;
            }

            this.ShowInTaskbar = true;

            if (!this.Visible)
            {
                this.Show();
            }

            if (this.WindowState == FormWindowState.Minimized)
            {
                this.WindowState = FormWindowState.Normal;
            }

            this.Activate();
            this.BringToFront();
        }

        /// <summary>
        /// 중복 실행된 인스턴스가 보낸 창 복원 윈도우 메시지(<see cref="Program.WM_SHOW_EXISTING_INSTANCE"/>)를 처리합니다.
        /// </summary>
        /// <param name="m">처리할 윈도우 메시지입니다.</param>
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Program.WM_SHOW_EXISTING_INSTANCE)
            {
                this.RestoreFromTray();
            }

            base.WndProc(ref m);
        }

        /// <summary>
        /// 폼 크기 변경 시 창이 최소화 상태가 되면 메인 폼을 숨겨 시스템 트레이로 보냅니다.
        /// </summary>
        /// <param name="sender">이벤트를 발생시킨 폼 인스턴스입니다.</param>
        /// <param name="e">이벤트 인자입니다.</param>
        private void Form1_Resize(object sender, EventArgs e)
        {
            if (this.WindowState == FormWindowState.Minimized)
            {
                this.Hide();
            }
        }

        /// <summary>
        /// 폼 레이아웃을 동기화한 뒤 최소화 상태로 전환하고 화면에서 숨겨 트레이로 최소화합니다.
        /// </summary>
        private void MinimizeToTray()
        {
            this.EnsureFormLayoutSynced();

            if (this.WindowState != FormWindowState.Minimized)
            {
                this.WindowState = FormWindowState.Minimized;
            }
            this.Hide();
        }

        /// <summary>
        /// Esc 키 입력 시 메인 폼을 시스템 트레이로 최소화합니다.
        /// </summary>
        /// <param name="sender">이벤트를 발생시킨 폼 인스턴스입니다.</param>
        /// <param name="e">키 이벤트 인자입니다.</param>
        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                this.MinimizeToTray();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        /// <summary>
        /// 트레이 컨텍스트 메뉴의 [열기] 항목 클릭 시 메인 폼을 화면에 복원합니다.
        /// </summary>
        /// <param name="sender">이벤트를 발생시킨 메뉴 항목입니다.</param>
        /// <param name="e">이벤트 인자입니다.</param>
        private void TrayMenu_Open_Click(object sender, EventArgs e)
        {
            this.RestoreFromTray();
        }

        /// <summary>
        /// 트레이 컨텍스트 메뉴의 [종료] 항목 클릭 시 트레이 아이콘을 숨기고 애플리케이션을 종료합니다.
        /// </summary>
        /// <param name="sender">이벤트를 발생시킨 메뉴 항목입니다.</param>
        /// <param name="e">이벤트 인자입니다.</param>
        private void TrayMenu_Exit_Click(object sender, EventArgs e)
        {
            if (this.notifyIcon1 != null)
            {
                this.notifyIcon1.Visible = false;
            }
            Application.Exit();
        }

        /// <summary>
        /// 시스템 트레이 아이콘 더블클릭 시 메인 폼을 복원합니다.
        /// </summary>
        /// <param name="sender">이벤트를 발생시킨 트레이 아이콘입니다.</param>
        /// <param name="e">마우스 이벤트 인자입니다.</param>
        private void NotifyIcon_DoubleClick(object sender, EventArgs e)
        {
            this.RestoreFromTray();
        }

        /// <summary>
        /// 설정 입력 텍스트박스에서 Enter 키 입력 시 현재 설정값을 즉시 적용합니다.
        /// </summary>
        /// <param name="sender">이벤트를 발생시킨 텍스트박스입니다.</param>
        /// <param name="e">키 이벤트 인자입니다.</param>
        private void textBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Return)
            {
                this.SettingApply_Save();
            }
        }

        /// <summary>
        /// [설정값 저장] 버튼 클릭 시 설정을 적용하고 안내 메시지를 표시한 뒤 INI 파일에 저장합니다.
        /// </summary>
        /// <param name="sender">이벤트를 발생시킨 버튼입니다.</param>
        /// <param name="e">이벤트 인자입니다.</param>
        private void button_Apply_Click(object sender, EventArgs e)
        {
            try
            {
                this.SettingApply_Save();
                this.SaveSettings();
                MessageBox.Show("설정값이 저장되었습니다.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// 폼 로드 시 시작 프로그램 레지스트리 등록 여부와 INI의 트레이 최소화 옵션을 읽어 하단 체크박스 UI를 동기화합니다.
        /// </summary>
        private void InitStartupOptionsUiOnLoad()
        {
            if (this.checkBox_RunAtStartup != null)
            {
                this.checkBox_RunAtStartup.Checked = this.IsRegisteredInStartup();
            }
            if (this.checkBox_StartMinimized != null)
            {
                this.checkBox_StartMinimized.Checked = this._startMinimizedToTray;
            }
        }

        /// <summary>
        /// 설정 저장 시점에 하단 시작 옵션 체크박스 상태에 따라 시작 프로그램 레지스트리와 시작 시 트레이 최소화 필드를 반영합니다.
        /// </summary>
        private void ApplyStartupOptionsFromUi()
        {
            if (this.checkBox_RunAtStartup != null)
            {
                bool desiredRunAtStartup = this.checkBox_RunAtStartup.Checked;
                try
                {
                    this.SetRunAtStartup(desiredRunAtStartup);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("시작 프로그램 등록 설정에 실패했습니다: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Hand);
                    this.checkBox_RunAtStartup.Checked = this.IsRegisteredInStartup();
                }
            }

            if (this.checkBox_StartMinimized != null)
            {
                this._startMinimizedToTray = this.checkBox_StartMinimized.Checked;
            }
        }

        /// <summary>
        /// 현재 실행 파일 경로가 Windows 시작 프로그램 레지스트리에 등록되어 있는지 확인합니다.
        /// </summary>
        /// <returns>현재 실행 파일로 등록되어 있으면 <c>true</c>, 아니면 <c>false</c>를 반환합니다.</returns>
        private bool IsRegisteredInStartup()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(STARTUP_REGISTRY_KEY_PATH, false))
                {
                    if (key == null) return false;
                    object value = key.GetValue(STARTUP_APP_NAME);
                    if (value == null) return false;

                    string regPath = value.ToString().Trim('"');
                    return string.Equals(regPath, Application.ExecutablePath, StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Windows 시작 프로그램 레지스트리에 현재 실행 파일을 등록하거나 기존 항목을 삭제합니다.
        /// </summary>
        /// <param name="enable">시작 프로그램에 등록하려면 <c>true</c>, 해제하려면 <c>false</c>를 지정합니다.</param>
        private void SetRunAtStartup(bool enable)
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(STARTUP_REGISTRY_KEY_PATH, true))
            {
                if (key == null)
                {
                    throw new InvalidOperationException("시작 프로그램 레지스트리 키를 열 수 없습니다.");
                }

                if (enable)
                {
                    key.SetValue(STARTUP_APP_NAME, $"\"{Application.ExecutablePath}\"");
                }
                else if (key.GetValue(STARTUP_APP_NAME) != null)
                {
                    key.DeleteValue(STARTUP_APP_NAME, false);
                }
            }
        }

        /// <summary>
        /// '시작 프로그램 등록' 체크박스 상태 변경 이벤트 핸들러입니다(실제 레지스트리 반영은 설정값 저장 시 수행).
        /// </summary>
        /// <param name="sender">이벤트를 발생시킨 체크박스입니다.</param>
        /// <param name="e">이벤트 인자입니다.</param>
        private void checkBox_RunAtStartup_CheckedChanged(object sender, EventArgs e)
        {
        }

        /// <summary>
        /// '시작 시 트레이 최소화' 체크박스 상태 변경 이벤트 핸들러입니다(실제 필드 반영 및 INI 저장은 설정값 저장 시 수행).
        /// </summary>
        /// <param name="sender">이벤트를 발생시킨 체크박스입니다.</param>
        /// <param name="e">이벤트 인자입니다.</param>
        private void checkBox_StartMinimized_CheckedChanged(object sender, EventArgs e)
        {
        }
        #endregion

        #region [8. Github]
        /// <summary>
        /// 하단 GitHub 링크 클릭 시 기본 브라우저로 프로젝트 저장소 페이지를 엽니다.
        /// </summary>
        /// <param name="sender">이벤트를 발생시킨 링크 라벨입니다.</param>
        /// <param name="e">링크 클릭 이벤트 인자입니다.</param>
        private void linkLabel_GitHub_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "https://github.com/Bad-Factory/TalesWeaver_Assistance",
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show("GitHub 링크를 열 수 없습니다: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Hand);
            }
        }
        private void linkLabel_GitHub_MouseEnter(object sender, EventArgs e)
        {
            this.linkLabel_GitHub.LinkColor = StormyDarkNavy;
        }

        private void linkLabel_GitHub_MouseLeave(object sender, EventArgs e)
        {
            this.linkLabel_GitHub.LinkColor = StormySteel;
        }
        #endregion
    }
}