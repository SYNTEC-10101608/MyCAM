using MyCAM.App;
using MyCAM.Data;
using MyCAM.Helper;
using OCC.gp;
using OCCViewer;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace MyCAM.Editor
{
	internal class PathOrderAction : EditActionBase
	{
		public PathOrderAction( DataManager dataManager, Viewer viewer, TreeView treeView, ViewManager viewManager,
			SelectPathAction selectPathAction ) : base( dataManager )
		{
			m_Viewer = viewer;
			m_TreeView = treeView;
			m_ViewManager = viewManager;
			m_SelectPathAction = selectPathAction;
		}

		public override EditActionType ActionType => EditActionType.PathOrder;

		public Action UpdateOrderDisplay;
		public Action<bool> FinishOrder;
		public Action BeginOrder;

		public void ChangePathProperties( int? nTechLayer, bool? isProcessPath )
		{
			List<string> selectedIDList = m_SelectPathAction.GetSelectedIDs();
			if( selectedIDList.Count == 0 ) {
				MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "NoPathSelected", NO_PATH_SELECTED ), MyApp.NoticeType.Hint );
				return;
			}
			// Update only the requested properties
			List<string> changedIDList = new List<string>();
			foreach( string szPathID in selectedIDList ) {
				CraftData craftData = m_CraftDataMap[ szPathID ];
				if( nTechLayer.HasValue && craftData.TechLayer != nTechLayer.Value ) {
					int nPreviousLayer = craftData.TechLayer;
					craftData.TechLayer = nTechLayer.Value;
					if( craftData.TechLayer != nPreviousLayer ) {
						changedIDList.Add( szPathID );
					}
				}
				if( isProcessPath.HasValue && craftData.ProcessPath != isProcessPath.Value ) {
					craftData.ProcessPath = isProcessPath.Value;
					m_isProcessChanged = true;
					changedIDList.Add( szPathID );
				}
			}
			if( changedIDList.Count == 0 ) {
				return;
			}
			// Pause selection sync while updating the view
			m_isSyncing = true;
			try {
				m_ViewManager.UpdatePaths( changedIDList );
				foreach( string szPathID in changedIDList ) {
					m_ViewManager.UpdatePathNodeForeColor( szPathID, !m_CraftDataMap[ szPathID ].ProcessPath );
				}
				m_Viewer.UpdateView();
			}
			finally {
				// Restore selection sync even if update fails
				m_isSyncing = false;
			}
			SetSelection( selectedIDList );
			UpdateRows();
		}

		public override void Start()
		{
			base.Start();

			// Prepare path data before starting selection and display
			if( !InitializeCraftData() ) {
				base.End();
				return;
			}
			m_SelectPathAction.Start();
			m_SelectPathAction.SelectionChange += OnSelectionChanged;
			BeginOrder?.Invoke();

			m_Dialog = new PathOrderDlg();
			m_Dialog.SetCylinderAxis( GetCylinderAxis() );
			m_Dialog.SelectedPathIDsChanged += OnDialogSelectionChanged;
			m_Dialog.MoveRequested += OnMoveRequested;
			m_Dialog.CloseRequested += End;
			m_Dialog.SortRequested += OnSortRequested;
			m_Dialog.ManualMoveRequested += OnManualMove;
			m_Dialog.SetFlagRequested += OnSetFlag;
			m_Dialog.MoveAfterFlagRequested += OnMoveAfterFlag;
			m_Dialog.ManualModeChanged += OnManualModeChanged;
			m_Dialog.TechLayerChangeRequested += OnTechLayerChangeRequested;
			m_Dialog.ProcessPathChangeRequested += OnProcessPathChangeRequested;
			UpdateRows();
			OnSelectionChanged();
			m_Dialog.Show( MyApp.MainForm );
		}

		bool InitializeCraftData()
		{
			foreach( string szPathID in m_DataManager.PathIDList ) {
				if( !DataGettingHelper.GetCraftDataByID( szPathID, out CraftData craftData ) ) {
					MyApp.Logger.ShowOnLogPanel(
						string.Format( m_LanguageManager.TryGetString( "CannotGetPathCraftInfo", CANNOT_GET_PATH_CRAFT_INFO ),
							m_DataManager.GetPathName( szPathID ) ),
						MyApp.NoticeType.Warning );
					return false;
				}
				m_CraftDataMap.Add( szPathID, craftData );
			}
			return true;
		}

		CylinderAxisType GetCylinderAxis()
		{
			if( DataGettingHelper.GetMachineData( out FiveAxisMachineData machineData )
				&& machineData != null && machineData.TubeDir != RotaryAxis.None ) {
				return machineData.TubeDir == RotaryAxis.X ? CylinderAxisType.X
					: machineData.TubeDir == RotaryAxis.Y ? CylinderAxisType.Y : CylinderAxisType.Z;
			}
			// Use Z when the machine axis is unavailable
			return CylinderAxisType.Z;
		}

		public override void End()
		{
			if( m_isEnding ) {
				return;
			}
			m_isEnding = true;
			UpdateFlagDisplay( null );
			m_SelectPathAction.SelectionChange -= OnSelectionChanged;
			if( m_Dialog != null ) {
				m_Dialog.SelectedPathIDsChanged -= OnDialogSelectionChanged;
				m_Dialog.MoveRequested -= OnMoveRequested;
				m_Dialog.CloseRequested -= End;
				m_Dialog.SortRequested -= OnSortRequested;
				m_Dialog.ManualMoveRequested -= OnManualMove;
				m_Dialog.SetFlagRequested -= OnSetFlag;
				m_Dialog.MoveAfterFlagRequested -= OnMoveAfterFlag;
				m_Dialog.ManualModeChanged -= OnManualModeChanged;
				m_Dialog.TechLayerChangeRequested -= OnTechLayerChangeRequested;
				m_Dialog.ProcessPathChangeRequested -= OnProcessPathChangeRequested;
				m_Dialog.Close();
				m_Dialog.Dispose();
				m_Dialog = null;
			}

			List<string> selectedIDList = m_SelectPathAction.GetSelectedIDs();

			// Refresh display and optimize IK when needed
			FinishOrder?.Invoke( m_isOrderChanged || m_isProcessChanged );

			// Restore selection after the tree is refreshed
			SetSelection( selectedIDList );
			m_SelectPathAction.End();
			base.End();
		}

		void OnSelectionChanged()
		{
			if( !m_isSyncing && m_Dialog != null ) {
				m_Dialog.SetSelectedPathIDs( m_SelectPathAction.GetSelectedIDs() );
				UpdateOperationState();
			}
		}

		void OnTechLayerChangeRequested( int nTechLayer )
		{
			ChangePathProperties( nTechLayer, null );
		}

		void OnProcessPathChangeRequested( bool isProcessPath )
		{
			ChangePathProperties( null, isProcessPath );
		}

		void OnDialogSelectionChanged( List<string> selectedIDList )
		{
			if( m_isSyncing ) {
				return;
			}
			SetSelection( selectedIDList );
			UpdateOperationState();
		}

		void UpdateOperationState()
		{
			string szFlagName = m_szFlagID == null ? null : m_DataManager.GetPathTree().First( path => path.UID == m_szFlagID ).Name;
			m_Dialog.SetOperationState( m_OrderIDList, m_SelectPathAction.GetSelectedIDs(), m_szFlagID, szFlagName );
			UpdateFlagDisplay( m_isFlagShown ? m_szFlagID : null );
		}

		void UpdateFlagDisplay( string szFlagID )
		{
			MultiSelectTreeView tree = m_TreeView as MultiSelectTreeView;
			if( tree == null ) {
				return;
			}
			TreeNode nextNode = null;
			if( szFlagID != null ) {
				m_ViewManager.TreeNodeMap.TryGetValue( szFlagID, out nextNode );
			}
			if( ReferenceEquals( m_FlagNode, nextNode ) ) {
				return;
			}
			// Clear the old flag and restore path color
			if( m_FlagNode != null ) {
				tree.SetFlagNode( m_FlagNode, false );
				string szOldID = m_FlagNode.Tag as string;
				if( szOldID != null ) {
					m_ViewManager.UpdatePathNodeForeColor( szOldID, !m_CraftDataMap[ szOldID ].ProcessPath );
				}
			}
			m_FlagNode = nextNode;
			if( m_FlagNode != null ) {
				tree.SetFlagNode( m_FlagNode, true );
			}
		}

		void OnManualModeChanged( bool isManual )
		{
			m_isFlagShown = isManual;
			UpdateOperationState();
		}

		bool TryGetSingleSelection( out string szPathID )
		{
			List<string> selectedIDList = m_SelectPathAction.GetSelectedIDs();
			szPathID = selectedIDList.Count == 1 ? selectedIDList[ 0 ] : null;
			if( szPathID != null ) {
				return true;
			}
			return false;
		}

		void OnManualMove( int nDirection )
		{
			if( !TryGetSingleSelection( out string szPathID ) ) {
				return;
			}
			int nIndex = m_OrderIDList.IndexOf( szPathID );

			// Zero moves the path to the top
			int nDestinationIndex = nDirection == 0 ? 0 : nIndex + nDirection;
			if( nDestinationIndex < 0 || nDestinationIndex >= m_OrderIDList.Count || nDestinationIndex == nIndex ) {
				return;
			}
			List<string> orderList = new List<string>( m_OrderIDList );
			orderList.RemoveAt( nIndex );
			orderList.Insert( nDestinationIndex, szPathID );
			CommitOrder( orderList );
		}

		void OnSetFlag()
		{
			if( TryGetSingleSelection( out string szPathID ) ) {
				m_szFlagID = szPathID;
				UpdateOperationState();
			}
		}

		void OnMoveAfterFlag()
		{
			if( !TryGetSingleSelection( out string szPathID ) ) {
				return;
			}
			if( m_szFlagID == null ) {
				return;
			}
			OnMoveRequested( new List<string> { szPathID }, m_szFlagID, true );

			// Move the flag to the selected path
			m_szFlagID = szPathID;
			UpdateOperationState();
		}

		void OnSortRequested( SortParams parameters )
		{
			HashSet<string> selectedSet = new HashSet<string>( m_SelectPathAction.GetSelectedIDs() );

			// Keep selected paths in the current order
			List<string> inputList = m_OrderIDList.Where( selectedSet.Contains ).ToList();
			if( inputList.Count < 2 ) {
				return;
			}
			List<string> resultList;
			if( parameters.Method == SortMethod.ShortestPath ) {
				resultList = PathSortHelper.SortByShortestPath( inputList, inputList[ 0 ] );
			}
			else {
				RotaryAxis rotaryAxis = parameters.CylinderAxis == CylinderAxisType.X ? RotaryAxis.X
					: parameters.CylinderAxis == CylinderAxisType.Y ? RotaryAxis.Y : RotaryAxis.Z;
				gp_Dir axis = RotateAxisDef.RotaryAxisToDir( rotaryAxis );
				resultList = parameters.Method == SortMethod.CylinderVertical
					? PathSortHelper.SortCylinderVertical( inputList, axis, new gp_Pnt(),
						parameters.IsRotationDescending, parameters.IsExtrusionDescending, parameters.RotationBandwidth_deg )
					: PathSortHelper.SortCylinderHorizontal( inputList, axis, new gp_Pnt(),
						parameters.IsExtrusionDescending, parameters.IsRotationDescending, parameters.ExtrusionBandwidth_mm );
			}
			HashSet<string> inputSet = new HashSet<string>( inputList );

			// Reject missing, duplicate, or unexpected paths
			if( resultList == null || resultList.Count != inputList.Count || new HashSet<string>( resultList ).Count != inputList.Count
				|| !inputSet.SetEquals( resultList ) ) {
				MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "SortFailed", SORT_FAILED ), MyApp.NoticeType.Warning );
				return;
			}
			// Insert sorted paths at the first selected position
			int nFirstIndex = m_OrderIDList.FindIndex( inputSet.Contains );
			List<string> remainingList = m_OrderIDList.Where( szID => !inputSet.Contains( szID ) ).ToList();
			remainingList.InsertRange( nFirstIndex, resultList );
			CommitOrder( remainingList );
		}

		void SetSelection( List<string> selectedIDList )
		{
			// Prevent selection events from syncing back
			m_isSyncing = true;
			try {
				m_SelectPathAction.SelectPathsByID( selectedIDList );
			}
			finally {
				// Restore selection sync even if selection fails
				m_isSyncing = false;
			}
		}

		void OnMoveRequested( List<string> selectedIDList, string szTargetID, bool isAfter )
		{
			if( selectedIDList.Contains( szTargetID ) ) {
				return;
			}
			HashSet<string> selectedSet = new HashSet<string>( selectedIDList );

			// Keep moved paths in the current order
			List<string> movedIDList = m_OrderIDList.Where( selectedSet.Contains ).ToList();
			if( movedIDList.Count == 0 ) {
				return;
			}
			List<string> remainingIDList = m_OrderIDList.Where( szID => !selectedSet.Contains( szID ) ).ToList();

			// Find the target after removing selected paths
			int nTargetIndex = remainingIDList.IndexOf( szTargetID );
			if( nTargetIndex < 0 ) {
				return;
			}
			remainingIDList.InsertRange( nTargetIndex + ( isAfter ? 1 : 0 ), movedIDList );
			CommitOrder( remainingIDList );
		}

		void CommitOrder( List<string> orderList )
		{
			if( orderList.SequenceEqual( m_DataManager.PathIDList ) ) {
				return;
			}
			List<string> selectedIDList = m_SelectPathAction.GetSelectedIDs();

			// Pause selection sync while rebuilding the tree
			m_isSyncing = true;
			try {
				// Update the official order before refreshing the view
				m_DataManager.SetSortedPathIDList( new List<string>( orderList ) );
				m_isOrderChanged = true;
				m_ViewManager.SyncPathTree( m_DataManager.GetPathTree() );
				UpdateFlagDisplay( m_isFlagShown ? m_szFlagID : null );
				UpdateOrderDisplay.Invoke();
				m_Viewer.UpdateView();
			}
			finally {
				// Restore selection sync even if refresh fails
				m_isSyncing = false;
			}
			// Restore selection using the same path IDs
			SetSelection( selectedIDList );
			UpdateRows();
		}

		void UpdateRows()
		{
			List<PathOrderRow> rowList = new List<PathOrderRow>();
			IReadOnlyList<PathTreeItem> pathList = m_DataManager.GetPathTree();
			m_OrderIDList = pathList.Select( path => path.UID ).ToList();
			for( int i = 0; i < pathList.Count; i++ ) {
				CraftData craftData = m_CraftDataMap[ pathList[ i ].UID ];
				rowList.Add( new PathOrderRow {
					PathID = pathList[ i ].UID,
					NewOrder = i + 1,
					TechLayer = craftData.TechLayer,
					ProcessPath = craftData.ProcessPath
				} );
			}
			m_Dialog.SetRows( rowList );
			OnSelectionChanged();
		}

		readonly Viewer m_Viewer;
		readonly TreeView m_TreeView;
		readonly ViewManager m_ViewManager;
		readonly SelectPathAction m_SelectPathAction;
		readonly Dictionary<string, CraftData> m_CraftDataMap = new Dictionary<string, CraftData>();
		readonly LanguageManager.LanguageManager m_LanguageManager = new LanguageManager.LanguageManager( "PathOrderAction" );
		const string NO_PATH_SELECTED = "[操作提醒]未選取任何路徑";
		const string CANNOT_GET_PATH_CRAFT_INFO = "無法獲取路徑 {0} 的加工資訊";
		const string SORT_FAILED = "排序未產生有效結果，已保留原順序。";
		List<string> m_OrderIDList;
		PathOrderDlg m_Dialog;
		bool m_isSyncing;
		bool m_isEnding;
		bool m_isOrderChanged;
		bool m_isProcessChanged;
		string m_szFlagID;
		TreeNode m_FlagNode;
		bool m_isFlagShown = true;
	}
}
