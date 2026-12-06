using System;

namespace MyCAM.Editor.Dialog
{
	internal partial class PathCompensateDlg : ActionDialogBase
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

		/// <summary>
		/// The user changed the increments; the action accepts or refuses them and shows the result with
		/// <see cref="SetParam"/>.
		/// </summary>
		public event Action<CompensationData> ParamChanged;

		/// <summary>
		/// Show the increments the action accepted without raising <see cref="ParamChanged"/>.
		/// </summary>
		public void SetParam( CompensationData data )
		{
			using( BeginFill() ) {
				m_CompensateData = data;
				m_numCompensate.SilentSetValue = (decimal)data.SizeIncrement;
				m_numNormalCompensate.SilentSetValue = (decimal)data.NormalIncrement;
			}
		}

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
			RaiseValues();
		}

		void m_numNormalCompensate_DebouncedValueChanged( object sender, EventArgs e )
		{
			RaiseValues();
		}

		public void SetTotalCompsensation( double? totalCompsensation, double? totalNormalCompensation )
		{
			string szMixed = m_LanguageManager.TryGetString( "IsMixData", IS_MIX_DATA );
			m_lblTotalCompensateValue.Text = totalCompsensation?.ToString( "F3" ) ?? szMixed;
			m_lblTotalNormalCompensateValue.Text = totalNormalCompensation?.ToString( "F3" ) ?? szMixed;
		}

		void RaiseValues()
		{
			CompensationData candidate = m_CompensateData;
			candidate.SizeIncrement = (double)m_numCompensate.Value;
			candidate.NormalIncrement = (double)m_numNormalCompensate.Value;
			RaiseParamChanged( candidate );
		}

		void m_btnReset_Click( object sender, System.EventArgs e )
		{
			CompensationData candidate = m_CompensateData;
			candidate.SizeIncrement = 0;
			candidate.ResetSize = true;
			RaiseParamChanged( candidate );
		}

		void m_btnResetNormal_Click( object sender, EventArgs e )
		{
			CompensationData candidate = m_CompensateData;
			candidate.NormalIncrement = 0;
			candidate.ResetNormal = true;
			RaiseParamChanged( candidate );
		}

		void m_btnClear_Click( object sender, System.EventArgs e )
		{
			CompensationData candidate = m_CompensateData;
			candidate.SizeIncrement = 0;
			candidate.NormalIncrement = 0;
			RaiseParamChanged( candidate );
		}

		void m_btnComplete_Click( object sender, System.EventArgs e )
		{
			RequestClose();
		}

		void RaiseParamChanged( CompensationData candidate )
		{
			RaiseToAction( () => ParamChanged?.Invoke( candidate ) );
		}

		CompensationData m_CompensateData;
		readonly LanguageManager.LanguageManager m_LanguageManager;

		const string IS_MIX_DATA = "補償不一致";
	}
}
