using System;

namespace MyCAM.Editor
{
	internal partial class SewPartDlg : ActionDialogBase
	{
		/// <summary>
		/// The user finished with the sewing tolerance; the action sews the parts and ends.
		/// </summary>
		public event Action<double> CompleteRequested;

		public SewPartDlg( double dSewTolerance )
		{
			InitializeComponent();
			ApplyLanguage();
			m_numSewTol.SilentSetValue = (decimal)dSewTolerance;
		}

		void m_btnComplete_Click( object sender, EventArgs e )
		{
			double dSewTolerance = (double)m_numSewTol.Value;
			RaiseToAction( () => CompleteRequested?.Invoke( dSewTolerance ) );
		}
	}
}
