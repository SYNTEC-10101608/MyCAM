namespace MyCAM.Editor.Dialog
{
	partial class PathOrderDlg
	{
		/// <summary>
		/// Required designer variable.
		/// </summary>
		private System.ComponentModel.IContainer components = null;

		/// <summary>
		/// Clean up any resources being used.
		/// </summary>
		/// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
		protected override void Dispose( bool disposing )
		{
			if( disposing && ( components != null ) ) {
				components.Dispose();
			}

			// dispose preview images
			if( disposing ) {
				m_imgExtrusionFirst_FromTop_Counterclockwise?.Dispose();
				m_imgExtrusionFirst_FromBottom_Counterclockwise?.Dispose();
				m_imgRotationFirst_FromTop_Clockwise?.Dispose();
				m_imgRotationFirst_FromTop_Counterclockwise?.Dispose();
			}
			base.Dispose( disposing );
		}

		#region Windows Form Designer generated code

		/// <summary>
		/// Required method for Designer support - do not modify
		/// the contents of this method with the code editor.
		/// </summary>
		private void InitializeComponent()
		{
			this.m_pnlManual = new CommonUI.Controls.SectionPanel();
			this.m_lblInsertGuide = new CommonUI.Controls.ThemedLabel();
			this.m_btnMoveUp = new CommonUI.Controls.ThemedButton();
			this.m_btnMoveDown = new CommonUI.Controls.ThemedButton();
			this.m_btnMoveToTop = new CommonUI.Controls.ThemedButton();
			this.m_pnlAuto = new CommonUI.Controls.SectionPanel();
			this.m_lblSortMethod = new CommonUI.Controls.ThemedLabel();
			this.m_cmbSortMethod = new System.Windows.Forms.ComboBox();
			this.m_btnApply = new CommonUI.Controls.ThemedButton();
			this.m_lblStartPath = new CommonUI.Controls.ThemedLabel();
			this.m_lblCylinderAxis = new CommonUI.Controls.ThemedLabel();
			this.m_cmbCylinderAxis = new System.Windows.Forms.ComboBox();
			this.m_lblExtrusionDir = new CommonUI.Controls.ThemedLabel();
			this.m_cmbExtrusionDir = new System.Windows.Forms.ComboBox();
			this.m_lblRotationDir = new CommonUI.Controls.ThemedLabel();
			this.m_cmbRotationDir = new System.Windows.Forms.ComboBox();
			this.m_lblExtrusionBandwidth = new CommonUI.Controls.ThemedLabel();
			this.m_numExtrusionBandwidth = new CommonUI.Controls.DebouncedNumericUpDown();
			this.m_lblExtrusionUnit = new CommonUI.Controls.ThemedLabel();
			this.m_lblRotationBandwidth = new CommonUI.Controls.ThemedLabel();
			this.m_numRotationBandwidth = new CommonUI.Controls.DebouncedNumericUpDown();
			this.m_lblRotationUnit = new CommonUI.Controls.ThemedLabel();
			this.m_picPreview = new System.Windows.Forms.PictureBox();
			this.m_btnComplete = new CommonUI.Controls.ThemedButton();
			this.m_pnlManual.SuspendLayout();
			this.m_pnlAuto.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)(this.m_numExtrusionBandwidth)).BeginInit();
			((System.ComponentModel.ISupportInitialize)(this.m_numRotationBandwidth)).BeginInit();
			((System.ComponentModel.ISupportInitialize)(this.m_picPreview)).BeginInit();
			this.SuspendLayout();
			// 
			// m_pnlManual
			// 
			this.m_pnlManual.Controls.Add(this.m_lblInsertGuide);
			this.m_pnlManual.Controls.Add(this.m_btnMoveUp);
			this.m_pnlManual.Controls.Add(this.m_btnMoveDown);
			this.m_pnlManual.Controls.Add(this.m_btnMoveToTop);
			this.m_pnlManual.Location = new System.Drawing.Point(12, 12);
			this.m_pnlManual.Name = "m_pnlManual";
			this.m_pnlManual.Size = new System.Drawing.Size(296, 129);
			this.m_pnlManual.TabIndex = 0;
			this.m_pnlManual.Text = "手動排序";
			// 
			// m_lblInsertGuide
			// 
			this.m_lblInsertGuide.Location = new System.Drawing.Point(10, 36);
			this.m_lblInsertGuide.Name = "m_lblInsertGuide";
			this.m_lblInsertGuide.Role = CommonUI.Theme.TextRole.Secondary;
			this.m_lblInsertGuide.Size = new System.Drawing.Size(276, 54);
			this.m_lblInsertGuide.TabIndex = 0;
			this.m_lblInsertGuide.Text = "雙擊路徑設為旗標；選取路徑後按 Enter，插入到旗標路徑之後。";
			// 
			// m_btnMoveUp
			// 
			this.m_btnMoveUp.Location = new System.Drawing.Point(10, 96);
			this.m_btnMoveUp.Name = "m_btnMoveUp";
			this.m_btnMoveUp.Size = new System.Drawing.Size(88, 23);
			this.m_btnMoveUp.TabIndex = 1;
			this.m_btnMoveUp.Text = "上移";
			this.m_btnMoveUp.Click += new System.EventHandler(this.m_btnMoveUp_Click);
			// 
			// m_btnMoveDown
			// 
			this.m_btnMoveDown.Location = new System.Drawing.Point(104, 96);
			this.m_btnMoveDown.Name = "m_btnMoveDown";
			this.m_btnMoveDown.Size = new System.Drawing.Size(88, 23);
			this.m_btnMoveDown.TabIndex = 2;
			this.m_btnMoveDown.Text = "下移";
			this.m_btnMoveDown.Click += new System.EventHandler(this.m_btnMoveDown_Click);
			// 
			// m_btnMoveToTop
			// 
			this.m_btnMoveToTop.Location = new System.Drawing.Point(198, 96);
			this.m_btnMoveToTop.Name = "m_btnMoveToTop";
			this.m_btnMoveToTop.Size = new System.Drawing.Size(88, 23);
			this.m_btnMoveToTop.TabIndex = 3;
			this.m_btnMoveToTop.Text = "置頂";
			this.m_btnMoveToTop.Click += new System.EventHandler(this.m_btnMoveToTop_Click);
			// 
			// m_pnlAuto
			// 
			this.m_pnlAuto.Controls.Add(this.m_lblSortMethod);
			this.m_pnlAuto.Controls.Add(this.m_cmbSortMethod);
			this.m_pnlAuto.Controls.Add(this.m_btnApply);
			this.m_pnlAuto.Controls.Add(this.m_lblStartPath);
			this.m_pnlAuto.Controls.Add(this.m_lblCylinderAxis);
			this.m_pnlAuto.Controls.Add(this.m_cmbCylinderAxis);
			this.m_pnlAuto.Controls.Add(this.m_lblExtrusionDir);
			this.m_pnlAuto.Controls.Add(this.m_cmbExtrusionDir);
			this.m_pnlAuto.Controls.Add(this.m_lblRotationDir);
			this.m_pnlAuto.Controls.Add(this.m_cmbRotationDir);
			this.m_pnlAuto.Controls.Add(this.m_lblExtrusionBandwidth);
			this.m_pnlAuto.Controls.Add(this.m_numExtrusionBandwidth);
			this.m_pnlAuto.Controls.Add(this.m_lblExtrusionUnit);
			this.m_pnlAuto.Controls.Add(this.m_lblRotationBandwidth);
			this.m_pnlAuto.Controls.Add(this.m_numRotationBandwidth);
			this.m_pnlAuto.Controls.Add(this.m_lblRotationUnit);
			this.m_pnlAuto.Controls.Add(this.m_picPreview);
			this.m_pnlAuto.Location = new System.Drawing.Point(12, 149);
			this.m_pnlAuto.Name = "m_pnlAuto";
			this.m_pnlAuto.Size = new System.Drawing.Size(296, 503);
			this.m_pnlAuto.TabIndex = 1;
			this.m_pnlAuto.Text = "自動排序";
			// 
			// m_lblSortMethod
			// 
			this.m_lblSortMethod.AutoSize = true;
			this.m_lblSortMethod.Location = new System.Drawing.Point(10, 40);
			this.m_lblSortMethod.Name = "m_lblSortMethod";
			this.m_lblSortMethod.Size = new System.Drawing.Size(58, 16);
			this.m_lblSortMethod.TabIndex = 0;
			this.m_lblSortMethod.Text = "排序方式:";
			// 
			// m_cmbSortMethod
			// 
			this.m_cmbSortMethod.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
			this.m_cmbSortMethod.FormattingEnabled = true;
			this.m_cmbSortMethod.Location = new System.Drawing.Point(100, 36);
			this.m_cmbSortMethod.Name = "m_cmbSortMethod";
			this.m_cmbSortMethod.Size = new System.Drawing.Size(100, 24);
			this.m_cmbSortMethod.TabIndex = 1;
			this.m_cmbSortMethod.SelectedIndexChanged += new System.EventHandler(this.m_cmbSortMethod_SelectedIndexChanged);
			// 
			// m_btnApply
			// 
			this.m_btnApply.Location = new System.Drawing.Point(206, 36);
			this.m_btnApply.Name = "m_btnApply";
			this.m_btnApply.Size = new System.Drawing.Size(80, 23);
			this.m_btnApply.TabIndex = 2;
			this.m_btnApply.Text = "套用";
			this.m_btnApply.Click += new System.EventHandler(this.m_btnApply_Click);
			// 
			// m_lblStartPath
			// 
			this.m_lblStartPath.AutoSize = true;
			this.m_lblStartPath.Location = new System.Drawing.Point(10, 70);
			this.m_lblStartPath.Name = "m_lblStartPath";
			this.m_lblStartPath.Role = CommonUI.Theme.TextRole.Secondary;
			this.m_lblStartPath.Size = new System.Drawing.Size(103, 16);
			this.m_lblStartPath.TabIndex = 3;
			this.m_lblStartPath.Text = "以旗標路徑為起點";
			// 
			// m_lblCylinderAxis
			// 
			this.m_lblCylinderAxis.AutoSize = true;
			this.m_lblCylinderAxis.Location = new System.Drawing.Point(10, 70);
			this.m_lblCylinderAxis.Name = "m_lblCylinderAxis";
			this.m_lblCylinderAxis.Size = new System.Drawing.Size(58, 16);
			this.m_lblCylinderAxis.TabIndex = 4;
			this.m_lblCylinderAxis.Text = "圓管軸向:";
			// 
			// m_cmbCylinderAxis
			// 
			this.m_cmbCylinderAxis.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
			this.m_cmbCylinderAxis.FormattingEnabled = true;
			this.m_cmbCylinderAxis.Location = new System.Drawing.Point(100, 66);
			this.m_cmbCylinderAxis.Name = "m_cmbCylinderAxis";
			this.m_cmbCylinderAxis.Size = new System.Drawing.Size(186, 24);
			this.m_cmbCylinderAxis.TabIndex = 5;
			// 
			// m_lblExtrusionDir
			// 
			this.m_lblExtrusionDir.AutoSize = true;
			this.m_lblExtrusionDir.Location = new System.Drawing.Point(10, 100);
			this.m_lblExtrusionDir.Name = "m_lblExtrusionDir";
			this.m_lblExtrusionDir.Size = new System.Drawing.Size(70, 16);
			this.m_lblExtrusionDir.TabIndex = 7;
			this.m_lblExtrusionDir.Text = "拉伸軸方向:";
			// 
			// m_cmbExtrusionDir
			// 
			this.m_cmbExtrusionDir.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
			this.m_cmbExtrusionDir.FormattingEnabled = true;
			this.m_cmbExtrusionDir.Location = new System.Drawing.Point(100, 96);
			this.m_cmbExtrusionDir.Name = "m_cmbExtrusionDir";
			this.m_cmbExtrusionDir.Size = new System.Drawing.Size(186, 24);
			this.m_cmbExtrusionDir.TabIndex = 8;
			this.m_cmbExtrusionDir.SelectedIndexChanged += new System.EventHandler(this.m_cmbExtrusionDir_SelectedIndexChanged);
			// 
			// m_lblRotationDir
			// 
			this.m_lblRotationDir.AutoSize = true;
			this.m_lblRotationDir.Location = new System.Drawing.Point(10, 100);
			this.m_lblRotationDir.Name = "m_lblRotationDir";
			this.m_lblRotationDir.Size = new System.Drawing.Size(70, 16);
			this.m_lblRotationDir.TabIndex = 6;
			this.m_lblRotationDir.Text = "旋轉軸方向:";
			// 
			// m_cmbRotationDir
			// 
			this.m_cmbRotationDir.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
			this.m_cmbRotationDir.FormattingEnabled = true;
			this.m_cmbRotationDir.Location = new System.Drawing.Point(100, 96);
			this.m_cmbRotationDir.Name = "m_cmbRotationDir";
			this.m_cmbRotationDir.Size = new System.Drawing.Size(186, 24);
			this.m_cmbRotationDir.TabIndex = 9;
			this.m_cmbRotationDir.SelectedIndexChanged += new System.EventHandler(this.m_cmbRotationDir_SelectedIndexChanged);
			// 
			// m_lblExtrusionBandwidth
			// 
			this.m_lblExtrusionBandwidth.AutoSize = true;
			this.m_lblExtrusionBandwidth.Location = new System.Drawing.Point(10, 130);
			this.m_lblExtrusionBandwidth.Name = "m_lblExtrusionBandwidth";
			this.m_lblExtrusionBandwidth.Size = new System.Drawing.Size(58, 16);
			this.m_lblExtrusionBandwidth.TabIndex = 11;
			this.m_lblExtrusionBandwidth.Text = "分組帶寬:";
			// 
			// m_numExtrusionBandwidth
			// 
			this.m_numExtrusionBandwidth.DecimalPlaces = 1;
			this.m_numExtrusionBandwidth.Increment = new decimal(new int[] {
            5,
            0,
            0,
            65536});
			this.m_numExtrusionBandwidth.Location = new System.Drawing.Point(100, 126);
			this.m_numExtrusionBandwidth.Maximum = new decimal(new int[] {
            1000,
            0,
            0,
            0});
			this.m_numExtrusionBandwidth.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            65536});
			this.m_numExtrusionBandwidth.Name = "m_numExtrusionBandwidth";
			this.m_numExtrusionBandwidth.Size = new System.Drawing.Size(100, 23);
			this.m_numExtrusionBandwidth.TabIndex = 13;
			this.m_numExtrusionBandwidth.Value = new decimal(new int[] {
            50,
            0,
            0,
            65536});
			// 
			// m_lblExtrusionUnit
			// 
			this.m_lblExtrusionUnit.AutoSize = true;
			this.m_lblExtrusionUnit.Location = new System.Drawing.Point(206, 130);
			this.m_lblExtrusionUnit.Name = "m_lblExtrusionUnit";
			this.m_lblExtrusionUnit.Role = CommonUI.Theme.TextRole.Secondary;
			this.m_lblExtrusionUnit.Size = new System.Drawing.Size(26, 16);
			this.m_lblExtrusionUnit.TabIndex = 14;
			this.m_lblExtrusionUnit.Text = "mm";
			// 
			// m_lblRotationBandwidth
			// 
			this.m_lblRotationBandwidth.AutoSize = true;
			this.m_lblRotationBandwidth.Location = new System.Drawing.Point(10, 130);
			this.m_lblRotationBandwidth.Name = "m_lblRotationBandwidth";
			this.m_lblRotationBandwidth.Size = new System.Drawing.Size(58, 16);
			this.m_lblRotationBandwidth.TabIndex = 10;
			this.m_lblRotationBandwidth.Text = "分組帶寬:";
			// 
			// m_numRotationBandwidth
			// 
			this.m_numRotationBandwidth.DecimalPlaces = 1;
			this.m_numRotationBandwidth.Increment = new decimal(new int[] {
            5,
            0,
            0,
            65536});
			this.m_numRotationBandwidth.Location = new System.Drawing.Point(100, 126);
			this.m_numRotationBandwidth.Maximum = new decimal(new int[] {
            180,
            0,
            0,
            0});
			this.m_numRotationBandwidth.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            65536});
			this.m_numRotationBandwidth.Name = "m_numRotationBandwidth";
			this.m_numRotationBandwidth.Size = new System.Drawing.Size(100, 23);
			this.m_numRotationBandwidth.TabIndex = 12;
			this.m_numRotationBandwidth.Value = new decimal(new int[] {
            30,
            0,
            0,
            65536});
			// 
			// m_lblRotationUnit
			// 
			this.m_lblRotationUnit.AutoSize = true;
			this.m_lblRotationUnit.Location = new System.Drawing.Point(206, 130);
			this.m_lblRotationUnit.Name = "m_lblRotationUnit";
			this.m_lblRotationUnit.Role = CommonUI.Theme.TextRole.Secondary;
			this.m_lblRotationUnit.Size = new System.Drawing.Size(19, 16);
			this.m_lblRotationUnit.TabIndex = 15;
			this.m_lblRotationUnit.Text = "度";
			// 
			// m_picPreview
			// 
			this.m_picPreview.Location = new System.Drawing.Point(10, 156);
			this.m_picPreview.Name = "m_picPreview";
			this.m_picPreview.Size = new System.Drawing.Size(276, 337);
			this.m_picPreview.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
			this.m_picPreview.TabIndex = 16;
			this.m_picPreview.TabStop = false;
			// 
			// m_btnComplete
			// 
			this.m_btnComplete.CommonText = CommonUI.Controls.CommonButtonText.Complete;
			this.m_btnComplete.Kind = CommonUI.Controls.ButtonKind.Primary;
			this.m_btnComplete.Location = new System.Drawing.Point(228, 668);
			this.m_btnComplete.Name = "m_btnComplete";
			this.m_btnComplete.Size = new System.Drawing.Size(80, 28);
			this.m_btnComplete.TabIndex = 2;
			this.m_btnComplete.Text = "完成";
			this.m_btnComplete.Click += new System.EventHandler(this.m_btnComplete_Click);
			// 
			// PathOrderDlg
			// 
			this.ClientSize = new System.Drawing.Size(320, 708);
			this.Controls.Add(this.m_pnlManual);
			this.Controls.Add(this.m_pnlAuto);
			this.Controls.Add(this.m_btnComplete);
			this.Name = "PathOrderDlg";
			this.Text = "路徑排序";
			this.m_pnlManual.ResumeLayout(false);
			this.m_pnlAuto.ResumeLayout(false);
			this.m_pnlAuto.PerformLayout();
			((System.ComponentModel.ISupportInitialize)(this.m_numExtrusionBandwidth)).EndInit();
			((System.ComponentModel.ISupportInitialize)(this.m_numRotationBandwidth)).EndInit();
			((System.ComponentModel.ISupportInitialize)(this.m_picPreview)).EndInit();
			this.ResumeLayout(false);

		}

		#endregion

		private CommonUI.Controls.SectionPanel m_pnlManual;
		private CommonUI.Controls.ThemedLabel m_lblInsertGuide;
		private CommonUI.Controls.ThemedButton m_btnMoveUp;
		private CommonUI.Controls.ThemedButton m_btnMoveDown;
		private CommonUI.Controls.ThemedButton m_btnMoveToTop;
		private CommonUI.Controls.SectionPanel m_pnlAuto;
		private CommonUI.Controls.ThemedLabel m_lblSortMethod;
		private System.Windows.Forms.ComboBox m_cmbSortMethod;
		private CommonUI.Controls.ThemedButton m_btnApply;
		private CommonUI.Controls.ThemedLabel m_lblStartPath;
		private CommonUI.Controls.ThemedLabel m_lblCylinderAxis;
		private System.Windows.Forms.ComboBox m_cmbCylinderAxis;
		private CommonUI.Controls.ThemedLabel m_lblExtrusionDir;
		private System.Windows.Forms.ComboBox m_cmbExtrusionDir;
		private CommonUI.Controls.ThemedLabel m_lblRotationDir;
		private System.Windows.Forms.ComboBox m_cmbRotationDir;
		private CommonUI.Controls.ThemedLabel m_lblExtrusionBandwidth;
		private CommonUI.Controls.DebouncedNumericUpDown m_numExtrusionBandwidth;
		private CommonUI.Controls.ThemedLabel m_lblExtrusionUnit;
		private CommonUI.Controls.ThemedLabel m_lblRotationBandwidth;
		private CommonUI.Controls.DebouncedNumericUpDown m_numRotationBandwidth;
		private CommonUI.Controls.ThemedLabel m_lblRotationUnit;
		private System.Windows.Forms.PictureBox m_picPreview;
		private CommonUI.Controls.ThemedButton m_btnComplete;
	}
}
