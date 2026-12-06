using System;

namespace MyCAM.Editor
{
	internal partial class SplitPathDlg : ActionDialogBase
	{
		public SplitPathDlg()
		{
			InitializeComponent();
			ApplyLanguage();
			SetPathCount( null, false );
		}

		/// <summary>
		/// The user split the path at the picked points.
		/// </summary>
		public event Action SplitRequested;

		/// <summary>
		/// Show how many paths the split makes; the count is a result, not a parameter.
		/// </summary>
		public void SetPathCount( int? nPathCount, bool canSplit )
		{
			m_lblPathCountValue.Text = nPathCount.HasValue ? nPathCount.Value.ToString() : PATH_COUNT_UNAVAILABLE;
			m_btnSplit.Enabled = canSplit;
		}

		private void m_btnSplit_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => SplitRequested?.Invoke() );
		}

		private void m_btnComplete_Click( object sender, EventArgs e )
		{
			RequestClose();
		}

		private const string PATH_COUNT_UNAVAILABLE = "—";
	}
}
