using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using CommonUI.Controls;
using MyCAM.App;
using MyCAM.Data;
using MyCAM.Editor.Dialog;
using MyCAM.Helper;
using OCC.gp;

namespace MyCAM.Editor
{
	/// <summary>
	/// Orders the paths by hand or automatically; every operation reorders at once and keeps the selection. The
	/// manual operations work on one selected path, the automatic sort on all paths, starting at the flag path.
	/// </summary>
	internal class PathOrderAction : EditActionBase, IViewerInputReceiver
	{
		public PathOrderAction( EditorContext context )
			: base( context )
		{
			m_Selection = context.Selection as SelectPathComponent;
			if( m_Selection == null ) {
				throw new ArgumentException( "PathOrderAction needs the shared path selection" );
			}
			m_TreeView = context.TreeView as MultiSelectTreeView;
			m_InputHook = new ViewerInputHook( context.Viewer, context.TreeView, this );
		}

		public override EditActionType ActionType => EditActionType.PathOrder;

		/// <summary>
		/// Whether the order now differs from the order at the start; reorders that end in the start order do not
		/// count. The editor optimizes the axes once at the end.
		/// </summary>
		public bool IsOrderChanged
		{
			get
			{
				return m_StartIDList.SequenceEqual( m_DataManager.PathIDList ) == false;
			}
		}

		public override void Start()
		{
			base.Start();
			m_StartIDList = new List<string>( m_DataManager.PathIDList );

			// the manual operations work on one path; the paths selected at the entry stay selected
			m_ConstraintScope = m_Selection.ApplyConstraint( new SelectionConstraint( null, true ) );
			m_Selection.SelectionChange += OnSelectionChange;
			if( m_TreeView != null ) {
				m_TreeView.NodeDoubleClicked += OnTreeNodeDoubleClicked;
			}
			m_InputHook.Attach();
			m_PathOrderDlg = new PathOrderDlg();
			m_PathOrderDlg.MoveUpRequested += MoveUp;
			m_PathOrderDlg.MoveDownRequested += MoveDown;
			m_PathOrderDlg.MoveToTopRequested += MoveToTop;
			m_PathOrderDlg.InsertRequested += InsertAfterFlag;
			m_PathOrderDlg.ApplyRequested += Sort;
			m_PathOrderDlg.SetApplyEnabled( m_DataManager.PathIDList.Count >= MIN_SORT_PATH_COUNT );
			OpenDialog( m_PathOrderDlg );
			m_FlagPathID = m_DataManager.PathIDList.Count > 0 ? m_DataManager.PathIDList[ 0 ] : null;
			ShowFlag();
			UpdateManualEnabled( true );
		}

		protected override void OnEnd()
		{
			m_InputHook.Detach();
			if( m_TreeView != null ) {
				m_TreeView.NodeDoubleClicked -= OnTreeNodeDoubleClicked;
			}
			m_Selection.SelectionChange -= OnSelectionChange;
			m_ConstraintScope?.Dispose();
			m_ConstraintScope = null;

			// the start may fail before the dialog exists
			if( m_PathOrderDlg != null ) {
				m_PathOrderDlg.MoveUpRequested -= MoveUp;
				m_PathOrderDlg.MoveDownRequested -= MoveDown;
				m_PathOrderDlg.MoveToTopRequested -= MoveToTop;
				m_PathOrderDlg.InsertRequested -= InsertAfterFlag;
				m_PathOrderDlg.ApplyRequested -= Sort;
				m_PathOrderDlg = null;
			}
			ClearFlag();
			base.OnEnd();
		}

		void OnSelectionChange()
		{
			if( IsEnded ) {
				return;
			}
			UpdateManualEnabled( true );
		}

		// the manual buttons need exactly one selected path; the hint tells what to select
		bool UpdateManualEnabled( bool isHintShown )
		{
			int nSelectedCount = m_Selection.GetSelectedIDs().Count;
			m_PathOrderDlg?.SetManualEnabled( nSelectedCount == 1 );
			if( nSelectedCount == 1 ) {
				return true;
			}
			if( isHintShown ) {
				string szHint = nSelectedCount == 0
					? m_LanguageManager.TryGetString( "PleaseSelectPath", PLEASE_SELECT_PATH )
					: m_LanguageManager.TryGetString( "OnlySinglePath", ONLY_SINGLE_PATH );
				MyApp.Logger.ShowOnLogPanel( szHint, MyApp.NoticeType.Hint );
			}
			return false;
		}

		bool TryGetSelectedPath( out string szPathID, out int nIndex )
		{
			szPathID = null;
			nIndex = -1;
			if( UpdateManualEnabled( true ) == false ) {
				return false;
			}
			szPathID = m_Selection.GetSelectedIDs()[ 0 ];
			nIndex = m_DataManager.PathIndexOf( szPathID );
			return nIndex >= 0;
		}

		void MoveUp()
		{
			if( !TryGetSelectedPath( out string szPathID, out int nIndex ) ) {
				return;
			}

			// already the first one
			if( nIndex == 0 ) {
				return;
			}
			MovePath( szPathID, nIndex - 1 );
		}

		void MoveDown()
		{
			if( !TryGetSelectedPath( out string szPathID, out int nIndex ) ) {
				return;
			}

			// already the last one
			int nLastIndex = m_DataManager.PathIDList.Count - 1;
			if( nIndex == nLastIndex ) {
				return;
			}
			MovePath( szPathID, nIndex + 1 );
		}

		void MoveToTop()
		{
			if( !TryGetSelectedPath( out string szPathID, out int nIndex ) ) {
				return;
			}

			// already the first one
			if( nIndex == 0 ) {
				return;
			}
			MovePath( szPathID, 0 );
		}

		// the selected path goes right after the flag path, and the flag follows it for the next insertion
		void InsertAfterFlag()
		{
			if( !TryGetSelectedPath( out string szPathID, out int nIndex ) ) {
				return;
			}
			int nFlagIndex = m_FlagPathID == null ? -1 : m_DataManager.PathIndexOf( m_FlagPathID );
			if( nFlagIndex < 0 ) {
				MyApp.Logger.ShowOnLogPanel(
					m_LanguageManager.TryGetString( "InvalidFlagPosition", INVALID_FLAG_POSITION ),
					MyApp.NoticeType.Warning );
				return;
			}

			// removing the path from before the flag shifts the flag one place forward
			int nTargetIndex = nIndex <= nFlagIndex ? nFlagIndex : nFlagIndex + 1;
			if( nTargetIndex != nIndex ) {
				MovePath( szPathID, nTargetIndex );
			}
			m_FlagPathID = szPathID;
			ShowFlag();
		}

		void MovePath( string szPathID, int nTargetIndex )
		{
			m_DataManager.MovePath( szPathID, nTargetIndex );

			// the editor rebuilds the tree on the reorder, which drops the flag mark
			ShowFlag();
		}

		void Sort( SortParams sortParams )
		{
			List<string> pathIDList = new List<string>( m_DataManager.PathIDList );
			if( pathIDList.Count < MIN_SORT_PATH_COUNT ) {
				MyApp.Logger.ShowOnLogPanel(
					m_LanguageManager.TryGetString( "Log_InsufficientPaths", LOG_INSUFFICIENT_PATHS ),
					MyApp.NoticeType.Warning );
				return;
			}
			List<string> sortedIDList = GetSortedIDList( pathIDList, sortParams );
			if( sortedIDList == null || sortedIDList.Count == 0 ) {
				string szMethodName = GetSortMethodName( sortParams.Method );
				MyApp.Logger.ShowOnLogPanel(
					string.Format( m_LanguageManager.TryGetString( "Log_SortFailed", LOG_SORT_FAILED ), szMethodName ),
					MyApp.NoticeType.Warning );
				return;
			}
			m_DataManager.SetSortedPathIDList( sortedIDList );
			ShowFlag();
		}

		List<string> GetSortedIDList( List<string> pathIDList, SortParams sortParams )
		{
			gp_Dir axisDir = GetAxisDir( sortParams.CylinderAxis );
			gp_Pnt axisLocation = new gp_Pnt( 0, 0, 0 );
			switch( sortParams.Method ) {
				case SortMethod.ShortestPath:
					return PathSortHelper.SortByShortestPath( pathIDList, m_FlagPathID );
				case SortMethod.CylinderVertical:
					return PathSortHelper.SortCylinderVertical( pathIDList, axisDir, axisLocation,
						sortParams.IsRotationDescending, sortParams.IsExtrusionDescending,
						sortParams.RotationBandwidth_deg );
				case SortMethod.CylinderHorizontal:
					return PathSortHelper.SortCylinderHorizontal( pathIDList, axisDir, axisLocation,
						sortParams.IsExtrusionDescending, sortParams.IsRotationDescending,
						sortParams.ExtrusionBandwidth_mm );
				default:
					return null;
			}
		}

		static gp_Dir GetAxisDir( CylinderAxisType axisType )
		{
			switch( axisType ) {
				case CylinderAxisType.X:
					return new gp_Dir( 1, 0, 0 );
				case CylinderAxisType.Y:
					return new gp_Dir( 0, 1, 0 );
				default:
					return new gp_Dir( 0, 0, 1 );
			}
		}

		string GetSortMethodName( SortMethod method )
		{
			switch( method ) {
				case SortMethod.ShortestPath:
					return m_LanguageManager.TryGetString( "SortMethod_ShortestPath", SORT_METHOD_SHORTEST_PATH );
				case SortMethod.CylinderVertical:
					return m_LanguageManager.TryGetString( "SortMethod_CylinderVertical",
						SORT_METHOD_CYLINDER_VERTICAL );
				case SortMethod.CylinderHorizontal:
					return m_LanguageManager.TryGetString( "SortMethod_CylinderHorizontal",
						SORT_METHOD_CYLINDER_HORIZONTAL );
				default:
					return m_LanguageManager.TryGetString( "SortMethod_Unknown", SORT_METHOD_UNKNOWN );
			}
		}

		// a double click selects the path first, then puts the flag on it
		void MoveFlagToSelected()
		{
			List<string> selectedIDList = m_Selection.GetSelectedIDs();
			if( selectedIDList.Count != 1 ) {
				return;
			}
			m_FlagPathID = selectedIDList[ 0 ];
			ShowFlag();
		}

		void ShowFlag()
		{
			ClearFlag();
			if( m_TreeView == null || m_FlagPathID == null ) {
				return;
			}
			if( !m_Context.ViewManager.TreeNodeMap.TryGetValue( m_FlagPathID, out TreeNode node ) ) {
				return;
			}
			m_FlagNode = node;
			m_TreeView.SetFlagNode( node, true );
		}

		void ClearFlag()
		{
			if( m_FlagNode == null ) {
				return;
			}
			m_TreeView.SetFlagNode( m_FlagNode, false );
			m_FlagNode = null;
		}

		void OnTreeNodeDoubleClicked( object sender, TreeNodeMouseClickEventArgs e )
		{
			MoveFlagToSelected();
		}

		void IViewerInputReceiver.OnViewerMouseDoubleClick( MouseEventArgs e )
		{
			if( e.Button == MouseButtons.Left ) {
				MoveFlagToSelected();
			}
		}

		void IViewerInputReceiver.OnViewerKeyDown( KeyEventArgs e )
		{
			if( e.KeyCode == Keys.Enter ) {
				e.Handled = true;
				InsertAfterFlag();
			}
		}

		void IViewerInputReceiver.OnTreeViewKeyDown( KeyEventArgs e )
		{
			if( e.KeyCode == Keys.Enter ) {
				e.Handled = true;
				InsertAfterFlag();
			}
		}

		void IViewerInputReceiver.OnViewerMouseDown( MouseEventArgs e )
		{
		}

		void IViewerInputReceiver.OnViewerMouseMove( MouseEventArgs e )
		{
		}

		void IViewerInputReceiver.OnViewerMouseUp( MouseEventArgs e )
		{
		}

		void IViewerInputReceiver.OnViewerMouseClick( MouseEventArgs e )
		{
		}

		const int MIN_SORT_PATH_COUNT = 2;
		const string PLEASE_SELECT_PATH = "[操作提醒]請選擇路徑";
		const string ONLY_SINGLE_PATH = "[操作提醒]只能選擇一個路徑";
		const string INVALID_FLAG_POSITION = "[操作提醒]旗標位置無效";
		const string LOG_INSUFFICIENT_PATHS = "[路徑排序] 路徑數量不足，至少需要 2 條路徑";
		const string LOG_SORT_FAILED = "[路徑排序] {0}排序未產生有效結果，請確認路徑資料是否正確";
		const string SORT_METHOD_SHORTEST_PATH = "最短路徑";
		const string SORT_METHOD_CYLINDER_VERTICAL = "圓管直排";
		const string SORT_METHOD_CYLINDER_HORIZONTAL = "圓管橫排";
		const string SORT_METHOD_UNKNOWN = "未知";

		readonly SelectPathComponent m_Selection;
		readonly MultiSelectTreeView m_TreeView;
		readonly ViewerInputHook m_InputHook;
		readonly LanguageManager.LanguageManager m_LanguageManager =
			new LanguageManager.LanguageManager( "PathOrderAction" );
		IDisposable m_ConstraintScope;
		PathOrderDlg m_PathOrderDlg;
		string m_FlagPathID;
		TreeNode m_FlagNode;
		List<string> m_StartIDList = new List<string>();
	}
}
