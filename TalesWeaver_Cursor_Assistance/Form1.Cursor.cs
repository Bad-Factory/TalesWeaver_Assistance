using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace TalesWeaver_Cursor_Assistance
{
    public partial class Form1
    {
        #region [1. 커서 오버레이 필드 및 상태 변수]
        /// <summary>커서 오버레이 사용 여부 (기본값: true = 활성)</summary>
        private bool _cursorOverlayEnabled = true;
        /// <summary>마우스 커서 오버레이를 표시하는 GDI 투명 폼</summary>
        private GdiForm mCursorForm;
        /// <summary>현재 렌더링 중인 마우스 커서 비트맵 캐시</summary>
        private static Bitmap mBitmap_Mouse;

        /// <summary>현재 적용된 커서 이미지 파일 경로(상대 경로는 실행 폴더 기준)</summary>
        private string CursorImagePath = PRESET_DEFAULT;
        /// <summary>커서 크기 배율 값 (렌더링 시 x2 픽셀 적용)</summary>
        private int CursorSize;
        /// <summary>커서 불투명도 값 (0 ~ 255)</summary>
        private byte CursorOpacity;
        /// <summary>직전 마우스 클릭(누름) 상태 캐시</summary>
        private bool _isMousePressedCached;
        #endregion

        #region [2. 커서 모듈 초기화 및 해제]
        /// <summary>
        /// 커서 오버레이 폼 및 기본 상태값을 초기화합니다.
        /// </summary>
        private void InitializeCursorModule()
        {
            this.mCursorForm = new GdiForm();
            this.CursorSize = 80;
            this.CursorOpacity = byte.MaxValue;
        }

        /// <summary>
        /// Form1_Load 시 커서 관련 UI를 초기화하고 커서 이미지를 적용합니다.
        /// </summary>
        private void InitCursorUiOnLoad()
        {
            if (this.textBox_Mouse_Size != null) this.textBox_Mouse_Size.Text = this.CursorSize.ToString();
            if (this.Mouse_Opacity != null) this.Mouse_Opacity.Value = this.CursorOpacity;

            this._isMousePressedCached = IsAnyMouseButtonPressed();
            this.UpdatePresetSelection();
            this.SetCursor();
            this.SyncCursorOverlayEnableUi();
        }

        /// <summary>
        /// Form1_Shown 시 초기화 누락 시 커서 UI를 재동기화합니다.
        /// </summary>
        private void InitCursorUiOnShown()
        {
            if (this.textBox_Mouse_Size != null) this.textBox_Mouse_Size.Text = this.CursorSize.ToString();
            if (this.Mouse_Opacity != null) this.Mouse_Opacity.Value = this.CursorOpacity;
            this.UpdatePresetSelection();
            this.SetCursor();
            this.SyncCursorOverlayEnableUi();
        }

        /// <summary>
        /// 커서 오버레이 폼 및 비트맵 리소스를 정리합니다.
        /// </summary>
        private void DisposeCursorModule()
        {
            if (this.mCursorForm != null)
            {
                this.mCursorForm.Hide();
                this.mCursorForm.Dispose();
                this.mCursorForm = null;
            }
            if (Form1.mBitmap_Mouse != null)
            {
                Form1.mBitmap_Mouse.Dispose();
                Form1.mBitmap_Mouse = null;
            }
        }
        #endregion

        #region [3. 커서 오버레이 표시, 위치 추적 및 클릭 상태 동기화]
        private void SyncCursorOverlayEnableUi()
        {
            if (this.button_CursorOverlay_Enable == null) return;

            this.button_CursorOverlay_Enable.UseVisualStyleBackColor = false;
            if (this._cursorOverlayEnabled)
            {
                this.button_CursorOverlay_Enable.Text = "활성";
                this.button_CursorOverlay_Enable.BackColor = Color.FromArgb(212, 237, 218);
                this.button_CursorOverlay_Enable.ForeColor = Color.FromArgb(21, 87, 36);
            }
            else
            {
                this.button_CursorOverlay_Enable.Text = "비활성";
                this.button_CursorOverlay_Enable.BackColor = Color.FromArgb(240, 240, 240);
                this.button_CursorOverlay_Enable.ForeColor = SystemColors.ControlText;
            }
        }

        /// <summary>
        /// 커서 오버레이를 숨깁니다.
        /// </summary>
        private void HideCursorOverlay()
        {
            if (this.mCursorForm != null && this.mCursorForm.Visible)
            {
                this.mCursorForm.Hide();
            }
        }

        /// <summary>
        /// 현재 마우스 위치에 커서 오버레이를 비활성 상태로 표시합니다.
        /// </summary>
        private void ShowCursorOverlay()
        {
            if (!this._cursorOverlayEnabled || this.mCursorForm == null || Form1.mBitmap_Mouse == null)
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

        /// <summary>
        /// 마우스 이동 좌표로 커서 오버레이 위치를 갱신합니다.
        /// </summary>
        private void UpdateCursorPosition(int x, int y)
        {
            if (!this._cursorOverlayEnabled || this.mCursorForm == null) return;

            this.mCursorForm.Left = x - 1;
            this.mCursorForm.Top = y - 1;
        }

        /// <summary>
        /// 마우스 버튼이 현재 눌려 있는지 여부를 반환합니다.
        /// </summary>
        private static bool IsAnyMouseButtonPressed()
        {
            return Control.MouseButtons != MouseButtons.None;
        }

        /// <summary>
        /// 마우스 클릭(누름) 상태가 변경되었을 때 커서 크기를 갱신합니다(클릭 중 90%).
        /// </summary>
        private void SyncMousePressStateIfChanged()
        {
            bool isPressed = IsAnyMouseButtonPressed();
            if (isPressed != this._isMousePressedCached)
            {
                this._isMousePressedCached = isPressed;
                this.SetCursor();
            }
        }
        #endregion

        #region [4. 커서 렌더링 및 설정 적용/로드]
        /// <summary>
        /// UI에서 커서 크기 및 투명도 입력값을 검증하고 적용합니다.
        /// </summary>
        private void ApplyCursorSettingsFromUi()
        {
            int cursorSize = 0;
            if (this.textBox_Mouse_Size != null && (!int.TryParse(this.textBox_Mouse_Size.Text, out cursorSize) || cursorSize == 0))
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

            this.NormalizeCursorSettings();
            this.UpdatePresetSelection();
            this._isMousePressedCached = IsAnyMouseButtonPressed();
            this.SetCursor();
        }

        /// <summary>
        /// INI 키-값이 커서 설정 항목이면 파싱하여 반영합니다.
        /// </summary>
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
            return false;
        }

        /// <summary>
        /// 커서 관련 설정값의 유효 범위를 보정합니다.
        /// </summary>
        private void NormalizeCursorSettings()
        {
            if (this.CursorSize <= 0) this.CursorSize = 20;
            if (this.CursorOpacity == 0) this.CursorOpacity = byte.MaxValue;
            if (string.IsNullOrWhiteSpace(this.CursorImagePath)) this.CursorImagePath = PRESET_DEFAULT;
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

        /// <summary>
        /// 상대/절대 경로를 실행 파일 기준 전체 경로로 변환합니다.
        /// </summary>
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

        /// <summary>
        /// 지정한 이미지 파일 경로에서 비트맵을 안전하게 읽어옵니다.
        /// </summary>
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

                // 파일 잠금을 피하기 위해 바이트 배열로 읽은 뒤 메모리 스트림에서 로드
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

        /// <summary>
        /// Form1.resx에 등록된 프리셋 리소스 또는 지정된 파일 경로에서 원본 비트맵을 로드합니다.
        /// </summary>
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

        /// <summary>
        /// 클릭(누름) 상태일 때 커서 이미지 색상을 약간 강조/변형한 새 32bpp ARGB 비트맵을 반환합니다.
        /// </summary>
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

        /// <summary>
        /// 현재 이미지 파일과 크기/투명도/클릭 상태(누름 시 90% 축소 및 색상 변화)를 바탕으로 커서 비트맵을 생성하여 오버레이 폼에 적용합니다.
        /// </summary>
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

                bool isPressed = this._isMousePressedCached;
                double pressScale = isPressed ? 0.9 : 1.0;
                int targetSize = Math.Max(1, (int)Math.Round(this.CursorSize * pressScale));

                Bitmap nextBitmap;
                using (sourceBitmap)
                using (Bitmap resizedBitmap = new Bitmap(sourceBitmap, new Size(targetSize, targetSize)))
                {
                    nextBitmap = isPressed
                        ? CreatePressedTintedBitmap(resizedBitmap)
                        : new Bitmap(resizedBitmap, new Size(resizedBitmap.Width, resizedBitmap.Height));
                }

                Bitmap previousBitmap = Form1.mBitmap_Mouse;
                Form1.mBitmap_Mouse = nextBitmap;

                if (this.mIsLoadForm && this.IsFeatureActiveNow() && this.mCursorForm != null)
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
        /// <summary>
        /// 커서 투명도 트랙바 스크롤 시 커서 불투명도를 실시간으로 변경합니다.
        /// </summary>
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

        /// <summary>
        /// "사용자 커서 (Custom)" 선택 여부에 따라 파일 선택 버튼의 활성화 상태를 동기화합니다.
        /// </summary>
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

        /// <summary>
        /// 지정한 이미지 파일 경로의 유효성을 검사하고 현재 커서 이미지로 적용합니다.
        /// </summary>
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

        /// <summary>
        /// 이미지 파일 찾아보기 버튼 클릭 시 파일 선택 대화상자를 엽니다.
        /// </summary>
        private void button_BrowseCursorImage_Click(object sender, EventArgs e)
        {
            try
            {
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
        }

        /// <summary>
        /// 커서 프리셋 콤보박스 선택 변경 시 프리셋 파일 경로를 반영하고 파일 선택 버튼 상태를 제어합니다.
        /// </summary>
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

        /// <summary>
        /// 현재 적용된 CursorImagePath 값에 맞춰 프리셋 콤보박스와 파일 선택 버튼 활성 상태를 동기화합니다.
        /// </summary>
        private void UpdatePresetSelection()
        {
            if (this.comboBox_CursorPreset == null) return;

            if (IsSameImagePath(this.CursorImagePath, PRESET_DEFAULT))
            {
                this.comboBox_CursorPreset.SelectedItem = "기본 커서 (Default)";
            }
            else if (IsSameImagePath(this.CursorImagePath, PRESET_YELLOW))
            {
                this.comboBox_CursorPreset.SelectedItem = "옐로 커서 (Yellow)";
            }
            else if (IsSameImagePath(this.CursorImagePath, PRESET_RED))
            {
                this.comboBox_CursorPreset.SelectedItem = "레드 커서 (Red)";
            }
            else
            {
                this.comboBox_CursorPreset.SelectedItem = "사용자 커서 (Custom)";
                this.comboBox_CursorPreset.Text = this.CursorImagePath ?? string.Empty;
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