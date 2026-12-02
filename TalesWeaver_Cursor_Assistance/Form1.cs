using Hook;
using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TalesWeaver_Cursor_Assistance
{
    public partial class Form1 : Form
    {
        #region [1. 상수 및 P/Invoke 선언 (Constants & Native Imports)]

        #region [1-1. 앱 및 타겟 프로세스 상수]
        /// <summary>기능 동작을 제한할 대상 클라이언트 프로세스 이름 (확장자 제외)</summary>
        private const string TARGET_PROCESS_NAME = "InphaseNXD";
        /// <summary>포그라운드 프로세스 변경 감시 주기 (ms)</summary>
        private const int FOCUS_POLL_INTERVAL_MS = 100;
        /// <summary>Space → Enter 치환 유지 시간 최대값 (ms)</summary>
        private const int MAX_SPACE_TO_ENTER_DURATION_MS = 2000;
        /// <summary>직선 범위 내 사거리 오버레이 기본값</summary>
        private const int DEFAULT_SKILL_ATTACK_RANGE = 30;
        /// <summary>Windows 시작 프로그램 레지스트리 경로</summary>
        private const string STARTUP_REGISTRY_KEY_PATH = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
        /// <summary>Windows 시작 프로그램 레지스트리 등록 이름</summary>
        private const string STARTUP_APP_NAME = "TalesWeaver_Cursor_Assistance";
        #endregion

        #region [1-2. Win32 API 상수]
        /// <summary>폼을 활성화하지 않고 표시하기 위한 ShowWindow 명령 상수</summary>
        private const int SW_SHOWNOACTIVATE = 4;
        /// <summary>저수준 키보드 후크 ID</summary>
        private const int WH_KEYBOARD_LL = 13;
        /// <summary>일반 키 다운 윈도우 메시지</summary>
        private const int WM_KEYDOWN = 0x0100;
        /// <summary>시스템 키 다운 윈도우 메시지</summary>
        private const int WM_SYSKEYDOWN = 0x0104;
        /// <summary>Space 키 가상 키 코드</summary>
        private const int VK_SPACE = 0x20;
        /// <summary>Enter 키 가상 키 코드</summary>
        private const int VK_RETURN = 0x0D;
        /// <summary>키 업(Key Up) 이벤트 플래그</summary>
        private const uint KEYEVENTF_KEYUP = 0x0002;
        #endregion

        #region [1-3. 커서 프리셋 상수]
        private const string PRESET_DEFAULT = "Preset:Default";
        private const string PRESET_YELLOW = "Preset:Yellow";
        private const string PRESET_RED = "Preset:Red";
        #endregion

        #region [1-4. Win32 API 메서드 및 대리자]
        /// <summary>저수준 키보드 후크 콜백 대리자</summary>
        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
        /// <summary>스레드 소속 최상위 창 열거 콜백 대리자</summary>
        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern bool EnumThreadWindows(uint dwThreadId, EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        private static extern bool ClientToScreen(IntPtr hWnd, ref Point lpPoint);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOACTIVATE = 0x0010;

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
        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);
        #endregion

        #endregion

        #region [2. 공통 필드 및 상태 변수 (Common Fields & State)]
        /// <summary>폼 초기 로드 완료 여부 플래그</summary>
        private bool mIsLoadForm;
        /// <summary>TalesWeaver 실행(포커스) 중에만 기능을 활성화할지 여부</summary>
        private bool _onlyWhenTalesWeaverRunning = true;
        /// <summary>현재 기능 활성 상태(포커스 제한 반영 결과) 캐시</summary>
        private bool _isFeatureActiveCached;
        /// <summary>포그라운드 창 활성 상태를 주기적으로 확인하는 타이머</summary>
        private Timer _focusCheckTimer;
        /// <summary>INI 설정 파일의 전체 경로</summary>
        private readonly string configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "TalesWeaver_Cursor_Assistance_config.ini");
        /// <summary>프로그램 시작 시 시스템 트레이로 최소화할지 여부</summary>
        private bool _startMinimizedToTray;
        #endregion

        #region [3. 생성자 및 폼 생명주기 (Constructor & Lifecycle)]
        /// <summary>
        /// Form1의 새 인스턴스를 초기화하고 각 기능 모듈(커서/스킬/편의)을 초기화합니다.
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
        /// 폼 로드 시 후크 및 타이머를 등록하고 INI 설정값을 불러와 각 모듈 UI와 오버레이를 초기화합니다.
        /// </summary>
        private void Form1_Load(object sender, EventArgs e)
        {
            try
            {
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
                this.StartSpaceToEnterHook();
                this.StartFocusMonitor();
                this.UpdateOverlayVisibilityByFocus(forceRefresh: true);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Initialization failed. - " + ex.Message);
            }
        }

        /// <summary>
        /// 메인 폼의 레이아웃 계산 및 컨트롤 배치를 즉시 동기화합니다.
        /// </summary>
        private void EnsureFormLayoutSynced()
        {
            if (this.IsDisposed) return;

            this.ResumeLayout(false);
            this.PerformLayout();
            this.Update();
        }

        /// <summary>
        /// 폼이 화면에 처음 표시될 때 초기화 누락 여부를 재확인하고 포커스를 활성화합니다.
        /// </summary>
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
        /// 폼 종료 시 타이머와 모든 후크를 해제하고 트레이 아이콘 및 각 모듈 리소스를 정리합니다.
        /// </summary>
        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            try
            {
                if (this.notifyIcon1 != null)
                {
                    this.notifyIcon1.Visible = false;
                }

                this.StopFocusMonitor();
                MouseHook.HookClose();
                MouseHook.MouseMove -= this.MouseHook_MouseMove;
                this.StopSpaceToEnterHook();

                this.DisposeCursorModule();
                this.DisposeSkillModule();
                this.DisposeClockOverlay();
                this.StopQuickSlotWorker();
            }
            catch (Exception)
            {
            }
        }
        #endregion

        #region [4. 대상 프로세스 포커스 감시 및 오버레이 제어 (Target Focus & Overlay Visibility)]
        /// <summary>
        /// 현재 포그라운드 창이 대상 프로세스(InphaseNXD.exe)에 속하는지 확인합니다.
        /// </summary>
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
        /// 대상 프로세스(InphaseNXD.exe)의 활성 창 핸들을 조회합니다.
        /// </summary>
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
                        using (Process fgProc = Process.GetProcessById((int)fgPid))
                        {
                            if (string.Equals(fgProc.ProcessName, TARGET_PROCESS_NAME, StringComparison.OrdinalIgnoreCase) && IsWindowVisible(fgWindow))
                            {
                                return fgWindow;
                            }
                        }
                    }
                }

                Process[] procs = Process.GetProcessesByName(TARGET_PROCESS_NAME);
                try
                {
                    for (int i = 0; i < procs.Length; i++)
                    {
                        Process p = procs[i];
                        if (p.MainWindowHandle != IntPtr.Zero && IsWindowVisible(p.MainWindowHandle))
                        {
                            return p.MainWindowHandle;
                        }

                        IntPtr found = IntPtr.Zero;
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
        /// 현재 "TalesWeaver 실행 중에만 활성화" 옵션과 포커스 상태를 기준으로 기능 동작이 허용되는지 반환합니다.
        /// </summary>
        private bool IsFeatureActiveNow()
        {
            if (!this._onlyWhenTalesWeaverRunning)
            {
                return true;
            }

            return this.IsTargetProcessFocused();
        }

        /// <summary>
        /// "TalesWeaver 실행 중에만 활성화" 버튼의 텍스트와 시각적 활성 상태를 동기화합니다.
        /// </summary>
        private void SyncOnlyWhenTalesWeaverRunningUi()
        {
            if (this.button_OnlyWhenTalesWeaverRunning == null) return;

            this.button_OnlyWhenTalesWeaverRunning.UseVisualStyleBackColor = false;
            if (this._onlyWhenTalesWeaverRunning)
            {
                this.button_OnlyWhenTalesWeaverRunning.Text = "TalesWeaver 실행 중에만 활성화: ON";
                this.button_OnlyWhenTalesWeaverRunning.BackColor = Color.FromArgb(212, 237, 218);
                this.button_OnlyWhenTalesWeaverRunning.ForeColor = Color.FromArgb(21, 87, 36);
            }
            else
            {
                this.button_OnlyWhenTalesWeaverRunning.Text = "TalesWeaver 실행 중에만 활성화: OFF";
                this.button_OnlyWhenTalesWeaverRunning.BackColor = Color.FromArgb(240, 240, 240);
                this.button_OnlyWhenTalesWeaverRunning.ForeColor = SystemColors.ControlText;
            }
        }

        /// <summary>
        /// 대상 프로세스의 포커스 상태를 주기적으로 감시하는 타이머를 시작합니다.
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
        /// 포커스 감시 타이머를 정지하고 해제합니다.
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
        /// 타이머 틱마다 대상 프로세스 포커스 상태와 마우스 클릭 상태를 확인하고 오버레이 표시를 갱신합니다.
        /// </summary>
        private void FocusCheckTimer_Tick(object sender, EventArgs e)
        {
            this.SyncMousePressStateIfChanged();
            this.UpdateOverlayVisibilityByFocus(forceRefresh: false);
        }

        /// <summary>
        /// 현재 기능 활성 상태에 따라 커서, 스킬 범위 및 현재시간 오버레이의 표시 여부를 동기화합니다.
        /// </summary>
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
                this.HideSkillOverlay();
                this.HideClockOverlay();
                return;
            }

            this.ShowCursorOverlay();
            this.ShowSkillOverlayIfEnabled();
            this.EnsureCursorOverlayAboveOverlay();
            this.SyncClockOverlayState(forceRedraw: false);
        }

        /// <summary>
        /// 커서 오버레이(mCursorForm)가 다른 오버레이 보다 항상 상단 Z-순서에 위치하도록 정렬합니다.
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

            SetWindowPos(
                this.mCursorForm.Handle,
                HWND_TOPMOST,
                0, 0, 0, 0,
                SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        }
        #endregion

        #region [5. 마우스 후크 이벤트 분배 (Mouse Hook Dispatch)]
        /// <summary>
        /// 마우스 이동 이벤트 발생 시 커서(Form2)와 스킬 범위(Form3) 오버레이 좌표를 갱신합니다.
        /// </summary>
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
        /// UI에 입력된 각 모듈의 설정값을 검증하고 즉시 반영합니다.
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
        /// INI 설정 파일에서 저장된 값을 읽어 필드에 반영하고 유효 범위를 보정합니다.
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
        /// 현재 설정값들을 INI 파일에 기록합니다.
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

                string contents = string.Format(
                    "OnlyWhenTalesWeaverRunning={0}\nSize={1}\nOpacity={2}\nCursor={3}\nSkillEnable_UserRange={4}\nSkillEnable_StraightRange={5}\nSkillEnable_CustomRange={6}\nSkill_RangeColor={7}\nSkill_AttackRangeColor={8}\nSkill_RangeExtension={9}\nSkill_RangeExtensionItem={10}\nSkill_Range={11}\nSkill_AttackRange={12}\nSkill_RangeOpacity={13}\nSpaceToEnter_Enable={14}\nSpaceToEnter_DurationMs={15}\nStartMinimizedToTray={16}\nSkillOverlay_Enable={17}\nSkillOverlay_Hotkey={18}\nClockOverlay_Enable={19}\nClockOverlay_Opacity={20}\nQuickSlot_Enable={21}\nQuickSlot_DelayMs={22}\nQuickSlot_Hotkey={23}\nQuickSlot_Keys={24}\nCursorOverlay_Enable={25}",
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
                        this._clockOverlayOpacity,
                        this._quickSlotEnabled,
                        this._quickSlotDelayMs,
                        (int)this._quickSlotHotkey,
                        this.GetQuickSlotKeysConfigString(),
                        this._cursorOverlayEnabled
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
        /// 상단 "TalesWeaver 실행 중에만 활성화" 버튼 클릭 시 제한 모드를 토글합니다.
        /// </summary>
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
        /// 트레이 또는 숨김 상태의 메인 폼을 화면에 복원하고 최상위로 활성화합니다.
        /// </summary>
        public void RestoreFromTray()
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(this.RestoreFromTray));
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
        /// 중복 실행 시 기존 인스턴스를 활성화하기 위한 사용자 정의 윈도우 메시지를 처리합니다.
        /// </summary>
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Program.WM_SHOW_EXISTING_INSTANCE)
            {
                this.RestoreFromTray();
            }

            base.WndProc(ref m);
        }

        /// <summary>
        /// 폼 크기 변경 시 최소화 상태이면 메인 폼을 숨겨 트레이로 보냅니다.
        /// </summary>
        private void Form1_Resize(object sender, EventArgs e)
        {
            if (this.WindowState == FormWindowState.Minimized)
            {
                this.Hide();
            }
        }

        /// <summary>
        /// 폼 레이아웃 동기화 완료 후 메인 폼을 숨겨 트레이로 최소화합니다.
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
        /// ESC 키 입력 시 메인 폼을 트레이로 숨깁니다.
        /// </summary>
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
        /// 트레이 메뉴 [열기] 클릭 시 메인 폼을 복원합니다.
        /// </summary>
        private void TrayMenu_Open_Click(object sender, EventArgs e)
        {
            this.RestoreFromTray();
        }

        /// <summary>
        /// 트레이 메뉴 [종료] 클릭 시 애플리케이션을 종료합니다.
        /// </summary>
        private void TrayMenu_Exit_Click(object sender, EventArgs e)
        {
            if (this.notifyIcon1 != null)
            {
                this.notifyIcon1.Visible = false;
            }
            Application.Exit();
        }

        /// <summary>
        /// 트레이 아이콘 더블클릭 시 메인 폼을 복원합니다.
        /// </summary>
        private void NotifyIcon_DoubleClick(object sender, EventArgs e)
        {
            this.RestoreFromTray();
        }

        /// <summary>
        /// 텍스트박스에서 Enter 키 입력 시 설정을 즉시 적용합니다.
        /// </summary>
        private void textBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Return)
            {
                this.SettingApply_Save();
            }
        }

        /// <summary>
        /// [설정값 저장] 버튼 클릭 시 설정을 적용하고 INI 파일에 저장합니다.
        /// </summary>
        private void button_Apply_Click(object sender, EventArgs e)
        {
            try
            {
                this.SettingApply_Save();
                MessageBox.Show("설정값이 저장되었습니다.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
                this.SaveSettings();
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// 폼 로드 시 레지스트리 및 INI 상태를 읽어 하단 시작 옵션 체크박스 UI를 동기화합니다.
        /// </summary>
        /// <summary>
        /// 폼 로드 시 레지스트리 및 INI 상태를 읽어 하단 시작 옵션 체크박스 UI를 동기화합니다.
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
        /// '설정값 저장' 시점에 체크박스 상태를 기준으로 시작 프로그램 레지스트리 및 시작 시 트레이 최소화 설정을 적용합니다.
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
        /// 현재 실행 파일이 Windows 시작 프로그램 레지스트리에 등록되어 있는지 확인합니다.
        /// </summary>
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
        /// Windows 시작 프로그램 레지스트리에 현재 실행 파일을 등록하거나 해제합니다.
        /// </summary>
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
        /// '시작 프로그램 등록' 체크박스 상태 변경 이벤트(실제 반영은 '설정값 저장' 시 수행).
        /// </summary>
        private void checkBox_RunAtStartup_CheckedChanged(object sender, EventArgs e)
        {
        }

        /// <summary>
        /// '시작 시 트레이 최소화' 체크박스 상태 변경 이벤트(실제 반영 및 INI 저장은 '설정값 저장' 시 수행).
        /// </summary>
        private void checkBox_StartMinimized_CheckedChanged(object sender, EventArgs e)
        {
        }
        #endregion

        /// <summary>
        /// 하단 GitHub 링크 클릭 시 기본 브라우저로 저장소 페이지를 엽니다.
        /// </summary>
        private void linkLabel_GitHub_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "https://github.com/Bad-Factory/TalesWeaver_Cursor_Assistance",
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show("GitHub 링크를 열 수 없습니다: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Hand);
            }
        }
    }
}