using System;

namespace MyCAM.Editor.Dialog
{
	public partial class PathCompensateDlg : EditDialogBase<PathCompensateDlg.CompensationData>
	{
		public struct CompensationData
		{
			public double SizeIncrement;
			public double NormalIncrement;
			public bool ResetSize;
			public bool ResetNormal;
		}

		public PathCompensateDlg()
		{
			InitializeComponent();
			ApplyLanguage();
			m_LanguageManager = new LanguageManager.LanguageManager( "PathCompensateDlg" );
			Initialization();
		}

		public Func<CompensationData, bool> IsGeomConstraintExceedsLimit;

		void Initialization()
		{
			// initialize numeric up down controls
			m_numCompensate.Maximum = decimal.MaxValue;
			m_numCompensate.Minimum = decimal.MinValue;
			m_numCompensate.DecimalPlaces = 3;
			m_numCompensate.Increment = 0.25m;
			m_numNormalCompensate.Maximum = decimal.MaxValue;
			m_numNormalCompensate.Minimum = decimal.MinValue;
			m_numNormalCompensate.DecimalPlaces = 3;
			m_numNormalCompensate.Increment = 0.25m;
		}

		void m_numCompensate_DebouncedValueChanged( object sender, System.EventArgs e )
		{
			PreviewValues();
		}

		void m_numNormalCompensate_DebouncedValueChanged( object sender, EventArgs e )
		{
			PreviewValues();
		}

		public void SetTotalCompsensation( double? totalCompsensation, double? totalNormalCompensation )
		{
			string szMixed = m_LanguageManager.TryGetString( "IsMixData", IS_MIX_DATA );
			m_lblTotalCompensateValue.Text = totalCompsensation?.ToString( "F3" ) ?? szMixed;
			m_lblTotalNormalCompensateValue.Text = totalNormalCompensation?.ToString( "F3" ) ?? szMixed;
		}

		bool TryAccept( CompensationData candidate )
		{
			if( IsGeomConstraintExceedsLimit( candidate ) ) {
				m_numCompensate.SilentSetValue = (decimal)m_CompensateData.SizeIncrement;
				m_numNormalCompensate.SilentSetValue = (decimal)m_CompensateData.NormalIncrement;
				return false;
			}
			m_CompensateData = candidate;
			return true;
		}

		void PreviewValues()
		{
			CompensationData candidate = m_CompensateData;
			candidate.SizeIncrement = (double)m_numCompensate.Value;
			candidate.NormalIncrement = (double)m_numNormalCompensate.Value;
			if( TryAccept( candidate ) ) {
				RaisePreview( m_CompensateData );
			}
		}

		void m_btnReset_Click( object sender, System.EventArgs e )
		{
			CompensationData candidate = m_CompensateData;
			candidate.SizeIncrement = 0;
			candidate.ResetSize = true;
			if( TryAccept( candidate ) ) {
				m_numCompensate.SilentSetValue = 0;
				RaisePreview( m_CompensateData );
			}
		}

		void m_btnResetNormal_Click( object sender, EventArgs e )
		{
			CompensationData candidate = m_CompensateData;
			candidate.NormalIncrement = 0;
			candidate.ResetNormal = true;
			if( TryAccept( candidate ) ) {
				m_numNormalCompensate.SilentSetValue = 0;
				RaisePreview( m_CompensateData );
			}
		}

		void m_btnClear_Click( object sender, System.EventArgs e )
		{
			CompensationData candidate = m_CompensateData;
			candidate.SizeIncrement = 0;
			candidate.NormalIncrement = 0;
			if( TryAccept( candidate ) ) {
				m_numCompensate.SilentSetValue = 0;
				m_numNormalCompensate.SilentSetValue = 0;
				RaisePreview( m_CompensateData );
			}
		}

		void m_btnConfirm_Click( object sender, System.EventArgs e )
		{
			CompensationData candidate = m_CompensateData;
			candidate.SizeIncrement = (double)m_numCompensate.Value;
			candidate.NormalIncrement = (double)m_numNormalCompensate.Value;
			if( TryAccept( candidate ) ) {
				RaiseConfirm( m_CompensateData );
			}
		}

		CompensationData m_CompensateData;
		readonly LanguageManager.LanguageManager m_LanguageManager;

		const string IS_MIX_DATA = "補償不一致";
	}
}
