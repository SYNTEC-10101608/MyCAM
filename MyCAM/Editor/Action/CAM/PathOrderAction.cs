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

		public void ChangePathProperties( int? techLayer, bool? processPath )
		{
			List<string> selectedIDs = m_SelectPathAction.GetSelectedIDs();
			if( selectedIDs.Count == 0 ) {
				MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "NoPathSelected", NO_PATH_SELECTED ), MyApp.NoticeType.Hint );
				return;
			}
			// Update only the requested properties
			List<string> changedIDs = new List<string>();
			foreach( string pathID in selectedIDs ) {
				CraftData craftData = m_CraftDataByID[ pathID ];
				if( techLayer.HasValue && craftData.TechLayer != techLayer.Value ) {
					int previousLayer = craftData.TechLayer;
					craftData.TechLayer = techLayer.Value;
					if( craftData.TechLayer != previousLayer ) {
						changedIDs.Add( pathID );
					}
				}
				if( processPath.HasValue && craftData.ProcessPath != processPath.Value ) {
					craftData.ProcessPath = processPath.Value;
					m_ProcessChanged = true;
					changedIDs.Add( pathID );
				}
			}
			if( changedIDs.Count == 0 ) {
				return;
			}
			// Pause selection sync while updating the view
			m_IsSyncing = true;
			try {
				m_ViewManager.UpdatePaths( changedIDs );
				foreach( string pathID in changedIDs ) {
					m_ViewManager.UpdatePathNodeForeColor( pathID, !m_CraftDataByID[ pathID ].ProcessPath );
				}
				m_Viewer.UpdateView();
			}
			finally {
				// Restore selection sync even if update fails
				m_IsSyncing = false;
			}
			SetSelection( selectedIDs );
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
			UpdateRows();
			OnSelectionChanged();
			m_Dialog.Show( MyApp.MainForm );
		}

		bool InitializeCraftData()
		{
			foreach( string pathID in m_DataManager.PathIDList ) {
				if( !DataGettingHelper.GetCraftDataByID( pathID, out CraftData craftData ) ) {
					MyApp.Logger.ShowOnLogPanel(
						string.Format( m_LanguageManager.TryGetString( "CannotGetPathCraftInfo", CANNOT_GET_PATH_CRAFT_INFO ),
							m_DataManager.GetPathName( pathID ) ),
						MyApp.NoticeType.Warning );
					return false;
				}
				m_CraftDataByID.Add( pathID, craftData );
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
			if( m_IsEnding ) {
				return;
			}
			m_IsEnding = true;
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
				m_Dialog.Close();
				m_Dialog.Dispose();
				m_Dialog = null;
			}

			List<string> selectedIDs = m_SelectPathAction.GetSelectedIDs();
			// Refresh display and optimize IK when needed
			FinishOrder?.Invoke( m_HasAppliedChanges || m_ProcessChanged );
			// Restore selection after the tree is refreshed
			SetSelection( selectedIDs );
			m_SelectPathAction.End();
			base.End();
		}

		void OnSelectionChanged()
		{
			if( !m_IsSyncing && m_Dialog != null ) {
				m_Dialog.SetSelectedPathIDs( m_SelectPathAction.GetSelectedIDs() );
				UpdateOperationState();
			}
		}

		void OnDialogSelectionChanged( List<string> selectedIDs )
		{
			if( m_IsSyncing ) {
				return;
			}
			SetSelection( selectedIDs );
			UpdateOperationState();
		}

		void UpdateOperationState()
		{
			string flagName = m_FlagID == null ? null : m_DataManager.GetPathTree().First( path => path.UID == m_FlagID ).Name;
			m_Dialog.SetOperationState( m_OrderIDs, m_SelectPathAction.GetSelectedIDs(), m_FlagID, flagName );
			UpdateFlagDisplay( m_ShowFlag ? m_FlagID : null );
		}

		void UpdateFlagDisplay( string flagID )
		{
			MultiSelectTreeView tree = m_TreeView as MultiSelectTreeView;
			if( tree == null ) {
				return;
			}
			TreeNode nextNode = null;
			if( flagID != null ) {
				m_ViewManager.TreeNodeMap.TryGetValue( flagID, out nextNode );
			}
			if( ReferenceEquals( m_FlagNode, nextNode ) ) {
				return;
			}
			// Clear the old flag and restore path color
			if( m_FlagNode != null ) {
				tree.SetFlagNode( m_FlagNode, false );
				string oldID = m_FlagNode.Tag as string;
				if( oldID != null ) {
					m_ViewManager.UpdatePathNodeForeColor( oldID, !m_CraftDataByID[ oldID ].ProcessPath );
				}
			}
			m_FlagNode = nextNode;
			if( m_FlagNode != null ) {
				tree.SetFlagNode( m_FlagNode, true );
			}
		}

		void OnManualModeChanged( bool isManual )
		{
			m_ShowFlag = isManual;
			UpdateOperationState();
		}

		bool TryGetSingleSelection( out string pathID )
		{
			List<string> selectedIDs = m_SelectPathAction.GetSelectedIDs();
			pathID = selectedIDs.Count == 1 ? selectedIDs[ 0 ] : null;
			if( pathID != null ) {
				return true;
			}
			return false;
		}

		void OnManualMove( int direction )
		{
			if( !TryGetSingleSelection( out string pathID ) ) {
				return;
			}
			int index = m_OrderIDs.IndexOf( pathID );
			// Zero moves the path to the top
			int destination = direction == 0 ? 0 : index + direction;
			if( destination < 0 || destination >= m_OrderIDs.Count || destination == index ) {
				return;
			}
			List<string> order = new List<string>( m_OrderIDs );
			order.RemoveAt( index );
			order.Insert( destination, pathID );
			CommitOrder( order );
		}

		void OnSetFlag()
		{
			if( TryGetSingleSelection( out string pathID ) ) {
				m_FlagID = pathID;
				UpdateOperationState();
			}
		}

		void OnMoveAfterFlag()
		{
			if( !TryGetSingleSelection( out string pathID ) ) {
				return;
			}
			if( m_FlagID == null ) {
				return;
			}
			OnMoveRequested( new List<string> { pathID }, m_FlagID, true );
			// Move the flag to the selected path
			m_FlagID = pathID;
			UpdateOperationState();
		}

		void OnSortRequested( SortParams parameters )
		{
			HashSet<string> selectedSet = new HashSet<string>( m_SelectPathAction.GetSelectedIDs() );
			// Keep selected paths in the current order
			List<string> input = m_OrderIDs.Where( selectedSet.Contains ).ToList();
			if( input.Count < 2 ) {
				return;
			}
			List<string> result;
			if( parameters.Method == SortMethod.ShortestPath ) {
				result = PathSortHelper.SortByShortestPath( input, input[ 0 ] );
			}
			else {
				RotaryAxis rotaryAxis = parameters.CylinderAxis == CylinderAxisType.X ? RotaryAxis.X
					: parameters.CylinderAxis == CylinderAxisType.Y ? RotaryAxis.Y : RotaryAxis.Z;
				gp_Dir axis = RotateAxisDef.RotaryAxisToDir( rotaryAxis );
				result = parameters.Method == SortMethod.CylinderVertical
					? PathSortHelper.SortCylinderVertical( input, axis, new gp_Pnt(),
						parameters.IsRotationDescending, parameters.IsExtrusionDescending, parameters.RotationBandwidth_deg )
					: PathSortHelper.SortCylinderHorizontal( input, axis, new gp_Pnt(),
						parameters.IsExtrusionDescending, parameters.IsRotationDescending, parameters.ExtrusionBandwidth_mm );
			}
			HashSet<string> inputSet = new HashSet<string>( input );
			// Reject missing, duplicate, or unexpected paths
			if( result == null || result.Count != input.Count || new HashSet<string>( result ).Count != input.Count
				|| !inputSet.SetEquals( result ) ) {
				MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "SortFailed", SORT_FAILED ), MyApp.NoticeType.Warning );
				return;
			}
			// Insert sorted paths at the first selected position
			int firstIndex = m_OrderIDs.FindIndex( inputSet.Contains );
			List<string> remaining = m_OrderIDs.Where( id => !inputSet.Contains( id ) ).ToList();
			remaining.InsertRange( firstIndex, result );
			CommitOrder( remaining );
		}

		void SetSelection( List<string> selectedIDs )
		{
			// Prevent selection events from syncing back
			m_IsSyncing = true;
			try {
				m_SelectPathAction.ClearSelection();
				foreach( string pathID in selectedIDs ) {
					m_SelectPathAction.SelectPathByID( pathID );
				}
			}
			finally {
				// Restore selection sync even if selection fails
				m_IsSyncing = false;
			}
		}

		void OnMoveRequested( List<string> selectedIDs, string targetID, bool after )
		{
			if( selectedIDs.Contains( targetID ) ) {
				return;
			}
			HashSet<string> selectedSet = new HashSet<string>( selectedIDs );
			// Keep moved paths in the current order
			List<string> movedIDs = m_OrderIDs.Where( selectedSet.Contains ).ToList();
			if( movedIDs.Count == 0 ) {
				return;
			}
			List<string> remainingIDs = m_OrderIDs.Where( id => !selectedSet.Contains( id ) ).ToList();
			// Find the target after removing selected paths
			int targetIndex = remainingIDs.IndexOf( targetID );
			if( targetIndex < 0 ) {
				return;
			}
			remainingIDs.InsertRange( targetIndex + ( after ? 1 : 0 ), movedIDs );
			CommitOrder( remainingIDs );
		}

		void CommitOrder( List<string> order )
		{
			if( order.SequenceEqual( m_DataManager.PathIDList ) ) {
				return;
			}
			List<string> selectedIDs = m_SelectPathAction.GetSelectedIDs();
			// Pause selection sync while rebuilding the tree
			m_IsSyncing = true;
			try {
				// Update the official order before refreshing the view
				m_DataManager.SetSortedPathIDList( new List<string>( order ) );
				m_HasAppliedChanges = true;
				m_ViewManager.SyncPathTree( m_DataManager.GetPathTree() );
				UpdateFlagDisplay( m_ShowFlag ? m_FlagID : null );
				UpdateOrderDisplay.Invoke();
				m_Viewer.UpdateView();
			}
			finally {
				// Restore selection sync even if refresh fails
				m_IsSyncing = false;
			}
			// Restore selection using the same path IDs
			SetSelection( selectedIDs );
			UpdateRows();
		}

		void UpdateRows()
		{
			List<PathOrderRow> rows = new List<PathOrderRow>();
			IReadOnlyList<PathTreeItem> paths = m_DataManager.GetPathTree();
			m_OrderIDs = paths.Select( path => path.UID ).ToList();
			for( int i = 0; i < paths.Count; i++ ) {
				CraftData craftData = m_CraftDataByID[ paths[ i ].UID ];
				rows.Add( new PathOrderRow {
					PathID = paths[ i ].UID,
					NewOrder = i + 1,
					TechLayer = craftData.TechLayer,
					ProcessPath = craftData.ProcessPath
				} );
			}
			m_Dialog.SetRows( rows );
			OnSelectionChanged();
		}

		readonly Viewer m_Viewer;
		readonly TreeView m_TreeView;
		readonly ViewManager m_ViewManager;
		readonly SelectPathAction m_SelectPathAction;
		readonly Dictionary<string, CraftData> m_CraftDataByID = new Dictionary<string, CraftData>();
		readonly LanguageManager.LanguageManager m_LanguageManager = new LanguageManager.LanguageManager( "PathOrderAction" );
		const string NO_PATH_SELECTED = "[操作提醒]未選取任何路徑";
		const string CANNOT_GET_PATH_CRAFT_INFO = "無法獲取路徑 {0} 的加工資訊";
		const string SORT_FAILED = "排序未產生有效結果，已保留原順序。";
		List<string> m_OrderIDs;
		PathOrderDlg m_Dialog;
		bool m_IsSyncing;
		bool m_IsEnding;
		bool m_HasAppliedChanges;
		bool m_ProcessChanged;
		string m_FlagID;
		TreeNode m_FlagNode;
		bool m_ShowFlag = true;
	}
}
