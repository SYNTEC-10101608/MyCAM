using System.Collections.Generic;
using System.Linq;
using MyCAM.Data;
using MyCAM.Editor.Dialog;

namespace MyCAM.Editor
{
	internal class LeadAction : PathTargetActionBase
	{
		public LeadAction( EditorContext context )
			: base( context )
		{
		}

		public override EditActionType ActionType
		{
			get
			{
				return EditActionType.SetLead;
			}
		}

		protected override void OnStart()
		{
			m_Dlg = new LeadDlg();
			m_Dlg.ParamChanged += OnParamChanged;
			OpenDialog( m_Dlg );
		}

		protected override void OnTargetsChanged( IReadOnlyList<string> targetIDList )
		{
			List<LeadData> leadDataList = targetIDList.Select( GetLeadData ).ToList();
			bool isStdPattern = targetIDList.Any( SelectPathComponent.IsStdPatternPath );
			m_Dlg.SetParam( GetRepresentativeLead( leadDataList ), isStdPattern );
		}

		protected override void OnEnd()
		{
			if( m_Dlg != null ) {
				m_Dlg.ParamChanged -= OnParamChanged;
			}
			base.OnEnd();
		}

		// the whole parameter set shown overwrites every target
		void OnParamChanged( LeadData leadData )
		{
			foreach( string szPathID in TargetIDList ) {
				if( DataGettingHelper.GetCraftDataByID( szPathID, out CraftData craftData ) ) {
					craftData.LeadData = leadData.Clone();
				}
			}
			RaisePathDataChanged( TargetIDList );
		}

		static LeadData GetLeadData( string szPathID )
		{
			if( DataGettingHelper.GetCraftDataByID( szPathID, out CraftData craftData ) == false
				|| craftData.LeadData == null ) {
				return new LeadData();
			}
			return craftData.LeadData;
		}

		// each field shows the value the targets agree on, otherwise its default
		static LeadData GetRepresentativeLead( List<LeadData> leadDataList )
		{
			LeadData defaultData = new LeadData();
			return new LeadData(
				GetRepresentative( leadDataList.Select( data => data.LeadIn.StraightLength ),
					defaultData.LeadIn.StraightLength ),
				GetRepresentative( leadDataList.Select( data => data.LeadIn.ArcLength ), defaultData.LeadIn.ArcLength ),
				GetRepresentative( leadDataList.Select( data => data.LeadIn.Angle_deg ), defaultData.LeadIn.Angle_deg ),
				GetRepresentative( leadDataList.Select( data => data.LeadOut.StraightLength ),
					defaultData.LeadOut.StraightLength ),
				GetRepresentative( leadDataList.Select( data => data.LeadOut.ArcLength ),
					defaultData.LeadOut.ArcLength ),
				GetRepresentative( leadDataList.Select( data => data.LeadOut.Angle_deg ),
					defaultData.LeadOut.Angle_deg ),
				GetRepresentative( leadDataList.Select( data => data.IsChangeLeadDirection ),
					defaultData.IsChangeLeadDirection ) );
		}

		LeadDlg m_Dlg;
	}
}
