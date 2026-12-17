using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Hook;

namespace TalesWeaver_Assistance
{
    public partial class Form1
    {
        #region [0. 포인트 속도 및 커서 고정 Win32 선언]
        private const uint SPI_GETMOUSESPEED = 0x0070;
        private const uint SPI_SETMOUSESPEED = 0x0071;
        private const uint SPIF_SENDCHANGE = 0x02;

        private const int MIN_MOUSE_SPEED = 1;
        private const int MAX_MOUSE_SPEED = 20;
        private const int DEFAULT_MOUSE_SPEED = 10;

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SystemParametersInfo(
            uint uiAction,
            uint uiParam,
            IntPtr pvParam,
            uint fWinIni);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool ClipCursor(ref RECT lpRect);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool ClipCursor(IntPtr lpRect);
        #endregion

        #region [1. 커서 오버레이, 포인터 속도 및 커서 고정 필드]
        /// <summary>커서 오버레이 기능 사용 여부 (기본값: true = 활성)</summary>
        private bool _cursorOverlayEnabled = true;
        /// <summary>게임 창 포커스 중 커서를 게임 화면 내부로 고정할지 여부 (기본값: false)</summary>
        private bool _cursorClipEnabled;
        /// <summary>현재 ClipCursor 제한이 적용 중인지 여부</summary>
        private bool _isCursorClipApplied;
        /// <summary>마우스 커서 오버레이를 표시하는 GDI 레이어드 투명 폼</summary>
        private GdiForm mCursorForm;
        /// <summary>현재 렌더링 중인 마우스 커서 비트맵 캐시</summary>
        private static Bitmap mBitmap_Mouse;

        /// <summary>현재 적용된 커서 이미지 식별자 또는 파일 경로 (상대 경로는 실행 폴더 기준)</summary>
        private string CursorImagePath = PRESET_DEFAULT;
        /// <summary>커서 오버레이 크기 (가로·세로 픽셀 값)</summary>
        private int CursorSize;
        /// <summary>커서 오버레이 불투명도 값 (0 ~ 255)</summary>
        private byte CursorOpacity;

        /// <summary>직전 마우스 버튼 누름 상태 캐시 (커서 축소 전용)</summary>
        private bool _isMousePressedCached;
        /// <summary>직전 커서 색상 변경(클릭 또는 Alt 누름) 활성 상태 캐시 (색상 변경 전용)</summary>
        private bool _isCursorTintActiveCached;

        /// <summary>마우스 포인트 속도 (1 ~ 20, 기본 10)</summary>
        private int _mousePointerSpeed = DEFAULT_MOUSE_SPEED;

        private bool _hasOriginalMouseSpeed;
        private int _originalMouseSpeed = DEFAULT_MOUSE_SPEED;
        private bool _isCustomMouseApplied;
        #endregion

        #region [2. 커서 모듈 초기화 및 해제]
        /// <summary>
        /// 커서 오버레이 폼 및 기본 상태값(크기 80px, 불투명도 255, 포인터 속도)을 초기화합니다.
        /// </summary>
        private void InitializeCursorModule()
        {
            this.mCursorForm = new GdiForm();
            this.CursorSize = 80;
            this.CursorOpacity = byte.MaxValue;
            this.CaptureOriginalSystemMouseSettings();

            this._mousePointerSpeed = this._hasOriginalMouseSpeed
                ? this._originalMouseSpeed
                : DEFAULT_MOUSE_SPEED;
        }

        /// <summary>
        /// Form1_Load 시 커서 설정 UI 컨트롤 값을 반영하고 초기 커서 비트맵과 활성 상태를 동기화합니다.
        /// </summary>
        private void InitCursorUiOnLoad()
        {
            if (this.textBox_Mouse_Size != null) this.textBox_Mouse_Size.Text = this.CursorSize.ToString();
            if (this.Mouse_Opacity != null) this.Mouse_Opacity.Value = this.CursorOpacity;

            this.SyncMouseSpeedTrackBarUi();
            this.SyncSystemMouseSettingsByActiveState();
            this.SyncCursorClipState();

            this._isMousePressedCached = IsAnyMouseButtonPressed();
            this._isCursorTintActiveCached = this._isMousePressedCached || IsAltKeyPressed();
            this.UpdatePresetSelection();
            this.SetCursor();
            this.SyncCursorOverlayEnableUi();
            this.SyncCursorClipEnableUi();
        }

        /// <summary>
        /// Form1_Shown 시 초기화가 누락된 경우 커서 설정 UI와 오버레이 상태를 재동기화합니다.
        /// </summary>
        private void InitCursorUiOnShown()
        {
            if (this.textBox_Mouse_Size != null) this.textBox_Mouse_Size.Text = this.CursorSize.ToString();
            if (this.Mouse_Opacity != null) this.Mouse_Opacity.Value = this.CursorOpacity;

            this.SyncMouseSpeedTrackBarUi();
            this.SyncSystemMouseSettingsByActiveState();
            this.SyncCursorClipState();
            this.UpdatePresetSelection();
            this.SetCursor();
            this.SyncCursorOverlayEnableUi();
            this.SyncCursorClipEnableUi();
        }

        /// <summary>
        /// 커서 오버레이 폼 및 캐싱된 커서 비트맵 리소스를 해제하고 시스템 마우스 설정 및 커서 제한을 복원합니다.
        /// </summary>
        private void DisposeCursorModule()
        {
            this.ReleaseCursorClip();
            this.RestoreOriginalSystemMouseSettings();

            if (this.mCursorForm != null)
            {
                if (!this.mCursorForm.IsDisposed)
                {
                    this.mCursorForm.Hide();
                    this.mCursorForm.Dispose();
                }
                this.mCursorForm = null;
            }
            if (Form1.mBitmap_Mouse != null)
            {
                Form1.mBitmap_Mouse.Dispose();
                Form1.mBitmap_Mouse = null;
            }
        }
        #endregion

        #region [2-1. 마우스 포인트 속도 및 게임 내 커서 고정 제어]
        private void CaptureOriginalSystemMouseSettings()
        {
            try
            {
                IntPtr pSpeed = Marshal.AllocHGlobal(sizeof(int));
                try
                {
                    if (SystemParametersInfo(SPI_GETMOUSESPEED, 0, pSpeed, 0))
                    {
                        int speed = Marshal.ReadInt32(pSpeed);
                        if (speed >= MIN_MOUSE_SPEED && speed <= MAX_MOUSE_SPEED)
                        {
                            this._originalMouseSpeed = speed;
                            this._hasOriginalMouseSpeed = true;
                        }
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(pSpeed);
                }
            }
            catch
            {
            }
        }

        /// <summary>
        /// 실행 중 활성화 조건(IsFeatureActiveNow)에 따라 커스텀 속도를 적용하거나 원래 시스템 설정으로 복원합니다.
        /// </summary>
        private void SyncSystemMouseSettingsByActiveState()
        {
            if (this.IsFeatureActiveNow())
            {
                this.ApplySystemMousePointerSpeed(this._mousePointerSpeed);
                this._isCustomMouseApplied = true;
            }
            else if (this._isCustomMouseApplied)
            {
                this.RestoreOriginalSystemMouseSettings();
                this._isCustomMouseApplied = false;
            }
        }

        private void ApplySystemMousePointerSpeed(int speed)
        {
            try
            {
                int clamped = Math.Max(MIN_MOUSE_SPEED, Math.Min(MAX_MOUSE_SPEED, speed));
                SystemParametersInfo(SPI_SETMOUSESPEED, 0, new IntPtr(clamped), SPIF_SENDCHANGE);
            }
            catch
            {
            }
        }

        private void RestoreOriginalSystemMouseSettings()
        {
            try
            {
                if (this._hasOriginalMouseSpeed)
                {
                    int clamped = Math.Max(MIN_MOUSE_SPEED, Math.Min(MAX_MOUSE_SPEED, this._originalMouseSpeed));
                    SystemParametersInfo(SPI_SETMOUSESPEED, 0, new IntPtr(clamped), SPIF_SENDCHANGE);
                }
            }
            catch
            {
            }
        }

        private void ReleaseCursorClip()
        {
            try
            {
                if (this._isCursorClipApplied)
                {
                    ClipCursor(IntPtr.Zero);
                    this._isCursorClipApplied = false;
                }
            }
            catch
            {
            }
        }

        /// <summary>
        /// 게임 창이 포커스 중이고 커서 고정 옵션이 켜져 있을 때만 게임 클라이언트 영역으로 커서 이동을 제한합니다.
        /// </summary>
        private void SyncCursorClipState()
        {
            try
            {
                if (!this._cursorClipEnabled || !this.IsTargetProcessFocused())
                {
                    this.ReleaseCursorClip();
                    return;
                }

                IntPtr hWnd = this.GetTargetProcessWindowHandle();
                if (hWnd == IntPtr.Zero || !IsWindowVisible(hWnd))
                {
                    this.ReleaseCursorClip();
                    return;
                }

                if (!GetClientRect(hWnd, out RECT clientRect))
                {
                    this.ReleaseCursorClip();
                    return;
                }

                Point topLeft = new Point(clientRect.Left, clientRect.Top);
                Point bottomRight = new Point(clientRect.Right, clientRect.Bottom);

                if (!ClientToScreen(hWnd, ref topLeft) || !ClientToScreen(hWnd, ref bottomRight))
                {
                    this.ReleaseCursorClip();
                    return;
                }

                if (bottomRight.X <= topLeft.X || bottomRight.Y <= topLeft.Y)
                {
                    this.ReleaseCursorClip();
                    return;
                }

                RECT screenClipRect = new RECT
                {
                    Left = topLeft.X,
                    Top = topLeft.Y,
                    Right = bottomRight.X,
                    Bottom = bottomRight.Y
                };

                if (ClipCursor(ref screenClipRect))
                {
                    this._isCursorClipApplied = true;
                }
            }
            catch
            {
                this.ReleaseCursorClip();
            }
        }

        private void SyncCursorClipEnableUi()
        {
            if (this.button_CursorClip_Enable == null) return;

            this.button_CursorClip_Enable.UseVisualStyleBackColor = false;
            if (this._cursorClipEnabled)
            {
                this.button_CursorClip_Enable.Text = "게임 내 커서 고정: ON";
                this.button_CursorClip_Enable.BackColor = StormyIceTint;
                this.button_CursorClip_Enable.ForeColor = StormyDarkNavy;
            }
            else
            {
                this.button_CursorClip_Enable.Text = "게임 내 커서 고정: OFF";
                this.button_CursorClip_Enable.BackColor = StormyCardBg;
                this.button_CursorClip_Enable.ForeColor = StormySteel;
            }
        }

        private void SyncMouseSpeedTrackBarUi()
        {
            if (this.trackBar_Mouse_Speed != null)
            {
                int val = Math.Max(this.trackBar_Mouse_Speed.Minimum, Math.Min(this.trackBar_Mouse_Speed.Maximum, this._mousePointerSpeed));
                this.trackBar_Mouse_Speed.Value = val;
            }
            if (this.label_Mouse_Speed != null)
            {
                this.label_Mouse_Speed.Text = $"포인트 속도 ({this._mousePointerSpeed}/{MAX_MOUSE_SPEED})";
            }
        }

        private void trackBar_Mouse_Speed_Scroll(object sender, EventArgs e)
        {
            try
            {
                if (sender is TrackBar trackBar)
                {
                    this._mousePointerSpeed = trackBar.Value;
                    this.SyncMouseSpeedTrackBarUi();
                    this.SyncSystemMouseSettingsByActiveState();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("포인트 속도 조절 중 오류 발생: " + ex.Message);
            }
        }

        private void button_CursorClip_Enable_Click(object sender, EventArgs e)
        {
            try
            {
                this._cursorClipEnabled = !this._cursorClipEnabled;
                this.SyncCursorClipEnableUi();
                this.SyncCursorClipState();
            }
            catch (Exception ex)
            {
                MessageBox.Show("게임 내 커서 고정 상태 변경 실패: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Hand);
            }
        }
        #endregion

        #region [3. 커서 오버레이 표시, 위치 추적 및 클릭/Alt 상태 동기화]
        private void SyncCursorOverlayEnableUi()
        {
            if (this.button_CursorOverlay_Enable == null) return;

            this.button_CursorOverlay_Enable.UseVisualStyleBackColor = false;
            if (this._cursorOverlayEnabled)
            {
                this.button_CursorOverlay_Enable.Text = "활성";
                this.button_CursorOverlay_Enable.BackColor = StormyIceTint;
                this.button_CursorOverlay_Enable.ForeColor = StormyDarkNavy;
            }
            else
            {
                this.button_CursorOverlay_Enable.Text = "비활성";
                this.button_CursorOverlay_Enable.BackColor = StormyCardBg;
                this.button_CursorOverlay_Enable.ForeColor = StormySteel;
            }
        }

        private void HideCursorOverlay()
        {
            if (this.mCursorForm != null && !this.mCursorForm.IsDisposed && this.mCursorForm.Visible)
            {
                this.mCursorForm.Hide();
            }
        }

        private void ShowCursorOverlay()
        {
            this.SyncSystemMouseSettingsByActiveState();

            if (!this._cursorOverlayEnabled || this.mCursorForm == null || this.mCursorForm.IsDisposed || Form1.mBitmap_Mouse == null)
            {
                this.HideCursorOverlay();
                return;
            }

            if (!this.mCursorForm.IsHandleCreated)
            {
                IntPtr _ = this.mCursorForm.Handle;
            }

            Point cursorPos = Control.MousePosition;
            this.mCursorForm.Location = new Point(cursorPos.X - 1, cursorPos.Y - 1);
            ShowWindow(this.mCursorForm.Handle, SW_SHOWNOACTIVATE);
            this.mCursorForm.SetBitmap(Form1.mBitmap_Mouse, this.CursorOpacity);
            this.mCursorForm.Location = new Point(cursorPos.X - 1, cursorPos.Y - 1);
            this.EnsureCursorOverlayAboveOverlay();
        }

        private void UpdateCursorPosition(int x, int y)
        {
            if (!this._cursorOverlayEnabled || this.mCursorForm == null || this.mCursorForm.IsDisposed) return;

            this.mCursorForm.Left = x - 1;
            this.mCursorForm.Top = y - 1;
        }

        private static bool IsAnyMouseButtonPressed()
        {
            return Control.MouseButtons != MouseButtons.None;
        }

        private static bool IsAltKeyPressed()
        {
            if ((Control.ModifierKeys & Keys.Alt) == Keys.Alt)
            {
                return true;
            }

            return (GetAsyncKeyState(KeyboardHook.VK_MENU) & 0x8000) != 0
                || (GetAsyncKeyState(KeyboardHook.VK_LMENU) & 0x8000) != 0
                || (GetAsyncKeyState(KeyboardHook.VK_RMENU) & 0x8000) != 0;
        }

        private void SyncMousePressStateIfChanged()
        {
            bool isPressed = IsAnyMouseButtonPressed();
            bool isTintActive = isPressed || IsAltKeyPressed();

            bool changed = false;
            if (isPressed != this._isMousePressedCached)
            {
                this._isMousePressedCached = isPressed;
                changed = true;
            }
            if (isTintActive != this._isCursorTintActiveCached)
            {
                this._isCursorTintActiveCached = isTintActive;
                changed = true;
            }

            if (changed)
            {
                this.SetCursor();
            }
        }
        #endregion

        #region [4. 커서 렌더링 및 설정 적용/로드]
        private void ApplyCursorSettingsFromUi()
        {
            int cursorSize = 0;
            if (this.textBox_Mouse_Size != null && (!int.TryParse(this.textBox_Mouse_Size.Text, out cursorSize) || cursorSize <= 0))
            {
                MessageBox.Show("숫자만 입력 가능합니다.");
                cursorSize = 40;
                this.textBox_Mouse_Size.Text = cursorSize.ToString();
            }
            this.CursorSize = cursorSize;

            byte cursorOpacity = 0;
            if (this.Mouse_Opacity != null && !byte.TryParse(this.Mouse_Opacity.Value.ToString(), out cursorOpacity))
            {
                MessageBox.Show("0부터 255까지의 숫자만 입력 가능합니다.");
                cursorOpacity = byte.MaxValue;
                this.Mouse_Opacity.Value = cursorOpacity;
            }
            this.CursorOpacity = cursorOpacity;

            if (this.trackBar_Mouse_Speed != null)
            {
                this._mousePointerSpeed = this.trackBar_Mouse_Speed.Value;
            }

            this.NormalizeCursorSettings();
            this.SyncMouseSpeedTrackBarUi();
            this.SyncSystemMouseSettingsByActiveState();
            this.SyncCursorClipState();

            this.UpdatePresetSelection();
            this._isMousePressedCached = IsAnyMouseButtonPressed();
            this._isCursorTintActiveCached = this._isMousePressedCached || IsAltKeyPressed();
            this.SetCursor();
        }

        private bool TryLoadCursorSetting(string key, string value)
        {
            if (key == "Size" && int.TryParse(value, out int parsedCursorSize))
            {
                this.CursorSize = parsedCursorSize;
                return true;
            }
            if (key == "Opacity" && byte.TryParse(value, out byte parsedCursorOpacity))
            {
                this.CursorOpacity = parsedCursorOpacity;
                return true;
            }
            if (key == "Cursor" && !string.IsNullOrWhiteSpace(value))
            {
                this.CursorImagePath = value.Trim().Trim('"');
                return true;
            }
            if (key == "CursorOverlay_Enable" && bool.TryParse(value, out bool parsedCursorEnable))
            {
                this._cursorOverlayEnabled = parsedCursorEnable;
                return true;
            }
            if (key == "CursorClip_Enable" && bool.TryParse(value, out bool parsedCursorClip))
            {
                this._cursorClipEnabled = parsedCursorClip;
                return true;
            }
            if (key == "Mouse_Speed" && int.TryParse(value, out int parsedSpeed))
            {
                this._mousePointerSpeed = parsedSpeed;
                return true;
            }
            return false;
        }

        private void NormalizeCursorSettings()
        {
            if (this.CursorSize <= 0) this.CursorSize = 20;
            if (this.CursorOpacity == 0) this.CursorOpacity = byte.MaxValue;
            if (string.IsNullOrWhiteSpace(this.CursorImagePath)) this.CursorImagePath = PRESET_DEFAULT;
            if (this._mousePointerSpeed < MIN_MOUSE_SPEED || this._mousePointerSpeed > MAX_MOUSE_SPEED)
            {
                this._mousePointerSpeed = this._hasOriginalMouseSpeed ? this._originalMouseSpeed : DEFAULT_MOUSE_SPEED;
            }
        }

        private static bool IsPresetIdentifier(string value)
        {
            return !string.IsNullOrWhiteSpace(value)
                && value.Trim().StartsWith("Preset:", StringComparison.OrdinalIgnoreCase);
        }

        private static string NormalizePresetIdentifier(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            string trimmed = value.Trim();
            if (string.Equals(trimmed, PRESET_DEFAULT, StringComparison.OrdinalIgnoreCase)
                || string.Equals(trimmed, @"Resx\Default.png", StringComparison.OrdinalIgnoreCase))
            {
                return PRESET_DEFAULT;
            }
            if (string.Equals(trimmed, PRESET_YELLOW, StringComparison.OrdinalIgnoreCase)
                || string.Equals(trimmed, @"Resx\Yellow.png", StringComparison.OrdinalIgnoreCase))
            {
                return PRESET_YELLOW;
            }
            if (string.Equals(trimmed, PRESET_RED, StringComparison.OrdinalIgnoreCase)
                || string.Equals(trimmed, @"Resx\Red.png", StringComparison.OrdinalIgnoreCase))
            {
                return PRESET_RED;
            }

            return IsPresetIdentifier(trimmed) ? trimmed : string.Empty;
        }

        private static string ResolveCursorImageFullPath(string imagePath)
        {
            if (string.IsNullOrWhiteSpace(imagePath) || IsPresetIdentifier(imagePath))
            {
                return string.Empty;
            }

            string trimmed = imagePath.Trim().Trim('"');
            if (Path.IsPathRooted(trimmed))
            {
                return Path.GetFullPath(trimmed);
            }

            return Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, trimmed));
        }

        private static bool IsSameImagePath(string left, string right)
        {
            if (string.IsNullOrWhiteSpace(left) || string.IsNullOrWhiteSpace(right))
            {
                return false;
            }

            string leftPreset = NormalizePresetIdentifier(left);
            string rightPreset = NormalizePresetIdentifier(right);

            if (!string.IsNullOrEmpty(leftPreset) || !string.IsNullOrEmpty(rightPreset))
            {
                return !string.IsNullOrEmpty(leftPreset)
                    && string.Equals(leftPreset, rightPreset, StringComparison.OrdinalIgnoreCase);
            }

            try
            {
                string fullLeft = ResolveCursorImageFullPath(left);
                string fullRight = ResolveCursorImageFullPath(right);
                if (string.IsNullOrEmpty(fullLeft) || string.IsNullOrEmpty(fullRight))
                {
                    return false;
                }
                return string.Equals(fullLeft, fullRight, StringComparison.OrdinalIgnoreCase);
            }
            catch (NotSupportedException)
            {
                return false;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        private static bool TryLoadBitmapFromImagePath(string imagePath, out Bitmap loadedBitmap)
        {
            loadedBitmap = null;
            try
            {
                string fullPath = ResolveCursorImageFullPath(imagePath);
                if (string.IsNullOrEmpty(fullPath) || !File.Exists(fullPath))
                {
                    return false;
                }

                byte[] fileBytes = File.ReadAllBytes(fullPath);
                using (MemoryStream ms = new MemoryStream(fileBytes))
                using (Image rawImage = Image.FromStream(ms))
                {
                    loadedBitmap = new Bitmap(rawImage);
                }
                return true;
            }
            catch
            {
                if (loadedBitmap != null)
                {
                    loadedBitmap.Dispose();
                    loadedBitmap = null;
                }
                return false;
            }
        }

        private bool TryLoadSourceCursorBitmap(string cursorSource, out Bitmap sourceBitmap)
        {
            sourceBitmap = null;
            string key = string.IsNullOrWhiteSpace(cursorSource) ? PRESET_DEFAULT : cursorSource.Trim();

            string resxName = null;
            if (string.Equals(key, PRESET_DEFAULT, StringComparison.OrdinalIgnoreCase)
                || string.Equals(key, @"Resx\Default.png", StringComparison.OrdinalIgnoreCase))
            {
                resxName = "Default";
            }
            else if (string.Equals(key, PRESET_YELLOW, StringComparison.OrdinalIgnoreCase)
                || string.Equals(key, @"Resx\Yellow.png", StringComparison.OrdinalIgnoreCase))
            {
                resxName = "Yellow";
            }
            else if (string.Equals(key, PRESET_RED, StringComparison.OrdinalIgnoreCase)
                || string.Equals(key, @"Resx\Red.png", StringComparison.OrdinalIgnoreCase))
            {
                resxName = "Red";
            }

            if (resxName != null)
            {
                try
                {
                    ComponentResourceManager resources = new ComponentResourceManager(typeof(Form1));
                    if (resources.GetObject(resxName) is Image resImage)
                    {
                        sourceBitmap = new Bitmap(resImage);
                        return true;
                    }
                }
                catch
                {
                }
            }

            return TryLoadBitmapFromImagePath(key, out sourceBitmap);
        }

        private static Bitmap CreatePressedTintedBitmap(Bitmap source)
        {
            Bitmap result = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppArgb);

            ColorMatrix colorMatrix = new ColorMatrix(new float[][]
            {
                new float[] { 0.88f,  0.00f,  0.00f,  0.00f, 0.00f },
                new float[] { 0.00f,  1.08f,  0.00f,  0.00f, 0.00f },
                new float[] { 0.00f,  0.00f,  1.06f,  0.00f, 0.00f },
                new float[] { 0.00f,  0.00f,  0.00f,  1.00f, 0.00f },
                new float[] { -0.02f, 0.04f,  0.03f,  0.00f, 1.00f }
            });

            using (Graphics g = Graphics.FromImage(result))
            using (ImageAttributes attributes = new ImageAttributes())
            {
                attributes.SetColorMatrix(colorMatrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
                g.Clear(Color.Transparent);
                g.DrawImage(
                    source,
                    new Rectangle(0, 0, result.Width, result.Height),
                    0,
                    0,
                    source.Width,
                    source.Height,
                    GraphicsUnit.Pixel,
                    attributes);
            }

            return result;
        }

        private void SetCursor()
        {
            try
            {
                string targetSource = string.IsNullOrWhiteSpace(this.CursorImagePath)
                    ? PRESET_DEFAULT
                    : this.CursorImagePath.Trim();

                Bitmap sourceBitmap;
                if (!this.TryLoadSourceCursorBitmap(targetSource, out sourceBitmap))
                {
                    if (!string.Equals(targetSource, PRESET_DEFAULT, StringComparison.OrdinalIgnoreCase)
                        && this.TryLoadSourceCursorBitmap(PRESET_DEFAULT, out sourceBitmap))
                    {
                        this.CursorImagePath = PRESET_DEFAULT;
                        this.UpdatePresetSelection();
                    }
                    else
                    {
                        return;
                    }
                }

                bool isPressedForScale = this._isMousePressedCached;
                double pressScale = isPressedForScale ? 0.9 : 1.0;
                int targetSize = Math.Max(1, (int)Math.Round(this.CursorSize * pressScale));

                bool applyColorTint = this._isCursorTintActiveCached;

                Bitmap nextBitmap;
                using (sourceBitmap)
                using (Bitmap resizedBitmap = new Bitmap(sourceBitmap, new Size(targetSize, targetSize)))
                {
                    nextBitmap = applyColorTint
                        ? CreatePressedTintedBitmap(resizedBitmap)
                        : new Bitmap(resizedBitmap, new Size(resizedBitmap.Width, resizedBitmap.Height));
                }

                Bitmap previousBitmap = Form1.mBitmap_Mouse;
                Form1.mBitmap_Mouse = nextBitmap;

                if (this.mIsLoadForm && this.IsFeatureActiveNow() && this.mCursorForm != null && !this.mCursorForm.IsDisposed)
                {
                    this.mCursorForm.SetBitmap(Form1.mBitmap_Mouse, this.CursorOpacity);
                    this.EnsureCursorOverlayAboveOverlay();
                }

                if (previousBitmap != null && !ReferenceEquals(previousBitmap, nextBitmap))
                {
                    previousBitmap.Dispose();
                }
            }
            catch
            {
            }
        }
        #endregion

        #region [5. 커서 UI 이벤트 핸들러]
        private void Mouse_Opacity_Scroll(object sender, EventArgs e)
        {
            try
            {
                if (sender is TrackBar trackBar)
                {
                    this.CursorOpacity = (byte)trackBar.Value;
                    this.SetCursor();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("투명도 조절 중 오류 발생: " + ex.Message);
            }
        }

        private void SyncBrowseCursorImageButtonState()
        {
            if (this.button_BrowseCursorImage == null || this.comboBox_CursorPreset == null)
            {
                return;
            }

            string selected = this.comboBox_CursorPreset.SelectedItem?.ToString();
            this.button_BrowseCursorImage.Enabled = string.Equals(
                selected,
                "사용자 커서 (Custom)",
                StringComparison.Ordinal);
        }

        private bool TryApplyCursorImagePath(string imagePath)
        {
            string trimmed = string.IsNullOrWhiteSpace(imagePath) ? string.Empty : imagePath.Trim().Trim('"');
            if (string.IsNullOrEmpty(trimmed))
            {
                MessageBox.Show("커서 이미지 파일 경로를 입력해주세요.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                return false;
            }

            if (!TryLoadBitmapFromImagePath(trimmed, out Bitmap testBitmap))
            {
                MessageBox.Show("유효하지 않거나 찾을 수 없는 이미지 파일입니다: " + trimmed, "Error", MessageBoxButtons.OK, MessageBoxIcon.Hand);
                return false;
            }
            testBitmap.Dispose();

            this.CursorImagePath = trimmed;
            this.UpdatePresetSelection();
            this.SetCursor();
            return true;
        }

        private void button_BrowseCursorImage_Click(object sender, EventArgs e)
        {
            try
            {
                this.ReleaseCursorClip();
                using (OpenFileDialog dialog = new OpenFileDialog())
                {
                    string resxDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resx");
                    dialog.InitialDirectory = Directory.Exists(resxDir) ? resxDir : AppDomain.CurrentDomain.BaseDirectory;
                    dialog.Title = "커서 이미지 파일 선택";
                    dialog.Filter = "이미지 파일 (*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.ico)|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.ico|모든 파일 (*.*)|*.*";
                    dialog.RestoreDirectory = true;

                    if (dialog.ShowDialog(this) == DialogResult.OK)
                    {
                        string selectedPath = dialog.FileName;
                        string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                        string fullBaseDir = Path.GetFullPath(baseDir)
                            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                            + Path.DirectorySeparatorChar;
                        string fullSelected = Path.GetFullPath(selectedPath);

                        if (fullSelected.StartsWith(fullBaseDir, StringComparison.OrdinalIgnoreCase))
                        {
                            selectedPath = fullSelected.Substring(fullBaseDir.Length);
                        }

                        this.TryApplyCursorImagePath(selectedPath);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("파일을 열 수 없습니다: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Hand);
            }
            finally
            {
                this.SyncCursorClipState();
            }
        }

        private void comboBox_CursorPreset_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (this.comboBox_CursorPreset == null)
            {
                return;
            }

            this.SyncBrowseCursorImageButtonState();

            if (!this.mIsLoadForm)
            {
                return;
            }

            string selected = this.comboBox_CursorPreset.SelectedItem?.ToString();
            if (selected == "기본 커서 (Default)")
            {
                this.CursorImagePath = PRESET_DEFAULT;
                this.SetCursor();
            }
            else if (selected == "옐로 커서 (Yellow)")
            {
                this.CursorImagePath = PRESET_YELLOW;
                this.SetCursor();
            }
            else if (selected == "레드 커서 (Red)")
            {
                this.CursorImagePath = PRESET_RED;
                this.SetCursor();
            }
        }

        private void UpdatePresetSelection()
        {
            if (this.comboBox_CursorPreset == null) return;

            if (IsSameImagePath(this.CursorImagePath, PRESET_DEFAULT))
            {
                this.comboBox_CursorPreset.SelectedItem = "기본 커서 (Default)";
                this.toolTip1?.SetToolTip(this.comboBox_CursorPreset, "기본 제공 커서 프리셋 또는 사용자 커서(Custom)를 선택합니다.");
            }
            else if (IsSameImagePath(this.CursorImagePath, PRESET_YELLOW))
            {
                this.comboBox_CursorPreset.SelectedItem = "옐로 커서 (Yellow)";
                this.toolTip1?.SetToolTip(this.comboBox_CursorPreset, "기본 제공 커서 프리셋 또는 사용자 커서(Custom)를 선택합니다.");
            }
            else if (IsSameImagePath(this.CursorImagePath, PRESET_RED))
            {
                this.comboBox_CursorPreset.SelectedItem = "레드 커서 (Red)";
                this.toolTip1?.SetToolTip(this.comboBox_CursorPreset, "기본 제공 커서 프리셋 또는 사용자 커서(Custom)를 선택합니다.");
            }
            else
            {
                this.comboBox_CursorPreset.SelectedItem = "사용자 커서 (Custom)";
                this.toolTip1?.SetToolTip(this.comboBox_CursorPreset, "현재 사용자 커서: " + (this.CursorImagePath ?? string.Empty));
            }

            this.SyncBrowseCursorImageButtonState();
        }

        private void button_CursorOverlay_Enable_Click(object sender, EventArgs e)
        {
            try
            {
                this._cursorOverlayEnabled = !this._cursorOverlayEnabled;
                this.SyncCursorOverlayEnableUi();

                if (!this._cursorOverlayEnabled)
                {
                    this.HideCursorOverlay();
                }
                else if (this.mIsLoadForm && this.IsFeatureActiveNow())
                {
                    this.SetCursor();
                    this.ShowCursorOverlay();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("커서 오버레이 사용 상태 변경 실패: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Hand);
            }
        }
        #endregion
    }
}