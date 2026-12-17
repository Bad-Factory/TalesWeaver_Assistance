namespace TalesWeaver_Assistance
{
    public partial class Form1 : global::System.Windows.Forms.Form
    {
        #region [1. 폼 소멸 및 리소스 해제 기능 (Dispose)]
        /// <summary>
        /// 폼 종료 시 관리 리소스(트레이 아이콘, 컴포넌트 컨테이너 등)를 해제합니다.
        /// </summary>
        /// <param name="disposing">관리 리소스를 해제하려면 <c>true</c>, 비관리 리소스만 해제하려면 <c>false</c>입니다.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (this.notifyIcon1 != null)
                {
                    this.notifyIcon1.Dispose();
                }
                if (this.components != null)
                {
                    this.components.Dispose();
                }
            }
            base.Dispose(disposing);
        }
        #endregion

        #region [2. UI 컴포넌트 초기화 및 배치 기능 (InitializeComponent)]
        /// <summary>
        /// 폼 UI 컨트롤을 생성하고 배치, 속성, 툴팁 및 이벤트를 초기화합니다.
        /// </summary>
        private void InitializeComponent()
        {
            #region [2-1. 리소스 매니저 및 컨트롤 인스턴스 생성]
            // 폼 아이콘 및 리소스 로드를 위한 리소스 매니저 생성
            global::System.ComponentModel.ComponentResourceManager componentResourceManager =
                new global::System.ComponentModel.ComponentResourceManager(typeof(global::TalesWeaver_Assistance.Form1));

            // 상단 실행 제한 토글 버튼 생성
            this.button_OnlyWhenTalesWeaverRunning = new global::System.Windows.Forms.Button();

            // 구버전/호환성 유지용 커서 설정 그룹박스 및 하위 컨트롤 생성
            this.groupBox_cursor = new global::System.Windows.Forms.GroupBox();
            this.label1 = new global::System.Windows.Forms.Label();
            this.textBox_Mouse_Size = new global::System.Windows.Forms.TextBox();
            this.label2 = new global::System.Windows.Forms.Label();
            this.Mouse_Opacity = new System.Windows.Forms.TrackBar();
            ((System.ComponentModel.ISupportInitialize)(this.Mouse_Opacity)).BeginInit();
            this.trackBar_Mouse_Speed = new System.Windows.Forms.TrackBar();
            ((System.ComponentModel.ISupportInitialize)(this.trackBar_Mouse_Speed)).BeginInit();
            this.label_Mouse_Speed = new global::System.Windows.Forms.Label();
            this.button_CursorClip_Enable = new global::System.Windows.Forms.Button();

            // 전역 툴팁 컴포넌트 생성
            this.toolTip1 = new global::System.Windows.Forms.ToolTip();

            // 커서 오버레이 통합 설정 그룹박스 및 하위 컨트롤 생성
            this.groupBox_CustomCursor = new global::System.Windows.Forms.GroupBox();
            this.button_CursorOverlay_Enable = new global::System.Windows.Forms.Button();
            this.comboBox_CursorPreset = new global::System.Windows.Forms.ComboBox();
            this.button_BrowseCursorImage = new global::System.Windows.Forms.Button();

            // 스킬 범위 오버레이 설정 그룹박스 및 하위 컨트롤 생성
            this.groupBox_Skill = new global::System.Windows.Forms.GroupBox();
            this.button_SkillOverlay_Enable = new global::System.Windows.Forms.Button();
            this.textBox_SkillOverlay_Hotkey = new global::System.Windows.Forms.TextBox();
            this.radioButton_Skill_UserRange = new global::System.Windows.Forms.RadioButton();
            this.button_Skill_RangeColor = new global::System.Windows.Forms.Button();
            this.radioButton_Skill_StraightRange = new global::System.Windows.Forms.RadioButton();
            this.radioButton_Skill_CustomRange = new global::System.Windows.Forms.RadioButton();
            this.panel_SkillSeparator = new global::System.Windows.Forms.Panel();
            this.checkBox_Skill_RangeExtension = new global::System.Windows.Forms.CheckBox();
            this.checkBox_Skill_RangeExtensionItem = new global::System.Windows.Forms.CheckBox();
            this.label_Skill_Range = new global::System.Windows.Forms.Label();
            this.textBox_Skill_Range = new global::System.Windows.Forms.TextBox();
            this.textBox_Skill_AttackRange = new global::System.Windows.Forms.TextBox();
            this.label_Skill_AttackRange = new global::System.Windows.Forms.Label();
            this.button_Skill_AttackRangeColor = new global::System.Windows.Forms.Button();
            this.label_Skill_RangeOpacity = new global::System.Windows.Forms.Label();
            this.Skill_Range_Opacity = new System.Windows.Forms.TrackBar();
            ((System.ComponentModel.ISupportInitialize)(this.Skill_Range_Opacity)).BeginInit();

            // 시스템 트레이 아이콘 및 우클릭 컨텍스트 메뉴 생성
            this.notifyIcon1 = new global::System.Windows.Forms.NotifyIcon();
            this.contextMenuStrip1 = new global::System.Windows.Forms.ContextMenuStrip();
            this.toolStripMenuItemOpen = new global::System.Windows.Forms.ToolStripMenuItem();
            this.toolStripMenuItemExit = new global::System.Windows.Forms.ToolStripMenuItem();

            // 편의 기능(Space → Enter 치환, 현재시간 오버레이) 그룹박스 및 하위 컨트롤 생성
            this.groupBox_Convenience = new global::System.Windows.Forms.GroupBox();
            this.checkBox_SpaceToEnter_Enable = new global::System.Windows.Forms.CheckBox();
            this.textBox_SpaceToEnter_Duration = new global::System.Windows.Forms.TextBox();
            this.label_SpaceToEnter_Duration = new global::System.Windows.Forms.Label();
            this.panel_ConvenienceSeparator1 = new global::System.Windows.Forms.Panel();
            this.checkBox_ClockOverlay_Enable = new global::System.Windows.Forms.CheckBox();
            this.checkBox_NgsxOverlay_Enable = new global::System.Windows.Forms.CheckBox();
            this.comboBox_Convenience_FontSize = new global::System.Windows.Forms.ComboBox();
            this.label_Convenience_FontSize = new global::System.Windows.Forms.Label();
            this.trackBar_Convenience_Opacity = new System.Windows.Forms.TrackBar();
            ((System.ComponentModel.ISupportInitialize)(this.trackBar_Convenience_Opacity)).BeginInit();
            this.label_Convenience_Opacity = new global::System.Windows.Forms.Label();

            // 퀵슬롯 빠른 사용 그룹박스 및 하위 컨트롤(F1~F12 배열 포함) 생성
            this.groupBox_QuickSlot = new global::System.Windows.Forms.GroupBox();
            this.button_QuickSlot_Enable = new global::System.Windows.Forms.Button();
            this.textBox_QuickSlot_Hotkey = new global::System.Windows.Forms.TextBox();
            this.buttons_QuickSlot_FKeys = new global::System.Windows.Forms.Button[12];
            this.textBox_QuickSlot_Delay = new global::System.Windows.Forms.TextBox();
            this.label_QuickSlot_Delay = new global::System.Windows.Forms.Label();

            // 하단 링크, 시작 옵션 체크박스 및 설정 저장 버튼 생성
            this.linkLabel_GitHub = new global::System.Windows.Forms.LinkLabel();
            this.checkBox_RunAtStartup = new global::System.Windows.Forms.CheckBox();
            this.checkBox_StartMinimized = new global::System.Windows.Forms.CheckBox();
            this.button_Apply = new global::System.Windows.Forms.Button();
            #endregion

            #region [2-2. 레이아웃 일괄 업데이트 일시 정지 (SuspendLayout)]
            this.groupBox_CustomCursor.SuspendLayout();
            this.groupBox_Skill.SuspendLayout();
            this.contextMenuStrip1.SuspendLayout();
            this.groupBox_Convenience.SuspendLayout();
            this.groupBox_QuickSlot.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.Mouse_Opacity)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.trackBar_Mouse_Speed)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.Skill_Range_Opacity)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.trackBar_Convenience_Opacity)).BeginInit();
            base.SuspendLayout();
            #endregion

            #region [2-3. 상단 실행 제한 토글 버튼 배치 및 속성 설정]
            this.button_OnlyWhenTalesWeaverRunning.Font = new global::System.Drawing.Font("Segoe UI", 9f, global::System.Drawing.FontStyle.Bold, global::System.Drawing.GraphicsUnit.Point, 0);
            this.button_OnlyWhenTalesWeaverRunning.Location = new global::System.Drawing.Point(15, 10);
            this.button_OnlyWhenTalesWeaverRunning.Name = "button_OnlyWhenTalesWeaverRunning";
            this.button_OnlyWhenTalesWeaverRunning.Size = new global::System.Drawing.Size(670, 30);
            this.button_OnlyWhenTalesWeaverRunning.TabIndex = 0;
            this.button_OnlyWhenTalesWeaverRunning.Text = "TalesWeaver 실행 중에만 활성화: ON";
            this.button_OnlyWhenTalesWeaverRunning.UseCompatibleTextRendering = true;
            this.button_OnlyWhenTalesWeaverRunning.UseVisualStyleBackColor = false;
            this.button_OnlyWhenTalesWeaverRunning.Click += new System.EventHandler(this.button_OnlyWhenTalesWeaverRunning_Click);
            #endregion

            #region [2-4. 커서 오버레이 그룹 UI 배치 및 속성 설정 (중단 우상)]
            this.groupBox_CustomCursor.Controls.Add(this.button_CursorOverlay_Enable);
            this.groupBox_CustomCursor.Controls.Add(this.comboBox_CursorPreset);
            this.groupBox_CustomCursor.Controls.Add(this.button_BrowseCursorImage);
            this.groupBox_CustomCursor.Controls.Add(this.textBox_Mouse_Size);
            this.groupBox_CustomCursor.Controls.Add(this.label1);
            this.groupBox_CustomCursor.Controls.Add(this.Mouse_Opacity);
            this.groupBox_CustomCursor.Controls.Add(this.label2);
            this.groupBox_CustomCursor.Controls.Add(this.trackBar_Mouse_Speed);
            this.groupBox_CustomCursor.Controls.Add(this.label_Mouse_Speed);
            this.groupBox_CustomCursor.Controls.Add(this.button_CursorClip_Enable);

            this.groupBox_CustomCursor.Font = new global::System.Drawing.Font("Segoe UI", 11f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.groupBox_CustomCursor.Location = new global::System.Drawing.Point(355, 50);
            this.groupBox_CustomCursor.Name = "groupBox_CustomCursor";
            this.groupBox_CustomCursor.Size = new global::System.Drawing.Size(330, 254);
            this.groupBox_CustomCursor.TabIndex = 1;
            this.groupBox_CustomCursor.TabStop = false;
            this.groupBox_CustomCursor.Text = "커서";
            this.groupBox_CustomCursor.UseCompatibleTextRendering = true;

            // 커서 오버레이 활성/비활성 토글 버튼
            this.button_CursorOverlay_Enable.Font = new global::System.Drawing.Font("Segoe UI", 9f, global::System.Drawing.FontStyle.Bold, global::System.Drawing.GraphicsUnit.Point, 0);
            this.button_CursorOverlay_Enable.Location = new global::System.Drawing.Point(15, 24);
            this.button_CursorOverlay_Enable.Name = "button_CursorOverlay_Enable";
            this.button_CursorOverlay_Enable.Size = new global::System.Drawing.Size(300, 26);
            this.button_CursorOverlay_Enable.TabIndex = 0;
            this.button_CursorOverlay_Enable.Text = "활성";
            this.button_CursorOverlay_Enable.UseCompatibleTextRendering = true;
            this.button_CursorOverlay_Enable.UseVisualStyleBackColor = false;
            this.button_CursorOverlay_Enable.Click += new System.EventHandler(this.button_CursorOverlay_Enable_Click);

            // 커서 프리셋 선택 콤보박스
            this.comboBox_CursorPreset.DropDownStyle = global::System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBox_CursorPreset.Font = new global::System.Drawing.Font("Segoe UI", 9f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.comboBox_CursorPreset.Items.AddRange(new object[]
            {
                "기본 커서 (Default)",
                "옐로 커서 (Yellow)",
                "레드 커서 (Red)",
                "사용자 커서 (Custom)"
            });
            this.comboBox_CursorPreset.Location = new global::System.Drawing.Point(15, 56);
            this.comboBox_CursorPreset.Name = "comboBox_CursorPreset";
            this.comboBox_CursorPreset.Size = new global::System.Drawing.Size(212, 23);
            this.comboBox_CursorPreset.TabIndex = 2;
            this.comboBox_CursorPreset.SelectedIndexChanged += new System.EventHandler(this.comboBox_CursorPreset_SelectedIndexChanged);

            // 사용자 커서 이미지 파일 선택 버튼
            this.button_BrowseCursorImage.Enabled = false;
            this.button_BrowseCursorImage.Font = new global::System.Drawing.Font("Segoe UI", 8.5f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.button_BrowseCursorImage.Location = new global::System.Drawing.Point(233, 56);
            this.button_BrowseCursorImage.Name = "button_BrowseCursorImage";
            this.button_BrowseCursorImage.Size = new global::System.Drawing.Size(82, 23);
            this.button_BrowseCursorImage.TabIndex = 3;
            this.button_BrowseCursorImage.Text = "파일 선택";
            this.button_BrowseCursorImage.UseVisualStyleBackColor = true;
            this.button_BrowseCursorImage.Click += new System.EventHandler(this.button_BrowseCursorImage_Click);

            // 커서 크기 입력 텍스트박스
            this.textBox_Mouse_Size.Font = new global::System.Drawing.Font("Segoe UI", 9.5f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.textBox_Mouse_Size.ImeMode = global::System.Windows.Forms.ImeMode.Disable;
            this.textBox_Mouse_Size.Location = new global::System.Drawing.Point(15, 93);
            this.textBox_Mouse_Size.MaxLength = 3;
            this.textBox_Mouse_Size.Name = "textBox_Mouse_Size";
            this.textBox_Mouse_Size.Size = new global::System.Drawing.Size(130, 24);
            this.textBox_Mouse_Size.TabIndex = 4;
            this.textBox_Mouse_Size.KeyDown += new global::System.Windows.Forms.KeyEventHandler(this.textBox_KeyDown);

            // 커서 크기 안내 라벨
            this.label1.AutoSize = true;
            this.label1.Font = new global::System.Drawing.Font("Segoe UI", 9.5f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.label1.Location = new global::System.Drawing.Point(155, 96);
            this.label1.Name = "label1";
            this.label1.Size = new global::System.Drawing.Size(150, 20);
            this.label1.TabIndex = 5;
            this.label1.Text = "커서 크기 (px)";
            this.label1.UseCompatibleTextRendering = true;

            // 커서 투명도 조절 트랙바 (0~255)
            this.Mouse_Opacity.AutoSize = false;
            this.Mouse_Opacity.Location = new global::System.Drawing.Point(15, 132);
            this.Mouse_Opacity.Name = "Mouse_Opacity";
            this.Mouse_Opacity.Size = new global::System.Drawing.Size(130, 32);
            this.Mouse_Opacity.TabIndex = 6;
            this.Mouse_Opacity.Maximum = 255;
            this.Mouse_Opacity.TickFrequency = 51;
            this.Mouse_Opacity.Scroll += new System.EventHandler(this.Mouse_Opacity_Scroll);

            // 커서 투명도 안내 라벨
            this.label2.AutoSize = true;
            this.label2.Font = new global::System.Drawing.Font("Segoe UI", 9.5f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.label2.Location = new global::System.Drawing.Point(155, 138);
            this.label2.Name = "label2";
            this.label2.Size = new global::System.Drawing.Size(150, 20);
            this.label2.TabIndex = 7;
            this.label2.Text = "커서 투명도";
            this.label2.UseCompatibleTextRendering = true;

            // 마우스 포인트 속도 조절 트랙바 (1~20) - 커서 투명도 바로 아래로 이동
            this.trackBar_Mouse_Speed.AutoSize = false;
            this.trackBar_Mouse_Speed.Location = new global::System.Drawing.Point(15, 171);
            this.trackBar_Mouse_Speed.Maximum = 20;
            this.trackBar_Mouse_Speed.Minimum = 1;
            this.trackBar_Mouse_Speed.Name = "trackBar_Mouse_Speed";
            this.trackBar_Mouse_Speed.Size = new global::System.Drawing.Size(130, 32);
            this.trackBar_Mouse_Speed.TabIndex = 10;
            this.trackBar_Mouse_Speed.TickFrequency = 5;
            this.trackBar_Mouse_Speed.Value = 10;
            this.trackBar_Mouse_Speed.Scroll += new System.EventHandler(this.trackBar_Mouse_Speed_Scroll);

            // 마우스 포인트 속도 안내 라벨 - 커서 투명도 라벨 바로 아래로 이동
            this.label_Mouse_Speed.AutoSize = true;
            this.label_Mouse_Speed.Font = new global::System.Drawing.Font("Segoe UI", 9.5f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.label_Mouse_Speed.Location = new global::System.Drawing.Point(155, 175);
            this.label_Mouse_Speed.Name = "label_Mouse_Speed";
            this.label_Mouse_Speed.Size = new global::System.Drawing.Size(160, 20);
            this.label_Mouse_Speed.TabIndex = 11;
            this.label_Mouse_Speed.Text = "포인트 속도 (10/20)";
            this.label_Mouse_Speed.UseCompatibleTextRendering = true;

            // 게임 내 커서 고정 토글 버튼
            this.button_CursorClip_Enable.Font = new global::System.Drawing.Font("Segoe UI", 8.5f, global::System.Drawing.FontStyle.Bold, global::System.Drawing.GraphicsUnit.Point, 0);
            this.button_CursorClip_Enable.Location = new global::System.Drawing.Point(15, 212);
            this.button_CursorClip_Enable.Name = "button_CursorClip_Enable";
            this.button_CursorClip_Enable.Size = new global::System.Drawing.Size(300, 26);
            this.button_CursorClip_Enable.TabIndex = 12;
            this.button_CursorClip_Enable.Text = "게임 내 커서 고정: OFF";
            this.button_CursorClip_Enable.UseCompatibleTextRendering = true;
            this.button_CursorClip_Enable.UseVisualStyleBackColor = false;
            this.button_CursorClip_Enable.Click += new System.EventHandler(this.button_CursorClip_Enable_Click);
            #endregion

            #region [2-5. 퀵슬롯 빠른 사용 그룹 UI 배치 및 속성 설정 (중단 우중)]
            this.groupBox_QuickSlot.Controls.Add(this.button_QuickSlot_Enable);
            this.groupBox_QuickSlot.Controls.Add(this.textBox_QuickSlot_Hotkey);
            this.groupBox_QuickSlot.Controls.Add(this.textBox_QuickSlot_Delay);
            this.groupBox_QuickSlot.Controls.Add(this.label_QuickSlot_Delay);

            this.groupBox_QuickSlot.Font = new global::System.Drawing.Font("Segoe UI", 11f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.groupBox_QuickSlot.Location = new global::System.Drawing.Point(355, 312);
            this.groupBox_QuickSlot.Name = "groupBox_QuickSlot";
            this.groupBox_QuickSlot.Size = new global::System.Drawing.Size(330, 200);
            this.groupBox_QuickSlot.TabIndex = 2;
            this.groupBox_QuickSlot.TabStop = false;
            this.groupBox_QuickSlot.Text = "퀵슬롯 빠른 사용";
            this.groupBox_QuickSlot.UseCompatibleTextRendering = true;

            // 퀵슬롯 빠른 사용 활성/비활성 토글 버튼
            this.button_QuickSlot_Enable.Font = new global::System.Drawing.Font("Segoe UI", 9f, global::System.Drawing.FontStyle.Bold, global::System.Drawing.GraphicsUnit.Point, 0);
            this.button_QuickSlot_Enable.Location = new global::System.Drawing.Point(15, 33);
            this.button_QuickSlot_Enable.Name = "button_QuickSlot_Enable";
            this.button_QuickSlot_Enable.Size = new global::System.Drawing.Size(148, 26);
            this.button_QuickSlot_Enable.TabIndex = 0;
            this.button_QuickSlot_Enable.Text = "활성";
            this.button_QuickSlot_Enable.UseCompatibleTextRendering = true;
            this.button_QuickSlot_Enable.UseVisualStyleBackColor = false;
            this.button_QuickSlot_Enable.Click += new System.EventHandler(this.button_QuickSlot_Enable_Click);

            // 퀵슬롯 실행 단축키 입력 박스
            this.textBox_QuickSlot_Hotkey.Font = new global::System.Drawing.Font("Segoe UI", 9f, global::System.Drawing.FontStyle.Bold, global::System.Drawing.GraphicsUnit.Point, 0);
            this.textBox_QuickSlot_Hotkey.Location = new global::System.Drawing.Point(169, 33);
            this.textBox_QuickSlot_Hotkey.Name = "textBox_QuickSlot_Hotkey";
            this.textBox_QuickSlot_Hotkey.ReadOnly = true;
            this.textBox_QuickSlot_Hotkey.Size = new global::System.Drawing.Size(146, 26);
            this.textBox_QuickSlot_Hotkey.TabIndex = 1;
            this.textBox_QuickSlot_Hotkey.Text = "단축키 입력";
            this.textBox_QuickSlot_Hotkey.TextAlign = global::System.Windows.Forms.HorizontalAlignment.Center;
            this.textBox_QuickSlot_Hotkey.Click += new System.EventHandler(this.textBox_QuickSlot_Hotkey_Click);
            this.textBox_QuickSlot_Hotkey.KeyDown += new global::System.Windows.Forms.KeyEventHandler(this.textBox_QuickSlot_Hotkey_KeyDown);
            this.textBox_QuickSlot_Hotkey.Leave += new System.EventHandler(this.textBox_QuickSlot_Hotkey_Leave);

            // F1~F12 퀵슬롯 키 선택 버튼(2행 x 6열 격자 배치) 생성 및 등록
            for (int i = 0; i < 12; i++)
            {
                int row = i / 6;
                int col = i % 6;
                global::System.Windows.Forms.Button btn = new global::System.Windows.Forms.Button();
                btn.Font = new global::System.Drawing.Font("Segoe UI", 9f, global::System.Drawing.FontStyle.Bold, global::System.Drawing.GraphicsUnit.Point, 0);
                btn.Location = new global::System.Drawing.Point(15 + col * 50, 72 + row * 41);
                btn.Name = $"button_QuickSlot_F{i + 1}";
                btn.Size = new global::System.Drawing.Size(46, 30);
                btn.TabIndex = 2 + i;
                btn.Tag = i;
                btn.Text = $"F{i + 1}";
                btn.UseVisualStyleBackColor = false;
                btn.Click += new System.EventHandler(this.button_QuickSlot_FKey_Click);
                this.buttons_QuickSlot_FKeys[i] = btn;
                this.groupBox_QuickSlot.Controls.Add(btn);
            }

            // 퀵슬롯 키 간 입력 지연 시간(ms) 입력 텍스트박스
            this.textBox_QuickSlot_Delay.Font = new global::System.Drawing.Font("Segoe UI", 10.5f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.textBox_QuickSlot_Delay.ImeMode = global::System.Windows.Forms.ImeMode.Disable;
            this.textBox_QuickSlot_Delay.Location = new global::System.Drawing.Point(15, 156);
            this.textBox_QuickSlot_Delay.MaxLength = 4;
            this.textBox_QuickSlot_Delay.Name = "textBox_QuickSlot_Delay";
            this.textBox_QuickSlot_Delay.Size = new global::System.Drawing.Size(130, 26);
            this.textBox_QuickSlot_Delay.TabIndex = 14;
            this.textBox_QuickSlot_Delay.Text = "100";
            this.textBox_QuickSlot_Delay.KeyDown += new global::System.Windows.Forms.KeyEventHandler(this.textBox_KeyDown);

            // 퀵슬롯 입력 지연 시간 안내 라벨
            this.label_QuickSlot_Delay.AutoSize = true;
            this.label_QuickSlot_Delay.Font = new global::System.Drawing.Font("Segoe UI", 9.5f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.label_QuickSlot_Delay.Location = new global::System.Drawing.Point(155, 160);
            this.label_QuickSlot_Delay.Name = "label_QuickSlot_Delay";
            this.label_QuickSlot_Delay.Size = new global::System.Drawing.Size(140, 20);
            this.label_QuickSlot_Delay.TabIndex = 15;
            this.label_QuickSlot_Delay.Text = "입력 지연 (ms)";
            this.label_QuickSlot_Delay.UseCompatibleTextRendering = true;
            #endregion

            #region [2-6. 스킬 범위 오버레이 그룹 UI 배치 및 속성 설정 (중단 좌상)]
            this.groupBox_Skill.Controls.Add(this.button_SkillOverlay_Enable);
            this.groupBox_Skill.Controls.Add(this.textBox_SkillOverlay_Hotkey);
            this.groupBox_Skill.Controls.Add(this.radioButton_Skill_UserRange);
            this.groupBox_Skill.Controls.Add(this.button_Skill_RangeColor);
            this.groupBox_Skill.Controls.Add(this.radioButton_Skill_StraightRange);
            this.groupBox_Skill.Controls.Add(this.radioButton_Skill_CustomRange);
            this.groupBox_Skill.Controls.Add(this.panel_SkillSeparator);
            this.groupBox_Skill.Controls.Add(this.checkBox_Skill_RangeExtension);
            this.groupBox_Skill.Controls.Add(this.checkBox_Skill_RangeExtensionItem);
            this.groupBox_Skill.Controls.Add(this.label_Skill_Range);
            this.groupBox_Skill.Controls.Add(this.textBox_Skill_Range);
            this.groupBox_Skill.Controls.Add(this.textBox_Skill_AttackRange);
            this.groupBox_Skill.Controls.Add(this.label_Skill_AttackRange);
            this.groupBox_Skill.Controls.Add(this.button_Skill_AttackRangeColor);
            this.groupBox_Skill.Controls.Add(this.label_Skill_RangeOpacity);
            this.groupBox_Skill.Controls.Add(this.Skill_Range_Opacity);

            this.groupBox_Skill.Font = new global::System.Drawing.Font("Segoe UI", 11f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.groupBox_Skill.Location = new global::System.Drawing.Point(15, 50);
            this.groupBox_Skill.Name = "groupBox_Skill";
            this.groupBox_Skill.Size = new global::System.Drawing.Size(330, 278);
            this.groupBox_Skill.TabIndex = 3;
            this.groupBox_Skill.TabStop = false;
            this.groupBox_Skill.Text = "스킬 범위 오버레이";
            this.groupBox_Skill.UseCompatibleTextRendering = true;

            // 스킬 범위 오버레이 활성/비활성 토글 버튼
            this.button_SkillOverlay_Enable.Font = new global::System.Drawing.Font("Segoe UI", 9f, global::System.Drawing.FontStyle.Bold, global::System.Drawing.GraphicsUnit.Point, 0);
            this.button_SkillOverlay_Enable.Location = new global::System.Drawing.Point(15, 27);
            this.button_SkillOverlay_Enable.Name = "button_SkillOverlay_Enable";
            this.button_SkillOverlay_Enable.Size = new global::System.Drawing.Size(148, 26);
            this.button_SkillOverlay_Enable.TabIndex = 0;
            this.button_SkillOverlay_Enable.Text = "활성";
            this.button_SkillOverlay_Enable.UseCompatibleTextRendering = true;
            this.button_SkillOverlay_Enable.UseVisualStyleBackColor = false;
            this.button_SkillOverlay_Enable.Click += new System.EventHandler(this.button_SkillOverlay_Enable_Click);

            // 스킬 범위 오버레이 토글 단축키 입력 박스
            this.textBox_SkillOverlay_Hotkey.Font = new global::System.Drawing.Font("Segoe UI", 9f, global::System.Drawing.FontStyle.Bold, global::System.Drawing.GraphicsUnit.Point, 0);
            this.textBox_SkillOverlay_Hotkey.Location = new global::System.Drawing.Point(169, 27);
            this.textBox_SkillOverlay_Hotkey.Name = "textBox_SkillOverlay_Hotkey";
            this.textBox_SkillOverlay_Hotkey.ReadOnly = true;
            this.textBox_SkillOverlay_Hotkey.Size = new global::System.Drawing.Size(146, 26);
            this.textBox_SkillOverlay_Hotkey.TabIndex = 13;
            this.textBox_SkillOverlay_Hotkey.Text = "단축키 입력";
            this.textBox_SkillOverlay_Hotkey.TextAlign = global::System.Windows.Forms.HorizontalAlignment.Center;
            this.textBox_SkillOverlay_Hotkey.Click += new System.EventHandler(this.textBox_SkillOverlay_Hotkey_Click);
            this.textBox_SkillOverlay_Hotkey.KeyDown += new global::System.Windows.Forms.KeyEventHandler(this.textBox_SkillOverlay_Hotkey_KeyDown);
            this.textBox_SkillOverlay_Hotkey.Leave += new System.EventHandler(this.textBox_SkillOverlay_Hotkey_Leave);

            // 자기 중심 범위 모드 라디오 버튼
            this.radioButton_Skill_UserRange.AutoSize = true;
            this.radioButton_Skill_UserRange.Checked = true;
            this.radioButton_Skill_UserRange.Font = new global::System.Drawing.Font("Segoe UI", 9f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.radioButton_Skill_UserRange.Location = new global::System.Drawing.Point(15, 60);
            this.radioButton_Skill_UserRange.Name = "radioButton_Skill_UserRange";
            this.radioButton_Skill_UserRange.Size = new global::System.Drawing.Size(80, 20);
            this.radioButton_Skill_UserRange.TabIndex = 1;
            this.radioButton_Skill_UserRange.TabStop = true;
            this.radioButton_Skill_UserRange.Text = "자기중심";
            this.radioButton_Skill_UserRange.UseVisualStyleBackColor = true;
            this.radioButton_Skill_UserRange.CheckedChanged += new System.EventHandler(this.radioButton_SkillEnable_UserRange_CheckedChanged);

            // 직선 범위 모드 라디오 버튼
            this.radioButton_Skill_StraightRange.AutoSize = true;
            this.radioButton_Skill_StraightRange.Font = new global::System.Drawing.Font("Segoe UI", 9f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.radioButton_Skill_StraightRange.Location = new global::System.Drawing.Point(15, 89);
            this.radioButton_Skill_StraightRange.Name = "radioButton_Skill_StraightRange";
            this.radioButton_Skill_StraightRange.Size = new global::System.Drawing.Size(110, 20);
            this.radioButton_Skill_StraightRange.TabIndex = 2;
            this.radioButton_Skill_StraightRange.TabStop = true;
            this.radioButton_Skill_StraightRange.Text = "직선범위 (길이)";
            this.radioButton_Skill_StraightRange.UseVisualStyleBackColor = true;
            this.radioButton_Skill_StraightRange.CheckedChanged += new System.EventHandler(this.radioButton_Skill_StraightRange_CheckedChanged);

            // 지정 범위(마우스 추적) 모드 라디오 버튼
            this.radioButton_Skill_CustomRange.AutoSize = true;
            this.radioButton_Skill_CustomRange.Font = new global::System.Drawing.Font("Segoe UI", 9f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.radioButton_Skill_CustomRange.Location = new global::System.Drawing.Point(165, 89);
            this.radioButton_Skill_CustomRange.Name = "radioButton_Skill_CustomRange";
            this.radioButton_Skill_CustomRange.Size = new global::System.Drawing.Size(80, 20);
            this.radioButton_Skill_CustomRange.TabIndex = 3;
            this.radioButton_Skill_CustomRange.TabStop = true;
            this.radioButton_Skill_CustomRange.Text = "지정범위";
            this.radioButton_Skill_CustomRange.UseVisualStyleBackColor = true;
            this.radioButton_Skill_CustomRange.CheckedChanged += new System.EventHandler(this.radioButton_Skill_CustomRange_CheckedChanged);

            // 스킬 범위 색상 선택 버튼
            this.button_Skill_RangeColor.Font = new global::System.Drawing.Font("Segoe UI", 8f, global::System.Drawing.FontStyle.Bold, global::System.Drawing.GraphicsUnit.Point, 0);
            this.button_Skill_RangeColor.Location = new global::System.Drawing.Point(275, 86);
            this.button_Skill_RangeColor.Name = "button_Skill_RangeColor";
            this.button_Skill_RangeColor.Size = new global::System.Drawing.Size(40, 24);
            this.button_Skill_RangeColor.TabIndex = 11;
            this.button_Skill_RangeColor.Text = "색상";
            this.button_Skill_RangeColor.UseCompatibleTextRendering = true;
            this.button_Skill_RangeColor.UseVisualStyleBackColor = false;
            this.button_Skill_RangeColor.Click += new System.EventHandler(this.button_Skill_RangeColor_Click);

            // 모드 영역과 확장/수치 입력 영역을 구분하는 수평선 패널
            this.panel_SkillSeparator.BorderStyle = global::System.Windows.Forms.BorderStyle.None;
            this.panel_SkillSeparator.BackColor = global::System.Drawing.Color.LightGray;
            this.panel_SkillSeparator.Location = new global::System.Drawing.Point(15, 117);
            this.panel_SkillSeparator.Name = "panel_SkillSeparator";
            this.panel_SkillSeparator.Size = new global::System.Drawing.Size(300, 1);
            this.panel_SkillSeparator.TabIndex = 4;
            this.panel_SkillSeparator.TabStop = false;

            // 범위 연마(+20) 효과 적용 체크박스
            this.checkBox_Skill_RangeExtension.AutoSize = true;
            this.checkBox_Skill_RangeExtension.Font = new global::System.Drawing.Font("Segoe UI", 9f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.checkBox_Skill_RangeExtension.Location = new global::System.Drawing.Point(15, 129);
            this.checkBox_Skill_RangeExtension.Name = "checkBox_Skill_RangeExtension";
            this.checkBox_Skill_RangeExtension.Size = new global::System.Drawing.Size(82, 24);
            this.checkBox_Skill_RangeExtension.TabIndex = 5;
            this.checkBox_Skill_RangeExtension.Text = "범위 연마";
            this.checkBox_Skill_RangeExtension.UseVisualStyleBackColor = true;
            this.checkBox_Skill_RangeExtension.CheckedChanged += new System.EventHandler(this.checkBox_Skill_RangeExtension_CheckedChanged);

            // 불시엔(+7) 아이템 효과 적용 체크박스
            this.checkBox_Skill_RangeExtensionItem.AutoSize = true;
            this.checkBox_Skill_RangeExtensionItem.Font = new global::System.Drawing.Font("Segoe UI", 9f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.checkBox_Skill_RangeExtensionItem.Location = new global::System.Drawing.Point(165, 129);
            this.checkBox_Skill_RangeExtensionItem.Name = "checkBox_Skill_RangeExtensionItem";
            this.checkBox_Skill_RangeExtensionItem.Size = new global::System.Drawing.Size(65, 24);
            this.checkBox_Skill_RangeExtensionItem.TabIndex = 6;
            this.checkBox_Skill_RangeExtensionItem.Text = "불시엔";
            this.checkBox_Skill_RangeExtensionItem.UseVisualStyleBackColor = true;
            this.checkBox_Skill_RangeExtensionItem.CheckedChanged += new System.EventHandler(this.checkBox_Skill_RangeExtensionItem_CheckedChanged);

            // 스킬 범위값 입력 텍스트박스
            this.textBox_Skill_Range.Font = new global::System.Drawing.Font("Segoe UI", 11f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.textBox_Skill_Range.ImeMode = global::System.Windows.Forms.ImeMode.Disable;
            this.textBox_Skill_Range.Location = new global::System.Drawing.Point(15, 161);
            this.textBox_Skill_Range.MaxLength = 2;
            this.textBox_Skill_Range.Name = "textBox_Skill_Range";
            this.textBox_Skill_Range.Size = new global::System.Drawing.Size(130, 27);
            this.textBox_Skill_Range.TabIndex = 7;
            this.textBox_Skill_Range.KeyDown += new global::System.Windows.Forms.KeyEventHandler(this.textBox_KeyDown);

            // 스킬 범위값 안내 라벨
            this.label_Skill_Range.AutoSize = true;
            this.label_Skill_Range.Font = new global::System.Drawing.Font("Segoe UI", 9.5f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.label_Skill_Range.Location = new global::System.Drawing.Point(155, 165);
            this.label_Skill_Range.Name = "label_Skill_Range";
            this.label_Skill_Range.Size = new global::System.Drawing.Size(150, 20);
            this.label_Skill_Range.TabIndex = 14;
            this.label_Skill_Range.Text = "스킬 범위값 (예: 30~60)";
            this.label_Skill_Range.UseCompatibleTextRendering = true;

            // 직선 범위 내 사거리 외곽선 원 값 입력 텍스트박스(직선 범위 전용)
            this.textBox_Skill_AttackRange.Enabled = false;
            this.textBox_Skill_AttackRange.Font = new global::System.Drawing.Font("Segoe UI", 11f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.textBox_Skill_AttackRange.ImeMode = global::System.Windows.Forms.ImeMode.Disable;
            this.textBox_Skill_AttackRange.Location = new global::System.Drawing.Point(15, 197);
            this.textBox_Skill_AttackRange.MaxLength = 2;
            this.textBox_Skill_AttackRange.Name = "textBox_Skill_AttackRange";
            this.textBox_Skill_AttackRange.Size = new global::System.Drawing.Size(130, 27);
            this.textBox_Skill_AttackRange.TabIndex = 8;
            this.textBox_Skill_AttackRange.Text = "30";
            this.textBox_Skill_AttackRange.KeyDown += new global::System.Windows.Forms.KeyEventHandler(this.textBox_KeyDown);

            // 직선 범위 내 사거리 안내 라벨
            this.label_Skill_AttackRange.AutoSize = true;
            this.label_Skill_AttackRange.Enabled = false;
            this.label_Skill_AttackRange.Font = new global::System.Drawing.Font("Segoe UI", 9.5f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.label_Skill_AttackRange.Location = new global::System.Drawing.Point(155, 201);
            this.label_Skill_AttackRange.Name = "label_Skill_AttackRange";
            this.label_Skill_AttackRange.Size = new global::System.Drawing.Size(115, 20);
            this.label_Skill_AttackRange.TabIndex = 9;
            this.label_Skill_AttackRange.Text = "사거리 (직선 전용)";
            this.label_Skill_AttackRange.UseCompatibleTextRendering = true;

            // 직선 범위 내 사거리 외곽선 원 색상 선택 버튼
            this.button_Skill_AttackRangeColor.Enabled = false;
            this.button_Skill_AttackRangeColor.Font = new global::System.Drawing.Font("Segoe UI", 8f, global::System.Drawing.FontStyle.Bold, global::System.Drawing.GraphicsUnit.Point, 0);
            this.button_Skill_AttackRangeColor.Location = new global::System.Drawing.Point(275, 198);
            this.button_Skill_AttackRangeColor.Name = "button_Skill_AttackRangeColor";
            this.button_Skill_AttackRangeColor.Size = new global::System.Drawing.Size(40, 24);
            this.button_Skill_AttackRangeColor.TabIndex = 12;
            this.button_Skill_AttackRangeColor.Text = "원색상";
            this.button_Skill_AttackRangeColor.UseCompatibleTextRendering = true;
            this.button_Skill_AttackRangeColor.UseVisualStyleBackColor = false;
            this.button_Skill_AttackRangeColor.Click += new System.EventHandler(this.button_Skill_AttackRangeColor_Click);

            // 스킬 범위 오버레이 투명도 조절 트랙바 (0~200)
            this.Skill_Range_Opacity.Location = new global::System.Drawing.Point(15, 230);
            this.Skill_Range_Opacity.Name = "Skill_Range_Opacity";
            this.Skill_Range_Opacity.Size = new global::System.Drawing.Size(130, 45);
            this.Skill_Range_Opacity.TabIndex = 15;
            this.Skill_Range_Opacity.Maximum = 200;
            this.Skill_Range_Opacity.TickFrequency = 50;
            this.Skill_Range_Opacity.Scroll += new System.EventHandler(this.Skill_RangeOpacity_Scroll);

            // 스킬 범위 투명도 안내 라벨
            this.label_Skill_RangeOpacity.AutoSize = true;
            this.label_Skill_RangeOpacity.Font = new global::System.Drawing.Font("Segoe UI", 10f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.label_Skill_RangeOpacity.Location = new global::System.Drawing.Point(155, 238);
            this.label_Skill_RangeOpacity.Name = "label_Skill_RangeOpacity";
            this.label_Skill_RangeOpacity.Size = new global::System.Drawing.Size(150, 25);
            this.label_Skill_RangeOpacity.TabIndex = 10;
            this.label_Skill_RangeOpacity.Text = "스킬 범위 투명도";
            this.label_Skill_RangeOpacity.UseCompatibleTextRendering = true;
            #endregion

            #region [2-7. 편의 기능 그룹 UI 배치 및 속성 설정 (중단 좌중)]
            this.groupBox_Convenience.Controls.Add(this.checkBox_SpaceToEnter_Enable);
            this.groupBox_Convenience.Controls.Add(this.textBox_SpaceToEnter_Duration);
            this.groupBox_Convenience.Controls.Add(this.label_SpaceToEnter_Duration);
            this.groupBox_Convenience.Controls.Add(this.panel_ConvenienceSeparator1);
            this.groupBox_Convenience.Controls.Add(this.checkBox_ClockOverlay_Enable);
            this.groupBox_Convenience.Controls.Add(this.checkBox_NgsxOverlay_Enable);
            this.groupBox_Convenience.Controls.Add(this.comboBox_Convenience_FontSize);
            this.groupBox_Convenience.Controls.Add(this.label_Convenience_FontSize);
            this.groupBox_Convenience.Controls.Add(this.trackBar_Convenience_Opacity);
            this.groupBox_Convenience.Controls.Add(this.label_Convenience_Opacity);

            this.groupBox_Convenience.Font = new global::System.Drawing.Font("Segoe UI", 11f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.groupBox_Convenience.Location = new global::System.Drawing.Point(15, 336);
            this.groupBox_Convenience.Name = "groupBox_Convenience";
            this.groupBox_Convenience.Size = new global::System.Drawing.Size(330, 214);
            this.groupBox_Convenience.TabIndex = 4;
            this.groupBox_Convenience.TabStop = false;
            this.groupBox_Convenience.Text = "편의 기능";
            this.groupBox_Convenience.UseCompatibleTextRendering = true;

            // Space → Enter 치환(1~5 키 입력 후 일정 시간 유지) 기능 사용 체크박스
            this.checkBox_SpaceToEnter_Enable.AutoSize = true;
            this.checkBox_SpaceToEnter_Enable.Font = new global::System.Drawing.Font("Segoe UI", 9.5f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.checkBox_SpaceToEnter_Enable.Location = new global::System.Drawing.Point(15, 25);
            this.checkBox_SpaceToEnter_Enable.Name = "checkBox_SpaceToEnter_Enable";
            this.checkBox_SpaceToEnter_Enable.Size = new global::System.Drawing.Size(250, 24);
            this.checkBox_SpaceToEnter_Enable.TabIndex = 0;
            this.checkBox_SpaceToEnter_Enable.Text = "Space → Enter 치환 (1~5 키)";
            this.checkBox_SpaceToEnter_Enable.UseVisualStyleBackColor = true;
            this.checkBox_SpaceToEnter_Enable.CheckedChanged += new System.EventHandler(this.checkBox_SpaceToEnter_Enable_CheckedChanged);

            // Space → Enter 치환 유지 시간(ms) 입력 텍스트박스
            this.textBox_SpaceToEnter_Duration.Font = new global::System.Drawing.Font("Segoe UI", 10.5f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.textBox_SpaceToEnter_Duration.ImeMode = global::System.Windows.Forms.ImeMode.Disable;
            this.textBox_SpaceToEnter_Duration.Location = new global::System.Drawing.Point(15, 51);
            this.textBox_SpaceToEnter_Duration.MaxLength = 4;
            this.textBox_SpaceToEnter_Duration.Name = "textBox_SpaceToEnter_Duration";
            this.textBox_SpaceToEnter_Duration.Size = new global::System.Drawing.Size(130, 26);
            this.textBox_SpaceToEnter_Duration.TabIndex = 1;
            this.textBox_SpaceToEnter_Duration.KeyDown += new global::System.Windows.Forms.KeyEventHandler(this.textBox_KeyDown);

            // Space → Enter 치환 유지 시간 안내 라벨
            this.label_SpaceToEnter_Duration.AutoSize = true;
            this.label_SpaceToEnter_Duration.Font = new global::System.Drawing.Font("Segoe UI", 9.5f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.label_SpaceToEnter_Duration.Location = new global::System.Drawing.Point(155, 54);
            this.label_SpaceToEnter_Duration.Name = "label_SpaceToEnter_Duration";
            this.label_SpaceToEnter_Duration.Size = new global::System.Drawing.Size(155, 20);
            this.label_SpaceToEnter_Duration.TabIndex = 2;
            this.label_SpaceToEnter_Duration.Text = "유지 시간 (ms)";
            this.label_SpaceToEnter_Duration.UseCompatibleTextRendering = true;

            // 키 치환 항목과 오버레이 항목을 구분하는 수평선 패널
            this.panel_ConvenienceSeparator1.BorderStyle = global::System.Windows.Forms.BorderStyle.None;
            this.panel_ConvenienceSeparator1.BackColor = global::System.Drawing.Color.LightGray;
            this.panel_ConvenienceSeparator1.Location = new global::System.Drawing.Point(15, 89);
            this.panel_ConvenienceSeparator1.Name = "panel_ConvenienceSeparator1";
            this.panel_ConvenienceSeparator1.Size = new global::System.Drawing.Size(300, 1);
            this.panel_ConvenienceSeparator1.TabIndex = 3;
            this.panel_ConvenienceSeparator1.TabStop = false;

            // 현재시간 오버레이 표시 체크박스
            this.checkBox_ClockOverlay_Enable.AutoSize = true;
            this.checkBox_ClockOverlay_Enable.Font = new global::System.Drawing.Font("Segoe UI", 9.5f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.checkBox_ClockOverlay_Enable.Location = new global::System.Drawing.Point(15, 98);
            this.checkBox_ClockOverlay_Enable.Name = "checkBox_ClockOverlay_Enable";
            this.checkBox_ClockOverlay_Enable.Size = new global::System.Drawing.Size(150, 24);
            this.checkBox_ClockOverlay_Enable.TabIndex = 4;
            this.checkBox_ClockOverlay_Enable.Text = "현재시간 오버레이";
            this.checkBox_ClockOverlay_Enable.UseVisualStyleBackColor = true;
            this.checkBox_ClockOverlay_Enable.CheckedChanged += new System.EventHandler(this.checkBox_ClockOverlay_Enable_CheckedChanged);

            // NGS-X 동작확인 오버레이 표시 체크박스
            this.checkBox_NgsxOverlay_Enable.AutoSize = true;
            this.checkBox_NgsxOverlay_Enable.Font = new global::System.Drawing.Font("Segoe UI", 9.5f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.checkBox_NgsxOverlay_Enable.Location = new global::System.Drawing.Point(168, 98);
            this.checkBox_NgsxOverlay_Enable.Name = "checkBox_NgsxOverlay_Enable";
            this.checkBox_NgsxOverlay_Enable.Size = new global::System.Drawing.Size(152, 24);
            this.checkBox_NgsxOverlay_Enable.TabIndex = 5;
            this.checkBox_NgsxOverlay_Enable.Text = "NGS-X 동작확인";
            this.checkBox_NgsxOverlay_Enable.UseVisualStyleBackColor = true;
            this.checkBox_NgsxOverlay_Enable.CheckedChanged += new System.EventHandler(this.checkBox_NgsxOverlay_Enable_CheckedChanged);

            // [공용] 오버레이 글씨 크기 선택 드롭다운 및 라벨
            this.comboBox_Convenience_FontSize.DropDownStyle = global::System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBox_Convenience_FontSize.Enabled = false;
            this.comboBox_Convenience_FontSize.Font = new global::System.Drawing.Font("Segoe UI", 9f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.comboBox_Convenience_FontSize.Items.AddRange(new object[]
            {
                "15",
                "17",
                "19",
                "21",
                "23"
            });
            this.comboBox_Convenience_FontSize.Location = new global::System.Drawing.Point(15, 132);
            this.comboBox_Convenience_FontSize.Name = "comboBox_Convenience_FontSize";
            this.comboBox_Convenience_FontSize.Size = new global::System.Drawing.Size(130, 25);
            this.comboBox_Convenience_FontSize.TabIndex = 6;
            this.comboBox_Convenience_FontSize.SelectedIndexChanged += new System.EventHandler(this.comboBox_Convenience_FontSize_SelectedIndexChanged);

            // 공용 오버레이 글씨 크기 안내 라벨
            this.label_Convenience_FontSize.AutoSize = true;
            this.label_Convenience_FontSize.Enabled = false;
            this.label_Convenience_FontSize.Font = new global::System.Drawing.Font("Segoe UI", 9.5f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.label_Convenience_FontSize.Location = new global::System.Drawing.Point(155, 135);
            this.label_Convenience_FontSize.Name = "label_Convenience_FontSize";
            this.label_Convenience_FontSize.Size = new global::System.Drawing.Size(165, 20);
            this.label_Convenience_FontSize.TabIndex = 7;
            this.label_Convenience_FontSize.Text = "오버레이 글씨 크기 (px)";
            this.label_Convenience_FontSize.UseCompatibleTextRendering = true;

            // [공용] 오버레이 투명도 조절 트랙바 (0~100)
            this.trackBar_Convenience_Opacity.Enabled = false;
            this.trackBar_Convenience_Opacity.Location = new global::System.Drawing.Point(15, 166);
            this.trackBar_Convenience_Opacity.Maximum = 100;
            this.trackBar_Convenience_Opacity.Name = "trackBar_Convenience_Opacity";
            this.trackBar_Convenience_Opacity.Size = new global::System.Drawing.Size(130, 35);
            this.trackBar_Convenience_Opacity.TabIndex = 8;
            this.trackBar_Convenience_Opacity.TickFrequency = 20;
            this.trackBar_Convenience_Opacity.Scroll += new System.EventHandler(this.trackBar_Convenience_Opacity_Scroll);

            // 공용 오버레이 투명도 안내 라벨
            this.label_Convenience_Opacity.AutoSize = true;
            this.label_Convenience_Opacity.Enabled = false;
            this.label_Convenience_Opacity.Font = new global::System.Drawing.Font("Segoe UI", 9.5f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.label_Convenience_Opacity.Location = new global::System.Drawing.Point(155, 173);
            this.label_Convenience_Opacity.Name = "label_Convenience_Opacity";
            this.label_Convenience_Opacity.Size = new global::System.Drawing.Size(165, 20);
            this.label_Convenience_Opacity.TabIndex = 9;
            this.label_Convenience_Opacity.Text = "오버레이 투명도";
            this.label_Convenience_Opacity.UseCompatibleTextRendering = true;
            #endregion

            #region [2-8. 하단 링크 및 시작 프로그램/저장 버튼 UI 배치 (하단 좌하 / 하단 우하)]
            // 프로젝트 GitHub 저장소 이동 링크 라벨
            this.linkLabel_GitHub.AutoSize = true;
            this.linkLabel_GitHub.Cursor = global::System.Windows.Forms.Cursors.Hand;
            this.linkLabel_GitHub.Font = new global::System.Drawing.Font("Segoe UI", 9f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.linkLabel_GitHub.LinkBehavior = global::System.Windows.Forms.LinkBehavior.HoverUnderline;
            this.linkLabel_GitHub.LinkColor = global::System.Drawing.Color.FromArgb(65, 105, 160);
            this.linkLabel_GitHub.ActiveLinkColor = global::System.Drawing.Color.FromArgb(35, 75, 130);
            this.linkLabel_GitHub.Location = new global::System.Drawing.Point(15, 554);
            this.linkLabel_GitHub.Name = "linkLabel_GitHub";
            this.linkLabel_GitHub.Text = "GitHub · Bad-Factory";
            this.linkLabel_GitHub.UseCompatibleTextRendering = true;
            this.linkLabel_GitHub.LinkClicked += new global::System.Windows.Forms.LinkLabelLinkClickedEventHandler(this.linkLabel_GitHub_LinkClicked);
            this.linkLabel_GitHub.MouseEnter += new System.EventHandler(this.linkLabel_GitHub_MouseEnter);
            this.linkLabel_GitHub.MouseLeave += new System.EventHandler(this.linkLabel_GitHub_MouseLeave);

            // Windows 시작 프로그램 자동 실행 등록 체크박스
            this.checkBox_RunAtStartup.AutoSize = true;
            this.checkBox_RunAtStartup.Font = new global::System.Drawing.Font("Segoe UI", 9f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.checkBox_RunAtStartup.Location = new global::System.Drawing.Point(355, 528);
            this.checkBox_RunAtStartup.Name = "checkBox_RunAtStartup";
            this.checkBox_RunAtStartup.Size = new global::System.Drawing.Size(130, 20);
            this.checkBox_RunAtStartup.TabIndex = 5;
            this.checkBox_RunAtStartup.Text = "시작 프로그램 등록";
            this.checkBox_RunAtStartup.UseCompatibleTextRendering = true;
            this.checkBox_RunAtStartup.UseVisualStyleBackColor = true;
            this.checkBox_RunAtStartup.CheckedChanged += new System.EventHandler(this.checkBox_RunAtStartup_CheckedChanged);

            // 시작 시 시스템 트레이 최소화 체크박스
            this.checkBox_StartMinimized.AutoSize = true;
            this.checkBox_StartMinimized.Font = new global::System.Drawing.Font("Segoe UI", 9f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            this.checkBox_StartMinimized.Location = new global::System.Drawing.Point(355, 552);
            this.checkBox_StartMinimized.Name = "checkBox_StartMinimized";
            this.checkBox_StartMinimized.Size = new global::System.Drawing.Size(150, 20);
            this.checkBox_StartMinimized.TabIndex = 6;
            this.checkBox_StartMinimized.Text = "시작 시 트레이 최소화";
            this.checkBox_StartMinimized.UseCompatibleTextRendering = true;
            this.checkBox_StartMinimized.UseVisualStyleBackColor = true;
            this.checkBox_StartMinimized.CheckedChanged += new System.EventHandler(this.checkBox_StartMinimized_CheckedChanged);

            // 변경된 설정 적용 및 INI 파일 저장 버튼
            this.button_Apply.Font = new global::System.Drawing.Font("Segoe UI", 9.5f, global::System.Drawing.FontStyle.Bold, global::System.Drawing.GraphicsUnit.Point, 0);
            this.button_Apply.Location = new global::System.Drawing.Point(545, 528);
            this.button_Apply.Name = "button_Apply";
            this.button_Apply.Size = new global::System.Drawing.Size(140, 44);
            this.button_Apply.TabIndex = 7;
            this.button_Apply.Text = "설정값 저장";
            this.button_Apply.UseCompatibleTextRendering = true;
            this.button_Apply.UseVisualStyleBackColor = true;
            this.button_Apply.Click += new System.EventHandler(this.button_Apply_Click);
            #endregion

            #region [2-9. 시스템 트레이 아이콘 및 우클릭 컨텍스트 메뉴 설정]
            this.contextMenuStrip1.Items.AddRange(new global::System.Windows.Forms.ToolStripItem[]
            {
                this.toolStripMenuItemOpen,
                this.toolStripMenuItemExit
            });
            this.contextMenuStrip1.Name = "contextMenuStrip1";
            this.contextMenuStrip1.Size = new global::System.Drawing.Size(100, 48);

            // 트레이 컨텍스트 메뉴 [열기] 항목
            this.toolStripMenuItemOpen.Name = "toolStripMenuItemOpen";
            this.toolStripMenuItemOpen.Size = new global::System.Drawing.Size(99, 22);
            this.toolStripMenuItemOpen.Text = "열기";
            this.toolStripMenuItemOpen.Click += new System.EventHandler(this.TrayMenu_Open_Click);

            // 트레이 컨텍스트 메뉴 [종료] 항목
            this.toolStripMenuItemExit.Name = "toolStripMenuItemExit";
            this.toolStripMenuItemExit.Size = new global::System.Drawing.Size(99, 22);
            this.toolStripMenuItemExit.Text = "종료";
            this.toolStripMenuItemExit.Click += new System.EventHandler(this.TrayMenu_Exit_Click);

            // 시스템 트레이 아이콘 속성 및 이벤트 연결
            this.notifyIcon1.ContextMenuStrip = this.contextMenuStrip1;
            this.notifyIcon1.Icon = (global::System.Drawing.Icon)componentResourceManager.GetObject("$this.Icon");
            this.notifyIcon1.Text = "TalesWeaver Assistance";
            this.notifyIcon1.Visible = true;
            this.notifyIcon1.DoubleClick += new System.EventHandler(this.NotifyIcon_DoubleClick);
            #endregion

            #region [2-10. 메인 폼(Form1) 창 전체 속성 및 컨트롤 등록]
            base.AutoScaleDimensions = new global::System.Drawing.SizeF(96f, 96f);
            base.AutoScaleMode = global::System.Windows.Forms.AutoScaleMode.Dpi;
            this.AutoScroll = true;
            this.AutoSize = true;
            base.ClientSize = new global::System.Drawing.Size(700, 590);
            base.KeyPreview = true;

            // 메인 폼 최상위 컨트롤 컬렉션 등록
            base.Controls.Add(this.button_OnlyWhenTalesWeaverRunning);
            base.Controls.Add(this.linkLabel_GitHub);
            base.Controls.Add(this.checkBox_RunAtStartup);
            base.Controls.Add(this.checkBox_StartMinimized);
            base.Controls.Add(this.button_Apply);
            base.Controls.Add(this.groupBox_Skill);
            base.Controls.Add(this.groupBox_CustomCursor);
            base.Controls.Add(this.groupBox_QuickSlot);
            base.Controls.Add(this.groupBox_Convenience);

            // 고정 다이얼로그 스타일 및 창 제어 버튼 속성
            base.FormBorderStyle = global::System.Windows.Forms.FormBorderStyle.FixedDialog;
            base.MinimizeBox = true;
            base.MaximizeBox = false;
            base.Resize += new System.EventHandler(this.Form1_Resize);
            base.KeyDown += new global::System.Windows.Forms.KeyEventHandler(this.Form1_KeyDown);

            // 폼 기본 글꼴, 아이콘, 제목 및 생명주기 이벤트 등록
            this.Font = new global::System.Drawing.Font("Segoe UI", 9f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 0);
            base.Icon = (global::System.Drawing.Icon)componentResourceManager.GetObject("$this.Icon");
            base.Name = "Form1";
            this.Text = "TalesWeaver Assistance";

            base.FormClosing += new global::System.Windows.Forms.FormClosingEventHandler(this.Form1_FormClosing);
            base.StartPosition = global::System.Windows.Forms.FormStartPosition.CenterScreen;
            base.Load += new System.EventHandler(this.Form1_Load);
            base.Shown += new System.EventHandler(this.Form1_Shown);
            #endregion

            #region [2-11. 레이아웃 일괄 업데이트 재개 (ResumeLayout)]
            this.groupBox_CustomCursor.ResumeLayout(false);
            this.groupBox_CustomCursor.PerformLayout();
            this.groupBox_Skill.ResumeLayout(false);
            this.groupBox_Skill.PerformLayout();
            this.contextMenuStrip1.ResumeLayout(false);
            this.groupBox_Convenience.ResumeLayout(false);
            this.groupBox_Convenience.PerformLayout();
            this.groupBox_QuickSlot.ResumeLayout(false);
            this.groupBox_QuickSlot.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.Mouse_Opacity)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.trackBar_Mouse_Speed)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.Skill_Range_Opacity)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.trackBar_Convenience_Opacity)).EndInit();
            base.ResumeLayout(false);
            this.PerformLayout();
            #endregion

            #region [2-12. 툴팁(ToolTip) 안내 메시지 설정]
            // 상단 실행 제한 제어 툴팁
            this.toolTip1.SetToolTip(this.button_OnlyWhenTalesWeaverRunning, "ON일 때 TalesWeaver(InphaseNXD.exe)가 포커스 중일 때만 기능을 동작시킵니다.");

            // 커서 오버레이 그룹 툴팁
            this.toolTip1.SetToolTip(this.button_CursorOverlay_Enable, "커서 오버레이의 사용/미사용 상태를 전환합니다.");
            this.toolTip1.SetToolTip(this.comboBox_CursorPreset, "기본 제공 커서 프리셋 또는 사용자 커서(Custom)를 선택합니다.");
            this.toolTip1.SetToolTip(this.button_BrowseCursorImage, "사용자 커서로 사용할 이미지 파일(PNG, JPG, ICO 등)을 선택합니다.");
            this.toolTip1.SetToolTip(this.textBox_Mouse_Size, "커서 오버레이의 크기를 픽셀(px) 단위로 입력합니다.");
            this.toolTip1.SetToolTip(this.Mouse_Opacity, "커서 오버레이의 투명도를 조절합니다 (0~255).");
            this.toolTip1.SetToolTip(this.trackBar_Mouse_Speed, "마우스 포인트 속도를 조절합니다 (1~20).");
            this.toolTip1.SetToolTip(this.button_CursorClip_Enable, "게임 창이 포커스 중일 때 커서가 게임 창 밖으로 벗어나지 않도록 고정합니다.");

            // 스킬 범위 오버레이 그룹 툴팁
            this.toolTip1.SetToolTip(this.button_SkillOverlay_Enable, "스킬 범위 오버레이의 사용/미사용 상태를 전환합니다.");
            this.toolTip1.SetToolTip(this.textBox_SkillOverlay_Hotkey, "클릭 후 오버레이 전환에 사용할 단축키를 누르세요 (Esc/BackSpace/Delete로 해제).");
            this.toolTip1.SetToolTip(this.radioButton_Skill_UserRange, "캐릭터 위치를 기준으로 자기 중심 범위 오버레이를 표시합니다.");
            this.toolTip1.SetToolTip(this.radioButton_Skill_StraightRange, "캐릭터 위치를 기준으로 직선 범위 오버레이를 표시합니다.");
            this.toolTip1.SetToolTip(this.radioButton_Skill_CustomRange, "마우스 위치를 기준으로 지정 범위 오버레이를 표시합니다.");
            this.toolTip1.SetToolTip(this.button_Skill_RangeColor, "스킬 범위 오버레이의 색상을 선택합니다.");
            this.toolTip1.SetToolTip(this.checkBox_Skill_RangeExtension, "스킬 범위 연마 효과를 적용하여 범위를 넓힙니다 (+20).");
            this.toolTip1.SetToolTip(this.checkBox_Skill_RangeExtensionItem, "불시엔 효과를 적용하여 범위를 넓힙니다 (+7).");
            this.toolTip1.SetToolTip(this.textBox_Skill_Range, "스킬 범위값을 입력합니다 (예: 자기 중심 44/48, 직선 40'30, 지정 32/36).");
            this.toolTip1.SetToolTip(this.textBox_Skill_AttackRange, "직선 범위 사용 시 겹쳐 표시할 사거리 외곽선 원 값을 입력합니다 (기본 30, 직선 범위 이하).");
            this.toolTip1.SetToolTip(this.button_Skill_AttackRangeColor, "직선 범위 내 사거리 외곽선 원의 색상을 선택합니다 (기본 흰색).");
            this.toolTip1.SetToolTip(this.Skill_Range_Opacity, "스킬 범위 오버레이의 투명도를 조절합니다 (0~200).");

            // 편의 기능 그룹 툴팁
            this.toolTip1.SetToolTip(this.checkBox_SpaceToEnter_Enable, "1~5 키 입력 후 지정된 시간 동안 Space 키를 Enter 키로 치환합니다.");
            this.toolTip1.SetToolTip(this.textBox_SpaceToEnter_Duration, "Space → Enter 치환 유지 시간을 입력합니다 (ms, 최대 2000ms).");
            this.toolTip1.SetToolTip(this.checkBox_ClockOverlay_Enable, "게임 화면에 현재시간 오버레이를 표시합니다.");
            this.toolTip1.SetToolTip(this.checkBox_NgsxOverlay_Enable, "TalesWeaver 미포커스 5초 후 InphaseNXD.exe 및 grap-core64.aes 동작 상태를 우측 하단에 표시합니다.");
            this.toolTip1.SetToolTip(this.trackBar_Convenience_Opacity, "편의 기능 오버레이의 투명도를 조절합니다 (0~100).");
            this.toolTip1.SetToolTip(this.comboBox_Convenience_FontSize, "편의 기능 오버레이 글씨 크기를 선택합니다.");

            // 퀵슬롯 빠른 사용 그룹 툴팁
            this.toolTip1.SetToolTip(this.button_QuickSlot_Enable, "퀵슬롯 빠른 사용 기능의 활성화/비활성화 상태를 전환합니다.");
            this.toolTip1.SetToolTip(this.textBox_QuickSlot_Hotkey, "클릭 후 퀵슬롯 실행에 사용할 단축키를 누르세요 (Esc/BackSpace/Delete로 해제).");
            if (this.buttons_QuickSlot_FKeys != null)
            {
                for (int i = 0; i < this.buttons_QuickSlot_FKeys.Length; i++)
                {
                    if (this.buttons_QuickSlot_FKeys[i] != null)
                    {
                        this.toolTip1.SetToolTip(this.buttons_QuickSlot_FKeys[i], $"퀵슬롯 빠른 사용 시 F{i + 1} 키 포함 여부를 전환합니다.");
                    }
                }
            }
            this.toolTip1.SetToolTip(this.textBox_QuickSlot_Delay, "선택된 F1~F12 키 사이의 입력 지연 시간을 입력합니다 (ms, 최대 2000ms).");

            // 하단 링크, 시작 옵션 및 저장 버튼 툴팁
            this.toolTip1.SetToolTip(this.linkLabel_GitHub, "프로젝트 GitHub 저장소 페이지를 브라우저에서 엽니다.");
            this.toolTip1.SetToolTip(this.checkBox_RunAtStartup, "Windows 시작 시 프로그램을 자동으로 실행합니다.");
            this.toolTip1.SetToolTip(this.checkBox_StartMinimized, "프로그램 실행 시 메인 창을 열지 않고 시스템 트레이로 최소화합니다.");
            this.toolTip1.SetToolTip(this.button_Apply, "현재 변경된 설정값을 적용하고 설정 파일에 저장합니다.");
            #endregion
        }
        #endregion

        #region [3. 필드 및 컨트롤 변수 선언부 (Fields Declaration)]

        #region [3-1. 상단 실행 제한 제어 필드]
        /// <summary>TalesWeaver 실행 중 활성 제한 토글 버튼</summary>
        private global::System.Windows.Forms.Button button_OnlyWhenTalesWeaverRunning;
        #endregion

        #region [3-2. 시스템 컴포넌트 및 툴팁 관리 필드]
        /// <summary>컨트롤 및 자원 관리를 위한 컴포넌트 컨테이너</summary>
        private global::System.ComponentModel.IContainer components;
        /// <summary>각 UI 컨트롤에 대한 도움말 툴팁 컴포넌트</summary>
        private global::System.Windows.Forms.ToolTip toolTip1;
        #endregion

        #region [3-3. 커서 크기 및 투명도 설정 그룹 필드]
        /// <summary>병합 이전 호환용 커서 설정 그룹박스 필드</summary>
        private global::System.Windows.Forms.GroupBox groupBox_cursor;
        /// <summary>커서 투명도 조절 트랙바 안내 라벨</summary>
        private global::System.Windows.Forms.Label label2;
        /// <summary>마우스 커서 크기 입력 텍스트박스 안내 라벨</summary>
        private global::System.Windows.Forms.Label label1;
        /// <summary>커서 오버레이 투명도 조절 트랙바 (0~255)</summary>
        private System.Windows.Forms.TrackBar Mouse_Opacity;
        /// <summary>마우스 커서 크기 입력 텍스트박스 (px)</summary>
        private global::System.Windows.Forms.TextBox textBox_Mouse_Size;
        #endregion

        #region [3-4. 하단 제어 버튼 및 시스템 트레이/메뉴 관련 필드]
        /// <summary>변경된 설정 적용 및 INI 저장 버튼</summary>
        private global::System.Windows.Forms.Button button_Apply;
        /// <summary>시스템 트레이 알림 영역 아이콘 컨트롤</summary>
        private global::System.Windows.Forms.NotifyIcon notifyIcon1;
        /// <summary>트레이 아이콘 우클릭 시 표시되는 컨텍스트 메뉴 스트립</summary>
        private global::System.Windows.Forms.ContextMenuStrip contextMenuStrip1;
        /// <summary>트레이 컨텍스트 메뉴 [열기] 항목</summary>
        private global::System.Windows.Forms.ToolStripMenuItem toolStripMenuItemOpen;
        /// <summary>트레이 컨텍스트 메뉴 [종료] 항목</summary>
        private global::System.Windows.Forms.ToolStripMenuItem toolStripMenuItemExit;
        /// <summary>프로젝트 GitHub 저장소 링크 라벨</summary>
        private global::System.Windows.Forms.LinkLabel linkLabel_GitHub;
        /// <summary>Windows 시작 프로그램 등록 체크박스</summary>
        private global::System.Windows.Forms.CheckBox checkBox_RunAtStartup;
        /// <summary>프로그램 시작 시 시스템 트레이로 최소화 체크박스</summary>
        private global::System.Windows.Forms.CheckBox checkBox_StartMinimized;
        #endregion

        #region [3-5. 커서 프리셋, 이미지 및 크기/투명도/속도 통합 그룹 필드]
        /// <summary>커서 오버레이 통합 설정 그룹박스</summary>
        private global::System.Windows.Forms.GroupBox groupBox_CustomCursor;
        /// <summary>커서 오버레이 사용/미사용 토글 버튼</summary>
        private global::System.Windows.Forms.Button button_CursorOverlay_Enable;
        /// <summary>커서 이미지 파일 찾아보기 버튼</summary>
        private global::System.Windows.Forms.Button button_BrowseCursorImage;
        /// <summary>커서 프리셋 선택 콤보박스</summary>
        private global::System.Windows.Forms.ComboBox comboBox_CursorPreset;
        /// <summary>마우스 포인트 속도 조절 트랙바</summary>
        private System.Windows.Forms.TrackBar trackBar_Mouse_Speed;
        /// <summary>마우스 포인트 속도 안내 라벨</summary>
        private global::System.Windows.Forms.Label label_Mouse_Speed;
        /// <summary>게임 창 포커스 중 커서 화면 제한 토글 버튼</summary>
        private global::System.Windows.Forms.Button button_CursorClip_Enable;
        #endregion

        #region [3-6. 센터 스킬 영역 오버레이 관련 필드]
        /// <summary>스킬 범위 오버레이 설정 그룹박스</summary>
        private global::System.Windows.Forms.GroupBox groupBox_Skill;
        /// <summary>스킬 범위 오버레이 사용/미사용 토글 버튼</summary>
        private global::System.Windows.Forms.Button button_SkillOverlay_Enable;
        /// <summary>스킬 범위 오버레이 활성/비활성 전환 단축키 입력 박스</summary>
        private global::System.Windows.Forms.TextBox textBox_SkillOverlay_Hotkey;
        /// <summary>자기 중심 범위(마름모) 모드 라디오 버튼</summary>
        private global::System.Windows.Forms.RadioButton radioButton_Skill_UserRange;
        /// <summary>스킬 범위 오버레이 색상 선택 버튼</summary>
        private global::System.Windows.Forms.Button button_Skill_RangeColor;
        /// <summary>직선 범위(타원) 모드 라디오 버튼</summary>
        private global::System.Windows.Forms.RadioButton radioButton_Skill_StraightRange;
        /// <summary>지정 범위(마우스 추적 타원) 모드 라디오 버튼</summary>
        private global::System.Windows.Forms.RadioButton radioButton_Skill_CustomRange;
        /// <summary>스킬 범위값 안내 라벨</summary>
        private global::System.Windows.Forms.Label label_Skill_Range;
        /// <summary>스킬 범위값 입력 텍스트박스</summary>
        private global::System.Windows.Forms.TextBox textBox_Skill_Range;
        /// <summary>범위 연마(+20) 효과 적용 체크박스</summary>
        private global::System.Windows.Forms.CheckBox checkBox_Skill_RangeExtension;
        /// <summary>불시엔(+7) 아이템 효과 적용 체크박스</summary>
        private global::System.Windows.Forms.CheckBox checkBox_Skill_RangeExtensionItem;
        /// <summary>스킬 범위 오버레이 투명도 조절 트랙바 (0~200)</summary>
        private System.Windows.Forms.TrackBar Skill_Range_Opacity;
        /// <summary>스킬 범위 투명도 안내 라벨</summary>
        private global::System.Windows.Forms.Label label_Skill_RangeOpacity;
        /// <summary>직선 범위 내 사거리 외곽선 원 값 입력 텍스트박스</summary>
        private global::System.Windows.Forms.TextBox textBox_Skill_AttackRange;
        /// <summary>직선 범위 내 사거리 안내 라벨</summary>
        private global::System.Windows.Forms.Label label_Skill_AttackRange;
        /// <summary>직선 범위 내 사거리 외곽선 원 색상 선택 버튼</summary>
        private global::System.Windows.Forms.Button button_Skill_AttackRangeColor;
        /// <summary>스킬 범위 설정 영역 구분선 패널</summary>
        private global::System.Windows.Forms.Panel panel_SkillSeparator;
        #endregion

        #region [3-7. 편의 기능 설정 관련 필드]
        /// <summary>편의 기능 설정 그룹박스</summary>
        private global::System.Windows.Forms.GroupBox groupBox_Convenience;
        /// <summary>Space → Enter 치환(1~5 키) 기능 사용 체크박스</summary>
        private global::System.Windows.Forms.CheckBox checkBox_SpaceToEnter_Enable;
        /// <summary>Space → Enter 치환 유지 시간 입력 텍스트박스 (ms)</summary>
        private global::System.Windows.Forms.TextBox textBox_SpaceToEnter_Duration;
        /// <summary>Space → Enter 치환 유지 시간 안내 라벨</summary>
        private global::System.Windows.Forms.Label label_SpaceToEnter_Duration;
        /// <summary>편의 기능 항목 구분선 패널</summary>
        private global::System.Windows.Forms.Panel panel_ConvenienceSeparator1;
        /// <summary>현재시간 오버레이 표시 체크박스</summary>
        private global::System.Windows.Forms.CheckBox checkBox_ClockOverlay_Enable;
        /// <summary>NGS-X 동작확인 오버레이 표시 체크박스</summary>
        private global::System.Windows.Forms.CheckBox checkBox_NgsxOverlay_Enable;
        /// <summary>편의 기능 오버레이 공용 투명도 조절 트랙바 (0~100)</summary>
        private System.Windows.Forms.TrackBar trackBar_Convenience_Opacity;
        /// <summary>편의 기능 오버레이 공용 투명도 안내 라벨</summary>
        private global::System.Windows.Forms.Label label_Convenience_Opacity;
        /// <summary>편의 기능 오버레이 공용 글씨 크기 선택 콤보박스</summary>
        private global::System.Windows.Forms.ComboBox comboBox_Convenience_FontSize;
        /// <summary>편의 기능 오버레이 공용 글씨 크기 안내 라벨</summary>
        private global::System.Windows.Forms.Label label_Convenience_FontSize;
        #endregion

        #region [3-8. 퀵슬롯 빠른 사용 설정 관련 필드]
        /// <summary>퀵슬롯 빠른 사용 설정 그룹박스</summary>
        private global::System.Windows.Forms.GroupBox groupBox_QuickSlot;
        /// <summary>퀵슬롯 빠른 사용 활성/비활성 토글 버튼</summary>
        private global::System.Windows.Forms.Button button_QuickSlot_Enable;
        /// <summary>퀵슬롯 시퀀스 실행 단축키 입력 박스</summary>
        private global::System.Windows.Forms.TextBox textBox_QuickSlot_Hotkey;
        /// <summary>퀵슬롯 키 간 입력 지연 시간 입력 텍스트박스 (ms)</summary>
        private global::System.Windows.Forms.TextBox textBox_QuickSlot_Delay;
        /// <summary>퀵슬롯 입력 지연 시간 안내 라벨</summary>
        private global::System.Windows.Forms.Label label_QuickSlot_Delay;
        /// <summary>F1~F12 퀵슬롯 키 선택 토글 버튼 배열 (길이 12)</summary>
        private global::System.Windows.Forms.Button[] buttons_QuickSlot_FKeys;
        #endregion

        #endregion
    }
}