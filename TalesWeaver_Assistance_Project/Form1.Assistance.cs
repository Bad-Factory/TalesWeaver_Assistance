using Hook;
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;

namespace TalesWeaver_Assistance
{
    /// <summary>
    /// Space → Enter 키 치환, 전역 키보드 후크(<see cref="KeyboardHook"/>) 연동,
    /// 클라이언트 우측 상단 현재시간 오버레이 및 NGS-X 동작확인 오버레이를 담당하는 <see cref="Form1"/> 부분 클래스입니다.
    /// </summary>
    public partial class Form1
    {
        #region [1. 편의 기능 필드 및 상태 변수]
        /// <summary>Space → Enter 키 치환 기능 활성화 여부(기본값: true)</summary>
        private bool _spaceToEnterEnabled = true;
        /// <summary>숫자 키(1~5) 입력 후 Space를 Enter로 변환할 유지 시간(ms, 0 ~ MAX_SPACE_TO_ENTER_DURATION_MS)</summary>
        private int _spaceToEnterDurationMs = 200;
        /// <summary>키 치환 모드가 유지되는 만료 시각(64비트 단조 증가 Tick)</summary>
        private long _spaceAsEnterUntilTick = 0;
        /// <summary>치환 만료 시각(<see cref="_spaceAsEnterUntilTick"/>) 접근 동기화용 잠금 객체</summary>
        private readonly object _spaceEnterLock = new object();
        /// <summary>전역 저수준 키보드 후크(<c>WH_KEYBOARD_LL</c>)를 캡슐화한 후크 인스턴스</summary>
        private KeyboardHook _keyboardHook;
        /// <summary>현재 눌린 상태로 기록된 퀵슬롯 단축키(키를 떼기 전 반복 트리거 방지용)</summary>
        private Keys _activeQuickSlotDownKey = Keys.None;

        /// <summary>현재시간 오버레이 너비(px)</summary>
        private const int CLOCK_OVERLAY_WIDTH = 220;
        /// <summary>현재시간 오버레이 높이(px)</summary>
        private const int CLOCK_OVERLAY_HEIGHT = 40;
        /// <summary>대상 게임 클라이언트 화면 우측 끝에서 안쪽으로 들어가는 X 오프셋(px)</summary>
        private const int CLOCK_OFFSET_RIGHT_X = 257;
        /// <summary>대상 게임 클라이언트 화면 상단에서 아래로 내려오는 Y 오프셋(px)</summary>
        private const int CLOCK_OFFSET_TOP_Y = 13;
        /// <summary>편의 기능 오버레이 위치 및 상태 갱신 타이머 주기(ms)</summary>
        private const int CLOCK_TIMER_INTERVAL_MS = 250;

        /// <summary>현재시간 오버레이 활성화 여부(기본값: true)</summary>
        private bool _clockOverlayEnabled = true;
        /// <summary>NGS-X 동작확인 오버레이 활성화 여부(기본값: true)</summary>
        private bool _ngsxxOverlayEnabled = true;
        /// <summary>편의 기능 오버레이 공용 투명도(0 ~ 100%, 0이면 숨김)</summary>
        private int _convenienceOverlayOpacity = 100;
        /// <summary>편의 기능 오버레이 글꼴 기본 크기(px)</summary>
        private const int DEFAULT_CONVENIENCE_OVERLAY_FONT_SIZE_PX = 17;
        /// <summary>편의 기능 오버레이 글꼴 크기 옵션(px)</summary>
        private static readonly int[] ConvenienceOverlayFontSizeOptionsPx = { 15, 17, 19, 21, 23 };
        /// <summary>편의 기능 오버레이 공용 글꼴 크기(px)</summary>
        private int _convenienceOverlayFontSizePx = DEFAULT_CONVENIENCE_OVERLAY_FONT_SIZE_PX;

        /// <summary>마우스 클릭 투과 및 비활성 표시를 지원하는 현재시간 오버레이 GDI 폼</summary>
        private GdiForm _clockOverlayForm;
        /// <summary>현재시간 문자열 및 게임 창 기준 위치를 주기적으로 갱신하는 타이머</summary>
        private Timer _clockOverlayTimer;
        /// <summary>불필요한 비트맵 재생성을 방지하기 위한 마지막 렌더링 시간 문자열 캐시</summary>
        private string _lastRenderedClockText = string.Empty;
        /// <summary>불필요한 창 이동을 방지하기 위한 마지막 적용 오버레이 좌표 캐시</summary>
        private Point _lastClockLocation = new Point(int.MinValue, int.MinValue);

        /// <summary>NGS-X 동작확인 오버레이 너비(px)</summary>
        private const int NGSX_OVERLAY_WIDTH = 240;
        /// <summary>NGS-X 동작확인 오버레이 행 높이(px)</summary>
        private const int NGSX_OVERLAY_ROW_HEIGHT = 34;
        /// <summary>NGS-X 동작확인 오버레이 작업표시줄 상단 여백(px)</summary>
        private const int NGSX_OVERLAY_MARGIN_BOTTOM = 8;
        /// <summary>NGS-X 동작확인 오버레이 우측 여백(px)</summary>
        private const int NGSX_OVERLAY_MARGIN_RIGHT = 12;
        /// <summary>TalesWeaver 미포커스 상태 유지 후 오버레이를 표시할 대기 시간(ms, 5초)</summary>
        private const int NGSX_UNFOCUSED_DELAY_MS = 5000;
        /// <summary>감시 대상 프로세스 1 (확장자 제외 프로세스명)</summary>
        private const string NGSX_PROC_INPHASE_NAME = "InphaseNXD.exe";
        /// <summary>감시 대상 프로세스 2 (확장자 제외 프로세스명)</summary>
        private const string NGSX_PROC_GRAP_NAME = "grap-core64.aes";

        /// <summary>마우스 클릭 투과 및 비활성 표시를 지원하는 NGS-X 동작확인 오버레이 GDI 폼</summary>
        private GdiForm _ngsxxOverlayForm;
        /// <summary>TalesWeaver 포커스가 해제된 시점의 Tick(포커스 상태일 때는 0)</summary>
        private long _talesWeaverUnfocusedSinceTick = 0;
        /// <summary>불필요한 비트맵 재생성을 방지하기 위한 마지막 NGS-X 상태 키 캐시</summary>
        private string _lastRenderedNgsxStateKey = string.Empty;
        /// <summary>불필요한 창 이동을 방지하기 위한 마지막 NGS-X 오버레이 좌표 캐시</summary>
        private Point _lastNgsxLocation = new Point(int.MinValue, int.MinValue);
        /// <summary>InphaseNXD.exe 아이콘 캐시</summary>
        private Icon _inphaseIconCache;
        /// <summary>grap-core64.aes 아이콘 캐시</summary>
        private Icon _grapIconCache;
        /// <summary>아이콘 조회 완료 여부 플래그</summary>
        private bool _ngsxxIconsLoaded = false;
        #endregion

        #region [2. 편의 기능 모듈 초기화, 설정 동기화 및 리소스 해제]
        /// <summary>
        /// 편의 기능 모듈(Space → Enter 치환, 현재시간 오버레이, NGS-X 동작확인 오버레이)의 런타임 필드 기본값을 초기화합니다.
        /// </summary>
        private void InitializeConvenienceModule()
        {
            this._spaceToEnterEnabled = true;
            this._spaceToEnterDurationMs = 200;
            this._spaceAsEnterUntilTick = 0;
            this._activeQuickSlotDownKey = Keys.None;
            this._clockOverlayEnabled = true;
            this._ngsxxOverlayEnabled = true;
            this._convenienceOverlayOpacity = 100;
            this._convenienceOverlayFontSizePx = DEFAULT_CONVENIENCE_OVERLAY_FONT_SIZE_PX;
            this._lastRenderedClockText = string.Empty;
            this._lastClockLocation = new Point(int.MinValue, int.MinValue);
            this._talesWeaverUnfocusedSinceTick = 0;
            this._lastRenderedNgsxStateKey = string.Empty;
            this._lastNgsxLocation = new Point(int.MinValue, int.MinValue);
        }

        /// <summary>
        /// <see cref="Form1_Load"/> 시 편의 기능 관련 UI 컨트롤 상태를 동기화하고 오버레이 및 타이머를 시작합니다.
        /// </summary>
        private void InitConvenienceUiOnLoad()
        {
            this.EnsureNgsxProcessIconsLoaded();
            this.SyncConvenienceUiControls();
            this.EnsureKeyboardHookStarted();
            this.EnsureClockOverlayCreated();
            this.EnsureNgsxOverlayCreated();
            this.StartClockOverlayTimer();
            this.SyncClockOverlayState(forceRedraw: true);
            this.SyncNgsxOverlayState(forceRedraw: true);
        }

        /// <summary>
        /// <see cref="Form1_Shown"/> 시 초기화 누락이 발생한 경우 편의 기능 UI 컨트롤과 오버레이·후크 상태를 재동기화합니다.
        /// </summary>
        private void InitConvenienceUiOnShown()
        {
            this.EnsureNgsxProcessIconsLoaded();
            this.SyncConvenienceUiControls();
            this.EnsureKeyboardHookStarted();
            this.EnsureClockOverlayCreated();
            this.EnsureNgsxOverlayCreated();
            this.StartClockOverlayTimer();
            this.SyncClockOverlayState(forceRedraw: true);
            this.SyncNgsxOverlayState(forceRedraw: true);
        }

        /// <summary>
        /// 편의 기능 UI 컨트롤의 값과 활성 상태를 동기화합니다.
        /// </summary>
        private void SyncConvenienceUiControls()
        {
            if (this.checkBox_SpaceToEnter_Enable != null)
            {
                this.checkBox_SpaceToEnter_Enable.Checked = this._spaceToEnterEnabled;
            }
            if (this.textBox_SpaceToEnter_Duration != null)
            {
                this.textBox_SpaceToEnter_Duration.Text = this._spaceToEnterDurationMs.ToString();
                this.textBox_SpaceToEnter_Duration.Enabled = this._spaceToEnterEnabled;
            }
            if (this.checkBox_ClockOverlay_Enable != null)
            {
                this.checkBox_ClockOverlay_Enable.Checked = this._clockOverlayEnabled;
            }
            if (this.checkBox_NgsxOverlay_Enable != null)
            {
                this.checkBox_NgsxOverlay_Enable.Checked = this._ngsxxOverlayEnabled;
            }

            bool anyOverlayEnabled = this._clockOverlayEnabled || this._ngsxxOverlayEnabled;

            if (this.trackBar_Convenience_Opacity != null)
            {
                this.trackBar_Convenience_Opacity.Value = Math.Max(
                    this.trackBar_Convenience_Opacity.Minimum,
                    Math.Min(this.trackBar_Convenience_Opacity.Maximum, this._convenienceOverlayOpacity));
                this.trackBar_Convenience_Opacity.Enabled = anyOverlayEnabled;
            }
            if (this.label_Convenience_Opacity != null)
            {
                this.label_Convenience_Opacity.Enabled = anyOverlayEnabled;
            }

            this.SyncConvenienceOverlayFontSizeComboBox();
            if (this.comboBox_Convenience_FontSize != null)
            {
                this.comboBox_Convenience_FontSize.Enabled = anyOverlayEnabled;
            }
            if (this.label_Convenience_FontSize != null)
            {
                this.label_Convenience_FontSize.Enabled = anyOverlayEnabled;
            }
        }

        /// <summary>
        /// UI에 입력된 편의 기능 설정값을 검증하고 즉시 적용합니다.
        /// </summary>
        private void ApplyConvenienceSettingsFromUi()
        {
            int durationMs = 200;
            if (this.textBox_SpaceToEnter_Duration != null)
            {
                if (!int.TryParse(this.textBox_SpaceToEnter_Duration.Text, out durationMs) ||
                    durationMs < 0 ||
                    durationMs > MAX_SPACE_TO_ENTER_DURATION_MS)
                {
                    MessageBox.Show($"유지 시간은 0 ~ {MAX_SPACE_TO_ENTER_DURATION_MS}(ms) 사이의 숫자만 입력 가능합니다.");
                    durationMs = 200;
                    this.textBox_SpaceToEnter_Duration.Text = durationMs.ToString();
                }
            }
            this._spaceToEnterDurationMs = durationMs;

            if (this.checkBox_SpaceToEnter_Enable != null)
            {
                this._spaceToEnterEnabled = this.checkBox_SpaceToEnter_Enable.Checked;
            }

            if (this.checkBox_ClockOverlay_Enable != null)
            {
                this._clockOverlayEnabled = this.checkBox_ClockOverlay_Enable.Checked;
            }

            if (this.checkBox_NgsxOverlay_Enable != null)
            {
                this._ngsxxOverlayEnabled = this.checkBox_NgsxOverlay_Enable.Checked;
            }

            bool anyOverlayEnabled = this._clockOverlayEnabled || this._ngsxxOverlayEnabled;

            if (this.trackBar_Convenience_Opacity != null)
            {
                this._convenienceOverlayOpacity = this.trackBar_Convenience_Opacity.Value;
                this.trackBar_Convenience_Opacity.Enabled = anyOverlayEnabled;
            }

            if (this.label_Convenience_Opacity != null)
            {
                this.label_Convenience_Opacity.Enabled = anyOverlayEnabled;
            }

            if (!this._spaceToEnterEnabled)
            {
                this.ResetSpaceToEnterTimer();
            }

            if (this.comboBox_Convenience_FontSize != null)
            {
                this._convenienceOverlayFontSizePx = ParseConvenienceOverlayFontSizeFromComboBox();
                this.comboBox_Convenience_FontSize.Enabled = anyOverlayEnabled;
            }

            if (this.label_Convenience_FontSize != null)
            {
                this.label_Convenience_FontSize.Enabled = anyOverlayEnabled;
            }

            this.ApplyQuickSlotSettingsFromUi();
            this.SyncClockOverlayState(forceRedraw: true);
            this.SyncNgsxOverlayState(forceRedraw: true);
        }

        /// <summary>
        /// INI 설정 파일의 키-값 쌍이 편의 기능 항목에 해당하면 파싱하여 필드에 반영합니다.
        /// </summary>
        private bool TryLoadConvenienceSetting(string key, string value)
        {
            if (key == "SpaceToEnter_Enable" && bool.TryParse(value, out bool parsedSpaceToEnterEnable))
            {
                this._spaceToEnterEnabled = parsedSpaceToEnterEnable;
                return true;
            }
            if (key == "SpaceToEnter_DurationMs" && int.TryParse(value, out int parsedDuration) && parsedDuration >= 0)
            {
                this._spaceToEnterDurationMs = Math.Min(MAX_SPACE_TO_ENTER_DURATION_MS, parsedDuration);
                return true;
            }
            if (key == "ClockOverlay_Enable" && bool.TryParse(value, out bool parsedClockEnable))
            {
                this._clockOverlayEnabled = parsedClockEnable;
                return true;
            }
            if (key == "NgsxOverlay_Enable" && bool.TryParse(value, out bool parsedNgsxEnable))
            {
                this._ngsxxOverlayEnabled = parsedNgsxEnable;
                return true;
            }
            if ((key == "Convenience_Opacity" || key == "ClockOverlay_Opacity") && int.TryParse(value, out int parsedOpacity))
            {
                this._convenienceOverlayOpacity = parsedOpacity;
                return true;
            }
            if ((key == "Convenience_FontSize" || key == "ClockOverlay_FontSize") && int.TryParse(value, out int parsedFontSizePx))
            {
                this._convenienceOverlayFontSizePx = parsedFontSizePx;
                return true;
            }
            return false;
        }

        /// <summary>
        /// 편의 기능 관련 설정값들이 허용된 유효 범위 내에 있도록 보정합니다.
        /// </summary>
        private void NormalizeConvenienceSettings()
        {
            if (this._spaceToEnterDurationMs < 0) this._spaceToEnterDurationMs = 200;
            if (this._spaceToEnterDurationMs > MAX_SPACE_TO_ENTER_DURATION_MS) this._spaceToEnterDurationMs = MAX_SPACE_TO_ENTER_DURATION_MS;
            if (this._convenienceOverlayOpacity < 0) this._convenienceOverlayOpacity = 0;
            if (this._convenienceOverlayOpacity > 100) this._convenienceOverlayOpacity = 100;
            if (this._convenienceOverlayFontSizePx < 12) this._convenienceOverlayFontSizePx = 12;
            if (this._convenienceOverlayFontSizePx > 26) this._convenienceOverlayFontSizePx = 26;
        }

        /// <summary>
        /// 진행 중인 Space → Enter 치환 만료 시각을 즉시 초기화하여 치환 대기 상태를 해제합니다.
        /// </summary>
        private void ResetSpaceToEnterTimer()
        {
            lock (this._spaceEnterLock)
            {
                this._spaceAsEnterUntilTick = 0;
            }
        }

        /// <summary>
        /// 편의 기능 모듈에서 사용 중인 <see cref="KeyboardHook"/>, 타이머 및 오버레이 폼·아이콘 리소스를 일괄 정리합니다.
        /// </summary>
        private void DisposeConvenienceModule()
        {
            this.ResetSpaceToEnterTimer();
            this.StopKeyboardHook();
            this.DisposeClockOverlay();
            this.DisposeNgsxOverlay();
            this.DisposeNgsxProcessIcons();
        }
        #endregion

        #region [3. 편의 기능 UI 이벤트 핸들러]
        private void checkBox_SpaceToEnter_Enable_CheckedChanged(object sender, EventArgs e)
        {
            if (this.checkBox_SpaceToEnter_Enable == null) return;

            this._spaceToEnterEnabled = this.checkBox_SpaceToEnter_Enable.Checked;

            if (this.textBox_SpaceToEnter_Duration != null)
            {
                this.textBox_SpaceToEnter_Duration.Enabled = this._spaceToEnterEnabled;
            }

            if (!this._spaceToEnterEnabled)
            {
                this.ResetSpaceToEnterTimer();
            }
        }

        private void checkBox_ClockOverlay_Enable_CheckedChanged(object sender, EventArgs e)
        {
            if (this.checkBox_ClockOverlay_Enable == null) return;

            this._clockOverlayEnabled = this.checkBox_ClockOverlay_Enable.Checked;
            this.SyncSharedConvenienceControlEnabledState();
            this.SyncClockOverlayState(forceRedraw: true);
        }

        private void checkBox_NgsxOverlay_Enable_CheckedChanged(object sender, EventArgs e)
        {
            if (this.checkBox_NgsxOverlay_Enable == null) return;

            this._ngsxxOverlayEnabled = this.checkBox_NgsxOverlay_Enable.Checked;
            this.SyncSharedConvenienceControlEnabledState();
            this.SyncNgsxOverlayState(forceRedraw: true);
        }

        private void SyncSharedConvenienceControlEnabledState()
        {
            bool anyOverlayEnabled = this._clockOverlayEnabled || this._ngsxxOverlayEnabled;

            if (this.trackBar_Convenience_Opacity != null)
            {
                this.trackBar_Convenience_Opacity.Enabled = anyOverlayEnabled;
            }
            if (this.label_Convenience_Opacity != null)
            {
                this.label_Convenience_Opacity.Enabled = anyOverlayEnabled;
            }
            if (this.comboBox_Convenience_FontSize != null)
            {
                this.comboBox_Convenience_FontSize.Enabled = anyOverlayEnabled;
            }
            if (this.label_Convenience_FontSize != null)
            {
                this.label_Convenience_FontSize.Enabled = anyOverlayEnabled;
            }
        }

        private void trackBar_Convenience_Opacity_Scroll(object sender, EventArgs e)
        {
            if (this.trackBar_Convenience_Opacity == null) return;

            this._convenienceOverlayOpacity = this.trackBar_Convenience_Opacity.Value;
            this.SyncClockOverlayState(forceRedraw: true);
            this.SyncNgsxOverlayState(forceRedraw: true);
        }

        private void comboBox_Convenience_FontSize_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (this.comboBox_Convenience_FontSize == null) return;

            this._convenienceOverlayFontSizePx = ParseConvenienceOverlayFontSizeFromComboBox();
            this.SyncClockOverlayState(forceRedraw: true);
            this.SyncNgsxOverlayState(forceRedraw: true);
        }

        private void SyncConvenienceOverlayFontSizeComboBox()
        {
            if (this.comboBox_Convenience_FontSize == null) return;

            int targetSize = NormalizeConvenienceOverlayFontSizePx(this._convenienceOverlayFontSizePx);
            int matchedIndex = Array.IndexOf(ConvenienceOverlayFontSizeOptionsPx, targetSize);
            if (matchedIndex < 0)
            {
                matchedIndex = Array.IndexOf(ConvenienceOverlayFontSizeOptionsPx, DEFAULT_CONVENIENCE_OVERLAY_FONT_SIZE_PX);
            }

            if (matchedIndex >= 0 && this.comboBox_Convenience_FontSize.SelectedIndex != matchedIndex)
            {
                this.comboBox_Convenience_FontSize.SelectedIndex = matchedIndex;
            }
        }

        private int ParseConvenienceOverlayFontSizeFromComboBox()
        {
            if (this.comboBox_Convenience_FontSize == null || this.comboBox_Convenience_FontSize.SelectedIndex < 0)
            {
                return DEFAULT_CONVENIENCE_OVERLAY_FONT_SIZE_PX;
            }

            int idx = this.comboBox_Convenience_FontSize.SelectedIndex;
            if (idx >= 0 && idx < ConvenienceOverlayFontSizeOptionsPx.Length)
            {
                return ConvenienceOverlayFontSizeOptionsPx[idx];
            }

            return DEFAULT_CONVENIENCE_OVERLAY_FONT_SIZE_PX;
        }

        private static int NormalizeConvenienceOverlayFontSizePx(int fontSizePx)
        {
            return Math.Max(12, Math.Min(26, fontSizePx));
        }
        #endregion

        #region [4. 현재시간 오버레이 및 NGS-X 동작확인 오버레이 렌더링·위치 제어]
        private void EnsureClockOverlayCreated()
        {
            if (this._clockOverlayForm != null && !this._clockOverlayForm.IsDisposed)
            {
                return;
            }

            this._clockOverlayForm = new GdiForm
            {
                Size = new Size(CLOCK_OVERLAY_WIDTH, CLOCK_OVERLAY_HEIGHT)
            };
            if (!this._clockOverlayForm.IsHandleCreated)
            {
                IntPtr _ = this._clockOverlayForm.Handle;
            }
        }

        private void StartClockOverlayTimer()
        {
            if (this._clockOverlayTimer != null) return;

            this._clockOverlayTimer = new Timer
            {
                Interval = CLOCK_TIMER_INTERVAL_MS
            };
            this._clockOverlayTimer.Tick += ClockOverlayTimer_Tick;
            this._clockOverlayTimer.Start();
        }

        private void ClockOverlayTimer_Tick(object sender, EventArgs e)
        {
            this.SyncClockOverlayState(forceRedraw: false);
            this.SyncNgsxOverlayState(forceRedraw: false);
        }

        private void SyncClockOverlayState(bool forceRedraw)
        {
            if (this.IsDisposed) return;

            if (!this._clockOverlayEnabled || this._convenienceOverlayOpacity <= 0 || !this.IsFeatureActiveNow())
            {
                this.HideClockOverlay();
                return;
            }

            if (!this.TryGetClockOverlayLocation(out Point targetLocation))
            {
                this.HideClockOverlay();
                return;
            }

            this.EnsureClockOverlayCreated();
            if (this._clockOverlayForm == null || this._clockOverlayForm.IsDisposed)
            {
                return;
            }

            string currentTimeText = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            bool textChanged = !string.Equals(currentTimeText, this._lastRenderedClockText, StringComparison.Ordinal);
            bool locationChanged = targetLocation != this._lastClockLocation;

            if (forceRedraw || textChanged || locationChanged || !this._clockOverlayForm.Visible)
            {
                this._clockOverlayForm.Location = targetLocation;
                this._lastClockLocation = targetLocation;

                if (forceRedraw || textChanged || !this._clockOverlayForm.IsHandleCreated)
                {
                    byte alphaByte = (byte)Math.Max(0, Math.Min(255, (int)Math.Round(this._convenienceOverlayOpacity / 100.0 * 255.0)));
                    using (Bitmap bmp = CreateClockOverlayBitmap(currentTimeText, this._convenienceOverlayFontSizePx))
                    {
                        this._clockOverlayForm.SetBitmap(bmp, alphaByte);
                    }
                    this._lastRenderedClockText = currentTimeText;
                }

                if (!this._clockOverlayForm.Visible)
                {
                    ShowWindow(this._clockOverlayForm.Handle, SW_SHOWNOACTIVATE);
                }

                SetWindowPos(
                    this._clockOverlayForm.Handle,
                    HWND_TOPMOST,
                    targetLocation.X,
                    targetLocation.Y,
                    CLOCK_OVERLAY_WIDTH,
                    CLOCK_OVERLAY_HEIGHT,
                    SWP_NOACTIVATE);
            }

            this.EnsureCursorOverlayAboveOverlay();
        }

        private bool TryGetClockOverlayLocation(out Point location)
        {
            location = Point.Empty;

            IntPtr gameHwnd = this.GetTargetProcessWindowHandle();
            if (gameHwnd != IntPtr.Zero && IsWindowVisible(gameHwnd))
            {
                if (GetClientRect(gameHwnd, out RECT clientRect))
                {
                    Point clientTopLeft = new Point(0, 0);
                    if (ClientToScreen(gameHwnd, ref clientTopLeft))
                    {
                        int clientWidth = clientRect.Right - clientRect.Left;
                        int clientRight = clientTopLeft.X + clientWidth;
                        int clientTop = clientTopLeft.Y + clientRect.Top;

                        int x = clientRight - CLOCK_OFFSET_RIGHT_X;
                        int y = clientTop + CLOCK_OFFSET_TOP_Y;
                        location = new Point(x, y);
                        return true;
                    }
                }
            }

            Rectangle primaryBounds = Screen.PrimaryScreen.Bounds;
            location = new Point(
                primaryBounds.Right - CLOCK_OFFSET_RIGHT_X - CLOCK_OVERLAY_WIDTH,
                primaryBounds.Top + CLOCK_OFFSET_TOP_Y);
            return true;
        }

        private static Bitmap CreateClockOverlayBitmap(string timeText, int fontSizePx)
        {
            const float cornerRadius = 8f;
            const float outerBorderWidth = 1.5f;
            const float innerBorderWidth = 1.5f;

            Bitmap bmp = new Bitmap(CLOCK_OVERLAY_WIDTH, CLOCK_OVERLAY_HEIGHT, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                float halfOuter = outerBorderWidth / 2f;
                RectangleF outerRect = new RectangleF(
                    halfOuter,
                    halfOuter,
                    CLOCK_OVERLAY_WIDTH - outerBorderWidth,
                    CLOCK_OVERLAY_HEIGHT - outerBorderWidth);

                using (GraphicsPath outerPath = CreateRoundedRectanglePath(outerRect, cornerRadius))
                using (Pen outerBorderPen = new Pen(Color.FromArgb(255, 0, 0, 0), outerBorderWidth))
                {
                    g.DrawPath(outerBorderPen, outerPath);
                }

                float innerInset = outerBorderWidth + (innerBorderWidth / 2f);
                float innerRadius = Math.Max(0f, cornerRadius - outerBorderWidth);
                RectangleF innerRect = new RectangleF(
                    innerInset,
                    innerInset,
                    CLOCK_OVERLAY_WIDTH - (innerInset * 2f),
                    CLOCK_OVERLAY_HEIGHT - (innerInset * 2f));

                using (GraphicsPath innerPath = CreateRoundedRectanglePath(innerRect, innerRadius))
                using (SolidBrush bgBrush = new SolidBrush(Color.FromArgb(210, 18, 22, 28)))
                using (Pen innerBorderPen = new Pen(Color.FromArgb(255, 181, 166, 247), innerBorderWidth))
                {
                    g.FillPath(bgBrush, innerPath);
                    g.DrawPath(innerBorderPen, innerPath);
                }

                int safeFontSizePx = NormalizeConvenienceOverlayFontSizePx(fontSizePx);
                using (Font font = new Font("Consolas", safeFontSizePx, FontStyle.Bold, GraphicsUnit.Pixel))
                using (SolidBrush textBrush = new SolidBrush(Color.White))
                using (StringFormat sf = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                })
                {
                    g.DrawString(timeText, font, textBrush, new RectangleF(4, 0, CLOCK_OVERLAY_WIDTH - 8, CLOCK_OVERLAY_HEIGHT), sf);
                }
            }
            return bmp;
        }

        private void EnsureNgsxOverlayCreated()
        {
            if (this._ngsxxOverlayForm != null && !this._ngsxxOverlayForm.IsDisposed)
            {
                return;
            }

            int overlayHeight = GetNgsxOverlayHeight(this._convenienceOverlayFontSizePx);
            this._ngsxxOverlayForm = new GdiForm
            {
                Size = new Size(NGSX_OVERLAY_WIDTH, overlayHeight)
            };
            if (!this._ngsxxOverlayForm.IsHandleCreated)
            {
                IntPtr _ = this._ngsxxOverlayForm.Handle;
            }
        }

        private static int GetNgsxOverlayHeight(int fontSizePx)
        {
            int safeFont = NormalizeConvenienceOverlayFontSizePx(fontSizePx);
            int rowHeight = Math.Max(NGSX_OVERLAY_ROW_HEIGHT, safeFont + 16);
            return (rowHeight * 2) + 12;
        }

        private static bool IsTargetProcessRunning(string expectedFileNameWithExt, out string resolvedExePath)
        {
            resolvedExePath = null;
            if (string.IsNullOrWhiteSpace(expectedFileNameWithExt))
            {
                return false;
            }

            string targetFileName = expectedFileNameWithExt.Trim();
            string nameWithoutExt = Path.GetFileNameWithoutExtension(targetFileName);

            try
            {
                Process[] allProcs = Process.GetProcesses();
                try
                {
                    for (int i = 0; i < allProcs.Length; i++)
                    {
                        Process p = allProcs[i];
                        bool matched = false;

                        try
                        {
                            if (!string.IsNullOrEmpty(p.ProcessName) &&
                                (string.Equals(p.ProcessName, nameWithoutExt, StringComparison.OrdinalIgnoreCase) ||
                                 string.Equals(p.ProcessName, targetFileName, StringComparison.OrdinalIgnoreCase)))
                            {
                                matched = true;
                            }
                        }
                        catch
                        {
                        }

                        string modulePath = null;
                        try
                        {
                            modulePath = p.MainModule?.FileName;
                            if (!string.IsNullOrEmpty(modulePath))
                            {
                                string moduleFileName = Path.GetFileName(modulePath);
                                if (string.Equals(moduleFileName, targetFileName, StringComparison.OrdinalIgnoreCase) ||
                                    string.Equals(Path.GetFileNameWithoutExtension(moduleFileName), nameWithoutExt, StringComparison.OrdinalIgnoreCase))
                                {
                                    matched = true;
                                }
                            }
                        }
                        catch
                        {
                            // 보호된 프로세스(안티치트/NGS-X 등)는 MainModule 접근 시 Win32Exception/AccessDenied 발생 가능
                        }

                        if (matched)
                        {
                            if (!string.IsNullOrEmpty(modulePath))
                            {
                                resolvedExePath = modulePath;
                            }
                            return true;
                        }
                    }
                }
                finally
                {
                    for (int i = 0; i < allProcs.Length; i++)
                    {
                        allProcs[i].Dispose();
                    }
                }
            }
            catch
            {
            }

            // MainModule 접근이 차단된 프로세스 대비 Toolhelp 스냅샷으로 실행 파일명 재확인
            return IsProcessInToolhelpSnapshot(targetFileName, nameWithoutExt);
        }

        private static bool IsProcessInToolhelpSnapshot(string targetFileName, string nameWithoutExt)
        {
            IntPtr snapshot = IntPtr.Zero;
            try
            {
                snapshot = CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS, 0);
                if (snapshot == IntPtr.Zero || snapshot == INVALID_HANDLE_VALUE)
                {
                    return false;
                }

                PROCESSENTRY32 entry = new PROCESSENTRY32();
                entry.dwSize = (uint)System.Runtime.InteropServices.Marshal.SizeOf(typeof(PROCESSENTRY32));

                if (!Process32First(snapshot, ref entry))
                {
                    return false;
                }

                do
                {
                    string exeFile = entry.szExeFile;
                    if (string.IsNullOrEmpty(exeFile)) continue;

                    if (string.Equals(exeFile, targetFileName, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(Path.GetFileNameWithoutExtension(exeFile), nameWithoutExt, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
                while (Process32Next(snapshot, ref entry));
            }
            catch
            {
            }
            finally
            {
                if (snapshot != IntPtr.Zero && snapshot != INVALID_HANDLE_VALUE)
                {
                    CloseHandle(snapshot);
                }
            }

            return false;
        }

        private bool ShouldShowNgsxOverlayNow()
        {
            if (!this._ngsxxOverlayEnabled || this._convenienceOverlayOpacity <= 0)
            {
                this._talesWeaverUnfocusedSinceTick = 0;
                return false;
            }

            // TalesWeaver(InphaseNXD) 포커스 여부 추적
            if (this.IsTargetProcessFocused())
            {
                this._talesWeaverUnfocusedSinceTick = 0;
                return false;
            }

            long nowTick = GetSafeTickCount64();
            if (this._talesWeaverUnfocusedSinceTick == 0)
            {
                this._talesWeaverUnfocusedSinceTick = nowTick;
            }

            // 포커스가 잡혀있지 않은 상태가 5초 이상 지속되어야 함
            if ((nowTick - this._talesWeaverUnfocusedSinceTick) < NGSX_UNFOCUSED_DELAY_MS)
            {
                return false;
            }

            // 지정된 프로세스가 모두 미동작 시 출력하지 않음
            bool isInphaseRunning = IsTargetProcessRunning(NGSX_PROC_INPHASE_NAME, out _);
            bool isGrapRunning = IsTargetProcessRunning(NGSX_PROC_GRAP_NAME, out _);
            return isInphaseRunning || isGrapRunning;
        }

        private static Point GetNgsxOverlayLocationAboveTaskbar(int width, int height)
        {
            Rectangle workingArea = Screen.PrimaryScreen.WorkingArea;
            int x = workingArea.Right - width - NGSX_OVERLAY_MARGIN_RIGHT;
            int y = workingArea.Bottom - height - NGSX_OVERLAY_MARGIN_BOTTOM;
            return new Point(x, y);
        }

        private void SyncNgsxOverlayState(bool forceRedraw)
        {
            if (this.IsDisposed) return;

            if (!this.ShouldShowNgsxOverlayNow())
            {
                this.HideNgsxOverlay();
                return;
            }

            this.EnsureNgsxProcessIconsLoaded();

            bool isInphaseRunning = IsTargetProcessRunning(NGSX_PROC_INPHASE_NAME, out _);
            bool isGrapRunning = IsTargetProcessRunning(NGSX_PROC_GRAP_NAME, out _);

            int overlayHeight = GetNgsxOverlayHeight(this._convenienceOverlayFontSizePx);
            Point targetLocation = GetNgsxOverlayLocationAboveTaskbar(NGSX_OVERLAY_WIDTH, overlayHeight);

            string inphaseStatus = isInphaseRunning ? "동작중" : "미동작";
            string grapStatus = isGrapRunning ? "동작중" : "미동작";
            string stateKey = $"{inphaseStatus}|{grapStatus}|{this._convenienceOverlayFontSizePx}|{this._convenienceOverlayOpacity}";

            this.EnsureNgsxOverlayCreated();
            if (this._ngsxxOverlayForm == null || this._ngsxxOverlayForm.IsDisposed)
            {
                return;
            }

            bool stateChanged = !string.Equals(stateKey, this._lastRenderedNgsxStateKey, StringComparison.Ordinal);
            bool locationChanged = targetLocation != this._lastNgsxLocation || this._ngsxxOverlayForm.Height != overlayHeight;

            if (forceRedraw || stateChanged || locationChanged || !this._ngsxxOverlayForm.Visible)
            {
                this._ngsxxOverlayForm.Size = new Size(NGSX_OVERLAY_WIDTH, overlayHeight);
                this._ngsxxOverlayForm.Location = targetLocation;
                this._lastNgsxLocation = targetLocation;

                if (forceRedraw || stateChanged || !this._ngsxxOverlayForm.IsHandleCreated)
                {
                    byte alphaByte = (byte)Math.Max(0, Math.Min(255, (int)Math.Round(this._convenienceOverlayOpacity / 100.0 * 255.0)));
                    using (Bitmap bmp = CreateNgsxOverlayBitmap(
                        NGSX_OVERLAY_WIDTH,
                        overlayHeight,
                        this._convenienceOverlayFontSizePx,
                        this._inphaseIconCache ?? this.Icon,
                        "TalesWeaver",
                        inphaseStatus,
                        isInphaseRunning,
                        this._grapIconCache ?? this.Icon,
                        "NGS-X",
                        grapStatus,
                        isGrapRunning))
                    {
                        this._ngsxxOverlayForm.SetBitmap(bmp, alphaByte);
                    }
                    this._lastRenderedNgsxStateKey = stateKey;
                }

                if (!this._ngsxxOverlayForm.Visible)
                {
                    ShowWindow(this._ngsxxOverlayForm.Handle, SW_SHOWNOACTIVATE);
                }

                SetWindowPos(
                    this._ngsxxOverlayForm.Handle,
                    HWND_TOPMOST,
                    targetLocation.X,
                    targetLocation.Y,
                    NGSX_OVERLAY_WIDTH,
                    overlayHeight,
                    SWP_NOACTIVATE);
            }

            this.EnsureCursorOverlayAboveOverlay();
        }

        private static Bitmap CreateNgsxOverlayBitmap(
            int width,
            int height,
            int fontSizePx,
            Icon icon1,
            string label1,
            string status1,
            bool running1,
            Icon icon2,
            string label2,
            string status2,
            bool running2)
        {
            const float cornerRadius = 8f;
            const float outerBorderWidth = 1.5f;
            const float innerBorderWidth = 1.5f;

            Bitmap bmp = new Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                float halfOuter = outerBorderWidth / 2f;
                RectangleF outerRect = new RectangleF(halfOuter, halfOuter, width - outerBorderWidth, height - outerBorderWidth);
                using (GraphicsPath outerPath = CreateRoundedRectanglePath(outerRect, cornerRadius))
                using (Pen outerPen = new Pen(Color.FromArgb(255, 0, 0, 0), outerBorderWidth))
                {
                    g.DrawPath(outerPen, outerPath);
                }

                float innerInset = outerBorderWidth + (innerBorderWidth / 2f);
                float innerRadius = Math.Max(0f, cornerRadius - outerBorderWidth);
                RectangleF innerRect = new RectangleF(
                    innerInset,
                    innerInset,
                    width - (innerInset * 2f),
                    height - (innerInset * 2f));

                using (GraphicsPath innerPath = CreateRoundedRectanglePath(innerRect, innerRadius))
                using (SolidBrush bgBrush = new SolidBrush(Color.FromArgb(215, 18, 22, 28)))
                using (Pen innerPen = new Pen(Color.FromArgb(255, 181, 166, 247), innerBorderWidth))
                {
                    g.FillPath(bgBrush, innerPath);
                    g.DrawPath(innerPen, innerPath);
                }

                int safeFontSizePx = NormalizeConvenienceOverlayFontSizePx(fontSizePx);
                float contentTop = innerInset + 4f;
                float contentHeight = height - (innerInset * 2f) - 8f;
                float rowHeight = contentHeight / 2f;

                RectangleF row1Rect = new RectangleF(innerInset + 8f, contentTop, width - (innerInset * 2f) - 16f, rowHeight);
                RectangleF row2Rect = new RectangleF(innerInset + 8f, contentTop + rowHeight, width - (innerInset * 2f) - 16f, rowHeight);

                using (Font nameFont = new Font("Consolas", safeFontSizePx, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font statusFont = new Font("Malgun Gothic", Math.Max(12, safeFontSizePx - 1), FontStyle.Bold, GraphicsUnit.Pixel))
                {
                    DrawProcessStatusRow(g, row1Rect, icon1, label1, status1, running1, nameFont, statusFont);
                    DrawProcessStatusRow(g, row2Rect, icon2, label2, status2, running2, nameFont, statusFont);
                }
            }

            return bmp;
        }

        private static void DrawProcessStatusRow(
            Graphics g,
            RectangleF rowRect,
            Icon icon,
            string processName,
            string statusText,
            bool isRunning,
            Font nameFont,
            Font statusFont)
        {
            int iconSize = Math.Min(20, Math.Max(16, (int)Math.Round(rowRect.Height - 8f)));
            int iconX = (int)Math.Round(rowRect.X);
            int iconY = (int)Math.Round(rowRect.Y + (rowRect.Height - iconSize) / 2f);

            if (icon != null)
            {
                g.DrawIcon(icon, new Rectangle(iconX, iconY, iconSize, iconSize));
            }

            float textLeft = iconX + iconSize + 8f;
            float statusWidth = 68f;
            float nameWidth = Math.Max(40f, rowRect.Right - textLeft - statusWidth - 4f);

            RectangleF nameRect = new RectangleF(textLeft, rowRect.Y, nameWidth, rowRect.Height);
            RectangleF statusRect = new RectangleF(rowRect.Right - statusWidth, rowRect.Y, statusWidth, rowRect.Height);

            using (SolidBrush nameBrush = new SolidBrush(Color.White))
            using (SolidBrush statusBrush = new SolidBrush(isRunning
                ? Color.FromArgb(255, 130, 235, 165)
                : Color.FromArgb(255, 255, 135, 135)))
            using (StringFormat leftFormat = new StringFormat
            {
                Alignment = StringAlignment.Near,
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter
            })
            using (StringFormat rightFormat = new StringFormat
            {
                Alignment = StringAlignment.Far,
                LineAlignment = StringAlignment.Center
            })
            {
                g.DrawString(processName, nameFont, nameBrush, nameRect, leftFormat);
                g.DrawString(statusText, statusFont, statusBrush, statusRect, rightFormat);
            }
        }

        private static GraphicsPath CreateRoundedRectanglePath(RectangleF bounds, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float diameter = radius * 2f;

            if (diameter <= 0f)
            {
                path.AddRectangle(bounds);
                path.CloseFigure();
                return path;
            }

            if (diameter > bounds.Width) diameter = bounds.Width;
            if (diameter > bounds.Height) diameter = bounds.Height;

            RectangleF arc = new RectangleF(bounds.X, bounds.Y, diameter, diameter);
            path.AddArc(arc, 180f, 90f);

            arc.X = bounds.Right - diameter;
            path.AddArc(arc, 270f, 90f);

            arc.Y = bounds.Bottom - diameter;
            path.AddArc(arc, 0f, 90f);

            arc.X = bounds.Left;
            path.AddArc(arc, 90f, 90f);

            path.CloseFigure();
            return path;
        }

        private void HideClockOverlay()
        {
            if (this._clockOverlayForm != null && !this._clockOverlayForm.IsDisposed && this._clockOverlayForm.Visible)
            {
                this._clockOverlayForm.Hide();
            }
            this._lastClockLocation = new Point(int.MinValue, int.MinValue);
            this._lastRenderedClockText = string.Empty;
        }

        private void HideNgsxOverlay()
        {
            if (this._ngsxxOverlayForm != null && !this._ngsxxOverlayForm.IsDisposed && this._ngsxxOverlayForm.Visible)
            {
                this._ngsxxOverlayForm.Hide();
            }
            this._lastNgsxLocation = new Point(int.MinValue, int.MinValue);
            this._lastRenderedNgsxStateKey = string.Empty;
        }

        private void DisposeClockOverlay()
        {
            if (this._clockOverlayTimer != null)
            {
                this._clockOverlayTimer.Stop();
                this._clockOverlayTimer.Tick -= ClockOverlayTimer_Tick;
                this._clockOverlayTimer.Dispose();
                this._clockOverlayTimer = null;
            }

            if (this._clockOverlayForm != null)
            {
                if (!this._clockOverlayForm.IsDisposed)
                {
                    this._clockOverlayForm.Close();
                    this._clockOverlayForm.Dispose();
                }
                this._clockOverlayForm = null;
            }

            this._lastClockLocation = new Point(int.MinValue, int.MinValue);
            this._lastRenderedClockText = string.Empty;
        }

        private void DisposeNgsxOverlay()
        {
            if (this._ngsxxOverlayForm != null)
            {
                if (!this._ngsxxOverlayForm.IsDisposed)
                {
                    this._ngsxxOverlayForm.Close();
                    this._ngsxxOverlayForm.Dispose();
                }
                this._ngsxxOverlayForm = null;
            }

            this._talesWeaverUnfocusedSinceTick = 0;
            this._lastNgsxLocation = new Point(int.MinValue, int.MinValue);
            this._lastRenderedNgsxStateKey = string.Empty;
        }

        private Icon LoadIconFromFormResx(params string[] candidateNames)
        {
            if (candidateNames == null || candidateNames.Length == 0)
            {
                return null;
            }

            try
            {
                System.ComponentModel.ComponentResourceManager resources =
                    new System.ComponentModel.ComponentResourceManager(typeof(Form1));

                foreach (string baseName in candidateNames)
                {
                    if (string.IsNullOrWhiteSpace(baseName)) continue;

                    string[] variants =
                    {
                baseName,
                baseName.Replace('-', '_'),
                baseName.Replace('_', '-'),
                baseName + ".ico",
                baseName.Replace('-', '_') + ".ico"
            };

                    foreach (string key in variants)
                    {
                        object obj = null;
                        try
                        {
                            obj = resources.GetObject(key);
                        }
                        catch
                        {
                        }

                        if (obj is Icon icon)
                        {
                            return (Icon)icon.Clone();
                        }

                        if (obj is byte[] rawBytes && rawBytes.Length > 0)
                        {
                            using (MemoryStream ms = new MemoryStream(rawBytes))
                            {
                                using (Icon loadedIcon = new Icon(ms))
                                {
                                    return (Icon)loadedIcon.Clone();
                                }
                            }
                        }

                        if (obj is Bitmap bmp)
                        {
                            IntPtr hIcon = bmp.GetHicon();
                            try
                            {
                                using (Icon tempIcon = Icon.FromHandle(hIcon))
                                {
                                    return (Icon)tempIcon.Clone();
                                }
                            }
                            finally
                            {
                                DestroyIcon(hIcon);
                            }
                        }
                    }
                }
            }
            catch
            {
            }

            return null;
        }

        private void EnsureNgsxProcessIconsLoaded()
        {
            if (this._ngsxxIconsLoaded) return;
            this._ngsxxIconsLoaded = true;

            this._inphaseIconCache = this.LoadIconFromFormResx("InphaseNXD", "InphaseNXD.exe");
            this._grapIconCache = this.LoadIconFromFormResx("grap-core64", "grap_core64", "grap-core64.aes");
        }

        private void DisposeNgsxProcessIcons()
        {
            if (this._inphaseIconCache != null)
            {
                this._inphaseIconCache.Dispose();
                this._inphaseIconCache = null;
            }

            if (this._grapIconCache != null)
            {
                this._grapIconCache.Dispose();
                this._grapIconCache = null;
            }

            this._ngsxxIconsLoaded = false;
        }
        #endregion

        #region [5. 전역 키보드 후크 연동 (단축키 및 1~5 입력 후 Space → Enter 치환)]
        private static long GetSafeTickCount64()
        {
            return (long)(uint)Environment.TickCount;
        }

        private void EnsureKeyboardHookStarted()
        {
            if (this._keyboardHook == null)
            {
                this._keyboardHook = new KeyboardHook(this.OnGlobalKeyboardEvent);
            }

            if (!this._keyboardHook.IsInstalled)
            {
                this._keyboardHook.Start();
            }
        }

        private void StopKeyboardHook()
        {
            this._activeQuickSlotDownKey = Keys.None;

            if (this._keyboardHook != null)
            {
                this._keyboardHook.Dispose();
                this._keyboardHook = null;
            }
        }

        private static bool IsTriggerNumberKey(Keys key)
        {
            return (key >= Keys.D1 && key <= Keys.D5) ||
                   (key >= Keys.NumPad1 && key <= Keys.NumPad5);
        }

        private bool OnGlobalKeyboardEvent(int msgType, Keys keyCode, int flags)
        {
            Keys rawKey = keyCode & Keys.KeyCode;
            Keys keyWithModifiers = GetCurrentModifierKeys() | rawKey;

            if (msgType == KeyboardHook.WM_KEYUP || msgType == KeyboardHook.WM_SYSKEYUP)
            {
                if (this.IsQuickSlotReleaseKey(rawKey))
                {
                    this._activeQuickSlotDownKey = Keys.None;
                }
                return true;
            }

            if (msgType == KeyboardHook.WM_KEYDOWN || msgType == KeyboardHook.WM_SYSKEYDOWN)
            {
                if (this.TryToggleSkillOverlayByHotkey(rawKey))
                {
                    return true;
                }

                if (this._activeQuickSlotDownKey == Keys.None)
                {
                    if (this.TryTriggerQuickSlotByHotkey(keyWithModifiers))
                    {
                        this._activeQuickSlotDownKey = keyWithModifiers;
                        return true;
                    }

                    if (this.TryTriggerQuickSlotByHotkey(rawKey))
                    {
                        this._activeQuickSlotDownKey = rawKey;
                        return true;
                    }
                }
                else if (keyWithModifiers == this._activeQuickSlotDownKey || rawKey == this._activeQuickSlotDownKey)
                {
                    return true;
                }

                if (this._spaceToEnterEnabled)
                {
                    if (IsTriggerNumberKey(rawKey) && this.IsFeatureActiveNow())
                    {
                        int duration = Math.Max(0, Math.Min(MAX_SPACE_TO_ENTER_DURATION_MS, this._spaceToEnterDurationMs));
                        lock (this._spaceEnterLock)
                        {
                            this._spaceAsEnterUntilTick = GetSafeTickCount64() + duration;
                        }
                    }
                    else if (rawKey == Keys.Space && this.IsFeatureActiveNow())
                    {
                        bool shouldConvert;
                        lock (this._spaceEnterLock)
                        {
                            shouldConvert = GetSafeTickCount64() <= this._spaceAsEnterUntilTick;
                        }

                        if (shouldConvert)
                        {
                            SendEnterKey();
                            return false;
                        }
                    }
                }
            }

            return true;
        }

        private bool IsQuickSlotReleaseKey(Keys releasedKey)
        {
            if (this._activeQuickSlotDownKey == Keys.None) return false;

            Keys mainKey = this._activeQuickSlotDownKey & Keys.KeyCode;
            if (releasedKey == this._activeQuickSlotDownKey || releasedKey == mainKey)
            {
                return true;
            }

            if (releasedKey == Keys.ControlKey || releasedKey == Keys.LControlKey || releasedKey == Keys.RControlKey)
            {
                return this._activeQuickSlotDownKey.HasFlag(Keys.Control);
            }

            if (releasedKey == Keys.Menu || releasedKey == Keys.LMenu || releasedKey == Keys.RMenu)
            {
                return this._activeQuickSlotDownKey.HasFlag(Keys.Alt);
            }

            if (releasedKey == Keys.ShiftKey || releasedKey == Keys.LShiftKey || releasedKey == Keys.RShiftKey)
            {
                return this._activeQuickSlotDownKey.HasFlag(Keys.Shift);
            }

            return false;
        }

        private static void SendEnterKey()
        {
            keybd_event(VK_RETURN, 0, 0, UIntPtr.Zero);
            keybd_event(VK_RETURN, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        }
        #endregion
    }
}