using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TalesWeaver_Cursor_Assistance
{
    public partial class Form1
    {
        #region [1. 편의 기능 필드 및 상태 변수]
        /// <summary>키 치환 기능 활성화 여부</summary>
        private bool _spaceToEnterEnabled = true;
        /// <summary>숫자 키(1~5) 입력 후 Space를 Enter로 변환할 유지 시간(ms, 최대 2000)</summary>
        private int _spaceToEnterDurationMs = 200;
        /// <summary>치환 모드가 유지되는 만료 시각(64비트 단조 증가 Tick)</summary>
        private long _spaceAsEnterUntilTick = 0;
        /// <summary>치환 만료 시각 접근 동기화를 위한 잠금 객체</summary>
        private readonly object _spaceEnterLock = new object();
        /// <summary>GC 수거 방지를 위해 유지하는 키보드 후크 콜백 인스턴스</summary>
        private LowLevelKeyboardProc _keyboardProc;
        /// <summary>등록된 저수준 키보드 후크 핸들</summary>
        private IntPtr _keyboardHookId = IntPtr.Zero;

        /// <summary>현재시간 오버레이 너비(px)</summary>
        private const int CLOCK_OVERLAY_WIDTH = 220;
        /// <summary>현재시간 오버레이 높이(px)</summary>
        private const int CLOCK_OVERLAY_HEIGHT = 40;
        /// <summary>게임 화면 우측 끝에서 안쪽으로 들어가는 X 오프셋(px)</summary>
        private const int CLOCK_OFFSET_RIGHT_X = 257;
        /// <summary>게임 화면 상단에서 내려오는 Y 오프셋(px)</summary>
        private const int CLOCK_OFFSET_TOP_Y = 13;
        /// <summary>현재시간 오버레이 갱신 주기(ms)</summary>
        private const int CLOCK_TIMER_INTERVAL_MS = 250;

        /// <summary>현재시간 오버레이 활성화 여부</summary>
        private bool _clockOverlayEnabled = true;
        /// <summary>현재시간 오버레이 투명도(0~100)</summary>
        private int _clockOverlayOpacity = 100;
        /// <summary>마우스 투과 레이어드 현재시간 오버레이 폼</summary>
        private GdiForm _clockOverlayForm;
        /// <summary>현재시간 및 위치 갱신 타이머</summary>
        private System.Windows.Forms.Timer _clockOverlayTimer;
        /// <summary>마지막으로 그린 시간 문자열 캐시</summary>
        private string _lastRenderedClockText = string.Empty;
        /// <summary>마지막으로 적용한 오버레이 좌표 캐시</summary>
        private Point _lastClockLocation = new Point(int.MinValue, int.MinValue);
        #endregion

        #region [2. 편의 기능 모듈 초기화 및 설정 동기화]
        /// <summary>
        /// 편의 기능 모듈의 기본값을 초기화합니다.
        /// </summary>
        private void InitializeConvenienceModule()
        {
            this._spaceToEnterEnabled = true;
            this._spaceToEnterDurationMs = 200;
            this._spaceAsEnterUntilTick = 0;
            this._clockOverlayEnabled = true;
            this._clockOverlayOpacity = 100;
        }

        /// <summary>
        /// Form1_Load 시 편의 기능 관련 UI 컨트롤 및 현재시간 오버레이를 초기화합니다.
        /// </summary>
        private void InitConvenienceUiOnLoad()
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
            this.UpdateClockOpacityLabel();

            this.EnsureClockOverlayCreated();
            this.StartClockOverlayTimer();
            this.SyncClockOverlayState(forceRedraw: true);
        }

        /// <summary>
        /// UI에서 키 치환 및 현재시간 오버레이 설정값을 검증하고 적용합니다.
        /// </summary>
        private void ApplyConvenienceSettingsFromUi()
        {
            int durationMs = 200;
            if (this.textBox_SpaceToEnter_Duration != null)
            {
                if (!int.TryParse(this.textBox_SpaceToEnter_Duration.Text, out durationMs) || durationMs < 0 || durationMs > MAX_SPACE_TO_ENTER_DURATION_MS)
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

            this.UpdateClockOpacityLabel();
            this.ApplyQuickSlotSettingsFromUi();
            this.SyncClockOverlayState(forceRedraw: true);
        }

        /// <summary>
        /// INI 키-값이 편의 기능 설정 항목이면 파싱하여 반영합니다.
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
            if (key == "ClockOverlay_Opacity" && int.TryParse(value, out int parsedClockOpacity))
            {
                this._clockOverlayOpacity = parsedClockOpacity;
                return true;
            }
            return false;
        }

        /// <summary>
        /// 편의 기능 설정값의 유효 범위를 보정합니다.
        /// </summary>
        private void NormalizeConvenienceSettings()
        {
            if (this._spaceToEnterDurationMs < 0) this._spaceToEnterDurationMs = 200;
            if (this._spaceToEnterDurationMs > MAX_SPACE_TO_ENTER_DURATION_MS) this._spaceToEnterDurationMs = MAX_SPACE_TO_ENTER_DURATION_MS;
            if (this._clockOverlayOpacity < 0) this._clockOverlayOpacity = 0;
            if (this._clockOverlayOpacity > 100) this._clockOverlayOpacity = 100;
        }

        /// <summary>
        /// Space → Enter 치환 만료 타이머를 초기화합니다.
        /// </summary>
        private void ResetSpaceToEnterTimer()
        {
            lock (this._spaceEnterLock)
            {
                this._spaceAsEnterUntilTick = 0;
            }
        }
        #endregion

        #region [3. 편의 기능 UI 이벤트 핸들러]
        /// <summary>
        /// 'Space → Enter 치환 (1~5 키) 기능 사용' 체크박스 상태 변경 시 활성화 여부와 입력창 상태 및 타이머를 동기화합니다.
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
        /// 현재시간 오버레이 사용 체크박스 변경 시 오버레이 표시 상태를 동기화합니다.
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
        /// 현재시간 오버레이 투명도 트랙바 스크롤 시 투명도를 즉시 반영합니다.
        /// </summary>
        private void trackBar_ClockOverlay_Opacity_Scroll(object sender, EventArgs e)
        {
            if (this.trackBar_ClockOverlay_Opacity == null) return;
            this._clockOverlayOpacity = this.trackBar_ClockOverlay_Opacity.Value;
            this.UpdateClockOpacityLabel();
            this.SyncClockOverlayState(forceRedraw: true);
        }

        /// <summary>
        /// 현재시간 투명도 라벨 텍스트를 갱신합니다.
        /// </summary>
        private void UpdateClockOpacityLabel()
        {
            if (this.label_ClockOverlay_Opacity != null)
            {
                this.label_ClockOverlay_Opacity.Text = "현재시간 오버레이 투명도";
            }
        }
        #endregion

        #region [4. 현재시간 오버레이 렌더링 및 위치 제어]
        /// <summary>
        /// 마우스 투과용 GdiForm 오버레이 인스턴스를 생성합니다.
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
        /// 현재시간 오버레이 갱신 타이머를 시작합니다.
        /// </summary>
        private void StartClockOverlayTimer()
        {
            if (this._clockOverlayTimer != null) return;

            this._clockOverlayTimer = new System.Windows.Forms.Timer
            {
                Interval = CLOCK_TIMER_INTERVAL_MS
            };
            this._clockOverlayTimer.Tick += ClockOverlayTimer_Tick;
            this._clockOverlayTimer.Start();
        }

        /// <summary>
        /// 타이머 틱마다 현재시간 오버레이의 위치와 시각을 갱신합니다.
        /// </summary>
        private void ClockOverlayTimer_Tick(object sender, EventArgs e)
        {
            this.SyncClockOverlayState(forceRedraw: false);
        }

        /// <summary>
        /// 현재 활성화 조건, 게임 창 위치, 현재시간 및 투명도에 따라 오버레이 표시 상태를 동기화합니다.
        /// </summary>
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

                if (forceRedraw || textChanged || this._clockOverlayForm.Handle == IntPtr.Zero)
                {
                    byte alphaByte = (byte)Math.Max(0, Math.Min(255, (int)Math.Round(this._clockOverlayOpacity / 100.0 * 255.0)));
                    using (Bitmap bmp = CreateClockOverlayBitmap(currentTimeText))
                    {
                        this._clockOverlayForm.SetBitmap(bmp, alphaByte);
                    }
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
        /// 게임 화면 우측 끝에서 안쪽으로 X 300, Y 15 위치의 오버레이 좌표를 계산합니다.
        /// </summary>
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
        /// 둥근 모서리와 얇은 외곽선, 현재시간 문자열이 포함된 32bpp ARGB 비트맵(260x40)을 생성합니다.
        /// </summary>
        private static Bitmap CreateClockOverlayBitmap(string timeText)
        {
            const float cornerRadius = 8f;       // 바깥 모서리 둥근 정도(px)
            const float outerBorderWidth = 1.5f; // 바깥쪽 검정 외곽선 두께(px) - 2f~3.5f 범위로 조절 가능
            const float innerBorderWidth = 1.5f; // 안쪽 #b5a6f7 외곽선 두께(px)

            Bitmap bmp = new Bitmap(CLOCK_OVERLAY_WIDTH, CLOCK_OVERLAY_HEIGHT, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                // 1) 바깥쪽 외곽선(검정)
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

                // 2) 안쪽 영역(배경 + #b5a6f7 외곽선)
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

                using (Font font = new Font("Consolas", 12.5f, FontStyle.Bold, GraphicsUnit.Point))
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
        /// 지정한 사각형과 반지름으로 둥근 모서리 GraphicsPath를 생성합니다.
        /// </summary>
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

            // 좌상단
            path.AddArc(arc, 180f, 90f);

            // 우상단
            arc.X = bounds.Right - diameter;
            path.AddArc(arc, 270f, 90f);

            // 우하단
            arc.Y = bounds.Bottom - diameter;
            path.AddArc(arc, 0f, 90f);

            // 좌하단
            arc.X = bounds.Left;
            path.AddArc(arc, 90f, 90f);

            path.CloseFigure();
            return path;
        }

        /// <summary>
        /// 현재시간 오버레이를 숨깁니다.
        /// </summary>
        private void HideClockOverlay()
        {
            if (this._clockOverlayForm != null && !this._clockOverlayForm.IsDisposed && this._clockOverlayForm.Visible)
            {
                this._clockOverlayForm.Hide();
            }
            this._lastClockLocation = new Point(int.MinValue, int.MinValue);
        }

        /// <summary>
        /// 현재시간 오버레이 타이머와 폼 리소스를 해제합니다.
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
        }
        #endregion

        #region [5. 저수준 키보드 후크 (1~5 입력 후 Space -> Enter 치환)]
        /// <summary>
        /// 32비트 Environment.TickCount의 오버플로/부호 반전을 보정한 64비트 단조 증가 밀리초 값을 반환합니다.
        /// </summary>
        private static long GetSafeTickCount64()
        {
            return (long)(uint)Environment.TickCount;
        }

        /// <summary>
        /// 전역 저수준 키보드 후크(WH_KEYBOARD_LL)를 설치합니다.
        /// </summary>
        private void StartSpaceToEnterHook()
        {
            if (this._keyboardHookId != IntPtr.Zero) return;

            this._keyboardProc = KeyboardHookCallback;
            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
            {
                IntPtr hMod = curModule != null ? GetModuleHandle(curModule.ModuleName) : IntPtr.Zero;
                this._keyboardHookId = SetWindowsHookEx(WH_KEYBOARD_LL, this._keyboardProc, hMod, 0);
            }
        }

        /// <summary>
        /// 등록된 전역 저수준 키보드 후크를 해제합니다.
        /// </summary>
        private void StopSpaceToEnterHook()
        {
            if (this._keyboardHookId == IntPtr.Zero) return;

            UnhookWindowsHookEx(this._keyboardHookId);
            this._keyboardHookId = IntPtr.Zero;
            this._keyboardProc = null;
        }

        /// <summary>
        /// 입력된 가상 키 코드가 상단 숫자키(1~5) 또는 넘패드(1~5)인지 판별합니다.
        /// </summary>
        private static bool IsTriggerNumberKey(int vkCode)
        {
            return (vkCode >= 0x31 && vkCode <= 0x35) || (vkCode >= 0x61 && vkCode <= 0x65);
        }

        /// <summary>
        /// 저수준 키보드 후크 콜백: 기능 활성 상태에서 1~5 키 입력 후 지정 시간(최대 2000ms) 이내에 눌린 Space를 Enter로 치환합니다.
        /// </summary>
        private IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                if (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN)
                {
                    int vkCode = Marshal.ReadInt32(lParam);

                    if (this.TryToggleSkillOverlayByHotkey((Keys)vkCode))
                    {
                        return CallNextHookEx(this._keyboardHookId, nCode, wParam, lParam);
                    }

                    if (this.TryTriggerQuickSlotByHotkey((Keys)vkCode))
                    {
                        return CallNextHookEx(this._keyboardHookId, nCode, wParam, lParam);
                    }

                    if (this._spaceToEnterEnabled)
                    {
                        if (IsTriggerNumberKey(vkCode) && this.IsFeatureActiveNow())
                        {
                            int duration = Math.Max(0, Math.Min(MAX_SPACE_TO_ENTER_DURATION_MS, this._spaceToEnterDurationMs));
                            lock (this._spaceEnterLock)
                            {
                                this._spaceAsEnterUntilTick = GetSafeTickCount64() + duration;
                            }
                        }
                        else if (vkCode == VK_SPACE && this.IsFeatureActiveNow())
                        {
                            bool shouldConvert;
                            lock (this._spaceEnterLock)
                            {
                                shouldConvert = GetSafeTickCount64() <= this._spaceAsEnterUntilTick;
                            }

                            if (shouldConvert)
                            {
                                SendEnterKey();
                                return (IntPtr)1;
                            }
                        }
                    }
                }
            }

            return CallNextHookEx(this._keyboardHookId, nCode, wParam, lParam);
        }

        /// <summary>
        /// Enter 키의 KeyDown 및 KeyUp 이벤트를 순차적으로 발생시킵니다.
        /// </summary>
        private static void SendEnterKey()
        {
            keybd_event(VK_RETURN, 0, 0, UIntPtr.Zero);
            keybd_event(VK_RETURN, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        }
        #endregion
    }
}