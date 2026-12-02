using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace TalesWeaver_Cursor_Assistance
{
    public partial class Form1
    {
        #region [1. 퀵슬롯 빠른 사용 상수 및 상태 변수]
        /// <summary>퀵슬롯 키 간 기본 입력 지연 시간 (ms)</summary>
        private const int DEFAULT_QUICKSLOT_DELAY_MS = 100;
        /// <summary>퀵슬롯 키 간 최대 입력 지연 시간 (ms)</summary>
        private const int MAX_QUICKSLOT_DELAY_MS = 2000;
        /// <summary>F1 가상 키 코드</summary>
        private const byte VK_F1 = 0x70;
        /// <summary>F4 가상 키 코드</summary>
        private const byte VK_F4 = 0x73;
        /// <summary>Alt 가상 키 코드</summary>
        private const byte VK_MENU = 0x12;
        /// <summary>왼쪽 Alt 가상 키 코드</summary>
        private const byte VK_LMENU = 0xA4;
        /// <summary>오른쪽 Alt 가상 키 코드</summary>
        private const byte VK_RMENU = 0xA5;

        /// <summary>퀵슬롯 빠른 사용 활성화 여부</summary>
        private bool _quickSlotEnabled = true;
        /// <summary>퀵슬롯 키 간 입력 지연 시간 (ms)</summary>
        private int _quickSlotDelayMs = DEFAULT_QUICKSLOT_DELAY_MS;
        /// <summary>퀵슬롯 실행 단축키</summary>
        private Keys _quickSlotHotkey = Keys.None;
        /// <summary>단축키 입력 대기 상태 여부</summary>
        private bool _isCapturingQuickSlotHotkey = false;
        /// <summary>선택된 F1~F12 키 목록 (선택 순서 유지)</summary>
        private readonly List<Keys> _quickSlotSelectedKeys = new List<Keys>();
        /// <summary>선택 키 목록 동기화 잠금 객체</summary>
        private readonly object _quickSlotLock = new object();

        /// <summary>백그라운드 전송 작업 큐</summary>
        private readonly ConcurrentQueue<Keys[]> _quickSlotQueue = new ConcurrentQueue<Keys[]>();
        /// <summary>백그라운드 워커 깨우기 신호</summary>
        private readonly AutoResetEvent _quickSlotSignal = new AutoResetEvent(false);
        /// <summary>퀵슬롯 순차 키 입력 처리 스레드</summary>
        private Thread _quickSlotWorkerThread;
        /// <summary>백그라운드 워커 실행 상태 플래그</summary>
        private volatile bool _quickSlotWorkerRunning = false;
        /// <summary>현재 퀵슬롯 키 시퀀스 실행 중 여부</summary>
        private volatile bool _isQuickSlotExecuting = false;
        #endregion

        #region [2. 퀵슬롯 모듈 초기화, 설정 적용 및 INI 입출력]
        /// <summary>
        /// 퀵슬롯 빠른 사용 모듈의 기본 상태를 초기화하고 워커 스레드를 시작합니다.
        /// </summary>
        private void InitializeQuickSlotModule()
        {
            this._quickSlotEnabled = true;
            this._quickSlotDelayMs = DEFAULT_QUICKSLOT_DELAY_MS;
            this._quickSlotHotkey = Keys.None;
            this._isCapturingQuickSlotHotkey = false;
            this._isQuickSlotExecuting = false;
            lock (this._quickSlotLock)
            {
                this._quickSlotSelectedKeys.Clear();
            }
            this.StartQuickSlotWorker();
        }

        /// <summary>
        /// Form1_Load 시 퀵슬롯 관련 UI 컨트롤을 현재 설정값으로 초기화합니다.
        /// </summary>
        private void InitQuickSlotUiOnLoad()
        {
            if (this.textBox_QuickSlot_Delay != null)
            {
                this.textBox_QuickSlot_Delay.Text = this._quickSlotDelayMs.ToString();
                this.textBox_QuickSlot_Delay.Enabled = this._quickSlotEnabled;
            }
            if (this.label_QuickSlot_Delay != null)
            {
                this.label_QuickSlot_Delay.Enabled = this._quickSlotEnabled;
            }

            this.SyncQuickSlotEnableButtonUi();
            this.SyncQuickSlotHotkeyUi();
            this.SyncQuickSlotButtonsUi();
        }

        /// <summary>
        /// UI에 입력된 퀵슬롯 지연 시간 값을 검증하고 적용합니다.
        /// </summary>
        private void ApplyQuickSlotSettingsFromUi()
        {
            int delayMs = DEFAULT_QUICKSLOT_DELAY_MS;
            if (this.textBox_QuickSlot_Delay != null)
            {
                if (!int.TryParse(this.textBox_QuickSlot_Delay.Text, out delayMs) || delayMs < 0 || delayMs > MAX_QUICKSLOT_DELAY_MS)
                {
                    MessageBox.Show($"입력 지연 시간은 0 ~ {MAX_QUICKSLOT_DELAY_MS}(ms) 사이의 숫자만 입력 가능합니다.");
                    delayMs = DEFAULT_QUICKSLOT_DELAY_MS;
                    this.textBox_QuickSlot_Delay.Text = delayMs.ToString();
                }
            }
            this._quickSlotDelayMs = delayMs;
            this.SyncQuickSlotEnableButtonUi();
        }

        /// <summary>
        /// INI 키-값이 퀵슬롯 설정 항목이면 파싱하여 반영합니다.
        /// </summary>
        private bool TryLoadQuickSlotSetting(string key, string value)
        {
            if (key == "QuickSlot_Enable" && bool.TryParse(value, out bool enabled))
            {
                this._quickSlotEnabled = enabled;
                return true;
            }
            if (key == "QuickSlot_DelayMs" && int.TryParse(value, out int delay) && delay >= 0)
            {
                this._quickSlotDelayMs = Math.Min(MAX_QUICKSLOT_DELAY_MS, delay);
                return true;
            }
            if (key == "QuickSlot_Hotkey" && int.TryParse(value, out int vk))
            {
                this._quickSlotHotkey = (Keys)vk;
                return true;
            }
            if (key == "QuickSlot_Keys")
            {
                lock (this._quickSlotLock)
                {
                    this._quickSlotSelectedKeys.Clear();
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        string[] parts = value.Split(',');
                        for (int i = 0; i < parts.Length; i++)
                        {
                            if (int.TryParse(parts[i].Trim(), out int fvk) && fvk >= (int)Keys.F1 && fvk <= (int)Keys.F12)
                            {
                                Keys fk = (Keys)fvk;
                                if (!this._quickSlotSelectedKeys.Contains(fk))
                                {
                                    this._quickSlotSelectedKeys.Add(fk);
                                }
                            }
                        }
                    }
                }
                return true;
            }
            return false;
        }

        /// <summary>
        /// 퀵슬롯 설정값의 유효 범위 및 단축키 중복 여부를 보정합니다.
        /// </summary>
        private void NormalizeQuickSlotSettings()
        {
            if (this._quickSlotDelayMs < 0 || this._quickSlotDelayMs > MAX_QUICKSLOT_DELAY_MS)
            {
                this._quickSlotDelayMs = DEFAULT_QUICKSLOT_DELAY_MS;
            }
            if (this._quickSlotHotkey != Keys.None && this._quickSlotHotkey == this._skillOverlayHotkey)
            {
                this._quickSlotHotkey = Keys.None;
            }
        }

        /// <summary>
        /// 선택된 F1~F12 키 목록을 INI 저장용 콤마 구분 문자열로 직렬화합니다.
        /// </summary>
        private string GetQuickSlotKeysConfigString()
        {
            lock (this._quickSlotLock)
            {
                if (this._quickSlotSelectedKeys.Count == 0) return string.Empty;
                string[] codes = new string[this._quickSlotSelectedKeys.Count];
                for (int i = 0; i < this._quickSlotSelectedKeys.Count; i++)
                {
                    codes[i] = ((int)this._quickSlotSelectedKeys[i]).ToString();
                }
                return string.Join(",", codes);
            }
        }
        #endregion

        #region [3. 퀵슬롯 UI 동기화 및 이벤트 핸들러]
        /// <summary>
        /// F1~F12 토글 버튼 클릭 시 선택 목록에 추가하거나 제거합니다.
        /// </summary>
        private void button_QuickSlot_FKey_Click(object sender, EventArgs e)
        {
            if (!(sender is System.Windows.Forms.Button btn) || !(btn.Tag is int index) || index < 0 || index >= 12) return;

            Keys targetKey = Keys.F1 + index;
            lock (this._quickSlotLock)
            {
                if (this._quickSlotSelectedKeys.Contains(targetKey))
                {
                    this._quickSlotSelectedKeys.Remove(targetKey);
                }
                else
                {
                    this._quickSlotSelectedKeys.Add(targetKey);
                }
            }
            this.SyncQuickSlotButtonsUi();
        }

        /// <summary>
        /// F1~F12 버튼들의 활성 상태 및 선택 색상을 동기화합니다.
        /// </summary>
        private void SyncQuickSlotButtonsUi()
        {
            if (this.buttons_QuickSlot_FKeys == null) return;

            lock (this._quickSlotLock)
            {
                for (int i = 0; i < this.buttons_QuickSlot_FKeys.Length; i++)
                {
                    System.Windows.Forms.Button btn = this.buttons_QuickSlot_FKeys[i];
                    if (btn == null) continue;

                    Keys fk = Keys.F1 + i;
                    bool selected = this._quickSlotSelectedKeys.Contains(fk);

                    btn.Enabled = this._quickSlotEnabled;
                    btn.Text = $"F{i + 1}";
                    if (selected)
                    {
                        btn.BackColor = Color.FromArgb(204, 229, 255);
                        btn.ForeColor = Color.FromArgb(0, 51, 102);
                    }
                    else
                    {
                        btn.BackColor = Color.FromArgb(245, 245, 245);
                        btn.ForeColor = SystemColors.ControlText;
                    }
                }
            }
        }

        /// <summary>
        /// 퀵슬롯 실행 단축키 입력 박스의 텍스트와 배경색을 동기화합니다.
        /// </summary>
        private void SyncQuickSlotHotkeyUi()
        {
            if (this.textBox_QuickSlot_Hotkey == null) return;

            if (this._isCapturingQuickSlotHotkey)
            {
                this.textBox_QuickSlot_Hotkey.Text = "키 입력 대기...";
                this.textBox_QuickSlot_Hotkey.BackColor = Color.FromArgb(255, 248, 220);
                this.textBox_QuickSlot_Hotkey.ForeColor = SystemColors.WindowText;
                return;
            }

            this.textBox_QuickSlot_Hotkey.BackColor = SystemColors.Window;
            this.textBox_QuickSlot_Hotkey.Text = FormatHotkeyText(this._quickSlotHotkey);
        }

        /// <summary>
        /// 퀵슬롯 기능 활성/비활성 토글 버튼 UI를 동기화합니다.
        /// </summary>
        private void SyncQuickSlotEnableButtonUi()
        {
            if (this.button_QuickSlot_Enable == null) return;

            if (this._quickSlotEnabled)
            {
                this.button_QuickSlot_Enable.Text = "활성";
                this.button_QuickSlot_Enable.BackColor = Color.FromArgb(212, 237, 218);
                this.button_QuickSlot_Enable.ForeColor = Color.FromArgb(21, 87, 36);
            }
            else
            {
                this.button_QuickSlot_Enable.Text = "비활성";
                this.button_QuickSlot_Enable.BackColor = Color.FromArgb(240, 240, 240);
                this.button_QuickSlot_Enable.ForeColor = SystemColors.ControlText;
            }
        }

        /// <summary>
        /// 퀵슬롯 활성/비활성 토글 버튼 클릭 이벤트 핸들러입니다.
        /// </summary>
        private void button_QuickSlot_Enable_Click(object sender, EventArgs e)
        {
            if (this.button_QuickSlot_Enable == null) return;
            this._quickSlotEnabled = !this._quickSlotEnabled;

            if (this.textBox_QuickSlot_Delay != null) this.textBox_QuickSlot_Delay.Enabled = this._quickSlotEnabled;
            if (this.label_QuickSlot_Delay != null) this.label_QuickSlot_Delay.Enabled = this._quickSlotEnabled;

            if (!this._quickSlotEnabled)
            {
                this._isCapturingQuickSlotHotkey = false;
            }

            this.SyncQuickSlotEnableButtonUi();
            this.SyncQuickSlotHotkeyUi();
            this.SyncQuickSlotButtonsUi();
        }

        /// <summary>
        /// 단축키 텍스트박스 클릭 시 단축키 입력 대기 상태로 전환합니다.
        /// </summary>
        private void textBox_QuickSlot_Hotkey_Click(object sender, EventArgs e)
        {
            if (!this._quickSlotEnabled || this.textBox_QuickSlot_Hotkey == null) return;
            this._isCapturingQuickSlotHotkey = true;
            this.SyncQuickSlotHotkeyUi();
            this.textBox_QuickSlot_Hotkey.Focus();
        }

        /// <summary>
        /// 단축키 텍스트박스 포커스 이탈 시 입력 대기 상태를 해제합니다.
        /// </summary>
        private void textBox_QuickSlot_Hotkey_Leave(object sender, EventArgs e)
        {
            if (!this._isCapturingQuickSlotHotkey) return;
            this._isCapturingQuickSlotHotkey = false;
            this.SyncQuickSlotHotkeyUi();
        }

        /// <summary>
        /// 단축키 입력 대기 상태에서 눌린 키를 퀵슬롯 실행 단축키로 등록하거나 해제합니다.
        /// </summary>
        private void textBox_QuickSlot_Hotkey_KeyDown(object sender, KeyEventArgs e)
        {
            if (!this._quickSlotEnabled || !this._isCapturingQuickSlotHotkey) return;

            e.Handled = true;
            e.SuppressKeyPress = true;

            Keys mainKey = e.KeyCode;
            if (mainKey == Keys.ShiftKey || mainKey == Keys.ControlKey || mainKey == Keys.Menu ||
                mainKey == Keys.LShiftKey || mainKey == Keys.RShiftKey ||
                mainKey == Keys.LControlKey || mainKey == Keys.RControlKey ||
                mainKey == Keys.LMenu || mainKey == Keys.RMenu)
            {
                return;
            }

            if (e.Modifiers == Keys.None && (mainKey == Keys.Escape || mainKey == Keys.Back || mainKey == Keys.Delete))
            {
                this._quickSlotHotkey = Keys.None;
            }
            else
            {
                Keys mods = Keys.None;
                if (e.Control) mods |= Keys.Control;
                if (e.Alt) mods |= Keys.Alt;
                if (e.Shift) mods |= Keys.Shift;

                Keys combined = mods | mainKey;
                if (combined == this._skillOverlayHotkey)
                {
                    MessageBox.Show("스킬 범위 오버레이 단축키와 동일한 키는 사용할 수 없습니다.", "단축키 중복", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    this._isCapturingQuickSlotHotkey = false;
                    this.SyncQuickSlotHotkeyUi();
                    this.ActiveControl = null;
                    return;
                }

                this._quickSlotHotkey = combined;
            }

            this._isCapturingQuickSlotHotkey = false;
            this.SyncQuickSlotHotkeyUi();
            this.ActiveControl = null;
        }
        #endregion

        #region [4. 단축키 트리거 및 백그라운드 순차 키 전송 워커]
        /// <summary>
        /// 저수준 키보드 후크에서 지정된 단축키가 감지되면 선택된 F키 시퀀스를 전송 큐에 등록합니다.
        /// </summary>
        private bool TryTriggerQuickSlotByHotkey(Keys pressedKey)
        {
            if (!this._quickSlotEnabled) return false;
            if (this._isCapturingQuickSlotHotkey) return false;
            if (this._quickSlotHotkey == Keys.None || pressedKey != this._quickSlotHotkey) return false;
            if (!this.IsFeatureActiveNow()) return false;

            Keys[] snapshot;
            lock (this._quickSlotLock)
            {
                if (this._quickSlotSelectedKeys.Count == 0) return false;
                snapshot = this._quickSlotSelectedKeys.ToArray();
            }

            this._quickSlotQueue.Enqueue(snapshot);
            this._quickSlotSignal.Set();
            return true;
        }

        /// <summary>
        /// 퀵슬롯 순차 키 입력 백그라운드 워커 스레드를 시작합니다.
        /// </summary>
        private void StartQuickSlotWorker()
        {
            if (this._quickSlotWorkerRunning) return;
            this._quickSlotWorkerRunning = true;
            this._quickSlotWorkerThread = new Thread(QuickSlotWorkerLoop)
            {
                IsBackground = true,
                Name = "QuickSlotSenderThread"
            };
            this._quickSlotWorkerThread.Start();
        }

        /// <summary>
        /// 퀵슬롯 백그라운드 워커 스레드를 안전하게 종료합니다.
        /// </summary>
        private void StopQuickSlotWorker()
        {
            this._quickSlotWorkerRunning = false;
            this._quickSlotSignal.Set();
            if (this._quickSlotWorkerThread != null && this._quickSlotWorkerThread.IsAlive)
            {
                this._quickSlotWorkerThread.Join(500);
            }
            this._quickSlotWorkerThread = null;
        }

        /// <summary>
        /// 큐에 등록된 F1~F12 키 배열을 설정된 지연 시간 간격으로 순차 입력합니다.
        /// </summary>
        private void QuickSlotWorkerLoop()
        {
            while (this._quickSlotWorkerRunning)
            {
                this._quickSlotSignal.WaitOne();
                while (this._quickSlotWorkerRunning && this._quickSlotQueue.TryDequeue(out Keys[] keysToSend))
                {
                    if (keysToSend == null || keysToSend.Length == 0) continue;

                    this._isQuickSlotExecuting = true;
                    try
                    {
                        int delay = Math.Max(0, Math.Min(MAX_QUICKSLOT_DELAY_MS, this._quickSlotDelayMs));
                        for (int i = 0; i < keysToSend.Length; i++)
                        {
                            if (!this._quickSlotWorkerRunning) break;
                            SendQuickSlotSingleKey(keysToSend[i]);

                            if (delay > 0 && i < keysToSend.Length - 1)
                            {
                                Thread.Sleep(delay);
                            }
                        }
                    }
                    finally
                    {
                        this._isQuickSlotExecuting = false;
                    }
                }
            }
        }

        /// <summary>
        /// 단일 가상 키의 KeyDown 및 KeyUp 이벤트를 발생시킵니다.
        /// </summary>
        private static void SendQuickSlotSingleKey(Keys key)
        {
            byte vk = (byte)key;

            // F4 입력 시 Alt 키가 함께 눌려 있으면 Alt 키 업으로 해제하여 Alt+F4 오작동 방지
            if (vk == VK_F4)
            {
                ReleaseAltIfPressed();
            }

            keybd_event(vk, 0, 0, UIntPtr.Zero);
            keybd_event(vk, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        }

        /// <summary>
        /// Alt 키(좌/우/공통)가 눌린 상태이면 KeyUp 이벤트를 전송해 해제합니다.
        /// </summary>
        private static void ReleaseAltIfPressed()
        {
            if ((GetAsyncKeyState(VK_MENU) & 0x8000) != 0)
            {
                keybd_event(VK_MENU, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            }
            if ((GetAsyncKeyState(VK_LMENU) & 0x8000) != 0)
            {
                keybd_event(VK_LMENU, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            }
            if ((GetAsyncKeyState(VK_RMENU) & 0x8000) != 0)
            {
                keybd_event(VK_RMENU, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            }
        }
        #endregion
    }
}