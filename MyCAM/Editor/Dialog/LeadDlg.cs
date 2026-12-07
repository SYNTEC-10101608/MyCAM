using System;
using MyCAM.App;
using MyCAM.Data;

namespace MyCAM.Editor.Dialog
{
	internal partial class LeadDlg : ActionDialogBase
	{
		public LeadDlg()
		{
			InitializeComponent();
			ApplyLanguage();
			InitLocalizedTexts();
		}

		/// <summary>
		/// The user changed a parameter; carries the whole parameter set shown.
		/// </summary>
		public event Action<LeadData> ParamChanged;

		/// <summary>
		/// Show the lead of the targets without raising <see cref="ParamChanged"/>.
		/// </summary>
		/// <param name="leadData">The values to show.</param>
		/// <param name="isStdPattern">A standard pattern is among the targets: it has no lead out.</param>
		public void SetParam( LeadData leadData, bool isStdPattern )
		{
			using( BeginFill() ) {
				// lead in setting
				m_numLeadInStraightLength.SilentSetValue = (decimal)leadData.LeadIn.StraightLength;
				m_numLeadInArcLength.SilentSetValue = (decimal)leadData.LeadIn.ArcLength;
				m_numLeadInAngle.SilentSetValue = (decimal)leadData.LeadIn.Angle_deg;

				// lead out setting
				m_numLeadOutStraightLength.SilentSetValue = (decimal)leadData.LeadOut.StraightLength;
				m_numLeadOutArcLength.SilentSetValue = (decimal)leadData.LeadOut.ArcLength;
				m_numLeadOutAngle.SilentSetValue = (decimal)leadData.LeadOut.Angle_deg;
				m_chkFlip.Checked = leadData.IsChangeLeadDirection;

				// for std pattern lead setting disable lead out controls
				if( isStdPattern ) {
					DisableLeadOutControls();
				}
			}
		}

		// the lead-in and lead-out rows share their texts
		void InitLocalizedTexts()
		{
			m_lblLeadInLineLength.Text = m_LanguageManager.TryGetString( "m_lblLeadLineLength",
				m_lblLeadInLineLength.Text );
			m_lblLeadOutLineLength.Text = m_LanguageManager.TryGetString( "m_lblLeadLineLength",
				m_lblLeadOutLineLength.Text );
			m_lblLeadInAngle.Text = m_LanguageManager.TryGetString( "m_lblAngle", m_lblLeadInAngle.Text );
			m_lblLeadOutAngle.Text = m_LanguageManager.TryGetString( "m_lblAngle", m_lblLeadOutAngle.Text );
			m_lblLeadInLength.Text = m_LanguageManager.TryGetString( "m_lblRadius", m_lblLeadInLength.Text );
			m_lblLeadOutLength.Text = m_LanguageManager.TryGetString( "m_lblRadius", m_lblLeadOutLength.Text );
		}

		void DisableLeadOutControls()
		{
			m_numLeadOutStraightLength.Enabled = false;
			m_numLeadOutStraightLength.SilentSetValue = (decimal)DEFAULT_VALUE;
			m_numLeadOutArcLength.Enabled = false;
			m_numLeadOutArcLength.SilentSetValue = (decimal)DEFAULT_VALUE;
			m_numLeadOutAngle.Enabled = false;
			m_numLeadOutAngle.SilentSetValue = (decimal)DEFAULT_ANGLE_DEG;
			m_numLeadInAngle.Enabled = false;
			m_numLeadInAngle.SilentSetValue = (decimal)DEFAULT_ANGLE_DEG;
			m_chkFlip.Enabled = false;
		}

		void m_btnComplete_Click( object sender, EventArgs e )
		{
			RequestClose();
		}

		void RaiseParamChanged()
		{
			RaiseToAction( () =>
			{
				if( IsValidParam() ) {
					ParamChanged?.Invoke( GetParam() );
				}
			} );
		}

		bool IsValidParam()
		{
			double dLeadInAngle = (double)m_numLeadInAngle.Value;
			double dLeadOutAngle = (double)m_numLeadOutAngle.Value;
			if( !IsValidAngle( dLeadInAngle ) ) {
				MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "Error_AngleRange", ERROR_ANGLE_RANGE ), MyApp.NoticeType.Warning );
				return false;
			}
			if( !IsValidAngle( dLeadOutAngle ) ) {
				MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "Error_AngleRange", ERROR_ANGLE_RANGE ), MyApp.NoticeType.Warning );
				return false;
			}
			return true;
		}

		// before get param need to check params are valid
		LeadData GetParam()
		{
			return new LeadData( (double)m_numLeadInStraightLength.Value, (double)m_numLeadInArcLength.Value,
				(double)m_numLeadInAngle.Value, (double)m_numLeadOutStraightLength.Value,
				(double)m_numLeadOutArcLength.Value, (double)m_numLeadOutAngle.Value, m_chkFlip.Checked );
		}

		#region debounced value changed event
		void m_tbxLeadIn_DebouncedValueChanged( object sender, EventArgs e )
		{
			RaiseParamChanged();
		}

		void m_tbxLeadOut_DebouncedValueChanged( object sender, EventArgs e )
		{
			RaiseParamChanged();
		}

		void m_chkFlip_CheckedChanged( object sender, EventArgs e )
		{
			RaiseParamChanged();
		}

		#endregion

		bool IsValidAngle( double dAngle )
		{
			if( dAngle < 0 || dAngle > 180 ) {
				return false;
			}
			return true;
		}

		const double DEFAULT_ANGLE_DEG = 90;
		const double DEFAULT_VALUE = 0;

		const string ERROR_ANGLE_RANGE = "角度必須在0 ~ 180範圍內";
		readonly LanguageManager.LanguageManager m_LanguageManager = new LanguageManager.LanguageManager( "LeadDlg" );
	}
}
