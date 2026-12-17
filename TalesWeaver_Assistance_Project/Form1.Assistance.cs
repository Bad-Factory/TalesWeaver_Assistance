using Hook;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace TalesWeaver_Assistance
{
    /// <summary>
    /// Space → Enter 키 치환, 전역 키보드 후크(<see cref="KeyboardHook"/>) 연동 및
    /// 클라이언트 우측 상단 현재시간 오버레이를 담당하는 <see cref="Form1"/> 부분 클래스입니다.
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
        /// <summary>현재시간 오버레이 위치 및 시각 갱신 타이머 주기(ms)</summary>
        private const int CLOCK_TIMER_INTERVAL_MS = 250;

        /// <summary>현재시간 오버레이 활성화 여부(기본값: true)</summary>
        private bool _clockOverlayEnabled = true;
        /// <summary>현재시간 오버레이 투명도(0 ~ 100%, 0이면 숨김)</summary>
        private int _clockOverlayOpacity = 100;
        /// <summary>현재시간 오버레이 글꼴 기본 크기(px)</summary>
        private const int DEFAULT_CLOCK_OVERLAY_FONT_SIZE_PX = 17;
        /// <summary>현재시간 오버레이 글꼴 크기 옵션(px)</summary>
        private static readonly int[] ClockOverlayFontSizeOptionsPx = { 15, 17, 19, 21, 23 };
        /// <summary>현재시간 오버레이 글꼴 크기(px)</summary>
        private int _clockOverlayFontSizePx = DEFAULT_CLOCK_OVERLAY_FONT_SIZE_PX;
        /// <summary>마우스 클릭 투과 및 비활성 표시를 지원하는 현재시간 오버레이 GDI 폼</summary>
        private GdiForm _clockOverlayForm;
        /// <summary>현재시간 문자열 및 게임 창 기준 위치를 주기적으로 갱신하는 타이머</summary>
        private Timer _clockOverlayTimer;
        /// <summary>불필요한 비트맵 재생성을 방지하기 위한 마지막 렌더링 시간 문자열 캐시</summary>
        private string _lastRenderedClockText = string.Empty;
        /// <summary>불필요한 창 이동을 방지하기 위한 마지막 적용 오버레이 좌표 캐시</summary>
        private Point _lastClockLocation = new Point(int.MinValue, int.MinValue);
        #endregion

        #region [2. 편의 기능 모듈 초기화, 설정 동기화 및 리소스 해제]
        /// <summary>
        /// 편의 기능 모듈(Space → Enter 치환 및 현재시간 오버레이)의 런타임 필드 기본값을 초기화합니다.
        /// </summary>
        private void InitializeConvenienceModule()
        {
            this._spaceToEnterEnabled = true;
            this._spaceToEnterDurationMs = 200;
            this._spaceAsEnterUntilTick = 0;
            this._activeQuickSlotDownKey = Keys.None;
            this._clockOverlayEnabled = true;
            this._clockOverlayOpacity = 100;
            this._clockOverlayFontSizePx = DEFAULT_CLOCK_OVERLAY_FONT_SIZE_PX;
            this._lastRenderedClockText = string.Empty;
            this._lastClockLocation = new Point(int.MinValue, int.MinValue);
        }

        /// <summary>
        /// <see cref="Form1_Load"/> 시 편의 기능 관련 UI 컨트롤 상태를 동기화하고 현재시간 오버레이 및 타이머를 시작합니다.
        /// </summary>
        private void InitConvenienceUiOnLoad()
        {
            this.SyncConvenienceUiControls();
            this.EnsureKeyboardHookStarted();
            this.EnsureClockOverlayCreated();
            this.StartClockOverlayTimer();
            this.SyncClockOverlayState(forceRedraw: true);
        }

        /// <summary>
        /// <see cref="Form1_Shown"/> 시 초기화 누락이 발생한 경우 편의 기능 UI 컨트롤과 오버레이·후크 상태를 재동기화합니다.
        /// </summary>
        private void InitConvenienceUiOnShown()
        {
            this.SyncConvenienceUiControls();
            this.EnsureKeyboardHookStarted();
            this.EnsureClockOverlayCreated();
            this.StartClockOverlayTimer();
            this.SyncClockOverlayState(forceRedraw: true);
        }

        /// <summary>
        /// Space → Enter 치환 및 현재시간 오버레이 UI 컨트롤의 값과 활성 상태를 동기화합니다.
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
            if (this.trackBar_ClockOverlay_Opacity != null)
            {
                this.trackBar_ClockOverlay_Opacity.Value = Math.Max(
                    this.trackBar_ClockOverlay_Opacity.Minimum,
                    Math.Min(this.trackBar_ClockOverlay_Opacity.Maximum, this._clockOverlayOpacity));
                this.trackBar_ClockOverlay_Opacity.Enabled = this._clockOverlayEnabled;
            }
            if (this.label_ClockOverlay_Opacity != null)
            {
                this.label_ClockOverlay_Opacity.Enabled = this._clockOverlayEnabled;
            }
            {
                this.checkBox_ClockOverlay_Enable.Checked = this._clockOverlayEnabled;
            }
            if (this.trackBar_ClockOverlay_Opacity != null)
            {
                this.trackBar_ClockOverlay_Opacity.Value = Math.Max(
                    this.trackBar_ClockOverlay_Opacity.Minimum,
                    Math.Min(this.trackBar_ClockOverlay_Opacity.Maximum, this._clockOverlayOpacity));
                this.trackBar_ClockOverlay_Opacity.Enabled = this._clockOverlayEnabled;
            }
            if (this.label_ClockOverlay_Opacity != null)
            {
                this.label_ClockOverlay_Opacity.Enabled = this._clockOverlayEnabled;
            }
            this.SyncClockOverlayFontSizeComboBox();
            if (this.comboBox_ClockOverlay_FontSize != null)
            {
                this.comboBox_ClockOverlay_FontSize.Enabled = this._clockOverlayEnabled;
            }
            if (this.label_ClockOverlay_FontSize != null)
            {
                this.label_ClockOverlay_FontSize.Enabled = this._clockOverlayEnabled;
            }
        }

        /// <summary>
        /// UI에 입력된 키 치환 유지 시간 및 현재시간 오버레이 설정값을 검증하고 즉시 적용합니다.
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

            if (this.trackBar_ClockOverlay_Opacity != null)
            {
                this._clockOverlayOpacity = this.trackBar_ClockOverlay_Opacity.Value;
                this.trackBar_ClockOverlay_Opacity.Enabled = this._clockOverlayEnabled;
            }

            if (this.label_ClockOverlay_Opacity != null)
            {
                this.label_ClockOverlay_Opacity.Enabled = this._clockOverlayEnabled;
            }

            if (!this._spaceToEnterEnabled)
            {
                this.ResetSpaceToEnterTimer();
            }
            if (this.checkBox_ClockOverlay_Enable != null)
            {
                this._clockOverlayEnabled = this.checkBox_ClockOverlay_Enable.Checked;
            }

            if (this.trackBar_ClockOverlay_Opacity != null)
            {
                this._clockOverlayOpacity = this.trackBar_ClockOverlay_Opacity.Value;
                this.trackBar_ClockOverlay_Opacity.Enabled = this._clockOverlayEnabled;
            }

            if (this.label_ClockOverlay_Opacity != null)
            {
                this.label_ClockOverlay_Opacity.Enabled = this._clockOverlayEnabled;
            }

            if (this.comboBox_ClockOverlay_FontSize != null)
            {
                this._clockOverlayFontSizePx = ParseClockOverlayFontSizeFromComboBox();
                this.comboBox_ClockOverlay_FontSize.Enabled = this._clockOverlayEnabled;
            }

            if (this.label_ClockOverlay_FontSize != null)
            {
                this.label_ClockOverlay_FontSize.Enabled = this._clockOverlayEnabled;
            }

            this.ApplyQuickSlotSettingsFromUi();
            this.SyncClockOverlayState(forceRedraw: true);
        }

        /// <summary>
        /// INI 설정 파일의 키-값 쌍이 편의 기능 항목에 해당하면 파싱하여 필드에 반영합니다.
        /// </summary>
        /// <param name="key">INI 설정 키 이름</param>
        /// <param name="value">INI 설정 문자열 값</param>
        /// <returns>편의 기능 설정 항목으로 처리되었으면 <c>true</c>, 아니면 <c>false</c></returns>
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
            if (key == "ClockOverlay_Opacity" && int.TryParse(value, out int parsedClockOpacity))
            {
                this._clockOverlayOpacity = parsedClockOpacity;
                return true;
            }
            if (key == "ClockOverlay_FontSize" && int.TryParse(value, out int parsedClockFontSizePx))
            {
                this._clockOverlayFontSizePx = parsedClockFontSizePx;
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
            if (this._clockOverlayOpacity < 0) this._clockOverlayOpacity = 0;
            if (this._clockOverlayOpacity > 100) this._clockOverlayOpacity = 100;
            if (this._clockOverlayFontSizePx < 0) this._clockOverlayFontSizePx = 12;
            if (this._clockOverlayFontSizePx > 23) this._clockOverlayFontSizePx = 23;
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
        /// 편의 기능 모듈에서 사용 중인 <see cref="KeyboardHook"/>, 타이머 및 오버레이 폼 리소스를 일괄 정리합니다.
        /// </summary>
        private void DisposeConvenienceModule()
        {
            this.ResetSpaceToEnterTimer();
            this.StopKeyboardHook();
            this.DisposeClockOverlay();
        }
        #endregion

        #region [3. 편의 기능 UI 이벤트 핸들러]
        /// <summary>
        /// 'Space → Enter 치환 (1~5 키) 기능 사용' 체크박스 변경 시 기능 활성 여부와 유지 시간 입력창, 만료 타이머를 동기화합니다.
        /// </summary>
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

        /// <summary>
        /// '현재시간 오버레이 표시' 체크박스 변경 시 투명도 컨트롤 활성 상태와 오버레이 표시를 동기화합니다.
        /// </summary>
        private void checkBox_ClockOverlay_Enable_CheckedChanged(object sender, EventArgs e)
        {
            if (this.checkBox_ClockOverlay_Enable == null) return;

            this._clockOverlayEnabled = this.checkBox_ClockOverlay_Enable.Checked;

            if (this.trackBar_ClockOverlay_Opacity != null)
            {
                this.trackBar_ClockOverlay_Opacity.Enabled = this._clockOverlayEnabled;
            }
            if (this.label_ClockOverlay_Opacity != null)
            {
                this.label_ClockOverlay_Opacity.Enabled = this._clockOverlayEnabled;
            }

            this.SyncClockOverlayState(forceRedraw: true);
        }

        /// <summary>
        /// 현재시간 오버레이 투명도 트랙바 스크롤 시 변경된 불투명도를 오버레이에 즉시 반영합니다.
        /// </summary>
        private void trackBar_ClockOverlay_Opacity_Scroll(object sender, EventArgs e)
        {
            if (this.trackBar_ClockOverlay_Opacity == null) return;

            this._clockOverlayOpacity = this.trackBar_ClockOverlay_Opacity.Value;
            this.SyncClockOverlayState(forceRedraw: true);
        }

        private void comboBox_ClockOverlay_FontSize_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (this.comboBox_ClockOverlay_FontSize == null) return;

            this._clockOverlayFontSizePx = ParseClockOverlayFontSizeFromComboBox();
            this.SyncClockOverlayState(forceRedraw: true);
        }

        private void SyncClockOverlayFontSizeComboBox()
        {
            if (this.comboBox_ClockOverlay_FontSize == null) return;

            int targetSize = NormalizeClockOverlayFontSizePx(this._clockOverlayFontSizePx);
            int matchedIndex = Array.IndexOf(ClockOverlayFontSizeOptionsPx, targetSize);
            if (matchedIndex < 0)
            {
                matchedIndex = Array.IndexOf(ClockOverlayFontSizeOptionsPx, DEFAULT_CLOCK_OVERLAY_FONT_SIZE_PX);
            }

            if (matchedIndex >= 0 && this.comboBox_ClockOverlay_FontSize.SelectedIndex != matchedIndex)
            {
                this.comboBox_ClockOverlay_FontSize.SelectedIndex = matchedIndex;
            }
        }

        private int ParseClockOverlayFontSizeFromComboBox()
        {
            if (this.comboBox_ClockOverlay_FontSize == null || this.comboBox_ClockOverlay_FontSize.SelectedIndex < 0)
            {
                return DEFAULT_CLOCK_OVERLAY_FONT_SIZE_PX;
            }

            int idx = this.comboBox_ClockOverlay_FontSize.SelectedIndex;
            if (idx >= 0 && idx < ClockOverlayFontSizeOptionsPx.Length)
            {
                return ClockOverlayFontSizeOptionsPx[idx];
            }

            return DEFAULT_CLOCK_OVERLAY_FONT_SIZE_PX;
        }

        private static int NormalizeClockOverlayFontSizePx(int fontSizePx)
        {
            return Math.Max(12, Math.Min(26, fontSizePx));
        }
        #endregion

        #region [4. 현재시간 오버레이 렌더링 및 위치 제어]
        /// <summary>
        /// 마우스 클릭 투과용 <see cref="GdiForm"/> 기반 현재시간 오버레이 인스턴스가 유효하지 않으면 새로 생성하고 핸들을 초기화합니다.
        /// </summary>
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

        /// <summary>
        /// 현재시간 오버레이의 시각 및 위치를 주기적으로 갱신하는 UI 타이머를 시작합니다.
        /// </summary>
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

        /// <summary>
        /// 타이머 틱마다 현재시간 오버레이의 표시 여부, 좌표 및 현재 시각을 동기화합니다.
        /// </summary>
        private void ClockOverlayTimer_Tick(object sender, EventArgs e)
        {
            this.SyncClockOverlayState(forceRedraw: false);
        }

        /// <summary>
        /// 기능 활성 조건, 게임 창 위치, 현재 시각 문자열 및 투명도에 따라 현재시간 오버레이를 갱신하거나 숨깁니다.
        /// </summary>
        /// <param name="forceRedraw">캐시와 무관하게 비트맵 및 창 상태를 강제로 다시 그릴지 여부</param>
        private void SyncClockOverlayState(bool forceRedraw)
        {
            if (this.IsDisposed) return;

            if (!this._clockOverlayEnabled || this._clockOverlayOpacity <= 0 || !this.IsFeatureActiveNow())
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
                    byte alphaByte = (byte)Math.Max(0, Math.Min(255, (int)Math.Round(this._clockOverlayOpacity / 100.0 * 255.0)));
                    using (Bitmap bmp = CreateClockOverlayBitmap(currentTimeText, this._clockOverlayFontSizePx))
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

        /// <summary>
        /// 대상 게임 클라이언트 영역 우측 상단 기준(우측 끝에서 X -257px, 상단에서 Y +13px)의 화면 좌표를 계산합니다.
        /// 게임 창을 찾지 못하면 주 모니터 우측 상단을 기준으로 좌표를 반환합니다.
        /// </summary>
        /// <param name="location">계산된 오버레이 좌상단 스크린 좌표</param>
        /// <returns>좌표 계산 성공 여부</returns>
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

        /// <summary>
        /// 둥근 모서리, 이중 외곽선(검정 + 연보라 #B5A6F7), 현재 시각 텍스트가 렌더링된 32bpp ARGB 비트맵(220x40)을 생성합니다.
        /// </summary>
        /// <param name="timeText">오버레이 중앙에 표시할 시각 문자열</param>
        /// <param name="fontSize">시각 텍스트의 글꼴 크기</param>
        /// <returns>생성된 32bpp ARGB 비트맵 (호출 측에서 Dispose 필요)</returns>
        private static Bitmap CreateClockOverlayBitmap(string timeText, int fontSizePx)
        {
            const float cornerRadius = 8f;       // 바깥 모서리 둥근 정도(px)
            const float outerBorderWidth = 1.5f; // 바깥쪽 검정 외곽선 두께(px)
            const float innerBorderWidth = 1.5f; // 안쪽 #B5A6F7 외곽선 두께(px)

            Bitmap bmp = new Bitmap(CLOCK_OVERLAY_WIDTH, CLOCK_OVERLAY_HEIGHT, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                // 1) 바깥쪽 검정 외곽선 렌더링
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

                // 2) 안쪽 반투명 어두운 배경 및 연보라(#B5A6F7) 테두리 렌더링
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

                // 3) 현재 시각 문자열 중앙 정렬 렌더링
                int safeFontSizePx = NormalizeClockOverlayFontSizePx(fontSizePx);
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

        /// <summary>
        /// 지정한 경계 사각형과 모서리 반지름을 기반으로 둥근 직사각형 GraphicsPath를 생성합니다.
        /// </summary>
        /// <param name="bounds">경계 사각형 영역</param>
        /// <param name="radius">모서리 둥근 반지름(px)</param>
        /// <returns>닫힌 둥근 직사각형 경로</returns>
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

            // 좌상단 호
            path.AddArc(arc, 180f, 90f);

            // 우상단 호
            arc.X = bounds.Right - diameter;
            path.AddArc(arc, 270f, 90f);

            // 우하단 호
            arc.Y = bounds.Bottom - diameter;
            path.AddArc(arc, 0f, 90f);

            // 좌하단 호
            arc.X = bounds.Left;
            path.AddArc(arc, 90f, 90f);

            path.CloseFigure();
            return path;
        }

        /// <summary>
        /// 현재시간 오버레이 폼을 숨기고 위치/텍스트 캐시를 초기화합니다.
        /// </summary>
        private void HideClockOverlay()
        {
            if (this._clockOverlayForm != null && !this._clockOverlayForm.IsDisposed && this._clockOverlayForm.Visible)
            {
                this._clockOverlayForm.Hide();
            }
            this._lastClockLocation = new Point(int.MinValue, int.MinValue);
            this._lastRenderedClockText = string.Empty;
        }

        /// <summary>
        /// 현재시간 오버레이 갱신 타이머와 <see cref="GdiForm"/> 리소스를 정리하고 해제합니다.
        /// </summary>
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
        #endregion

        #region [5. 전역 키보드 후크 연동 (단축키 및 1~5 입력 후 Space → Enter 치환)]
        /// <summary>
        /// 32비트 <see cref="Environment.TickCount"/>의 49.7일 주기 오버플로 및 음수 반전을 보정한 64비트 단조 증가 밀리초 값을 반환합니다.
        /// </summary>
        private static long GetSafeTickCount64()
        {
            return (long)(uint)Environment.TickCount;
        }

        /// <summary>
        /// <see cref="KeyboardHook"/> 인스턴스를 생성하고 전역 키보드 후크 감시를 시작합니다.
        /// </summary>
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

        /// <summary>
        /// <see cref="KeyboardHook"/> 후크를 중지하고 폐기하여 리소스를 해제합니다.
        /// </summary>
        private void StopKeyboardHook()
        {
            this._activeQuickSlotDownKey = Keys.None;

            if (this._keyboardHook != null)
            {
                this._keyboardHook.Dispose();
                this._keyboardHook = null;
            }
        }

        /// <summary>
        /// 입력된 가상 키 코드가 상단 숫자키(1~5) 또는 키패드 숫자키(1~5)인지 판별합니다.
        /// </summary>
        /// <param name="key">판별할 가상 키 코드입니다.</param>
        /// <returns>1~5 숫자키이면 <c>true</c>, 아니면 <c>false</c>를 반환합니다.</returns>
        private static bool IsTriggerNumberKey(Keys key)
        {
            return (key >= Keys.D1 && key <= Keys.D5) ||
                   (key >= Keys.NumPad1 && key <= Keys.NumPad5);
        }

        /// <summary>
        /// <see cref="KeyboardHook"/>에서 전달받은 키 이벤트를 처리하고 후크 통과 여부를 반환합니다.
        /// 1) 스킬 범위 오버레이 토글 단축키 처리
        /// 2) 퀵슬롯 빠른 사용 실행 단축키 1회성 처리(자동 반복 및 키 유지 중 재트리거 방지)
        /// 3) 기능 활성 상태에서 숫자키(1~5) 입력 후 지정 유지 시간 이내에 눌린 Space 키를 Enter 키로 치환
        /// </summary>
        /// <param name="msgType">키보드 윈도우 메시지 코드입니다.</param>
        /// <param name="keyCode">입력된 가상 키 코드입니다.</param>
        /// <param name="flags">저수준 키보드 후크 플래그 값입니다.</param>
        /// <returns>이벤트를 다음 후크로 통과시키려면 <c>true</c>, 차단하려면 <c>false</c>를 반환합니다.</returns>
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
                // 1. 스킬 범위 오버레이 토글 단축키 확인
                if (this.TryToggleSkillOverlayByHotkey(rawKey))
                {
                    return true;
                }

                // 2. 퀵슬롯 빠른 사용 단축키 확인 (1회성 입력: 키를 떼기 전 반복 KeyDown 차단)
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

                // 3. 1~5 키 입력 후 지정 시간 이내 Space → Enter 치환 처리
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

        /// <summary>
        /// 올라온 키(<paramref name="releasedKey"/>)가 현재 눌림 상태로 기록된 퀵슬롯 단축키(주 키 또는 수식키)에 해당하는지 확인합니다.
        /// </summary>
        /// <param name="releasedKey">키 업 이벤트가 발생한 키 코드입니다.</param>
        /// <returns>눌림 상태를 해제해야 하는 키이면 <c>true</c>, 아니면 <c>false</c>를 반환합니다.</returns>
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

        /// <summary>
        /// Enter 키(VK_RETURN)의 KeyDown 및 KeyUp 이벤트를 순차적으로 발생시켜 입력을 시뮬레이션합니다.
        /// </summary>
        private static void SendEnterKey()
        {
            keybd_event(VK_RETURN, 0, 0, UIntPtr.Zero);
            keybd_event(VK_RETURN, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        }
        #endregion
    }
}