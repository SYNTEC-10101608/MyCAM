using System;

namespace MyCAM.Editor
{
	internal partial class RCornerDlg : ActionDialogBase
	{
		public RCornerDlg()
		{
			InitializeComponent();
			ApplyLanguage();
		}

		/// <summary>
		/// The user deleted the selected range.
		/// </summary>
		public event Action DeleteRequested;

		/// <summary>
		/// The user moved the selected range to the other side of the path start.
		/// </summary>
		public event Action SwitchStartOrEndRequested;

		public void SetStatus( string szStatus )
		{
			m_lblStatus.Text = szStatus;
		}

		public void SetDeleteEnabled( bool isEnabled )
		{
			m_btnDelete.Enabled = isEnabled;
		}

		public void SetSwitchEnabled( bool isEnabled )
		{
			m_btnSwitchStartOrEnd.Enabled = isEnabled;
		}

		void m_btnDelete_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => DeleteRequested?.Invoke() );
		}

		void m_btnSwitchStartOrEnd_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => SwitchStartOrEndRequested?.Invoke() );
		}

		void m_btnComplete_Click( object sender, EventArgs e )
		{
			RequestClose();
		}
	}
}
