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
	/// Orders the paths by hand or automatically and writes the tech layer and the machining state of the selected
	/// paths; every operation writes at once and keeps the selection. The manual operations work on one selected path,
	/// the automatic sort on the selected paths, which it puts back as one block where the first of them was. The
	/// dialog list follows the shared selection, and the user's selection on the list is passed to it.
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

		/// <summary>
		/// The tech layer or the machining state of these paths was written, or the flag left their tree node, which
		/// then has the default color; the editor redraws them and gives their nodes their colors.
		/// </summary>
		public event Action<IReadOnlyList<string>> PathDataChanged;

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

		/// <summary>
		/// Whether the machining state of a path now differs from its state at the start; states written back to the
		/// start state do not count. The editor optimizes the axes once at the end.
		/// </summary>
		public bool IsProcessChanged
		{
			get
			{
				foreach( KeyValuePair<string, bool> startProcess in m_StartProcessMap ) {
					if( !DataGettingHelper.GetCraftDataByID( startProcess.Key, out CraftData craftData ) ) {
						continue;
					}
					if( craftData.ProcessPath != startProcess.Value ) {
						return true;
					}
				}
				return false;
			}
		}

		public override void Start()
		{
			base.Start();
			m_StartIDList = new List<string>( m_DataManager.PathIDList );
			m_StartProcessMap = GetProcessMap( m_StartIDList );

			// the selection is not limited: the list, the tree and the canvas select several paths alike
			m_Selection.SelectionChange += OnSelectionChange;
			m_DataManager.PathListChanged += OnPathListChanged;
			if( m_TreeView != null ) {
				m_TreeView.NodeDoubleClicked += OnTreeNodeDoubleClicked;
			}
			m_InputHook.Attach();
			m_PathOrderDlg = new PathOrderDlg();
			m_PathOrderDlg.SelectedRowsChanged += OnListSelectedRowsChanged;
			m_PathOrderDlg.MoveRowsRequested += MoveRows;
			m_PathOrderDlg.MoveUpRequested += MoveUp;
			m_PathOrderDlg.MoveDownRequested += MoveDown;
			m_PathOrderDlg.MoveToTopRequested += MoveToTop;
			m_PathOrderDlg.SetFlagRequested += SetFlag;
			m_PathOrderDlg.MoveAfterFlagRequested += MoveAfterFlag;
			m_PathOrderDlg.LayerChangeRequested += ChangeLayer;
			m_PathOrderDlg.ProcessChangeRequested += ChangeProcess;
			m_PathOrderDlg.ApplyRequested += Sort;
			using( m_PathOrderDlg.BeginFill() ) {
				m_PathOrderDlg.SetCylinderAxis( PathOrderHelper.GetCylinderAxis( m_DataManager.MachineData ) );
			}
			OpenDialog( m_PathOrderDlg );
			m_FlagPathID = m_DataManager.PathIDList.Count > 0 ? m_DataManager.PathIDList[ 0 ] : null;
			FillList();
		}

		protected override void OnEnd()
		{
			m_InputHook.Detach();
			if( m_TreeView != null ) {
				m_TreeView.NodeDoubleClicked -= OnTreeNodeDoubleClicked;
			}
			m_DataManager.PathListChanged -= OnPathListChanged;
			m_Selection.SelectionChange -= OnSelectionChange;

			// the start may fail before the dialog exists
			if( m_PathOrderDlg != null ) {
				m_PathOrderDlg.SelectedRowsChanged -= OnListSelectedRowsChanged;
				m_PathOrderDlg.MoveRowsRequested -= MoveRows;
				m_PathOrderDlg.MoveUpRequested -= MoveUp;
				m_PathOrderDlg.MoveDownRequested -= MoveDown;
				m_PathOrderDlg.MoveToTopRequested -= MoveToTop;
				m_PathOrderDlg.SetFlagRequested -= SetFlag;
				m_PathOrderDlg.MoveAfterFlagRequested -= MoveAfterFlag;
				m_PathOrderDlg.LayerChangeRequested -= ChangeLayer;
				m_PathOrderDlg.ProcessChangeRequested -= ChangeProcess;
				m_PathOrderDlg.ApplyRequested -= Sort;
				m_PathOrderDlg = null;
			}

			// the editor gives every path its color at the end
			ClearFlag();
			base.OnEnd();
		}

		void OnSelectionChange()
		{
			if( IsEnded ) {
				return;
			}

			// the editor follows a list change with the selection before the list change reaches here
			if( m_RowIDList.SequenceEqual( m_DataManager.PathIDList ) == false ) {
				FillList();
				return;
			}
			using( m_PathOrderDlg.BeginFill() ) {
				FillSelection();
			}
		}

		private void OnPathListChanged( PathListChange change )
		{
			if( IsEnded ) {
				return;
			}
			FillList();
		}

		// AUTO-22189: the user's selection on the dialog list is the one case an action passes to the shared selection
		private void OnListSelectedRowsChanged( IReadOnlyList<int> rowIndexList )
		{
			List<string> selectedIDList = rowIndexList
				.Where( nRowIndex => nRowIndex >= 0 && nRowIndex < m_RowIDList.Count )
				.Select( nRowIndex => m_RowIDList[ nRowIndex ] )
				.ToList();
			m_Selection.SetSelectedIDs( selectedIDList );
		}

		#region Fill the dialog

		// rows, flag and selection; the editor rebuilds the tree on a list change, which drops the flag mark
		private void FillList()
		{
			// the anchor of Shift stays on its path, which the new order may put on another row
			int nAnchorRowIndex = m_PathOrderDlg.GetAnchorRow();
			bool isAnchorListed = nAnchorRowIndex >= 0 && nAnchorRowIndex < m_RowIDList.Count;
			string szAnchorPathID = isAnchorListed ? m_RowIDList[ nAnchorRowIndex ] : null;
			m_RowIDList = new List<string>( m_DataManager.PathIDList );
			List<PathOrderRow> rowList = new List<PathOrderRow>();
			foreach( string szPathID in m_RowIDList ) {
				DataGettingHelper.GetCraftDataByID( szPathID, out CraftData craftData );
				rowList.Add( new PathOrderRow( craftData?.TechLayer ?? 0, craftData?.ProcessPath ?? false ) );
			}
			using( m_PathOrderDlg.BeginFill() ) {
				m_PathOrderDlg.SetPathRows( rowList );
				FillFlag();
				FillSelection( szAnchorPathID );
			}
		}

		private void FillFlag()
		{
			// the flag path left the list
			if( m_FlagPathID != null && m_RowIDList.Contains( m_FlagPathID ) == false ) {
				m_FlagPathID = null;
			}
			m_PathOrderDlg.SetFlagRow( m_FlagPathID == null ? -1 : m_RowIDList.IndexOf( m_FlagPathID ) );
			ShowFlag();
		}

		// the selected rows, the layer they agree on and what can be done with them; without an anchor path the list
		// keeps or moves its anchor by itself
		private void FillSelection( string szAnchorPathID = null )
		{
			List<string> selectedIDList = GetSelectedIDList();

			// one map for all the selected paths, since Ctrl+A selects every row
			Dictionary<string, int> rowIndexMap = new Dictionary<string, int>();
			for( int i = 0; i < m_RowIDList.Count; i++ ) {
				rowIndexMap[ m_RowIDList[ i ] ] = i;
			}
			int nAnchorRowIndex = GetRowIndex( rowIndexMap, szAnchorPathID );
			m_PathOrderDlg.SetSelectedRows( selectedIDList.Select( szPathID => GetRowIndex( rowIndexMap, szPathID ) ),
				nAnchorRowIndex );
			List<int> techLayerList = new List<int>();
			foreach( string szPathID in selectedIDList ) {
				if( DataGettingHelper.GetCraftDataByID( szPathID, out CraftData craftData ) ) {
					techLayerList.Add( craftData.TechLayer );
				}
			}
			List<int> distinctLayerList = techLayerList.Distinct().Take( 2 ).ToList();
			int nTechLayer = distinctLayerList.Count == 1 ? distinctLayerList[ 0 ] : PathOrderDlg.NO_LAYER;
			m_PathOrderDlg.SetLayer( nTechLayer );
			UpdateEnabled( selectedIDList );
		}

		// -1 for no path or a path without a row
		private static int GetRowIndex( Dictionary<string, int> rowIndexMap, string szPathID )
		{
			if( szPathID == null || rowIndexMap.TryGetValue( szPathID, out int nRowIndex ) == false ) {
				return -1;
			}
			return nRowIndex;
		}

		private void UpdateEnabled( List<string> selectedIDList )
		{
			bool isSingle = selectedIDList.Count == 1;
			int nIndex = isSingle ? m_DataManager.PathIndexOf( selectedIDList[ 0 ] ) : -1;
			int nLastIndex = m_DataManager.PathIDList.Count - 1;
			bool isFlagValid = m_FlagPathID != null && m_DataManager.PathIndexOf( m_FlagPathID ) >= 0;
			bool isFlagSelected = isSingle && selectedIDList[ 0 ] == m_FlagPathID;
			m_PathOrderDlg.SetPropertyEnabled( selectedIDList.Count > 0 );
			m_PathOrderDlg.SetManualEnabled( isSingle && nIndex > 0, isSingle && nIndex >= 0 && nIndex < nLastIndex,
				isSingle, isSingle && isFlagValid && !isFlagSelected );
			m_PathOrderDlg.SetApplyEnabled( selectedIDList.Count >= MIN_SORT_PATH_COUNT );
		}

		#endregion

		#region Reorder

		private void MoveRows( IReadOnlyList<int> rowIndexList, int nInsertIndex )
		{
			List<string> movedIDList = rowIndexList
				.Where( nRowIndex => nRowIndex >= 0 && nRowIndex < m_RowIDList.Count )
				.Select( nRowIndex => m_RowIDList[ nRowIndex ] )
				.ToList();
			WriteOrder( PathOrderHelper.MoveBlock( m_DataManager.PathIDList, movedIDList, nInsertIndex ) );
		}

		private void MoveUp()
		{
			if( !TryGetSinglePath( out List<string> selectedIDList ) ) {
				return;
			}
			WriteOrder( PathOrderHelper.MoveUp( m_DataManager.PathIDList, selectedIDList ) );
		}

		private void MoveDown()
		{
			if( !TryGetSinglePath( out List<string> selectedIDList ) ) {
				return;
			}
			WriteOrder( PathOrderHelper.MoveDown( m_DataManager.PathIDList, selectedIDList ) );
		}

		private void MoveToTop()
		{
			if( !TryGetSinglePath( out List<string> selectedIDList ) ) {
				return;
			}
			WriteOrder( PathOrderHelper.MoveToTop( m_DataManager.PathIDList, selectedIDList ) );
		}

		// the selected path goes right after the flag path, and the flag follows it for the next insertion
		private void MoveAfterFlag()
		{
			if( !TryGetSinglePath( out List<string> selectedIDList ) ) {
				return;
			}
			bool isFlagValid = m_FlagPathID != null && m_DataManager.PathIndexOf( m_FlagPathID ) >= 0;
			if( isFlagValid == false ) {
				MyApp.Logger.ShowOnLogPanel(
					m_LanguageManager.TryGetString( "InvalidFlagPosition", INVALID_FLAG_POSITION ),
					MyApp.NoticeType.Warning );
				return;
			}

			// the flag path stays where it is
			if( selectedIDList[ 0 ] == m_FlagPathID ) {
				return;
			}
			List<string> newIDList = PathOrderHelper.MoveAfterFlag( m_DataManager.PathIDList, selectedIDList,
				m_FlagPathID );
			m_FlagPathID = selectedIDList[ 0 ];

			// a path already after the flag keeps the order, so the list change does not show the moved flag
			if( WriteOrder( newIDList ) == false ) {
				using( m_PathOrderDlg.BeginFill() ) {
					FillFlag();
					FillSelection();
				}
			}
		}

		void Sort( SortParams sortParams )
		{
			List<string> selectedIDList = GetSelectedIDList();
			if( selectedIDList.Count < MIN_SORT_PATH_COUNT ) {
				MyApp.Logger.ShowOnLogPanel(
					m_LanguageManager.TryGetString( "Log_InsufficientPaths", LOG_INSUFFICIENT_PATHS ),
					MyApp.NoticeType.Warning );
				return;
			}
			List<string> sortedIDList = GetSortedIDList( selectedIDList, sortParams );

			// a sort helper skips the paths it cannot read, and a path left out would stay apart from the block
			if( IsSortOf( selectedIDList, sortedIDList ) == false ) {
				string szMethodName = GetSortMethodName( sortParams.Method );
				MyApp.Logger.ShowOnLogPanel(
					string.Format( m_LanguageManager.TryGetString( "Log_SortFailed", LOG_SORT_FAILED ), szMethodName ),
					MyApp.NoticeType.Warning );
				return;
			}
			WriteOrder( PathOrderHelper.MergeSorted( m_DataManager.PathIDList, sortedIDList ) );
		}

		// the shortest path starts at the first selected path in the current order
		private List<string> GetSortedIDList( List<string> selectedIDList, SortParams sortParams )
		{
			gp_Dir axisDir = GetAxisDir( sortParams.CylinderAxis );
			gp_Pnt axisLocation = new gp_Pnt( 0, 0, 0 );
			switch( sortParams.Method ) {
				case SortMethod.ShortestPath:
					return PathSortHelper.SortByShortestPath( selectedIDList, selectedIDList[ 0 ] );
				case SortMethod.CylinderVertical:
					return PathSortHelper.SortCylinderVertical( selectedIDList, axisDir, axisLocation,
						sortParams.IsRotationDescending, sortParams.IsExtrusionDescending,
						sortParams.RotationBandwidth_deg );
				case SortMethod.CylinderHorizontal:
					return PathSortHelper.SortCylinderHorizontal( selectedIDList, axisDir, axisLocation,
						sortParams.IsExtrusionDescending, sortParams.IsRotationDescending,
						sortParams.ExtrusionBandwidth_mm );
				default:
					return null;
			}
		}

		// the sorted list holds each selected path exactly once
		private static bool IsSortOf( List<string> selectedIDList, List<string> sortedIDList )
		{
			if( sortedIDList == null || sortedIDList.Count != selectedIDList.Count ) {
				return false;
			}
			HashSet<string> sortedIDSet = new HashSet<string>( sortedIDList );
			return sortedIDSet.Count == sortedIDList.Count && sortedIDSet.SetEquals( selectedIDList );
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

		// an unchanged order is not written; the list change fills the dialog again
		private bool WriteOrder( List<string> newIDList )
		{
			if( newIDList.SequenceEqual( m_DataManager.PathIDList ) ) {
				return false;
			}
			m_DataManager.SetSortedPathIDList( newIDList );
			return true;
		}

		#endregion

		#region Path properties

		// only the tech layer is written, and only to the paths whose layer differs
		private void ChangeLayer( int nTechLayer )
		{
			List<string> changedIDList = new List<string>();
			foreach( string szPathID in GetSelectedIDList() ) {
				if( !DataGettingHelper.GetCraftDataByID( szPathID, out CraftData craftData ) ) {
					continue;
				}
				if( craftData.TechLayer == nTechLayer ) {
					continue;
				}
				craftData.TechLayer = nTechLayer;
				changedIDList.Add( szPathID );
			}
			RaisePathDataChanged( changedIDList );
		}

		// only the machining state is written, and only to the paths whose state differs
		private void ChangeProcess( bool isProcess )
		{
			List<string> changedIDList = new List<string>();
			foreach( string szPathID in GetSelectedIDList() ) {
				if( !DataGettingHelper.GetCraftDataByID( szPathID, out CraftData craftData ) ) {
					continue;
				}
				if( craftData.ProcessPath == isProcess ) {
					continue;
				}
				craftData.ProcessPath = isProcess;
				changedIDList.Add( szPathID );
			}
			RaisePathDataChanged( changedIDList );
		}

		// the editor redraws the written paths, then the rows show their new values
		private void RaisePathDataChanged( List<string> changedIDList )
		{
			if( changedIDList.Count == 0 ) {
				return;
			}
			PathDataChanged?.Invoke( changedIDList );
			FillList();
		}

		private static Dictionary<string, bool> GetProcessMap( IEnumerable<string> pathIDList )
		{
			Dictionary<string, bool> processMap = new Dictionary<string, bool>();
			foreach( string szPathID in pathIDList ) {
				if( DataGettingHelper.GetCraftDataByID( szPathID, out CraftData craftData ) ) {
					processMap[ szPathID ] = craftData.ProcessPath;
				}
			}
			return processMap;
		}

		#endregion

		#region Flag

		// a double click selects the path first, then puts the flag on it
		private void SetFlag()
		{
			if( !TryGetSinglePath( out List<string> selectedIDList ) ) {
				return;
			}
			m_FlagPathID = selectedIDList[ 0 ];
			using( m_PathOrderDlg.BeginFill() ) {
				FillFlag();
				FillSelection();
			}
		}

		void ShowFlag()
		{
			// the cleared node gets the default color, which shows a path that is not machined as machined; the editor
			// gives it the color of its path before the new flag takes its own style
			string szClearedPathID = ClearFlag();
			if( szClearedPathID != null && szClearedPathID != m_FlagPathID ) {
				PathDataChanged?.Invoke( new List<string> { szClearedPathID } );
			}
			if( m_TreeView == null || m_FlagPathID == null ) {
				return;
			}
			if( !m_Context.ViewManager.TreeNodeMap.TryGetValue( m_FlagPathID, out TreeNode node ) ) {
				return;
			}
			m_FlagNode = node;
			m_FlagNodePathID = m_FlagPathID;
			m_TreeView.SetFlagNode( node, true );
		}

		// the path whose tree node lost the flag style, or null when no node had it or the tree was rebuilt since,
		// which leaves the old node out of the tree
		private string ClearFlag()
		{
			if( m_FlagNode == null ) {
				return null;
			}
			m_TreeView.SetFlagNode( m_FlagNode, false );
			bool isNodeInTree = m_Context.ViewManager.TreeNodeMap.TryGetValue( m_FlagNodePathID, out TreeNode node )
				&& node == m_FlagNode;
			string szClearedPathID = isNodeInTree ? m_FlagNodePathID : null;
			m_FlagNode = null;
			m_FlagNodePathID = null;
			return szClearedPathID;
		}

		#endregion

		// the selected paths in the current order
		private List<string> GetSelectedIDList()
		{
			HashSet<string> selectedIDSet = new HashSet<string>( m_Selection.GetSelectedIDs() );
			return m_DataManager.PathIDList.Where( selectedIDSet.Contains ).ToList();
		}

		// the manual operations need exactly one selected path; the hint tells what to select
		private bool TryGetSinglePath( out List<string> selectedIDList )
		{
			selectedIDList = GetSelectedIDList();
			if( selectedIDList.Count == 1 ) {
				return true;
			}
			string szHint = selectedIDList.Count == 0
				? m_LanguageManager.TryGetString( "PleaseSelectPath", PLEASE_SELECT_PATH )
				: m_LanguageManager.TryGetString( "OnlySinglePath", ONLY_SINGLE_PATH );
			MyApp.Logger.ShowOnLogPanel( szHint, MyApp.NoticeType.Hint );
			return false;
		}

		void OnTreeNodeDoubleClicked( object sender, TreeNodeMouseClickEventArgs e )
		{
			SetFlag();
		}

		void IViewerInputReceiver.OnViewerMouseDoubleClick( MouseEventArgs e )
		{
			if( e.Button == MouseButtons.Left ) {
				SetFlag();
			}
		}

		void IViewerInputReceiver.OnViewerKeyDown( KeyEventArgs e )
		{
			if( e.KeyCode == Keys.Enter ) {
				e.Handled = true;
				MoveAfterFlag();
			}
		}

		void IViewerInputReceiver.OnTreeViewKeyDown( KeyEventArgs e )
		{
			if( e.KeyCode == Keys.Enter ) {
				e.Handled = true;
				MoveAfterFlag();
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
		private const string LOG_INSUFFICIENT_PATHS = "[路徑排序] 請選擇 2 條以上的路徑";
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
		PathOrderDlg m_PathOrderDlg;
		string m_FlagPathID;
		TreeNode m_FlagNode;
		private string m_FlagNodePathID;
		List<string> m_StartIDList = new List<string>();
		private Dictionary<string, bool> m_StartProcessMap = new Dictionary<string, bool>();
		private List<string> m_RowIDList = new List<string>();
	}
}
