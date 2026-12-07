using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using CommonUI.Controls;
using MyCAM.Data;
using MyCAM.Editor;
using MyCAM.Editor.Dialog;
using OCC.gp;

namespace EditorActionCheck
{
	// AUTO-22189 TEST-9: the sort orders only the selected paths and puts them back as one block where the first of
	// them was; the other paths keep their order, the shortest path starts at the first selected path, and the
	// selection, the flag, the layers and the machining states stay. The sort needs two selected paths, and a sort
	// without a result keeps the order with a hint.
	// AUTO-22189 TEST-10: the dialog list shows one row per path with its layer, machining state and flag, and its
	// selection follows the shared selection from the tree, the canvas and the list without raising events of its
	// own; the user's selection on the list goes to the shared selection. The selection is not limited while the
	// path order runs and nothing of it is left after the end.
	// AUTO-22189 TEST-11 (action part): a drop on the list moves the selected paths as one block.
	// AUTO-22189 TEST-12: the manual buttons follow the enable table; "Set flag" and "Move after flag" move the flag
	// and the path, and the flag stays on its path through drops and sorts. On the list a double click sets the flag
// and Enter moves after it, although the selection rule takes the mouse press and the list has keys of its own; Esc
// during a drag ends only the drag.
	// AUTO-22189 TEST-13: the tech layer and the machining state are written only to the selected paths whose value
	// differs, with one data event, and the action keeps running; the machining state counts as changed only when
	// it differs from the start.
	// AUTO-22189 TEST-14: the cylinder axis is preselected from the tube direction of the machine.
	internal static class PathOrderActionCases
	{
		public static void Add( CaseList caseList, TestSession session )
		{
			caseList.Add( "path order sort: only the selected paths move, as one block at the first of them",
				() => CheckPartitionSort( session ) );
			caseList.Add( "path order sort: Apply needs two selected paths, a sort without result keeps the order",
				() => CheckSortNeedsTwo( session ) );
			caseList.Add( "path order list: rows and selection follow the tree, the canvas and the list",
				() => CheckListFollowsSelection( session ) );
			caseList.Add( "path order list: a drop moves the selected paths as one block",
				() => CheckDropMove( session ) );
			caseList.Add( "path order manual: the buttons follow the enable table, the flag stays on its path",
				() => CheckManualAndFlag( session ) );
			caseList.Add( "path order list: a double click sets the flag, Enter moves after it, Esc ends only a drag",
				() => CheckListMouseAndKeys( session ) );
			caseList.Add( "path order properties: only the changed field of the selected paths is written",
				() => CheckPathProperties( session ) );
			caseList.Add( "path order: the cylinder axis is preselected from the tube direction",
				() => CheckCylinderAxis( session ) );
		}

		// TEST-9
		private static void CheckPartitionSort( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			TestPathFactory.TestPathSet pathSet = session.RequirePathSet();
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			Dictionary<string, bool> processBeforeMap = GetProcessMap( orderBeforeList );
			Dictionary<string, int> layerBeforeMap = GetLayerMap( orderBeforeList );

			// selected paths apart from each other, one of them not machined
			string[] selectedIDArray = { pathSet.OpenIDList[ 0 ], pathSet.ClosedIDList[ 1 ], pathSet.OpenIDList[ 1 ] };
			try {
				GetCraftData( pathSet.ClosedIDList[ 1 ] ).ProcessPath = false;
				Dictionary<string, bool> processMap = GetProcessMap( orderBeforeList );
				PathOrderDlg dialog = StartPathOrder( driver, selectedIDArray );
				PathOrderAction action = (PathOrderAction)driver.CurrentCAMAction;
				string szFlagID = GetFlagPathID( action );
				ComboBox sortMethod = Reflect.GetField<ComboBox>( dialog, "m_cmbSortMethod" );
				for( int nMethod = 0; nMethod < sortMethod.Items.Count; nMethod++ ) {
					string szStep = "sort " + nMethod;
					List<string> sortBeforeList = driver.DataManager.PathIDList.ToList();
					int nLogCount = driver.LogCount;
					sortMethod.SelectedIndex = nMethod;
					PressButton( dialog, "m_btnApply" );
					List<string> sortedList = driver.DataManager.PathIDList.ToList();
					CaseList.Check( driver.LogCount == nLogCount, szStep + " showed a message" );
					CheckBlock( szStep, sortBeforeList, sortedList, selectedIDArray );
					if( nMethod == 0 ) {
						string szFirstID = sortBeforeList.First( selectedIDArray.Contains );
						CaseList.Check( sortedList[ sortBeforeList.IndexOf( szFirstID ) ] == szFirstID,
							"the shortest path did not start at the first selected path" );
					}
					CheckSelectionSet( driver, selectedIDArray, szStep );
					CaseList.Check( GetFlagPathID( action ) == szFlagID, szStep + " moved the flag" );
					CaseList.Check( GetProcessMap( orderBeforeList ).SequenceEqual( processMap ),
						szStep + " changed a machining state" );
					CaseList.Check( GetLayerMap( orderBeforeList ).SequenceEqual( layerBeforeMap ),
						szStep + " changed a layer" );
					CaseList.Check( driver.CurrentCAMAction == action, szStep + " ended the action" );
				}
			}
			finally {
				RestoreOrder( driver, orderBeforeList );
				RestoreProcess( processBeforeMap );
			}
		}

		// TEST-9
		private static void CheckSortNeedsTwo( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			try {
				PathOrderDlg dialog = StartPathOrder( driver );
				ThemedButton apply = Reflect.GetField<ThemedButton>( dialog, "m_btnApply" );
				CaseList.Check( apply.Enabled == false, "Apply is enabled with nothing selected" );
				driver.SelectPaths( orderBeforeList[ 0 ] );
				CaseList.Check( apply.Enabled == false, "Apply is enabled with one selected path" );
				driver.SelectPaths( orderBeforeList[ 0 ], orderBeforeList[ 2 ] );
				CaseList.Check( apply.Enabled, "Apply is disabled with two selected paths" );

				// all rows selected on the list, as Ctrl+A does
				ThemedDataGridView list = GetList( dialog );
				list.SetSelectedRowIndexes( Enumerable.Range( 0, list.Rows.Count ) );
				MainWindowDriver.Wait( 100 );
				CaseList.Check( apply.Enabled, "Apply is disabled with all paths selected" );

				// a sort method the action does not know gives no result
				int nLogCount = driver.LogCount;
				SortParams unknownParams = new SortParams { Method = (SortMethod)UNKNOWN_SORT_METHOD };
				Reflect.GetField<Action<SortParams>>( dialog, "ApplyRequested" ).Invoke( unknownParams );
				MainWindowDriver.Wait( 100 );
				CaseList.Check( driver.DataManager.PathIDList.SequenceEqual( orderBeforeList ),
					"a sort without result changed the order" );
				CaseList.Check( driver.LogCount > nLogCount, "a sort without result showed no hint" );
				CaseList.Check( driver.CurrentCAMAction != null, "a sort without result ended the action" );
			}
			finally {
				RestoreOrder( driver, orderBeforeList );
			}
		}

		// TEST-10
		private static void CheckListFollowsSelection( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			TestPathFactory.TestPathSet pathSet = session.RequirePathSet();
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			SelectPathComponent selection =
				Reflect.GetField<SelectPathComponent>( driver.CAMEditor, "m_SelectionComponent" );
			try {
				string[] entryIDArray = { orderBeforeList[ 1 ], orderBeforeList[ 2 ] };
				PathOrderDlg dialog = StartPathOrder( driver, entryIDArray );
				PathOrderAction action = (PathOrderAction)driver.CurrentCAMAction;
				ThemedDataGridView list = GetList( dialog );
				CaseList.Check( selection.isSingleSelectMode == false, "the path order limits the selection to one" );
				CheckRows( driver, dialog, GetFlagPathID( action ), "the entry" );
				CheckListSelection( driver, list, entryIDArray, "the entry" );
				DialogEventCounter counter = DialogEventCounter.Listen( dialog );

				// from the tree and the canvas the list follows without raising an event
				string[] treeIDArray = { orderBeforeList[ 3 ], orderBeforeList[ 5 ] };
				driver.SelectPaths( treeIDArray );
				CheckListSelection( driver, list, treeIDArray, "the tree" );
				string szCanvasID = pathSet.ClosedIDList[ 1 ];
				gp_Pnt pickPoint = pathSet.PickPointMap[ szCanvasID ];
				driver.Viewer.ZoomAllView();
				driver.ClickCanvas( driver.ToCanvas( pickPoint.X(), pickPoint.Y(), pickPoint.Z() ) );
				CaseList.Check( driver.GetSelectedPathIDList().SequenceEqual( new[] { szCanvasID } ),
					"a click on the canvas did not select the path" );
				CheckListSelection( driver, list, new[] { szCanvasID }, "the canvas" );
				CaseList.Check( counter.Count == 0, "filling the list raised " + counter.Describe() );

				// the user's selection on the list goes to the shared selection
				list.SetSelectedRowIndexes( new[] { 0, 2 } );
				MainWindowDriver.Wait( 100 );
				string[] listIDArray = { orderBeforeList[ 0 ], orderBeforeList[ 2 ] };
				CheckSelectionSet( driver, listIDArray, "the list" );
				CaseList.Check( counter.Count == 1, "a selection on the list raised " + counter.Describe() );

				// a reorder rebuilds the rows, the selection and the flag stay on their paths
				driver.SelectPaths( orderBeforeList[ 2 ] );
				PressButton( dialog, "m_btnMoveUp" );
				CheckRows( driver, dialog, GetFlagPathID( action ), "a move" );
				CheckListSelection( driver, list, new[] { orderBeforeList[ 2 ] }, "a move" );

				driver.CAMEditor.EndCurrentAction();
				MainWindowDriver.Wait( 100 );
				CaseList.Check( Reflect.GetField<object>( selection, "m_Constraint" ) == null,
					"a selection constraint is left after the end" );
				CaseList.Check( DialogEventCounter.HasActionSubscriber( dialog ) == false,
					"the action still listens to the dialog after the end" );
			}
			finally {
				RestoreOrder( driver, orderBeforeList );
			}
		}

		// TEST-11 (action part): the example of the drag, with the paths P1 to P5 at the first five places
		private static void CheckDropMove( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			try {
				string[] selectedIDArray = { orderBeforeList[ 3 ], orderBeforeList[ 1 ] };
				PathOrderDlg dialog = StartPathOrder( driver, selectedIDArray );
				ThemedDataGridView list = GetList( dialog );
				Drop( dialog, list, new[] { 1, 3 }, 4 );
				List<string> expectedIDList = new List<string> {
					orderBeforeList[ 0 ], orderBeforeList[ 2 ], orderBeforeList[ 1 ], orderBeforeList[ 3 ] };
				expectedIDList.AddRange( orderBeforeList.Skip( 4 ) );
				CheckOrder( driver, expectedIDList, "the drop" );
				CheckSelectionSet( driver, selectedIDArray, "the drop" );
				CheckListSelection( driver, list, selectedIDArray, "the drop" );

				// a drop right after the block keeps the order
				Drop( dialog, list, new[] { 2, 3 }, 4 );
				CheckOrder( driver, expectedIDList, "a drop right after the block" );
				CaseList.Check( driver.CurrentCAMAction != null, "a drop ended the action" );
			}
			finally {
				RestoreOrder( driver, orderBeforeList );
			}
		}

		// TEST-12
		private static void CheckManualAndFlag( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			string szLastID = orderBeforeList.Last();
			try {
				PathOrderDlg dialog = StartPathOrder( driver, orderBeforeList[ 0 ] );
				PathOrderAction action = (PathOrderAction)driver.CurrentCAMAction;
				CheckManualEnabled( dialog, "the first path, which has the flag", false, true, true, false );
				driver.SelectPaths( szLastID );
				CheckManualEnabled( dialog, "the last path", true, false, true, true );
				driver.SelectPaths( orderBeforeList[ 1 ], orderBeforeList[ 2 ] );
				CheckManualEnabled( dialog, "two paths", false, false, false, false );
				CheckPropertyEnabled( dialog, true, "two paths" );
				driver.SelectPaths();
				CheckManualEnabled( dialog, "no path", false, false, false, false );
				CheckPropertyEnabled( dialog, false, "no path" );

				// "Set flag", then "Move after flag" puts the path after the flag and the flag follows it
				string szFlagID = orderBeforeList[ 3 ];
				driver.SelectPaths( szFlagID );
				PressButton( dialog, "m_btnSetFlag" );
				CheckFlag( driver, dialog, action, szFlagID, "Set flag" );
				string szMovedID = orderBeforeList[ 6 ];
				driver.SelectPaths( szMovedID );
				PressButton( dialog, "m_btnMoveAfterFlag" );
				CaseList.Check( driver.DataManager.PathIndexOf( szMovedID )
					== driver.DataManager.PathIndexOf( szFlagID ) + 1, "Move after flag did not move the path" );
				CheckFlag( driver, dialog, action, szMovedID, "Move after flag" );

				// the flag stays on its path through a drop and a sort
				Drop( dialog, GetList( dialog ), new[] { driver.DataManager.PathIndexOf( szMovedID ) }, 0 );
				CaseList.Check( driver.DataManager.PathIndexOf( szMovedID ) == 0, "the drop did not move the path" );
				CheckFlag( driver, dialog, action, szMovedID, "a drop" );
				driver.SelectPaths( orderBeforeList.ToArray() );
				PressButton( dialog, "m_btnApply" );
				CheckFlag( driver, dialog, action, szMovedID, "a sort" );
			}
			finally {
				RestoreOrder( driver, orderBeforeList );
			}
		}

		// TEST-12: the mouse and the keys go through the window messages, as the message loop delivers them
		private static void CheckListMouseAndKeys( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			try {
				string szFlagID = orderBeforeList[ 3 ];
				PathOrderDlg dialog = StartPathOrder( driver, szFlagID );
				PathOrderAction action = (PathOrderAction)driver.CurrentCAMAction;
				ThemedDataGridView list = GetList( dialog );
				DoubleClickRow( list, driver.DataManager.PathIndexOf( szFlagID ) );
				CheckFlag( driver, dialog, action, szFlagID, "a double click on the list" );

				// Enter on the list moves the selected path after the flag and the flag follows it
				string szMovedID = orderBeforeList[ 6 ];
				driver.SelectPaths( szMovedID );
				CaseList.Check( list.Focus(), "the list cannot take the focus" );
				PressKey( list, Keys.Enter );
				CaseList.Check( driver.DataManager.PathIndexOf( szMovedID )
					== driver.DataManager.PathIndexOf( szFlagID ) + 1, "Enter on the list did not move the path" );
				CheckFlag( driver, dialog, action, szMovedID, "Enter on the list" );
				CheckListSelection( driver, list, new[] { szMovedID }, "Enter on the list" );

				// Esc during a drag ends the drag; the release moves nothing and the dialog stays
				List<string> orderList = driver.DataManager.PathIDList.ToList();
				Point pressPoint = GetRowCenter( list, driver.DataManager.PathIndexOf( szMovedID ) );
				Point dragPoint = GetRowCenter( list, 0 );
				Reflect.Invoke( list, "OnMouseDown", new MouseEventArgs( MouseButtons.Left, 1, pressPoint.X,
					pressPoint.Y, 0 ) );
				Reflect.Invoke( list, "OnMouseMove", new MouseEventArgs( MouseButtons.Left, 0, dragPoint.X,
					dragPoint.Y, 0 ) );
				CaseList.Check( Reflect.GetField<bool>( list, "m_isDragging" ), "the drag did not start" );
				PressKey( list, Keys.Escape );
				CaseList.Check( Reflect.GetField<bool>( list, "m_isPressed" ) == false, "Esc did not end the drag" );
				Reflect.Invoke( list, "OnMouseUp", new MouseEventArgs( MouseButtons.Left, 1, dragPoint.X,
					dragPoint.Y, 0 ) );
				MainWindowDriver.Wait( 100 );
				CheckOrder( driver, orderList, "the release after Esc" );
				CaseList.Check( dialog.Visible && driver.CurrentCAMAction == action,
					"Esc during a drag closed the dialog" );
			}
			finally {
				RestoreOrder( driver, orderBeforeList );
			}
		}

		// TEST-13
		private static void CheckPathProperties( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			Dictionary<string, bool> processBeforeMap = GetProcessMap( orderBeforeList );
			Dictionary<string, int> layerBeforeMap = GetLayerMap( orderBeforeList );
			string szFirstID = orderBeforeList[ 0 ];
			string szSecondID = orderBeforeList[ 1 ];
			string[] selectedIDArray = { szFirstID, szSecondID };
			List<string> otherIDList = orderBeforeList.Except( selectedIDArray ).ToList();
			try {
				// the selected paths disagree on the layer and are machined
				foreach( string szPathID in selectedIDArray ) {
					GetCraftData( szPathID ).ProcessPath = true;
				}
				GetCraftData( szFirstID ).TechLayer = 1;
				GetCraftData( szSecondID ).TechLayer = 2;
				Dictionary<string, bool> processMap = GetProcessMap( orderBeforeList );
				Dictionary<string, int> layerMap = GetLayerMap( orderBeforeList );
				PathOrderDlg dialog = StartPathOrder( driver, selectedIDArray );
				PathOrderAction action = (PathOrderAction)driver.CurrentCAMAction;
				List<List<string>> eventList = new List<List<string>>();
				action.PathDataChanged += pathIDList => eventList.Add( pathIDList.ToList() );
				ComboBox layer = Reflect.GetField<ComboBox>( dialog, "m_cmbLayer" );
				CaseList.Check( layer.SelectedIndex < 0, "the layer shows a value for paths that disagree" );

				// a layer is written to the selected paths only
				layer.SelectedIndex = 2;
				MainWindowDriver.Wait( 100 );
				CaseList.Check( selectedIDArray.All( szPathID => GetCraftData( szPathID ).TechLayer == 3 ),
					"the layer was not written to the selected paths" );
				CaseList.Check( otherIDList.All( szPathID => GetCraftData( szPathID ).TechLayer
					== layerMap[ szPathID ] ), "the layer was written to a path that is not selected" );
				CaseList.Check( GetProcessMap( orderBeforeList ).SequenceEqual( processMap ),
					"writing the layer changed a machining state" );
				CheckEvents( eventList, 1, selectedIDArray, "the layer" );
				CaseList.Check( layer.SelectedIndex == 2, "the layer does not show the written value" );
				CheckRows( driver, dialog, GetFlagPathID( action ), "the layer" );
				CaseList.Check( action.IsProcessChanged == false, "the layer counts as a machining change" );

				// "No process" is written once; writing the same state again writes nothing
				PressButton( dialog, "m_btnNoProcess" );
				CaseList.Check( selectedIDArray.All( szPathID => GetCraftData( szPathID ).ProcessPath == false ),
					"No process was not written to the selected paths" );
				CaseList.Check( otherIDList.All( szPathID => GetCraftData( szPathID ).ProcessPath
					== processMap[ szPathID ] ), "No process was written to a path that is not selected" );
				CaseList.Check( selectedIDArray.All( szPathID => GetCraftData( szPathID ).TechLayer == 3 ),
					"No process changed the layer" );
				CheckEvents( eventList, 2, selectedIDArray, "No process" );
				CheckRows( driver, dialog, GetFlagPathID( action ), "No process" );
				PressButton( dialog, "m_btnNoProcess" );
				CaseList.Check( eventList.Count == 2, "No process again raised a data event" );
				CaseList.Check( action.IsProcessChanged, "No process does not count as a machining change" );
				CaseList.Check( action.IsOrderChanged == false, "No process counts as an order change" );

				// back to the start state is no change
				PressButton( dialog, "m_btnProcess" );
				CheckEvents( eventList, 3, selectedIDArray, "Process" );
				CaseList.Check( action.IsProcessChanged == false, "the start state counts as a machining change" );
				CaseList.Check( driver.CurrentCAMAction == action, "writing a property ended the action" );

				// one path shows its layer
				driver.SelectPaths( szFirstID );
				CaseList.Check( layer.SelectedIndex == 2, "the layer of one selected path is not shown" );
			}
			finally {
				driver.ResetCAM();
				RestoreProcess( processBeforeMap );
				foreach( KeyValuePair<string, int> layerBefore in layerBeforeMap ) {
					GetCraftData( layerBefore.Key ).TechLayer = layerBefore.Value;
				}
				RestoreOrder( driver, orderBeforeList );
			}
		}

		// TEST-14
		private static void CheckCylinderAxis( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			FiveAxisMachineData machineData = driver.DataManager.MachineData as FiveAxisMachineData;
			CaseList.Check( machineData != null, "the machine of the test is not a five-axis machine" );
			RotaryAxis tubeDirBefore = machineData.TubeDir;
			RotaryAxis[] tubeDirArray = { RotaryAxis.X, RotaryAxis.Y, RotaryAxis.Z, RotaryAxis.None };
			int[] expectedIndexArray = { 0, 1, 2, 2 };
			try {
				for( int i = 0; i < tubeDirArray.Length; i++ ) {
					machineData.TubeDir = tubeDirArray[ i ];
					PathOrderDlg dialog = StartPathOrder( driver );
					int nIndex = Reflect.GetField<ComboBox>( dialog, "m_cmbCylinderAxis" ).SelectedIndex;
					CaseList.Check( nIndex == expectedIndexArray[ i ], "tube direction " + tubeDirArray[ i ]
						+ ": expected the axis item " + expectedIndexArray[ i ] + ", actual " + nIndex );
				}
			}
			finally {
				machineData.TubeDir = tubeDirBefore;
				driver.ResetCAM();
			}
		}

		// start the path order with these paths selected; returns its dialog
		private static PathOrderDlg StartPathOrder( MainWindowDriver driver, params string[] szSelectedIDArray )
		{
			driver.ResetCAM();
			driver.SelectPaths( szSelectedIDArray );
			driver.CAMEditor.StartPathOrder();
			MainWindowDriver.Wait( 100 );
			IEditorAction action = driver.CurrentCAMAction;
			CaseList.Check( action is PathOrderAction, "the path order did not start" );
			return Reflect.GetField<PathOrderDlg>( action, "m_PathOrderDlg" );
		}

		private static void RestoreOrder( MainWindowDriver driver, List<string> orderList )
		{
			driver.ResetCAM();
			if( driver.DataManager.PathIDList.SequenceEqual( orderList ) == false ) {
				driver.DataManager.SetSortedPathIDList( orderList );
			}
			MainWindowDriver.Wait( 100 );
		}

		private static void RestoreProcess( Dictionary<string, bool> processMap )
		{
			foreach( KeyValuePair<string, bool> process in processMap ) {
				GetCraftData( process.Key ).ProcessPath = process.Value;
			}
		}

		private static void PressButton( PathOrderDlg dialog, string szName )
		{
			Reflect.GetField<ThemedButton>( dialog, szName ).PerformClick();
			MainWindowDriver.Wait( 100 );
		}

		// the list raises the drop of the dragged rows to the dialog
		private static void Drop( PathOrderDlg dialog, ThemedDataGridView list, int[] rowIndexArray, int nInsertIndex )
		{
			Reflect.Invoke( dialog, "OnPathListRowMoveRequested", list,
				new RowMoveRequestedEventArgs( rowIndexArray, nInsertIndex ) );
			MainWindowDriver.Wait( 100 );
		}

		// two presses on the row as the system sends a double click
		private static void DoubleClickRow( ThemedDataGridView list, int nRowIndex )
		{
			Point point = GetRowCenter( list, nRowIndex );
			IntPtr lParam = (IntPtr)( ( point.Y << 16 ) | ( point.X & 0xFFFF ) );
			SendMessage( list.Handle, WM_LBUTTONDOWN, (IntPtr)MK_LBUTTON, lParam );
			SendMessage( list.Handle, WM_LBUTTONUP, IntPtr.Zero, lParam );
			SendMessage( list.Handle, WM_LBUTTONDBLCLK, (IntPtr)MK_LBUTTON, lParam );
			SendMessage( list.Handle, WM_LBUTTONUP, IntPtr.Zero, lParam );
			MainWindowDriver.Wait( 100 );
		}

		// the command and dialog keys first, then the key message to the control, as the message loop does
		private static void PressKey( Control control, Keys keyData )
		{
			Message msg = Message.Create( control.Handle, WM_KEYDOWN, (IntPtr)keyData, IntPtr.Zero );
			PreProcessControlState state = control.PreProcessControlMessage( ref msg );
			if( state != PreProcessControlState.MessageProcessed ) {
				SendMessage( control.Handle, WM_KEYDOWN, (IntPtr)keyData, IntPtr.Zero );
			}
			MainWindowDriver.Wait( 100 );
		}

		private static Point GetRowCenter( ThemedDataGridView list, int nRowIndex )
		{
			Rectangle bounds = list.GetRowDisplayRectangle( nRowIndex, false );
			return new Point( bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2 );
		}

		private static ThemedDataGridView GetList( PathOrderDlg dialog )
		{
			return Reflect.GetField<ThemedDataGridView>( dialog, "m_dgvPathList" );
		}

		private static string GetFlagPathID( PathOrderAction action )
		{
			return Reflect.GetField<string>( action, "m_FlagPathID" );
		}

		private static CraftData GetCraftData( string szPathID )
		{
			CaseList.Check( DataGettingHelper.GetCraftDataByID( szPathID, out CraftData craftData ),
				"no craft data of " + szPathID );
			return craftData;
		}

		private static Dictionary<string, bool> GetProcessMap( List<string> pathIDList )
		{
			return pathIDList.ToDictionary( szPathID => szPathID, szPathID => GetCraftData( szPathID ).ProcessPath );
		}

		private static Dictionary<string, int> GetLayerMap( List<string> pathIDList )
		{
			return pathIDList.ToDictionary( szPathID => szPathID, szPathID => GetCraftData( szPathID ).TechLayer );
		}

		// the selected paths form one block at the place of the first of them; the others keep their order
		private static void CheckBlock( string szStep, List<string> beforeList, List<string> afterList,
			string[] selectedIDArray )
		{
			CaseList.Check( new HashSet<string>( afterList ).SetEquals( beforeList ), szStep + " changed the paths" );
			List<string> otherBeforeList = beforeList.Except( selectedIDArray ).ToList();
			List<string> otherAfterList = afterList.Except( selectedIDArray ).ToList();
			CaseList.Check( otherAfterList.SequenceEqual( otherBeforeList ), szStep + " moved a path not selected" );
			int nFirstIndex = beforeList.FindIndex( selectedIDArray.Contains );
			List<string> blockList = afterList.Skip( nFirstIndex ).Take( selectedIDArray.Length ).ToList();
			CaseList.Check( new HashSet<string>( blockList ).SetEquals( selectedIDArray ), szStep
				+ " did not put the selected paths at " + nFirstIndex + ": [" + string.Join( ", ", afterList ) + "]" );
		}

		private static void CheckOrder( MainWindowDriver driver, List<string> expectedIDList, string szStep )
		{
			List<string> actualIDList = driver.DataManager.PathIDList.ToList();
			CaseList.Check( actualIDList.SequenceEqual( expectedIDList ), szStep + ": expected ["
				+ string.Join( ", ", expectedIDList ) + "], actual [" + string.Join( ", ", actualIDList ) + "]" );
		}

		private static void CheckSelectionSet( MainWindowDriver driver, string[] szExpectedIDArray, string szStep )
		{
			List<string> selectedIDList = driver.GetSelectedPathIDList();
			CaseList.Check( new HashSet<string>( selectedIDList ).SetEquals( szExpectedIDArray ),
				szStep + " changed the selection to " + string.Join( ", ", selectedIDList ) );
		}

		// the list selects the rows of these paths, which are the shared selection
		private static void CheckListSelection( MainWindowDriver driver, ThemedDataGridView list,
			string[] szExpectedIDArray, string szStep )
		{
			List<string> rowIDList = list.GetSelectedRowIndexList()
				.Select( nRowIndex => driver.DataManager.PathIDList[ nRowIndex ] ).ToList();
			CaseList.Check( new HashSet<string>( rowIDList ).SetEquals( szExpectedIDArray ),
				"after " + szStep + " the list selects " + string.Join( ", ", rowIDList ) );
			CheckSelectionSet( driver, szExpectedIDArray, szStep );
		}

		// one row per path in the path order: order number, layer, one mark per machining state, the flag mark
		private static void CheckRows( MainWindowDriver driver, PathOrderDlg dialog, string szFlagID, string szStep )
		{
			DataGridViewRowCollection rows = GetList( dialog ).Rows;
			IReadOnlyList<string> pathIDList = driver.DataManager.PathIDList;
			CaseList.Check( rows.Count == pathIDList.Count,
				"after " + szStep + " the list has " + rows.Count + " rows for " + pathIDList.Count + " paths" );
			Dictionary<bool, HashSet<string>> processMarkMap = new Dictionary<bool, HashSet<string>> {
				{ true, new HashSet<string>() }, { false, new HashSet<string>() } };
			for( int i = 0; i < rows.Count; i++ ) {
				CraftData craftData = GetCraftData( pathIDList[ i ] );
				string szRow = "after " + szStep + " row " + i;
				CaseList.Check( Convert.ToString( rows[ i ].Cells[ 0 ].Value ) == ( i + 1 ).ToString(),
					szRow + " has the wrong order number" );
				CaseList.Check( Convert.ToString( rows[ i ].Cells[ 1 ].Value ) == craftData.TechLayer.ToString(),
					szRow + " has the wrong layer" );
				processMarkMap[ craftData.ProcessPath ].Add( Convert.ToString( rows[ i ].Cells[ 2 ].Value ) );
				bool isFlagShown = string.IsNullOrEmpty( Convert.ToString( rows[ i ].Cells[ 3 ].Value ) ) == false;
				CaseList.Check( isFlagShown == ( pathIDList[ i ] == szFlagID ), szRow + " shows the flag wrongly" );
			}
			bool isMarkDistinct = processMarkMap[ true ].Count <= 1 && processMarkMap[ false ].Count <= 1
				&& processMarkMap[ true ].Overlaps( processMarkMap[ false ] ) == false;
			CaseList.Check( isMarkDistinct, "after " + szStep + " the machining marks do not tell the states apart" );
		}

		private static void CheckManualEnabled( PathOrderDlg dialog, string szState, bool isMoveUpEnabled,
			bool isMoveDownEnabled, bool isSetFlagEnabled, bool isMoveAfterFlagEnabled )
		{
			Dictionary<string, bool> expectedMap = new Dictionary<string, bool> {
				{ "m_btnMoveUp", isMoveUpEnabled }, { "m_btnMoveToTop", isMoveUpEnabled },
				{ "m_btnMoveDown", isMoveDownEnabled }, { "m_btnSetFlag", isSetFlagEnabled },
				{ "m_btnMoveAfterFlag", isMoveAfterFlagEnabled } };
			foreach( KeyValuePair<string, bool> expected in expectedMap ) {
				bool isEnabled = Reflect.GetField<ThemedButton>( dialog, expected.Key ).Enabled;
				CaseList.Check( isEnabled == expected.Value,
					expected.Key + ( isEnabled ? " is enabled with " : " is disabled with " ) + szState );
			}
		}

		private static void CheckPropertyEnabled( PathOrderDlg dialog, bool isEnabled, string szState )
		{
			foreach( string szName in new[] { "m_cmbLayer", "m_btnProcess", "m_btnNoProcess" } ) {
				CaseList.Check( Reflect.GetField<Control>( dialog, szName ).Enabled == isEnabled,
					szName + ( isEnabled ? " is disabled with " : " is enabled with " ) + szState );
			}
		}

		// the flag is on the path in the action, on its row of the list and in the tree
		private static void CheckFlag( MainWindowDriver driver, PathOrderDlg dialog, PathOrderAction action,
			string szPathID, string szStep )
		{
			CaseList.Check( GetFlagPathID( action ) == szPathID, "after " + szStep + " the flag is not on the path" );
			CheckRows( driver, dialog, szPathID, szStep );
			CaseList.Check( driver.GetTreeNode( szPathID ).Text.EndsWith( FLAG_MARK ),
				"after " + szStep + " the tree lost the flag mark" );
		}

		private static void CheckEvents( List<List<string>> eventList, int nExpectedCount, string[] szExpectedIDArray,
			string szStep )
		{
			CaseList.Check( eventList.Count == nExpectedCount,
				szStep + " left " + eventList.Count + " data events in all, expected " + nExpectedCount );
			bool isLastRight = eventList.Count > 0
				&& new HashSet<string>( eventList.Last() ).SetEquals( szExpectedIDArray );
			CaseList.Check( isLastRight, szStep + " reported other paths than the selected ones" );
		}

		private const string FLAG_MARK = " 🚩";
		private const int WM_KEYDOWN = 0x0100;
		private const int WM_LBUTTONDOWN = 0x0201;
		private const int WM_LBUTTONUP = 0x0202;
		private const int WM_LBUTTONDBLCLK = 0x0203;
		private const int MK_LBUTTON = 0x0001;

		// no sort method has this value
		private const int UNKNOWN_SORT_METHOD = 99;

		[DllImport( "user32.dll" )]
		private static extern IntPtr SendMessage( IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam );
	}
}
