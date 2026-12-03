using System;

namespace MyCAM.Editor
{
	public partial class SplitPathDlg : EditDialogBase<object>
	{
		public Action SplitRequested;

		public SplitPathDlg()
		{
			InitializeComponent();
			ApplyLanguage();
			SetPathCount( null, false );
		}

		public void SetPathCount( int? nPathCount, bool canSplit )
		{
			m_lblPathCountValue.Text = nPathCount.HasValue ? nPathCount.Value.ToString() : PATH_COUNT_UNAVAILABLE;
			m_btnSplit.Enabled = canSplit;
		}

		private void m_btnSplit_Click( object sender, EventArgs e )
		{
			SplitRequested?.Invoke();
		}

		private const string PATH_COUNT_UNAVAILABLE = "—";
	}
}
