using System.Collections.Generic;
using MyCAM.App;
using MyCAM.Data;
using OCC.TopoDS;

namespace MyCAM.Editor
{
	internal class MicroJointAction : PointEditActionBase
	{
		public MicroJointAction( EditorContext context )
			: base( context )
		{
		}

		public override EditActionType ActionType
		{
			get
			{
				return EditActionType.MicroJoint;
			}
		}

		protected override void OnStart()
		{
			m_Dlg = new MicroJointDlg();
			m_Dlg.ClearAllRequested += OnClearAllRequested;
			m_Dlg.DeleteRequested += OnDeleteRequested;
			m_Dlg.LengthChanged += OnLengthChanged;
			OpenDialog( m_Dlg );
		}

		protected override void OnTargetsChanged( IReadOnlyList<string> targetIDList )
		{
			m_CurrentSelectIndex = UNSELECTED_INDEX;
			if( !DataGettingHelper.GetCraftDataByID( EditingPathID, out m_CraftData ) ) {
				MyApp.Logger.ShowOnLogPanel( string.Format( m_LanguageManager.TryGetString( "CannotGetPathCraftInfo",
					CANNOT_GET_PATH_CRAFT_INFO ), EditingPathID ), MyApp.NoticeType.Warning );
				m_Dlg.SetEditEnabled( false, null );
				return;
			}
			UpdateDialogState();
		}

		protected override void OnTargetsCleared()
		{
			m_CraftData = null;
			m_CurrentSelectIndex = UNSELECTED_INDEX;
		}

		protected override void OnPointSelected( int nIndex, TopoDS_Shape selectedVertex )
		{
			if( m_CraftData == null ) {
				return;
			}
			m_CurrentSelectIndex = nIndex;
			m_Context.Viewer.GetAISContext().ClearSelected( true );

			// a point that already starts a micro joint shows its length, another one starts a new micro joint
			if( m_CraftData.MicroJointStartIdxMap.TryGetValue( nIndex, out double dCurrentLength ) ) {
				m_Dlg.SetMicroJointLength( dCurrentLength );
			}
			else {
				m_CraftData.AddMicroJointStartIdx( nIndex, m_Dlg.GetMicroJointLength() );
				RaisePathDataChanged( new List<string> { EditingPathID } );
			}
			UpdateDialogState();
		}

		protected override void OnEnd()
		{
			if( m_Dlg != null ) {
				m_Dlg.ClearAllRequested -= OnClearAllRequested;
				m_Dlg.DeleteRequested -= OnDeleteRequested;
				m_Dlg.LengthChanged -= OnLengthChanged;
			}
			base.OnEnd();
		}

		void OnClearAllRequested()
		{
			if( m_CraftData == null ) {
				return;
			}
			m_CraftData.ClearMicroJointStartIdx();
			RaisePathDataChanged( new List<string> { EditingPathID } );
			UpdateDialogState();
		}

		void OnDeleteRequested()
		{
			if( IsOnMicroJoint() == false ) {
				return;
			}
			m_CraftData.RemoveMicroJointStartIdx( m_CurrentSelectIndex );
			RaisePathDataChanged( new List<string> { EditingPathID } );
			UpdateDialogState();
		}

		void OnLengthChanged( double dLength )
		{
			if( IsOnMicroJoint() == false ) {
				return;
			}
			m_CraftData.AddMicroJointStartIdx( m_CurrentSelectIndex, dLength );
			RaisePathDataChanged( new List<string> { EditingPathID } );
		}

		bool IsOnMicroJoint()
		{
			return m_CraftData != null && m_CraftData.MicroJointStartIdxMap.ContainsKey( m_CurrentSelectIndex );
		}

		// delete needs a picked micro joint, clear all needs any micro joint
		void UpdateDialogState()
		{
			m_Dlg.SetDeleteEnabled( IsOnMicroJoint() );
			m_Dlg.SetClearAllEnabled( m_CraftData != null && m_CraftData.MicroJointStartIdxMap.Count > 0 );
		}

		const int UNSELECTED_INDEX = -1;
		MicroJointDlg m_Dlg;
		CraftData m_CraftData;
		int m_CurrentSelectIndex = UNSELECTED_INDEX;

		const string CANNOT_GET_PATH_CRAFT_INFO = "無法獲取路徑 {0} 的加工資訊";
		readonly LanguageManager.LanguageManager m_LanguageManager =
			new LanguageManager.LanguageManager( "MicroJointAction" );
	}
}
