using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TalesWeaver_Assistance
{
    public partial class Form1
    {
        #region [1. 스킬 범위 오버레이 필드 및 상태 변수]
        /// <summary>스킬 범위 오버레이를 화면 최상단에 투과 표시하는 GDI 레이어드 폼</summary>
        private GdiForm mSkillForm;
        /// <summary>현재 렌더링된 스킬 범위 도형 비트맵 캐시</summary>
        private static Bitmap mBitmap_Skill;

        /// <summary>스킬 범위 오버레이 활성화 여부 (초기화 시 true로 설정)</summary>
        private bool _skillOverlayEnabled = false;
        /// <summary>자기 중심 범위(마름모) 모드 선택 여부 (기본값: true)</summary>
        private bool SkillEnable_UserRange = true;
        /// <summary>직선 범위(타원, 사거리 1.7배 보정 및 내부 사거리 원 표시) 모드 선택 여부</summary>
        private bool SkillEnable_StraightRange;
        /// <summary>지정 범위(마우스 커서 추적 타원) 모드 선택 여부</summary>
        private bool SkillEnable_CustomRange;
        /// <summary>사용자 지정 스킬 범위 색상 (null이면 모드별 기본색: Cyan/Orange/Red 사용)</summary>
        private Color? Skill_CustomColor = null;
        /// <summary>직선 범위 모드 시 겹쳐 그리는 사거리 외곽선 원 색상 (기본값: White)</summary>
        private Color Skill_AttackRangeColor = Color.White;
        /// <summary>범위 연마 효과 적용 여부 (유효 범위 +20, 세로 +100px 보정)</summary>
        private bool Skill_RangeExtension;
        /// <summary>불시엔 아이템 효과 적용 여부 (유효 범위 +7, 비직선 모드 시 세로 +100px 보정)</summary>
        private bool Skill_RangeExtensionItem;
        /// <summary>사용자 입력 기준 스킬 범위 값 (유효 입력 범위: 30 ~ 60, 기본값: 44)</summary>
        private int Skill_Range;
        /// <summary>직선 범위 모드 내 사거리 외곽선 원의 기준 값 (0 ~ Skill_Range, 기본값: DEFAULT_SKILL_ATTACK_RANGE)</summary>
        private int Skill_AttackRange = DEFAULT_SKILL_ATTACK_RANGE;
        /// <summary>계산된 스킬 범위 오버레이 가로 픽셀 크기 (세로 크기의 2배)</summary>
        private int Skill_RangeWidth;
        /// <summary>계산된 스킬 범위 오버레이 세로 픽셀 크기</summary>
        private int Skill_RangeHeight;
        /// <summary>스킬 범위 오버레이 전체 불투명도 값 (초기값: 100, UI 트랙바 범위: 0 ~ 200)</summary>
        private byte Skill_RangeOpacity;
        /// <summary>스킬 범위 세로 픽셀 최소 제한값 (기본값: 300px)</summary>
        private int Skill_Range_Min;
        /// <summary>스킬 범위 세로 픽셀 최대 제한값 (기본값: 1280px)</summary>
        private int Skill_Range_Max;
        /// <summary>INI 로드 시 SkillOverlay_Enable 키가 명시적으로 존재했는지 기록하는 내부 플래그 (구버전 INI 하위 호환용)</summary>
        private bool _hasExplicitSkillOverlayEnableInIni;
        /// <summary>스킬 범위 오버레이 활성/비활성 토글 단축키 (기본값: Keys.None)</summary>
        private Keys _skillOverlayHotkey = Keys.None;
        /// <summary>단축키 입력 박스에서 새 단축키 입력을 대기 중인지 여부</summary>
        private bool _isCapturingSkillOverlayHotkey = false;
        #endregion

        #region [2. 스킬 범위 모듈 초기화 및 해제]
        /// <summary>
        /// 스킬 범위 오버레이 폼 인스턴스와 기본 설정값(오버레이 활성, 자기 중심 모드, 범위 44, 불투명도 100 등)을 초기화합니다.
        /// </summary>
        private void InitializeSkillModule()
        {
            this.mSkillForm = new GdiForm();
            this._skillOverlayEnabled = true;
            this._hasExplicitSkillOverlayEnableInIni = false;
            this._skillOverlayHotkey = Keys.None;
            this._isCapturingSkillOverlayHotkey = false;
            this.SkillEnable_UserRange = true;
            this.SkillEnable_StraightRange = false;
            this.SkillEnable_CustomRange = false;
            this.Skill_CustomColor = null;
            this.Skill_AttackRangeColor = Color.White;
            this.Skill_Range = 44;
            this.Skill_AttackRange = DEFAULT_SKILL_ATTACK_RANGE;
            this.Skill_RangeHeight = this.Skill_Range * 10;
            this.Skill_RangeWidth = this.Skill_RangeHeight * 2;
            this.Skill_RangeOpacity = 100;
            this.Skill_Range_Min = 300;
            this.Skill_Range_Max = 1280;
        }

        /// <summary>
        /// 스킬 범위 오버레이가 활성화되어 있고, 세 가지 범위 모드 중 하나 이상이 선택된 상태인지 확인합니다.
        /// </summary>
        /// <returns>오버레이를 화면에 렌더링할 수 있는 상태이면 <c>true</c>, 아니면 <c>false</c></returns>
        private bool IsAnySkillModeActive()
        {
            return this._skillOverlayEnabled
                && (this.SkillEnable_UserRange || this.SkillEnable_StraightRange || this.SkillEnable_CustomRange);
        }

        /// <summary>
        /// 스킬 범위 오버레이 활성/비활성 토글 버튼의 텍스트("활성"/"비활성")와 배경·전경 색상을 현재 상태에 맞게 동기화합니다.
        /// </summary>
        private void SyncSkillOverlayEnableUi()
        {
            if (this.button_SkillOverlay_Enable == null) return;

            this.button_SkillOverlay_Enable.UseVisualStyleBackColor = false;
            if (this._skillOverlayEnabled)
            {
                this.button_SkillOverlay_Enable.Text = "활성";
                this.button_SkillOverlay_Enable.BackColor = StormyIceTint;
                this.button_SkillOverlay_Enable.ForeColor = StormyDarkNavy;
            }
            else
            {
                this.button_SkillOverlay_Enable.Text = "비활성";
                this.button_SkillOverlay_Enable.BackColor = StormyCardBg;
                this.button_SkillOverlay_Enable.ForeColor = StormySteel;
            }
        }

        /// <summary>
        /// <see cref="Keys"/> 플래그 조합(Ctrl, Alt, Shift + 주 키)을 UI 표시용 문자열(예: "Ctrl + Shift + F1")로 변환합니다.
        /// 스킬 범위 오버레이 및 퀵슬롯 단축키 UI에서 공용으로 사용됩니다.
        /// </summary>
        /// <param name="hotkey">변환할 단축키 조합</param>
        /// <returns>지정된 키가 없으면 "단축키 입력", 있으면 조합 문자열</returns>
        private static string FormatHotkeyText(Keys hotkey)
        {
            if (hotkey == Keys.None) return "단축키 입력";

            Keys modifiers = hotkey & Keys.Modifiers;
            Keys mainKey = hotkey & Keys.KeyCode;

            if (mainKey == Keys.None) return "단축키 입력";

            System.Collections.Generic.List<string> parts = new System.Collections.Generic.List<string>();
            if ((modifiers & Keys.Control) == Keys.Control) parts.Add("Ctrl");
            if ((modifiers & Keys.Alt) == Keys.Alt) parts.Add("Alt");
            if ((modifiers & Keys.Shift) == Keys.Shift) parts.Add("Shift");
            parts.Add(mainKey.ToString());

            return string.Join(" + ", parts);
        }

        /// <summary>
        /// 현재 단축키 설정값 및 키 입력 대기 상태에 따라 단축키 입력 박스의 텍스트와 강조 배경색을 갱신합니다.
        /// </summary>
        private void SyncSkillOverlayHotkeyUi()
        {
            if (this.textBox_SkillOverlay_Hotkey == null) return;

            if (this._isCapturingSkillOverlayHotkey)
            {
                this.textBox_SkillOverlay_Hotkey.Text = "키 입력 대기...";
                this.textBox_SkillOverlay_Hotkey.BackColor = Color.FromArgb(255, 248, 220);
                return;
            }

            this.textBox_SkillOverlay_Hotkey.BackColor = SystemColors.Window;
            this.textBox_SkillOverlay_Hotkey.Text = FormatHotkeyText(this._skillOverlayHotkey);
        }

        /// <summary>
        /// 현재 WinForms 기준 눌려 있는 수식키(Ctrl, Alt, Shift) 플래그를 조합해 반환합니다.
        /// </summary>
        /// <returns>눌려 있는 수식키 <see cref="Keys"/> 비트 플래그</returns>
        private static Keys GetCurrentModifierKeys()
        {
            Keys mods = Keys.None;
            if ((Control.ModifierKeys & Keys.Control) == Keys.Control) mods |= Keys.Control;
            if ((Control.ModifierKeys & Keys.Alt) == Keys.Alt) mods |= Keys.Alt;
            if ((Control.ModifierKeys & Keys.Shift) == Keys.Shift) mods |= Keys.Shift;
            return mods;
        }

        /// <summary>
        /// 전역 저수준 키보드 후크에서 전달된 주 키 코드와 현재 수식키 상태를 조합하여
        /// 등록된 스킬 범위 오버레이 단축키와 일치하면 오버레이 사용 상태를 토글합니다.
        /// </summary>
        /// <param name="keyCode">감지된 가상 키 코드</param>
        /// <returns>단축키가 일치하여 토글 동작을 수행했으면 <c>true</c>, 아니면 <c>false</c></returns>
        private bool TryToggleSkillOverlayByHotkey(Keys keyCode)
        {
            if (this.IsDisposed || !this.IsHandleCreated) return false;

            Keys mainKey = keyCode & Keys.KeyCode;
            if (mainKey == Keys.None ||
                mainKey == Keys.ShiftKey || mainKey == Keys.ControlKey || mainKey == Keys.Menu ||
                mainKey == Keys.LShiftKey || mainKey == Keys.RShiftKey ||
                mainKey == Keys.LControlKey || mainKey == Keys.RControlKey ||
                mainKey == Keys.LMenu || mainKey == Keys.RMenu)
            {
                return false;
            }

            Keys currentModifiers = GetCurrentModifierKeys();
            Keys combinedPressed = currentModifiers | mainKey;

            if (this.InvokeRequired)
            {
                bool isCapturing = this._isCapturingSkillOverlayHotkey;
                Keys targetHotkey = this._skillOverlayHotkey;
                if (isCapturing || targetHotkey == Keys.None || combinedPressed != targetHotkey)
                {
                    return false;
                }

                this.BeginInvoke(new Action(() =>
                {
                    if (this.IsDisposed || this._isCapturingSkillOverlayHotkey || this._skillOverlayHotkey != combinedPressed)
                    {
                        return;
                    }
                    this.button_SkillOverlay_Enable_Click(this.button_SkillOverlay_Enable, EventArgs.Empty);
                }));
                return true;
            }

            if (this._isCapturingSkillOverlayHotkey) return false;
            if (this._skillOverlayHotkey == Keys.None) return false;
            if (combinedPressed != this._skillOverlayHotkey) return false;

            this.button_SkillOverlay_Enable_Click(this.button_SkillOverlay_Enable, EventArgs.Empty);
            return true;
        }

        /// <summary>
        /// <c>Form1_Load</c> 시점에 로드된 설정값을 바탕으로 스킬 범위 그룹 내 모든 UI 컨트롤(토글, 라디오, 체크박스, 입력창, 트랙바, 색상, 단축키)을 초기화합니다.
        /// </summary>
        private void InitSkillUiOnLoad()
        {
            this.SyncSkillOverlayEnableUi();
            if (this.textBox_Skill_Range != null) this.textBox_Skill_Range.Text = this.Skill_Range.ToString();
            if (this.textBox_Skill_AttackRange != null) this.textBox_Skill_AttackRange.Text = this.Skill_AttackRange.ToString();
            if (this.checkBox_Skill_RangeExtension != null) this.checkBox_Skill_RangeExtension.Checked = this.Skill_RangeExtension;
            if (this.checkBox_Skill_RangeExtensionItem != null) this.checkBox_Skill_RangeExtensionItem.Checked = this.Skill_RangeExtensionItem;
            if (this.radioButton_Skill_UserRange != null) this.radioButton_Skill_UserRange.Checked = this.SkillEnable_UserRange;
            if (this.radioButton_Skill_StraightRange != null) this.radioButton_Skill_StraightRange.Checked = this.SkillEnable_StraightRange;
            if (this.radioButton_Skill_CustomRange != null) this.radioButton_Skill_CustomRange.Checked = this.SkillEnable_CustomRange;
            if (this.Skill_Range_Opacity != null)
            {
                int opacityVal = Math.Max(this.Skill_Range_Opacity.Minimum, Math.Min(this.Skill_Range_Opacity.Maximum, (int)this.Skill_RangeOpacity));
                this.Skill_Range_Opacity.Value = opacityVal;
            }

            this.SyncAttackRangeControlState();
            this.SyncSkillColorButtonUi();
            this.SyncSkillOverlayHotkeyUi();
            this.SyncAttackRangeColorButtonUi();
        }

        /// <summary>
        /// <c>Form1_Shown</c> 시점에 초기 로드가 누락된 경우 주요 스킬 범위 UI 컨트롤 상태를 재동기화합니다.
        /// </summary>
        private void InitSkillUiOnShown()
        {
            this.SyncSkillOverlayEnableUi();
            if (this.textBox_Skill_Range != null) this.textBox_Skill_Range.Text = this.Skill_Range.ToString();
            if (this.textBox_Skill_AttackRange != null) this.textBox_Skill_AttackRange.Text = this.Skill_AttackRange.ToString();
            if (this.checkBox_Skill_RangeExtension != null) this.checkBox_Skill_RangeExtension.Checked = this.Skill_RangeExtension;
            if (this.checkBox_Skill_RangeExtensionItem != null) this.checkBox_Skill_RangeExtensionItem.Checked = this.Skill_RangeExtensionItem;
            if (this.Skill_Range_Opacity != null)
            {
                int opacityVal = Math.Max(this.Skill_Range_Opacity.Minimum, Math.Min(this.Skill_Range_Opacity.Maximum, (int)this.Skill_RangeOpacity));
                this.Skill_Range_Opacity.Value = opacityVal;
            }

            this.SyncAttackRangeControlState();
            this.SyncSkillColorButtonUi();
            this.SyncSkillOverlayHotkeyUi();
            this.SyncAttackRangeColorButtonUi();
        }

        /// <summary>
        /// 폼 종료 시 스킬 범위 오버레이 폼과 정적 비트맵 캐시 리소스를 숨기고 해제합니다.
        /// </summary>
        private void DisposeSkillModule()
        {
            if (this.mSkillForm != null)
            {
                if (!this.mSkillForm.IsDisposed)
                {
                    this.mSkillForm.Hide();
                    this.mSkillForm.Dispose();
                }
                this.mSkillForm = null;
            }
            if (Form1.mBitmap_Skill != null)
            {
                Form1.mBitmap_Skill.Dispose();
                Form1.mBitmap_Skill = null;
            }
        }
        #endregion

        #region [3. 스킬 범위 오버레이 위치 계산, 표시 및 추적]
        /// <summary>
        /// 스킬 범위 오버레이 배치의 기준이 되는 사각형 영역을 조회합니다.
        /// 대상 게임 창(InphaseNXD)이 유효하면 해당 클라이언트 영역의 화면 좌표를, 그렇지 않으면 주 모니터 전체 영역을 반환합니다.
        /// </summary>
        /// <param name="referenceRect">조회된 화면 기준 사각형</param>
        /// <returns>게임 클라이언트 영역을 정상 조회했으면 <c>true</c>, 주 모니터로 대체되었으면 <c>false</c></returns>
        private bool TryGetSkillReferenceBounds(out Rectangle referenceRect)
        {
            IntPtr targetHwnd = this.GetTargetProcessWindowHandle();
            if (targetHwnd != IntPtr.Zero && GetClientRect(targetHwnd, out RECT clientRect))
            {
                int clientWidth = clientRect.Right - clientRect.Left;
                int clientHeight = clientRect.Bottom - clientRect.Top;
                if (clientWidth > 0 && clientHeight > 0)
                {
                    Point topLeft = new Point(clientRect.Left, clientRect.Top);
                    if (ClientToScreen(targetHwnd, ref topLeft))
                    {
                        referenceRect = new Rectangle(topLeft.X, topLeft.Y, clientWidth, clientHeight);
                        return true;
                    }
                }
            }

            referenceRect = Screen.PrimaryScreen.Bounds;
            return false;
        }

        /// <summary>
        /// 스킬 범위 오버레이 폼이 표시 중이면 화면에서 숨깁니다.
        /// </summary>
        private void HideSkillOverlay()
        {
            if (this.mSkillForm != null && !this.mSkillForm.IsDisposed && this.mSkillForm.Visible)
            {
                this.mSkillForm.Hide();
            }
        }

        /// <summary>
        /// 스킬 범위 오버레이가 활성화되어 있고 렌더링된 비트맵이 준비된 경우 오버레이를 화면에 표시합니다.
        /// </summary>
        private void ShowSkillOverlayIfEnabled()
        {
            if (this.IsAnySkillModeActive() && this.mSkillForm != null && !this.mSkillForm.IsDisposed && Form1.mBitmap_Skill != null)
            {
                this.PositionAndShowSkillForm();
            }
        }

        /// <summary>
        /// 지정 범위 모드(<see cref="SkillEnable_CustomRange"/>) 활성 시 마우스 커서 좌표를 중심으로 오버레이 위치를 실시간 이동합니다.
        /// </summary>
        /// <param name="x">마우스 커서의 화면 X 좌표</param>
        /// <param name="y">마우스 커서의 화면 Y 좌표</param>
        private void UpdateCustomSkillPosition(int x, int y)
        {
            if (this._skillOverlayEnabled && this.SkillEnable_CustomRange && this.mSkillForm != null && !this.mSkillForm.IsDisposed && Form1.mBitmap_Skill != null)
            {
                int width = Form1.mBitmap_Skill.Width;
                int height = Form1.mBitmap_Skill.Height;
                this.mSkillForm.Left = x - width / 2;
                this.mSkillForm.Top = y - height / 2;
            }
        }

        /// <summary>
        /// 현재 범위 모드에 따라 오버레이 좌표(자기중심·직선은 게임 화면 중앙에서 상단 30px 보정, 지정범위는 마우스 중심)를 계산하고,
        /// 포커스를 빼앗지 않는 상태(<c>SW_SHOWNOACTIVATE</c>)로 비트맵과 위치를 반영한 뒤 커서 오버레이 아래 Z-순서로 정렬합니다.
        /// </summary>
        private void PositionAndShowSkillForm()
        {
            if (this.mSkillForm == null || this.mSkillForm.IsDisposed || Form1.mBitmap_Skill == null) return;

            int width = Form1.mBitmap_Skill.Width;
            int height = Form1.mBitmap_Skill.Height;

            // 캐릭터 중심 위치 보정을 위해 기준 영역 중앙에서 Y축으로 30px 위로 배치
            this.TryGetSkillReferenceBounds(out Rectangle refBounds);
            int left = refBounds.Left + (refBounds.Width - width) / 2;
            int top = refBounds.Top + (refBounds.Height - height) / 2 - 30;

            // 지정 범위 모드일 경우 현재 마우스 커서 좌표를 중심으로 오버라이드
            if (this.SkillEnable_CustomRange)
            {
                Point cursorPos = Control.MousePosition;
                left = cursorPos.X - width / 2;
                top = cursorPos.Y - height / 2;
            }

            if (!this.mSkillForm.IsHandleCreated)
            {
                IntPtr _ = this.mSkillForm.Handle;
            }
            ShowWindow(this.mSkillForm.Handle, SW_SHOWNOACTIVATE);
            this.mSkillForm.Location = new Point(left, top);
            this.mSkillForm.SetBitmap(Form1.mBitmap_Skill, this.Skill_RangeOpacity);
            this.mSkillForm.Location = new Point(left, top);
            this.EnsureCursorOverlayAboveOverlay();
        }
        #endregion

        #region [4. 스킬 범위 색상/컨트롤 동기화, 렌더링 및 설정 적용/로드]
        /// <summary>
        /// 직선 범위 모드(<see cref="SkillEnable_StraightRange"/>) 선택 여부에 따라 사거리 입력창, 라벨, 사거리 원 색상 버튼의 활성 상태를 제어합니다.
        /// </summary>
        private void SyncAttackRangeControlState()
        {
            bool enabled = this.SkillEnable_StraightRange;
            if (this.textBox_Skill_AttackRange != null)
            {
                this.textBox_Skill_AttackRange.Enabled = enabled;
            }
            if (this.label_Skill_AttackRange != null)
            {
                this.label_Skill_AttackRange.Enabled = enabled;
            }
            if (this.button_Skill_AttackRangeColor != null)
            {
                this.button_Skill_AttackRangeColor.Enabled = enabled;
            }
        }

        /// <summary>
        /// 배경색의 인지 휘도(ITU-R BT.601 기준)를 계산하여 가독성이 높은 전경 텍스트 색상(검정 또는 흰색)을 반환합니다.
        /// </summary>
        /// <param name="backgroundColor">버튼 등의 배경색</param>
        /// <returns>밝은 배경이면 <see cref="Color.Black"/>, 어두운 배경이면 <see cref="Color.White"/></returns>
        private static Color GetContrastingForeColor(Color backgroundColor)
        {
            int brightness = (backgroundColor.R * 299 + backgroundColor.G * 587 + backgroundColor.B * 114) / 1000;
            return brightness >= 128 ? Color.Black : Color.White;
        }

        /// <summary>
        /// 현재 적용할 스킬 범위 도형 색상을 반환합니다.
        /// 사용자 지정 색상이 설정되어 있으면 우선 반환하며, 없으면 모드별 기본색(직선: 주황, 지정: 빨강, 자기중심: 시안)을 반환합니다.
        /// </summary>
        /// <returns>렌더링에 사용할 <see cref="Color"/></returns>
        private Color GetActiveSkillRangeColor()
        {
            if (this.Skill_CustomColor.HasValue)
            {
                return this.Skill_CustomColor.Value;
            }
            if (this.SkillEnable_StraightRange)
            {
                return Color.Orange;
            }
            if (this.SkillEnable_CustomRange)
            {
                return Color.Red;
            }
            return Color.Cyan;
        }

        /// <summary>
        /// 스킬 범위 색상 선택 버튼의 배경색과 대비 전경색을 현재 활성 색상에 맞게 동기화합니다.
        /// </summary>
        private void SyncSkillColorButtonUi()
        {
            if (this.button_Skill_RangeColor == null) return;

            Color c = this.GetActiveSkillRangeColor();
            this.button_Skill_RangeColor.UseVisualStyleBackColor = false;
            this.button_Skill_RangeColor.BackColor = c;
            this.button_Skill_RangeColor.ForeColor = GetContrastingForeColor(c);
        }

        /// <summary>
        /// 직선 모드 내 사거리 외곽선 원 색상 버튼의 배경색과 대비 전경색을 현재 설정 색상에 맞게 동기화합니다.
        /// </summary>
        private void SyncAttackRangeColorButtonUi()
        {
            if (this.button_Skill_AttackRangeColor == null) return;

            Color c = this.Skill_AttackRangeColor;
            this.button_Skill_AttackRangeColor.UseVisualStyleBackColor = false;
            this.button_Skill_AttackRangeColor.BackColor = c;
            this.button_Skill_AttackRangeColor.ForeColor = GetContrastingForeColor(c);
        }

        /// <summary>
        /// UI 입력창의 스킬 범위값(30~60) 및 직선 사거리값(0~Skill_Range)의 유효성을 검증·보정한 뒤 스킬 범위 도형을 다시 렌더링합니다.
        /// </summary>
        private void ApplySkillSettingsFromUi()
        {
            int skillRange = 44;
            if (this.textBox_Skill_Range != null)
            {
                if (!int.TryParse(this.textBox_Skill_Range.Text, out skillRange) || skillRange < 30 || skillRange > 60)
                {
                    MessageBox.Show("30 ~ 60 숫자만 입력 가능합니다.");
                    if (skillRange < 30) skillRange = 30;
                    else if (skillRange > 60) skillRange = 60;
                    this.textBox_Skill_Range.Text = skillRange.ToString();
                }
            }
            this.Skill_Range = skillRange;

            int attackRange = DEFAULT_SKILL_ATTACK_RANGE;
            if (this.textBox_Skill_AttackRange != null)
            {
                if (!int.TryParse(this.textBox_Skill_AttackRange.Text, out attackRange) || attackRange < 0)
                {
                    MessageBox.Show("사거리는 0 이상의 숫자만 입력 가능합니다.");
                    attackRange = Math.Min(DEFAULT_SKILL_ATTACK_RANGE, this.Skill_Range);
                }
                if (attackRange > this.Skill_Range)
                {
                    MessageBox.Show($"사거리는 직선 범위({this.Skill_Range})보다 클 수 없습니다.");
                    attackRange = this.Skill_Range;
                }
                this.textBox_Skill_AttackRange.Text = attackRange.ToString();
            }
            else if (attackRange > this.Skill_Range)
            {
                attackRange = this.Skill_Range;
            }
            this.Skill_AttackRange = attackRange;

            this.SetSkillShape();
        }

        /// <summary>
        /// INI 설정 파일의 단일 키-값 쌍이 스킬 범위 모듈 항목에 해당하면 파싱하여 필드에 반영합니다.
        /// </summary>
        /// <param name="key">INI 설정 키 이름</param>
        /// <param name="value">INI 설정 값 문자열</param>
        /// <returns>해당 키를 처리했으면 <c>true</c>, 다른 모듈 키이면 <c>false</c></returns>
        private bool TryLoadSkillSetting(string key, string value)
        {
            if (key == "SkillOverlay_Enable" && bool.TryParse(value, out bool parsedOverlayEnable))
            {
                this._skillOverlayEnabled = parsedOverlayEnable;
                this._hasExplicitSkillOverlayEnableInIni = true;
                return true;
            }
            if (key == "SkillOverlay_Hotkey" && int.TryParse(value, out int parsedHotkey))
            {
                this._skillOverlayHotkey = (Keys)parsedHotkey;
                return true;
            }
            if (key == "SkillEnable_UserRange" && bool.TryParse(value, out bool parsedUserRange))
            {
                this.SkillEnable_UserRange = parsedUserRange;
                if (!this._hasExplicitSkillOverlayEnableInIni && parsedUserRange) this._skillOverlayEnabled = true;
                return true;
            }
            if (key == "SkillEnable_StraightRange" && bool.TryParse(value, out bool parsedStraightRange))
            {
                this.SkillEnable_StraightRange = parsedStraightRange;
                if (!this._hasExplicitSkillOverlayEnableInIni && parsedStraightRange) this._skillOverlayEnabled = true;
                return true;
            }
            if (key == "SkillEnable_CustomRange" && bool.TryParse(value, out bool parsedCustomRange))
            {
                this.SkillEnable_CustomRange = parsedCustomRange;
                if (!this._hasExplicitSkillOverlayEnableInIni && parsedCustomRange) this._skillOverlayEnabled = true;
                return true;
            }
            if (key == "Skill_RangeColor" && !string.IsNullOrEmpty(value) && !string.Equals(value, "Default", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    Color parsedColor = ColorTranslator.FromHtml(value);
                    if (!parsedColor.IsEmpty)
                    {
                        this.Skill_CustomColor = parsedColor;
                    }
                }
                catch
                {
                }
                return true;
            }
            if (key == "Skill_AttackRangeColor" && !string.IsNullOrEmpty(value))
            {
                try
                {
                    Color parsedAttackColor = ColorTranslator.FromHtml(value);
                    if (!parsedAttackColor.IsEmpty)
                    {
                        this.Skill_AttackRangeColor = parsedAttackColor;
                    }
                }
                catch
                {
                }
                return true;
            }
            if (key == "Skill_RangeExtension" && bool.TryParse(value, out bool parsedRangeExtension))
            {
                this.Skill_RangeExtension = parsedRangeExtension;
                return true;
            }
            if (key == "Skill_RangeExtensionItem" && bool.TryParse(value, out bool parsedRangeExtensionItem))
            {
                this.Skill_RangeExtensionItem = parsedRangeExtensionItem;
                return true;
            }
            if (key == "Skill_Range" && int.TryParse(value, out int parsedSkillRange))
            {
                this.Skill_Range = parsedSkillRange;
                return true;
            }
            if (key == "Skill_AttackRange" && int.TryParse(value, out int parsedAttackRange))
            {
                this.Skill_AttackRange = parsedAttackRange;
                return true;
            }
            if (key == "Skill_RangeOpacity" && byte.TryParse(value, out byte parsedSkillOpacity))
            {
                this.Skill_RangeOpacity = parsedSkillOpacity;
                return true;
            }
            return false;
        }

        /// <summary>
        /// INI 로드 후 비정상 범위에 있는 스킬 범위 설정값을 안전한 기본값으로 보정하고 기본 가로·세로 픽셀 치수를 계산합니다.
        /// </summary>
        private void NormalizeSkillSettings()
        {
            if (this.Skill_AttackRangeColor.IsEmpty) this.Skill_AttackRangeColor = Color.White;
            if (this.Skill_Range <= 0) this.Skill_Range = 44;
            if (this.Skill_AttackRange < 0) this.Skill_AttackRange = DEFAULT_SKILL_ATTACK_RANGE;
            if (this.Skill_AttackRange > this.Skill_Range) this.Skill_AttackRange = this.Skill_Range;
            if (this.Skill_RangeOpacity <= 0) this.Skill_RangeOpacity = byte.MaxValue;

            int calcHeight = Math.Max(this.Skill_Range_Min, Math.Min(this.Skill_Range_Max, this.Skill_Range * 10));
            this.Skill_RangeHeight = calcHeight;
            this.Skill_RangeWidth = calcHeight * 2;
        }

        /// <summary>
        /// 현재 스킬 범위 활성화 상태, 범위 모드(자기중심 마름모 / 직선·지정 타원), 확장 옵션(범위 연마/불시엔) 및 색상을 기반으로
        /// 2:1 비율의 안티앨리어싱 도형 비트맵을 생성하고 오버레이 폼에 적용합니다.
        /// </summary>
        private void SetSkillShape()
        {
            try
            {
                this.SyncSkillOverlayEnableUi();
                this.SyncAttackRangeControlState();
                this.SyncSkillColorButtonUi();
                this.SyncAttackRangeColorButtonUi();

                if (!this.IsAnySkillModeActive())
                {
                    if (this.mSkillForm != null && !this.mSkillForm.IsDisposed)
                    {
                        this.mSkillForm.Hide();
                    }
                    if (Form1.mBitmap_Skill != null)
                    {
                        Form1.mBitmap_Skill.Dispose();
                        Form1.mBitmap_Skill = null;
                    }
                    return;
                }

                Color activeColor = this.GetActiveSkillRangeColor();

                // 1. 모드 및 확장 옵션(범위 연마 +20, 불시엔 +7)에 따른 유효 사거리 계산
                int effectiveRange = this.Skill_Range;
                bool isExtChecked = (this.checkBox_Skill_RangeExtension != null && this.checkBox_Skill_RangeExtension.Checked);
                bool isItemChecked = (this.checkBox_Skill_RangeExtensionItem != null && this.checkBox_Skill_RangeExtensionItem.Checked);

                if (this.SkillEnable_StraightRange)
                {
                    effectiveRange = (int)(effectiveRange * 1.7);
                }
                if (isExtChecked)
                {
                    effectiveRange += 20;
                }
                if (isItemChecked)
                {
                    effectiveRange += 7;
                }

                // 2. 쿼터뷰(2:1) 투영 비율을 반영한 픽셀 크기 계산 및 최소/최대 범위 제한
                int pixelHeight = effectiveRange * 10;
                if (isExtChecked || (isItemChecked && !this.SkillEnable_StraightRange))
                {
                    pixelHeight += 100;
                }

                pixelHeight = Math.Max(1, Math.Max(this.Skill_Range_Min, Math.Min(this.Skill_Range_Max, pixelHeight)));

                int shapeWidth = Math.Max(1, pixelHeight * 2);
                int shapeHeight = Math.Max(1, pixelHeight);
                this.Skill_RangeWidth = shapeWidth;

                // 3. 2px 외곽선 잘림 방지를 위해 상하좌우 2px씩 총 4px 여유를 둔 비트맵 생성 및 렌더링
                Bitmap image = new Bitmap(shapeWidth + 4, shapeHeight + 4);
                using (Graphics graphics = Graphics.FromImage(image))
                {
                    graphics.SmoothingMode = SmoothingMode.AntiAlias;

                    using (SolidBrush solidBrush = new SolidBrush(Color.FromArgb(100, activeColor)))
                    using (Pen pen = new Pen(activeColor, 2f))
                    {
                        if (this.SkillEnable_UserRange)
                        {
                            // 자기 중심 범위: 상·우·하·좌 4개 꼭짓점으로 마름모 렌더링
                            PointF[] points = new PointF[]
                            {
                                new PointF((float)shapeWidth / 2f + 2f, 2f),
                                new PointF((float)(shapeWidth + 2), (float)shapeHeight / 2f + 2f),
                                new PointF((float)shapeWidth / 2f + 2f, (float)(shapeHeight + 2)),
                                new PointF(2f, (float)shapeHeight / 2f + 2f)
                            };
                            graphics.FillPolygon(solidBrush, points);
                            graphics.DrawPolygon(pen, points);
                        }
                        else if (this.SkillEnable_StraightRange || this.SkillEnable_CustomRange)
                        {
                            // 직선 범위 및 지정 범위: 2:1 비율 타원 렌더링
                            graphics.FillEllipse(solidBrush, 2f, 2f, (float)shapeWidth, (float)shapeHeight);
                            graphics.DrawEllipse(pen, 2f, 2f, (float)shapeWidth, (float)shapeHeight);

                            if (this.SkillEnable_StraightRange)
                            {
                                // 직선 범위 전용: 내접하는 사거리 기준 외곽선 타원을 중앙 정렬하여 추가로 그림
                                int clampedAttackRange = Math.Max(0, Math.Min(this.Skill_Range, this.Skill_AttackRange));
                                int attackEffectiveRange = (int)(clampedAttackRange * 1.7);
                                if (isExtChecked)
                                {
                                    attackEffectiveRange += 20;
                                }
                                if (isItemChecked)
                                {
                                    attackEffectiveRange += 7;
                                }

                                int attackHeight = Math.Max(
                                    1,
                                    Math.Max(
                                        this.Skill_Range_Min,
                                        Math.Min(shapeHeight, attackEffectiveRange * 10)));
                                int attackWidth = Math.Max(1, Math.Min(shapeWidth, attackHeight * 2));

                                float circleLeft = 2f + (shapeWidth - attackWidth) / 2f;
                                float circleTop = 2f + (shapeHeight - attackHeight) / 2f;

                                using (Pen attackOutlinePen = new Pen(this.Skill_AttackRangeColor, 2f))
                                {
                                    graphics.DrawEllipse(attackOutlinePen, circleLeft, circleTop, (float)attackWidth, (float)attackHeight);
                                }
                            }
                        }
                    }
                }

                // 4. 비트맵 캐시 교체 후 현재 포커스 활성 조건에 따라 오버레이 표시 또는 숨김 처리
                Bitmap previousSkillBitmap = Form1.mBitmap_Skill;
                Form1.mBitmap_Skill = image;

                if (this.mIsLoadForm && this.IsFeatureActiveNow())
                {
                    this.PositionAndShowSkillForm();
                }
                else if (this.mSkillForm != null && !this.mSkillForm.IsDisposed)
                {
                    this.mSkillForm.Hide();
                }

                if (previousSkillBitmap != null && !ReferenceEquals(previousSkillBitmap, image))
                {
                    previousSkillBitmap.Dispose();
                }
            }
            catch
            {
            }
        }
        #endregion

        #region [5. 스킬 범위 UI 이벤트 핸들러]
        /// <summary>
        /// 스킬 범위 오버레이 활성/비활성 토글 버튼 클릭 시 상태를 반전하고 오버레이 표시 여부를 즉시 갱신합니다.
        /// </summary>
        private void button_SkillOverlay_Enable_Click(object sender, EventArgs e)
        {
            try
            {
                this._skillOverlayEnabled = !this._skillOverlayEnabled;
                this.SyncSkillOverlayEnableUi();

                if (!this._skillOverlayEnabled)
                {
                    this.HideSkillOverlay();
                }

                this.SetSkillShape();
            }
            catch (Exception ex)
            {
                MessageBox.Show("스킬 범위 오버레이 사용 상태 변경 실패: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Hand);
            }
        }

        /// <summary>
        /// 스킬 범위 색상 버튼 클릭 시 색상 선택 대화상자를 열어 사용자 지정 색상을 적용하고 도형을 다시 그립니다.
        /// </summary>
        private void button_Skill_RangeColor_Click(object sender, EventArgs e)
        {
            try
            {
                this.ReleaseCursorClip();
                using (ColorDialog dialog = new ColorDialog())
                {
                    dialog.FullOpen = true;
                    dialog.Color = this.GetActiveSkillRangeColor();

                    if (dialog.ShowDialog(this) == DialogResult.OK)
                    {
                        this.Skill_CustomColor = dialog.Color;
                        this.SyncSkillColorButtonUi();
                        this.SetSkillShape();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("색상 변경 실패: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Hand);
            }
            finally
            {
                this.SyncCursorClipState();
            }
        }

        /// <summary>
        /// 사거리 원 색상 버튼 클릭 시 색상 선택 대화상자를 열어 직선 모드 내 사거리 외곽선 원 색상을 변경합니다.
        /// </summary>
        private void button_Skill_AttackRangeColor_Click(object sender, EventArgs e)
        {
            try
            {
                this.ReleaseCursorClip();
                using (ColorDialog dialog = new ColorDialog())
                {
                    dialog.FullOpen = true;
                    dialog.Color = this.Skill_AttackRangeColor;

                    if (dialog.ShowDialog(this) == DialogResult.OK)
                    {
                        this.Skill_AttackRangeColor = dialog.Color;
                        this.SyncAttackRangeColorButtonUi();
                        this.SetSkillShape();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("사거리 원 색상 변경 실패: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Hand);
            }
            finally
            {
                this.SyncCursorClipState();
            }
        }

        /// <summary>
        /// '자기중심' 라디오 버튼 선택 시 다른 범위 모드를 해제하고 마름모 오버레이로 전환합니다.
        /// </summary>
        private void radioButton_SkillEnable_UserRange_CheckedChanged(object sender, EventArgs e)
        {
            try
            {
                if (this.radioButton_Skill_UserRange != null)
                {
                    this.SkillEnable_UserRange = this.radioButton_Skill_UserRange.Checked;
                }
                if (this.SkillEnable_UserRange)
                {
                    this.SkillEnable_StraightRange = false;
                    this.SkillEnable_CustomRange = false;
                }
                this.SyncAttackRangeControlState();

                if (this.textBox_Skill_Range != null && int.TryParse(this.textBox_Skill_Range.Text, out int range))
                {
                    int height = Math.Max(this.Skill_Range_Min, Math.Min(this.Skill_Range_Max, range * 10));
                    this.Skill_RangeHeight = height;
                    this.Skill_RangeWidth = height * 2;
                }
                this.SetSkillShape();
            }
            catch (Exception ex)
            {
                MessageBox.Show("설정 적용 실패: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Hand);
            }
        }

        /// <summary>
        /// '직선범위 (길이)' 라디오 버튼 선택 시 다른 범위 모드를 해제하고 사거리 원 관련 컨트롤을 활성화한 뒤 직선 오버레이로 전환합니다.
        /// </summary>
        private void radioButton_Skill_StraightRange_CheckedChanged(object sender, EventArgs e)
        {
            try
            {
                if (this.radioButton_Skill_StraightRange != null)
                {
                    this.SkillEnable_StraightRange = this.radioButton_Skill_StraightRange.Checked;
                }
                if (this.SkillEnable_StraightRange)
                {
                    this.SkillEnable_UserRange = false;
                    this.SkillEnable_CustomRange = false;
                }
                this.SyncAttackRangeControlState();

                if (this.textBox_Skill_Range != null && int.TryParse(this.textBox_Skill_Range.Text, out int range))
                {
                    int height = Math.Max(this.Skill_Range_Min, Math.Min(this.Skill_Range_Max, range * 10));
                    this.Skill_RangeHeight = height;
                    this.Skill_RangeWidth = height * 2;
                }
                this.SetSkillShape();
            }
            catch (Exception ex)
            {
                MessageBox.Show("설정 적용 실패: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Hand);
            }
        }

        /// <summary>
        /// '지정범위' 라디오 버튼 선택 시 다른 범위 모드를 해제하고 마우스 커서를 추적하는 타원 오버레이로 전환합니다.
        /// </summary>
        private void radioButton_Skill_CustomRange_CheckedChanged(object sender, EventArgs e)
        {
            try
            {
                if (this.radioButton_Skill_CustomRange != null)
                {
                    this.SkillEnable_CustomRange = this.radioButton_Skill_CustomRange.Checked;
                }
                if (this.SkillEnable_CustomRange)
                {
                    this.SkillEnable_UserRange = false;
                    this.SkillEnable_StraightRange = false;
                }
                this.SyncAttackRangeControlState();

                if (this.textBox_Skill_Range != null && int.TryParse(this.textBox_Skill_Range.Text, out int range))
                {
                    int height = Math.Max(this.Skill_Range_Min, Math.Min(this.Skill_Range_Max, range * 10));
                    this.Skill_RangeHeight = height;
                    this.Skill_RangeWidth = height * 2;
                }
                this.SetSkillShape();
            }
            catch (Exception ex)
            {
                MessageBox.Show("설정 적용 실패: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Hand);
            }
        }

        /// <summary>
        /// '범위 연마' 체크박스 변경 시 상태(+20 보정)를 반영하고 스킬 범위 도형을 다시 그립니다.
        /// </summary>
        private void checkBox_Skill_RangeExtension_CheckedChanged(object sender, EventArgs e)
        {
            try
            {
                if (this.checkBox_Skill_RangeExtension != null)
                {
                    this.Skill_RangeExtension = this.checkBox_Skill_RangeExtension.Checked;
                }
                this.SetSkillShape();
            }
            catch (Exception ex)
            {
                MessageBox.Show("범위 확장 설정 실패: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Hand);
            }
        }

        /// <summary>
        /// '불시엔' 체크박스 변경 시 상태(+7 보정)를 반영하고 스킬 범위 도형을 다시 그립니다.
        /// </summary>
        private void checkBox_Skill_RangeExtensionItem_CheckedChanged(object sender, EventArgs e)
        {
            try
            {
                if (this.checkBox_Skill_RangeExtensionItem != null)
                {
                    this.Skill_RangeExtensionItem = this.checkBox_Skill_RangeExtensionItem.Checked;
                }
                this.SetSkillShape();
            }
            catch (Exception ex)
            {
                MessageBox.Show("불시엔 설정 실패: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Hand);
            }
        }

        /// <summary>
        /// 스킬 범위 투명도 트랙바 스크롤 시 불투명도 값(0~200)을 갱신하고 오버레이를 다시 렌더링합니다.
        /// </summary>
        private void Skill_RangeOpacity_Scroll(object sender, EventArgs e)
        {
            try
            {
                if (sender is TrackBar trackBar)
                {
                    this.Skill_RangeOpacity = (byte)trackBar.Value;
                    this.SetSkillShape();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("투명도 조절 중 오류 발생: " + ex.Message);
            }
        }

        /// <summary>
        /// 단축키 지정 텍스트박스 클릭 시 단축키 입력 대기 모드(<see cref="_isCapturingSkillOverlayHotkey"/>)로 전환합니다.
        /// </summary>
        private void textBox_SkillOverlay_Hotkey_Click(object sender, EventArgs e)
        {
            this._isCapturingSkillOverlayHotkey = true;
            this.SyncSkillOverlayHotkeyUi();
            this.textBox_SkillOverlay_Hotkey?.Focus();
        }

        /// <summary>
        /// 단축키 지정 텍스트박스에서 포커스가 이탈하면 입력 대기 상태를 취소하고 기존 단축키 표시로 복구합니다.
        /// </summary>
        private void textBox_SkillOverlay_Hotkey_Leave(object sender, EventArgs e)
        {
            if (!this._isCapturingSkillOverlayHotkey) return;

            this._isCapturingSkillOverlayHotkey = false;
            this.SyncSkillOverlayHotkeyUi();
        }

        /// <summary>
        /// 단축키 입력 대기 상태에서 키 입력을 감지하여 단축키를 등록하거나(수식키 조합 지원),
        /// 단독 Esc/BackSpace/Delete 입력 시 등록된 단축키를 해제합니다.
        /// </summary>
        private void textBox_SkillOverlay_Hotkey_KeyDown(object sender, KeyEventArgs e)
        {
            if (!this._isCapturingSkillOverlayHotkey) return;

            e.Handled = true;
            e.SuppressKeyPress = true;

            Keys mainKey = e.KeyCode;

            // 단독 수식키만 누른 상태면 주 키가 입력될 때까지 대기
            if (mainKey == Keys.ShiftKey || mainKey == Keys.ControlKey || mainKey == Keys.Menu ||
                mainKey == Keys.LShiftKey || mainKey == Keys.RShiftKey ||
                mainKey == Keys.LControlKey || mainKey == Keys.RControlKey ||
                mainKey == Keys.LMenu || mainKey == Keys.RMenu)
            {
                return;
            }

            // 수식키 없이 Esc / BackSpace / Delete를 누르면 단축키 해제
            if (e.Modifiers == Keys.None && (mainKey == Keys.Escape || mainKey == Keys.Back || mainKey == Keys.Delete))
            {
                this._skillOverlayHotkey = Keys.None;
            }
            else
            {
                Keys mods = Keys.None;
                if (e.Control) mods |= Keys.Control;
                if (e.Alt) mods |= Keys.Alt;
                if (e.Shift) mods |= Keys.Shift;

                Keys combined = mods | mainKey;
                if (combined == this._quickSlotHotkey)
                {
                    MessageBox.Show("퀵슬롯 단축키와 동일한 키는 사용할 수 없습니다.", "단축키 중복", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    this._isCapturingSkillOverlayHotkey = false;
                    this.SyncSkillOverlayHotkeyUi();
                    this.ActiveControl = null;
                    return;
                }

                this._skillOverlayHotkey = combined;
            }

            this._isCapturingSkillOverlayHotkey = false;
            this.SyncSkillOverlayHotkeyUi();
            this.ActiveControl = null;
        }
        #endregion
    }
}