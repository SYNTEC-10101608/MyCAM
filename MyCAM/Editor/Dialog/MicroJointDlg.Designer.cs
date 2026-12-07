namespace MyCAM.Editor
{
	partial class MicroJointDlg
	{
		private System.ComponentModel.IContainer components = null;

		protected override void Dispose( bool disposing )
		{
			if( disposing && ( components != null ) ) {
				components.Dispose();
			}
			base.Dispose( disposing );
		}

		#region Windows Form Designer generated code

		private void InitializeComponent()
		{
			this.m_pnlLength = new CommonUI.Controls.SectionPanel();
			this.m_lblLength = new CommonUI.Controls.ThemedLabel();
			this.m_numMicroJointLength = new CommonUI.Controls.DebouncedNumericUpDown();
			this.m_btnClearAll = new CommonUI.Controls.ThemedButton();
			this.m_btnDelete = new CommonUI.Controls.ThemedButton();
			this.m_btnComplete = new CommonUI.Controls.ThemedButton();
			this.m_pnlLength.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)(this.m_numMicroJointLength)).BeginInit();
			this.SuspendLayout();
			//
			// m_pnlLength
			//
			this.m_pnlLength.Controls.Add(this.m_lblLength);
			this.m_pnlLength.Controls.Add(this.m_numMicroJointLength);
			this.m_pnlLength.Location = new System.Drawing.Point(12, 12);
			this.m_pnlLength.Name = "m_pnlLength";
			this.m_pnlLength.Size = new System.Drawing.Size(296, 43);
			this.m_pnlLength.TabIndex = 0;
			//
			// m_lblLength
			//
			this.m_lblLength.AutoSize = true;
			this.m_lblLength.Location = new System.Drawing.Point(10, 14);
			this.m_lblLength.Name = "m_lblLength";
			this.m_lblLength.Size = new System.Drawing.Size(55, 16);
			this.m_lblLength.TabIndex = 0;
			this.m_lblLength.Text = "微連長度";
			//
			// m_numMicroJointLength
			//
			this.m_numMicroJointLength.DecimalPlaces = 3;
			this.m_numMicroJointLength.Minimum = 0.001m;
			this.m_numMicroJointLength.Maximum = 99999;
			this.m_numMicroJointLength.Increment = 0.1m;
			this.m_numMicroJointLength.Location = new System.Drawing.Point(100, 10);
			this.m_numMicroJointLength.Name = "m_numMicroJointLength";
			this.m_numMicroJointLength.Size = new System.Drawing.Size(150, 23);
			this.m_numMicroJointLength.TabIndex = 1;
			this.m_numMicroJointLength.DebouncedValueChanged += new System.EventHandler(this.m_numMicroJointLength_DebouncedValueChanged);
			//
			// m_btnClearAll
			//
			this.m_btnClearAll.Kind = CommonUI.Controls.ButtonKind.Danger;
			this.m_btnClearAll.Location = new System.Drawing.Point(12, 71);
			this.m_btnClearAll.Name = "m_btnClearAll";
			this.m_btnClearAll.Size = new System.Drawing.Size(104, 28);
			this.m_btnClearAll.TabIndex = 1;
			this.m_btnClearAll.Text = "刪除所有微連";
			this.m_btnClearAll.Click += new System.EventHandler(this.m_btnClearAll_Click);
			//
			// m_btnDelete
			//
			this.m_btnDelete.Kind = CommonUI.Controls.ButtonKind.Danger;
			this.m_btnDelete.Location = new System.Drawing.Point(124, 71);
			this.m_btnDelete.Name = "m_btnDelete";
			this.m_btnDelete.Size = new System.Drawing.Size(80, 28);
			this.m_btnDelete.TabIndex = 2;
			this.m_btnDelete.Text = "刪除";
			this.m_btnDelete.Click += new System.EventHandler(this.m_btnDelete_Click);
			//
			// m_btnComplete
			//
			this.m_btnComplete.CommonText = CommonUI.Controls.CommonButtonText.Complete;
			this.m_btnComplete.Kind = CommonUI.Controls.ButtonKind.Primary;
			this.m_btnComplete.Location = new System.Drawing.Point(228, 71);
			this.m_btnComplete.Name = "m_btnComplete";
			this.m_btnComplete.Size = new System.Drawing.Size(80, 28);
			this.m_btnComplete.TabIndex = 3;
			this.m_btnComplete.Text = "完成";
			this.m_btnComplete.Click += new System.EventHandler(this.m_btnComplete_Click);
			//
			// MicroJointDlg
			//
			this.CancelButton = this.m_btnComplete;
			this.ClientSize = new System.Drawing.Size(320, 111);
			this.Controls.Add(this.m_pnlLength);
			this.Controls.Add(this.m_btnClearAll);
			this.Controls.Add(this.m_btnDelete);
			this.Controls.Add(this.m_btnComplete);
			this.Name = "MicroJointDlg";
			this.Text = "編輯微連";
			this.m_pnlLength.ResumeLayout(false);
			this.m_pnlLength.PerformLayout();
			((System.ComponentModel.ISupportInitialize)(this.m_numMicroJointLength)).EndInit();
			this.ResumeLayout(false);

		}

		#endregion

		private CommonUI.Controls.SectionPanel m_pnlLength;
		private CommonUI.Controls.ThemedLabel m_lblLength;
		private CommonUI.Controls.DebouncedNumericUpDown m_numMicroJointLength;
		private CommonUI.Controls.ThemedButton m_btnClearAll;
		private CommonUI.Controls.ThemedButton m_btnDelete;
		private CommonUI.Controls.ThemedButton m_btnComplete;
	}
}
