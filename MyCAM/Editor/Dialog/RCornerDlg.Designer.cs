namespace MyCAM.Editor
{
	partial class RCornerDlg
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
			this.m_pnlStatus = new CommonUI.Controls.SectionPanel();
			this.m_lblStatus = new CommonUI.Controls.ThemedLabel();
			this.m_btnDelete = new CommonUI.Controls.ThemedButton();
			this.m_btnSwitchStartOrEnd = new CommonUI.Controls.ThemedButton();
			this.m_btnComplete = new CommonUI.Controls.ThemedButton();
			this.m_pnlStatus.SuspendLayout();
			this.SuspendLayout();
			//
			// m_pnlStatus
			//
			this.m_pnlStatus.Controls.Add(this.m_lblStatus);
			this.m_pnlStatus.Location = new System.Drawing.Point(12, 12);
			this.m_pnlStatus.Name = "m_pnlStatus";
			this.m_pnlStatus.Size = new System.Drawing.Size(296, 43);
			this.m_pnlStatus.TabIndex = 0;
			//
			// m_lblStatus
			//
			this.m_lblStatus.Location = new System.Drawing.Point(10, 14);
			this.m_lblStatus.Name = "m_lblStatus";
			this.m_lblStatus.Size = new System.Drawing.Size(276, 19);
			this.m_lblStatus.TabIndex = 0;
			//
			// m_btnDelete
			//
			this.m_btnDelete.Kind = CommonUI.Controls.ButtonKind.Danger;
			this.m_btnDelete.Location = new System.Drawing.Point(12, 71);
			this.m_btnDelete.Name = "m_btnDelete";
			this.m_btnDelete.Size = new System.Drawing.Size(96, 28);
			this.m_btnDelete.TabIndex = 1;
			this.m_btnDelete.Text = "刪除";
			this.m_btnDelete.Click += new System.EventHandler(this.m_btnDelete_Click);
			//
			// m_btnSwitchStartOrEnd
			//
			this.m_btnSwitchStartOrEnd.Location = new System.Drawing.Point(116, 71);
			this.m_btnSwitchStartOrEnd.Name = "m_btnSwitchStartOrEnd";
			this.m_btnSwitchStartOrEnd.Size = new System.Drawing.Size(96, 28);
			this.m_btnSwitchStartOrEnd.TabIndex = 2;
			this.m_btnSwitchStartOrEnd.Text = "切換起終點";
			this.m_btnSwitchStartOrEnd.Click += new System.EventHandler(this.m_btnSwitchStartOrEnd_Click);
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
			// RCornerDlg
			//
			this.CancelButton = this.m_btnComplete;
			this.ClientSize = new System.Drawing.Size(320, 111);
			this.Controls.Add(this.m_pnlStatus);
			this.Controls.Add(this.m_btnDelete);
			this.Controls.Add(this.m_btnSwitchStartOrEnd);
			this.Controls.Add(this.m_btnComplete);
			this.Name = "RCornerDlg";
			this.Text = "R角";
			this.m_pnlStatus.ResumeLayout(false);
			this.ResumeLayout(false);

		}

		#endregion

		private CommonUI.Controls.SectionPanel m_pnlStatus;
		private CommonUI.Controls.ThemedLabel m_lblStatus;
		private CommonUI.Controls.ThemedButton m_btnDelete;
		private CommonUI.Controls.ThemedButton m_btnSwitchStartOrEnd;
		private CommonUI.Controls.ThemedButton m_btnComplete;
	}
}
