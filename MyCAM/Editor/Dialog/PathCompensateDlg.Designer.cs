namespace MyCAM.Editor.Dialog
{
	partial class PathCompensateDlg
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
			base.Dispose( disposing );
		}

		#region Windows Form Designer generated code

		/// <summary>
		/// Required method for Designer support - do not modify
		/// the contents of this method with the code editor.
		/// </summary>
		private void InitializeComponent()
		{
			this.m_pnlCompemsate = new CommonUI.Controls.SectionPanel();
			this.m_lblCompensate = new CommonUI.Controls.ThemedLabel();
			this.m_numCompensate = new CommonUI.Controls.DebouncedNumericUpDown();
			this.m_lblTotalCompensate = new CommonUI.Controls.ThemedLabel();
			this.m_lblTotalCompensateValue = new CommonUI.Controls.ThemedLabel();
			this.m_btnReset = new CommonUI.Controls.ThemedButton();
			this.m_pnlNormalCompensate = new CommonUI.Controls.SectionPanel();
			this.m_lblNormalCompensate = new CommonUI.Controls.ThemedLabel();
			this.m_numNormalCompensate = new CommonUI.Controls.DebouncedNumericUpDown();
			this.m_lblTotalNormalCompensate = new CommonUI.Controls.ThemedLabel();
			this.m_lblTotalNormalCompensateValue = new CommonUI.Controls.ThemedLabel();
			this.m_btnResetNormal = new CommonUI.Controls.ThemedButton();
			this.m_btnClear = new CommonUI.Controls.ThemedButton();
			this.m_btnComplete = new CommonUI.Controls.ThemedButton();
			this.m_pnlCompemsate.SuspendLayout();
			this.m_pnlNormalCompensate.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)(this.m_numCompensate)).BeginInit();
			((System.ComponentModel.ISupportInitialize)(this.m_numNormalCompensate)).BeginInit();
			this.SuspendLayout();
			//
			// m_pnlCompemsate
			//
			this.m_pnlCompemsate.Controls.Add(this.m_lblCompensate);
			this.m_pnlCompemsate.Controls.Add(this.m_numCompensate);
			this.m_pnlCompemsate.Controls.Add(this.m_lblTotalCompensate);
			this.m_pnlCompemsate.Controls.Add(this.m_lblTotalCompensateValue);
			this.m_pnlCompemsate.Controls.Add(this.m_btnReset);
			this.m_pnlCompemsate.Location = new System.Drawing.Point(12, 12);
			this.m_pnlCompemsate.Name = "m_pnlCompemsate";
			this.m_pnlCompemsate.Size = new System.Drawing.Size(296, 104);
			this.m_pnlCompemsate.TabIndex = 0;
			this.m_pnlCompemsate.Text = "尺寸補償";
			//
			// m_lblCompensate
			//
			this.m_lblCompensate.AutoSize = true;
			this.m_lblCompensate.Location = new System.Drawing.Point(10, 40);
			this.m_lblCompensate.Name = "m_lblCompensate";
			this.m_lblCompensate.Size = new System.Drawing.Size(55, 16);
			this.m_lblCompensate.TabIndex = 0;
			this.m_lblCompensate.Text = "補償距離";
			//
			// m_numCompensate
			//
			this.m_numCompensate.DecimalPlaces = 3;
			this.m_numCompensate.Location = new System.Drawing.Point(100, 36);
			this.m_numCompensate.Maximum = new decimal(new int[] {
            99999,
            0,
            0,
            0});
			this.m_numCompensate.Minimum = new decimal(new int[] {
            99999,
            0,
            0,
            -2147483648});
			this.m_numCompensate.Name = "m_numCompensate";
			this.m_numCompensate.RestrictInvalidCharacters = false;
			this.m_numCompensate.Size = new System.Drawing.Size(150, 23);
			this.m_numCompensate.TabIndex = 1;
			this.m_numCompensate.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
			this.m_numCompensate.DebouncedValueChanged += new System.EventHandler(this.m_numCompensate_DebouncedValueChanged);
			//
			// m_lblTotalCompensate
			//
			this.m_lblTotalCompensate.AutoSize = true;
			this.m_lblTotalCompensate.Location = new System.Drawing.Point(10, 70);
			this.m_lblTotalCompensate.Name = "m_lblTotalCompensate";
			this.m_lblTotalCompensate.Size = new System.Drawing.Size(43, 16);
			this.m_lblTotalCompensate.TabIndex = 2;
			this.m_lblTotalCompensate.Text = "總補償";
			//
			// m_lblTotalCompensateValue
			//
			this.m_lblTotalCompensateValue.AutoSize = true;
			this.m_lblTotalCompensateValue.Location = new System.Drawing.Point(100, 70);
			this.m_lblTotalCompensateValue.Name = "m_lblTotalCompensateValue";
			this.m_lblTotalCompensateValue.Size = new System.Drawing.Size(38, 16);
			this.m_lblTotalCompensateValue.TabIndex = 3;
			this.m_lblTotalCompensateValue.Text = "0.000";
			//
			// m_btnReset
			//
			this.m_btnReset.CommonText = CommonUI.Controls.CommonButtonText.Reset;
			this.m_btnReset.Location = new System.Drawing.Point(204, 66);
			this.m_btnReset.Name = "m_btnReset";
			this.m_btnReset.Size = new System.Drawing.Size(80, 28);
			this.m_btnReset.TabIndex = 4;
			this.m_btnReset.Text = "重設";
			this.m_btnReset.Click += new System.EventHandler(this.m_btnReset_Click);
			//
			// m_pnlNormalCompensate
			//
			this.m_pnlNormalCompensate.Controls.Add(this.m_lblNormalCompensate);
			this.m_pnlNormalCompensate.Controls.Add(this.m_numNormalCompensate);
			this.m_pnlNormalCompensate.Controls.Add(this.m_lblTotalNormalCompensate);
			this.m_pnlNormalCompensate.Controls.Add(this.m_lblTotalNormalCompensateValue);
			this.m_pnlNormalCompensate.Controls.Add(this.m_btnResetNormal);
			this.m_pnlNormalCompensate.Location = new System.Drawing.Point(12, 124);
			this.m_pnlNormalCompensate.Name = "m_pnlNormalCompensate";
			this.m_pnlNormalCompensate.Size = new System.Drawing.Size(296, 104);
			this.m_pnlNormalCompensate.TabIndex = 1;
			this.m_pnlNormalCompensate.Text = "刀長補償";
			//
			// m_lblNormalCompensate
			//
			this.m_lblNormalCompensate.AutoSize = true;
			this.m_lblNormalCompensate.Location = new System.Drawing.Point(10, 40);
			this.m_lblNormalCompensate.Name = "m_lblNormalCompensate";
			this.m_lblNormalCompensate.Text = "補償距離";
			this.m_lblNormalCompensate.TabIndex = 0;
			//
			// m_numNormalCompensate
			//
			this.m_numNormalCompensate.DecimalPlaces = 3;
			this.m_numNormalCompensate.Location = new System.Drawing.Point(100, 36);
			this.m_numNormalCompensate.Name = "m_numNormalCompensate";
			this.m_numNormalCompensate.RestrictInvalidCharacters = false;
			this.m_numNormalCompensate.Size = new System.Drawing.Size(150, 23);
			this.m_numNormalCompensate.TabIndex = 1;
			this.m_numNormalCompensate.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
			this.m_numNormalCompensate.DebouncedValueChanged += new System.EventHandler(this.m_numNormalCompensate_DebouncedValueChanged);
			//
			// m_lblTotalNormalCompensate
			//
			this.m_lblTotalNormalCompensate.AutoSize = true;
			this.m_lblTotalNormalCompensate.Location = new System.Drawing.Point(10, 70);
			this.m_lblTotalNormalCompensate.Name = "m_lblTotalNormalCompensate";
			this.m_lblTotalNormalCompensate.Text = "總補償";
			this.m_lblTotalNormalCompensate.TabIndex = 2;
			//
			// m_lblTotalNormalCompensateValue
			//
			this.m_lblTotalNormalCompensateValue.AutoSize = true;
			this.m_lblTotalNormalCompensateValue.Location = new System.Drawing.Point(100, 70);
			this.m_lblTotalNormalCompensateValue.Name = "m_lblTotalNormalCompensateValue";
			this.m_lblTotalNormalCompensateValue.Text = "0.000";
			this.m_lblTotalNormalCompensateValue.TabIndex = 3;
			//
			// m_btnResetNormal
			//
			this.m_btnResetNormal.CommonText = CommonUI.Controls.CommonButtonText.Reset;
			this.m_btnResetNormal.Location = new System.Drawing.Point(204, 66);
			this.m_btnResetNormal.Name = "m_btnResetNormal";
			this.m_btnResetNormal.Size = new System.Drawing.Size(80, 28);
			this.m_btnResetNormal.TabIndex = 4;
			this.m_btnResetNormal.Text = "重設";
			this.m_btnResetNormal.Click += new System.EventHandler(this.m_btnResetNormal_Click);
			//
			// m_btnClear
			//
			this.m_btnClear.Location = new System.Drawing.Point(12, 244);
			this.m_btnClear.Name = "m_btnClear";
			this.m_btnClear.Size = new System.Drawing.Size(80, 28);
			this.m_btnClear.TabIndex = 2;
			this.m_btnClear.Text = "清除";
			this.m_btnClear.Click += new System.EventHandler(this.m_btnClear_Click);
			//
			// m_btnComplete
			//
			this.m_btnComplete.CommonText = CommonUI.Controls.CommonButtonText.Complete;
			this.m_btnComplete.Kind = CommonUI.Controls.ButtonKind.Primary;
			this.m_btnComplete.Location = new System.Drawing.Point(228, 244);
			this.m_btnComplete.Name = "m_btnComplete";
			this.m_btnComplete.Size = new System.Drawing.Size(80, 28);
			this.m_btnComplete.TabIndex = 3;
			this.m_btnComplete.Text = "完成";
			this.m_btnComplete.Click += new System.EventHandler(this.m_btnComplete_Click);
			//
			// PathCompensateDlg
			//
			this.ClientSize = new System.Drawing.Size(320, 284);
			this.Controls.Add(this.m_pnlCompemsate);
			this.Controls.Add(this.m_pnlNormalCompensate);
			this.Controls.Add(this.m_btnClear);
			this.Controls.Add(this.m_btnComplete);
			this.Name = "PathCompensateDlg";
			this.Text = "路徑補償";
			this.m_pnlCompemsate.ResumeLayout(false);
			this.m_pnlCompemsate.PerformLayout();
			this.m_pnlNormalCompensate.ResumeLayout(false);
			this.m_pnlNormalCompensate.PerformLayout();
			((System.ComponentModel.ISupportInitialize)(this.m_numCompensate)).EndInit();
			((System.ComponentModel.ISupportInitialize)(this.m_numNormalCompensate)).EndInit();
			this.ResumeLayout(false);

		}

		#endregion

		private CommonUI.Controls.SectionPanel m_pnlCompemsate;
		private CommonUI.Controls.ThemedLabel m_lblCompensate;
		private CommonUI.Controls.DebouncedNumericUpDown m_numCompensate;
		private CommonUI.Controls.ThemedLabel m_lblTotalCompensate;
		private CommonUI.Controls.ThemedLabel m_lblTotalCompensateValue;
		private CommonUI.Controls.ThemedButton m_btnReset;
		private CommonUI.Controls.SectionPanel m_pnlNormalCompensate;
		private CommonUI.Controls.ThemedLabel m_lblNormalCompensate;
		private CommonUI.Controls.DebouncedNumericUpDown m_numNormalCompensate;
		private CommonUI.Controls.ThemedLabel m_lblTotalNormalCompensate;
		private CommonUI.Controls.ThemedLabel m_lblTotalNormalCompensateValue;
		private CommonUI.Controls.ThemedButton m_btnResetNormal;
		private CommonUI.Controls.ThemedButton m_btnClear;
		private CommonUI.Controls.ThemedButton m_btnComplete;
	}
}
