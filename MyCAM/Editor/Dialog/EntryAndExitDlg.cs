using System;
using MyCAM.Data;

namespace MyCAM.Editor
{
	internal partial class EntryAndExitDlg : ActionDialogBase
	{
		/// <summary>
		/// The user changed a distance; the action writes the whole set.
		/// </summary>
		public event Action<EntryAndExitData> ParamChanged;

		public EntryAndExitDlg( EntryAndExitData data )
		{
			InitializeComponent();
			ApplyLanguage();
			InitializeControlAndFieldValue( data );
		}

		void InitializeControlAndFieldValue( EntryAndExitData data )
		{
			if( data == null ) {
				m_numEntryDistance.SilentSetValue = (decimal)m_EntryDistance;
				m_numExitDistance.SilentSetValue = (decimal)m_ExitDistance;
				return;
			}

			// set control value
			m_numEntryDistance.SilentSetValue = (decimal)data.EntryDistance;
			m_numExitDistance.SilentSetValue = (decimal)data.ExitDistance;
			m_numFollowSafeDistance.SilentSetValue = (decimal)data.FollowSafeDistance;

			// set field value
			m_EntryDistance = data.EntryDistance;
			m_ExitDistance = data.ExitDistance;
			m_FollowSafeDistance = data.FollowSafeDistance;
		}

		void m_numEntryDistance_DebouncedValueChanged( object sender, EventArgs e )
		{
			m_EntryDistance = (double)m_numEntryDistance.Value;
			RaiseParamChanged();
		}

		void m_numExitDistance_DebouncedValueChanged( object sender, EventArgs e )
		{
			m_ExitDistance = (double)m_numExitDistance.Value;
			RaiseParamChanged();
		}

		void m_numFollowSafeDistance_DebouncedValueChanged( object sender, EventArgs e )
		{
			m_FollowSafeDistance = (double)m_numFollowSafeDistance.Value;
			RaiseParamChanged();
		}

		void m_btnComplete_Click( object sender, EventArgs e )
		{
			RequestClose();
		}

		void RaiseParamChanged()
		{
			EntryAndExitData data = new EntryAndExitData( m_EntryDistance, m_ExitDistance, m_FollowSafeDistance );
			RaiseToAction( () => ParamChanged?.Invoke( data ) );
		}

		double m_EntryDistance = EntryAndExitData.ENTRY_DISTANCE;
		double m_ExitDistance = EntryAndExitData.EXIT_DISTANCE;
		double m_FollowSafeDistance = EntryAndExitData.FOLLOW_SAFE_DISTANCE;

	}
}
