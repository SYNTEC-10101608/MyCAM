namespace MyCAM.Editor
{
	partial class SplitPathDlg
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
			this.m_pnlPathCount = new CommonUI.Controls.SectionPanel();
			this.m_lblPathCountValue = new CommonUI.Controls.ThemedLabel();
			this.m_btnSplit = new CommonUI.Controls.ThemedButton();
			this.m_lblPathCount = new CommonUI.Controls.ThemedLabel();
			this.m_btnComplete = new CommonUI.Controls.ThemedButton();
			this.m_pnlPathCount.SuspendLayout();
			this.SuspendLayout();
			//
			// m_pnlPathCount
			//
			this.m_pnlPathCount.Controls.Add(this.m_lblPathCount);
			this.m_pnlPathCount.Controls.Add(this.m_lblPathCountValue);
			this.m_pnlPathCount.Location = new System.Drawing.Point(12, 12);
			this.m_pnlPathCount.Name = "m_pnlPathCount";
			this.m_pnlPathCount.Size = new System.Drawing.Size(296, 43);
			this.m_pnlPathCount.TabIndex = 0;
			//
			// m_lblPathCountValue
			//
			this.m_lblPathCountValue.Location = new System.Drawing.Point(246, 14);
			this.m_lblPathCountValue.Name = "m_lblPathCountValue";
			this.m_lblPathCountValue.Role = CommonUI.Theme.TextRole.Emphasis;
			this.m_lblPathCountValue.Size = new System.Drawing.Size(40, 16);
			this.m_lblPathCountValue.TabIndex = 1;
			this.m_lblPathCountValue.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
			this.m_lblPathCountValue.Text = "—";
			//
			// m_btnSplit
			//
			this.m_btnSplit.Location = new System.Drawing.Point(140, 71);
			this.m_btnSplit.Name = "m_btnSplit";
			this.m_btnSplit.Size = new System.Drawing.Size(80, 28);
			this.m_btnSplit.TabIndex = 2;
			this.m_btnSplit.Text = "分割";
			this.m_btnSplit.Click += new System.EventHandler(this.m_btnSplit_Click);
			//
			// m_lblPathCount
			//
			this.m_lblPathCount.AutoSize = true;
			this.m_lblPathCount.Location = new System.Drawing.Point(10, 14);
			this.m_lblPathCount.Name = "m_lblPathCount";
			this.m_lblPathCount.Size = new System.Drawing.Size(100, 16);
			this.m_lblPathCount.TabIndex = 0;
			this.m_lblPathCount.Text = "預計路徑數：";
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
			// SplitPathDlg
			//
			this.CancelButton = this.m_btnComplete;
			this.ClientSize = new System.Drawing.Size(320, 111);
			this.Controls.Add(this.m_btnSplit);
			this.Controls.Add(this.m_btnComplete);
			this.Controls.Add(this.m_pnlPathCount);
			this.Name = "SplitPathDlg";
			this.Text = "分割路徑";
			this.m_pnlPathCount.ResumeLayout(false);
			this.m_pnlPathCount.PerformLayout();
			this.ResumeLayout(false);

		}

		#endregion

		private CommonUI.Controls.SectionPanel m_pnlPathCount;
		private CommonUI.Controls.ThemedLabel m_lblPathCountValue;
		private CommonUI.Controls.ThemedButton m_btnSplit;
		private CommonUI.Controls.ThemedLabel m_lblPathCount;
		private CommonUI.Controls.ThemedButton m_btnComplete;
	}
}
