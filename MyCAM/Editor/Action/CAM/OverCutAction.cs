using System.Collections.Generic;
using System.Linq;
using MyCAM.Data;
using MyCAM.Editor.Dialog;

namespace MyCAM.Editor
{
	internal class OverCutAction : PathTargetActionBase
	{
		public OverCutAction( EditorContext context )
			: base( context )
		{
		}

		public override EditActionType ActionType
		{
			get
			{
				return EditActionType.OverCut;
			}
		}

		protected override void OnStart()
		{
			m_Dlg = new OverCutDlg();
			m_Dlg.ParamChanged += OnParamChanged;
			OpenDialog( m_Dlg );
		}

		protected override void OnTargetsChanged( IReadOnlyList<string> targetIDList )
		{
			m_dShownLength = GetRepresentative( targetIDList.Select( GetOverCutLength ), DEFAULT_OVER_CUT_LENGTH );
			m_Dlg.SetParam( m_dShownLength );
		}

		protected override void OnEnd()
		{
			if( m_Dlg != null ) {
				m_Dlg.ParamChanged -= OnParamChanged;
			}
			base.OnEnd();
		}

		void OnParamChanged( double dOverCutLength )
		{
			if( IsValidOverCut( dOverCutLength ) == false ) {
				m_Dlg.RejectParam( m_dShownLength );
				return;
			}
			m_dShownLength = dOverCutLength;
			foreach( string szPathID in TargetIDList ) {
				if( DataGettingHelper.GetCraftDataByID( szPathID, out CraftData craftData ) ) {
					craftData.OverCutLength = dOverCutLength;
				}
			}
			RaisePathDataChanged( TargetIDList );
		}

		static double GetOverCutLength( string szPathID )
		{
			if( DataGettingHelper.GetCraftDataByID( szPathID, out CraftData craftData ) == false ) {
				return DEFAULT_OVER_CUT_LENGTH;
			}
			return craftData.OverCutLength;
		}

		// TODO: fix it
		bool IsValidOverCut( double overcut )
		{
			bool isValid = true;
			//foreach( string szID in m_PathIDList ) {
			//	PathCacheProvider.TryGetStdPatternMaxOverCutCache( szID, out IStdPatternMaxOverCutCache overCutCache );
			//	if( overCutCache != null ) {
			//		if( overcut > overCutCache.GetMaxOverCutLength() ) {
			//			isValid = false;
			//			break;
			//		}
			//	}
			//}
			return isValid;
		}

		const double DEFAULT_OVER_CUT_LENGTH = 0;
		OverCutDlg m_Dlg;
		double m_dShownLength;
	}
}
