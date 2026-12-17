using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using Hook;

namespace TalesWeaver_Assistance
{
    public partial class Form1
    {
        #region [1. 퀵슬롯 빠른 사용 상수 및 상태 변수]
        /// <summary>선택된 퀵슬롯 키 사이에 적용할 기본 입력 지연 시간(ms)</summary>
        private const int DEFAULT_QUICKSLOT_DELAY_MS = 100;
        /// <summary>선택된 퀵슬롯 키 사이에 적용할 최대 입력 지연 시간(ms)</summary>
        private const int MAX_QUICKSLOT_DELAY_MS = 2000;

        /// <summary>퀵슬롯 빠른 사용 기능 활성화 여부(기본값: true)</summary>
        private bool _quickSlotEnabled = true;
        /// <summary>퀵슬롯 키 시퀀스 실행 시 각 키 입력 간 대기 시간(ms)</summary>
        private volatile int _quickSlotDelayMs = DEFAULT_QUICKSLOT_DELAY_MS;
        /// <summary>퀵슬롯 키 시퀀스를 실행할 단축키 조합(기본값: Keys.None)</summary>
        private Keys _quickSlotHotkey = Keys.None;
        /// <summary>단축키 입력 박스 클릭 후 새 단축키 입력을 대기 중인지 여부</summary>
        private bool _isCapturingQuickSlotHotkey = false;
        /// <summary>퀵슬롯 빠른 사용에 포함된 F1~F12 키 목록(사용자가 선택한 순서 유지)</summary>
        private readonly List<Keys> _quickSlotSelectedKeys = new List<Keys>();
        /// <summary>선택된 F1~F12 키 목록 읽기/수정/직렬화 동기화용 잠금 객체</summary>
        private readonly object _quickSlotLock = new object();

        /// <summary>실행 요청된 F1~F12 키 배열 스냅샷을 보관하는 스레드 안전 큐</summary>
        private readonly ConcurrentQueue<Keys[]> _quickSlotQueue = new ConcurrentQueue<Keys[]>();
        /// <summary>새 키 시퀀스 작업 도착 또는 워커 종료를 백그라운드 스레드에 알리는 이벤트 신호</summary>
        private readonly AutoResetEvent _quickSlotSignal = new AutoResetEvent(false);
        /// <summary>큐에 쌓인 퀵슬롯 키 시퀀스를 지연 시간 간격으로 순차 전송하는 워커 스레드</summary>
        private Thread _quickSlotWorkerThread;
        /// <summary>백그라운드 워커 스레드 루프 유지 여부 플래그</summary>
        private volatile bool _quickSlotWorkerRunning = false;
        /// <summary>현재 퀵슬롯 키 시퀀스 전송을 수행 중인지 여부</summary>
        private volatile bool _isQuickSlotExecuting = false;
        #endregion

        #region [2. 퀵슬롯 모듈 초기화, 설정 적용 및 INI 입출력]
        /// <summary>
        /// 퀵슬롯 빠른 사용 모듈의 상태 필드를 기본값으로 초기화하고 백그라운드 키 전송 워커를 시작합니다.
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
        /// 폼 로드(<c>Form1_Load</c>) 시 퀵슬롯 관련 UI 컨트롤의 텍스트, 활성 상태 및 색상을 현재 설정값으로 초기화합니다.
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
        /// UI의 입력 지연 시간 텍스트박스 값을 검증하여 적용하고, 잘못된 입력 시 안내 메시지 후 기본값으로 복원합니다.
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
        /// INI 설정 파일의 <paramref name="key"/>와 <paramref name="value"/>가 퀵슬롯 항목인지 확인하고 파싱하여 필드에 반영합니다.
        /// </summary>
        /// <param name="key">INI 설정 키 이름</param>
        /// <param name="value">INI 설정 문자열 값</param>
        /// <returns>퀵슬롯 설정 키에 해당하여 처리했으면 <c>true</c>, 아니면 <c>false</c>를 반환합니다.</returns>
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
                            // F1~F12 범위의 유효한 가상 키 코드만 중복 없이 선택 목록에 추가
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
        /// 지연 시간 허용 범위(0~최대값)를 보정하고 스킬 범위 오버레이 단축키와의 중복을 방지합니다.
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
        /// 현재 선택된 F1~F12 키 목록을 INI 저장용 콤마(,) 구분 정수 문자열로 직렬화합니다.
        /// </summary>
        /// <returns>선택된 키의 정수 코드 문자열 또는 선택 항목이 없을 때 빈 문자열</returns>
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
        /// F1~F12 개별 토글 버튼 클릭 시 해당 키를 선택 목록에 추가하거나 제거하고 버튼 UI를 갱신합니다.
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
        /// 퀵슬롯 활성화 여부 및 선택된 F1~F12 키 목록에 따라 각 F키 버튼의 활성 상태와 색상을 동기화합니다.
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
        /// 단축키 캡처 대기 상태 또는 등록된 단축키 값에 맞춰 단축키 입력 박스의 텍스트와 색상을 동기화합니다.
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
        /// 퀵슬롯 빠른 사용 활성/비활성 토글 버튼의 텍스트와 색상 스타일을 현재 상태에 맞게 동기화합니다.
        /// </summary>
        private void SyncQuickSlotEnableButtonUi()
        {
            if (this.button_QuickSlot_Enable == null) return;

            this.button_QuickSlot_Enable.UseVisualStyleBackColor = false;
            if (this._quickSlotEnabled)
            {
                this.button_QuickSlot_Enable.Text = "활성";
                this.button_QuickSlot_Enable.BackColor = StormyIceTint;
                this.button_QuickSlot_Enable.ForeColor = StormyDarkNavy;
            }
            else
            {
                this.button_QuickSlot_Enable.Text = "비활성";
                this.button_QuickSlot_Enable.BackColor = StormyCardBg;
                this.button_QuickSlot_Enable.ForeColor = StormySteel;
            }
        }

        /// <summary>
        /// 퀵슬롯 빠른 사용 활성/비활성 토글 버튼 클릭 시 기능을 전환하고 하위 컨트롤 상태 및 UI를 동기화합니다.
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
        /// 퀵슬롯 단축키 입력 박스 클릭 시 기능 활성 상태라면 단축키 캡처 대기 모드로 진입하고 포커스를 부여합니다.
        /// </summary>
        private void textBox_QuickSlot_Hotkey_Click(object sender, EventArgs e)
        {
            if (!this._quickSlotEnabled || this.textBox_QuickSlot_Hotkey == null) return;
            this._isCapturingQuickSlotHotkey = true;
            this.SyncQuickSlotHotkeyUi();
            this.textBox_QuickSlot_Hotkey.Focus();
        }

        /// <summary>
        /// 퀵슬롯 단축키 입력 박스에서 포커스가 벗어나면 캡처 대기 상태를 취소하고 UI를 원래 상태로 복원합니다.
        /// </summary>
        private void textBox_QuickSlot_Hotkey_Leave(object sender, EventArgs e)
        {
            if (!this._isCapturingQuickSlotHotkey) return;
            this._isCapturingQuickSlotHotkey = false;
            this.SyncQuickSlotHotkeyUi();
        }

        /// <summary>
        /// 단축키 캡처 대기 중 키 입력을 처리하여 새 단축키(수식키 + 주키 또는 주키)를 등록하거나 Esc/BackSpace/Delete로 해제합니다.
        /// </summary>
        private void textBox_QuickSlot_Hotkey_KeyDown(object sender, KeyEventArgs e)
        {
            if (!this._quickSlotEnabled || !this._isCapturingQuickSlotHotkey) return;

            e.Handled = true;
            e.SuppressKeyPress = true;

            Keys mainKey = e.KeyCode;
            // 단독 수식키만 눌린 경우 주 키 입력이 올 때까지 캡처 대기 유지
            if (mainKey == Keys.ShiftKey || mainKey == Keys.ControlKey || mainKey == Keys.Menu ||
                mainKey == Keys.LShiftKey || mainKey == Keys.RShiftKey ||
                mainKey == Keys.LControlKey || mainKey == Keys.RControlKey ||
                mainKey == Keys.LMenu || mainKey == Keys.RMenu)
            {
                return;
            }

            // 수식키 없이 Esc, BackSpace, Delete를 누르면 단축키 등록 해제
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
                // 스킬 범위 오버레이 단축키와 동일한 조합인지 검사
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
        /// 키보드 후크에서 전달된 키가 퀵슬롯 단축키와 일치하고 기능이 활성화된 상태면 선택된 F키 시퀀스 스냅샷을 1회 전송 큐에 등록합니다.
        /// 이미 시퀀스를 전송 중인 경우에는 중복 적재를 방지합니다.
        /// </summary>
        /// <param name="pressedKey">눌린 키 코드</param>
        /// <returns>퀵슬롯 단축키가 트리거되어 큐에 등록되었으면 <c>true</c>, 아니면 <c>false</c>를 반환합니다.</returns>
        private bool TryTriggerQuickSlotByHotkey(Keys pressedKey)
        {
            if (!this._quickSlotEnabled) return false;
            if (this._isCapturingQuickSlotHotkey) return false;
            if (this._isQuickSlotExecuting) return false;
            if (this._quickSlotHotkey == Keys.None || pressedKey != this._quickSlotHotkey) return false;
            if (!this.IsFeatureActiveNow()) return false;

            Keys[] snapshot;
            lock (this._quickSlotLock)
            {
                if (this._quickSlotSelectedKeys.Count == 0) return false;
                snapshot = this._quickSlotSelectedKeys.ToArray();
            }

            this._quickSlotQueue.Enqueue(snapshot);
            try
            {
                this._quickSlotSignal.Set();
            }
            catch (ObjectDisposedException)
            {
                return false;
            }
            return true;
        }

        /// <summary>
        /// 퀵슬롯 키 시퀀스를 순차 전송하는 백그라운드 워커 스레드를 생성하고 시작합니다.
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
        /// 백그라운드 워커 스레드 종료 플래그를 설정하고 신호를 보낸 뒤 스레드가 종료될 때까지 대기합니다.
        /// 스레드가 완전히 종료된 경우에만 동기화 객체(_quickSlotSignal)를 해제합니다.
        /// </summary>
        private void StopQuickSlotWorker()
        {
            this._quickSlotWorkerRunning = false;
            try
            {
                this._quickSlotSignal.Set();
            }
            catch
            {
            }

            bool exited = true;
            if (this._quickSlotWorkerThread != null && this._quickSlotWorkerThread.IsAlive)
            {
                exited = this._quickSlotWorkerThread.Join(500);
            }
            this._quickSlotWorkerThread = null;

            if (exited)
            {
                try
                {
                    this._quickSlotSignal.Dispose();
                }
                catch
                {
                }
            }
        }

        /// <summary>
        /// 신호를 대기하다가 전송 큐에 들어온 F1~F12 키 배열을 설정된 지연 시간 간격으로 순차 입력합니다.
        /// </summary>
        private void QuickSlotWorkerLoop()
        {
            while (this._quickSlotWorkerRunning)
            {
                try
                {
                    this._quickSlotSignal.WaitOne();
                }
                catch (ObjectDisposedException)
                {
                    break;
                }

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

                            // 마지막 키 전송 이후에는 불필요한 지연 대기를 생략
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
        /// 지정한 단일 키의 KeyDown 및 KeyUp 이벤트를 순차 발생시킵니다(<c>F4</c> 전송 시 눌린 Alt 키를 먼저 해제).
        /// </summary>
        /// <param name="key">전송할 가상 키</param>
        private static void SendQuickSlotSingleKey(Keys key)
        {
            byte vk = (byte)key;

            // F4 입력 시 Alt 키가 함께 눌려 있으면 Alt 키 업으로 해제하여 Alt+F4 오작동 방지
            if (vk == KeyboardHook.VK_F4)
            {
                ReleaseAltIfPressed();
            }

            keybd_event(vk, 0, 0, UIntPtr.Zero);
            keybd_event(vk, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        }

        /// <summary>
        /// 공통 Alt(<c>VK_MENU</c>), 왼쪽 Alt(<c>VK_LMENU</c>), 오른쪽 Alt(<c>VK_RMENU</c>) 중 눌린 상태인 키에 KeyUp 이벤트를 전송해 해제합니다.
        /// </summary>
        private static void ReleaseAltIfPressed()
        {
            if ((GetAsyncKeyState(KeyboardHook.VK_MENU) & 0x8000) != 0)
            {
                keybd_event(KeyboardHook.VK_MENU, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            }
            if ((GetAsyncKeyState(KeyboardHook.VK_LMENU) & 0x8000) != 0)
            {
                keybd_event(KeyboardHook.VK_LMENU, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            }
            if ((GetAsyncKeyState(KeyboardHook.VK_RMENU) & 0x8000) != 0)
            {
                keybd_event(KeyboardHook.VK_RMENU, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            }
        }
        #endregion
    }
}