using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using CommonUI.Controls;
using CommonUI.Theme;
using MyCAM.Data;
using MyCAM.Editor;
using MyCAM.Editor.Dialog;
using OCC.AIS;
using OCC.gp;
using OCC.Quantity;

namespace EditorActionCheck
{
	// AUTO-22189 TEST-9: the sort orders only the selected paths and puts them back as one block where the first of
	// them was; the other paths keep their order, the shortest path starts at the first selected path, and the
	// selection, the flag, the layers and the machining states stay. The sort needs two selected paths, and a sort
	// result that is not exactly the selected paths, such as no result or one without a path, keeps the order with a
	// hint.
	// AUTO-22189 TEST-10: the dialog list shows one row per path with its layer, machining state and flag, and its
	// selection follows the shared selection from the tree, the canvas and the list without raising events of its
	// own; the user's selection on the list goes to the shared selection. A rebuild keeps the anchor of Shift on its
	// path and the first shown row of a long list. The selection is not limited while the path order runs, and the
	// selection limit and the display pause are gone after the end. Without a path the list is empty, every
	// operation is disabled and Complete ends the path order.
	// AUTO-22189 TEST-11 (action part): a drop on the list moves the selected paths as one block, also a drag with the
	// mouse to the lower half of the row right above a selected row, whose insert index is that selected row.
	// AUTO-22189 TEST-12: the manual buttons follow the enable table; "Set flag" and "Move after flag" move the flag
	// and the path, and the flag stays on its path through drops and sorts; once the flag path is removed nothing
	// moves after the flag. On the list a double click sets the flag and Enter moves after it, although the selection
	// rule takes the mouse press and the list has keys of its own; Esc during a drag ends only the drag.
	// AUTO-22189 TEST-13: the tech layer and the machining state are written only to the selected paths whose value
	// differs, with one data event, and the action keeps running; the machining state counts as changed only when
	// it differs from the start. The tree and the canvas show the written paths at once, while the other paths stay
	// paused, and the tree shows the machining state of the flag path again after the end. A changed machining
	// state alone is optimized once at the end; a changed layer or no change is not.
	// AUTO-22189 TEST-14: the cylinder axis is preselected from the tube direction of the machine.
	internal static class PathOrderActionCases
	{
		public static void Add( CaseList caseList, TestSession session )
		{
			caseList.Add( "path order sort: only the selected paths move, as one block at the first of them",
				() => CheckPartitionSort( session ) );
			caseList.Add( "path order sort: Apply needs two selected paths, a sort without result keeps the order",
				() => CheckSortNeedsTwo( session ) );
			caseList.Add( "path order sort: a sort result without every selected path keeps the order",
				() => CheckSortWithoutSelectedPath( session ) );
			caseList.Add( "path order list: rows and selection follow the tree, the canvas and the list",
				() => CheckListFollowsSelection( session ) );
			caseList.Add( "path order list: a drop moves the selected paths as one block",
				() => CheckDropMove( session ) );
			caseList.Add( "path order list: after a drop Shift selects from the anchor path on its new row",
				() => CheckAnchorAfterDrop( session ) );
			caseList.Add( "path order list: a rebuild keeps the first shown row of a long list",
				() => CheckRebuildKeepsScroll( session ) );
			caseList.Add( "path order manual: the buttons follow the enable table, the flag stays on its path",
				() => CheckManualAndFlag( session ) );
			caseList.Add( "path order list: a double click sets the flag, Enter moves after it, Esc ends only a drag",
				() => CheckListMouseAndKeys( session ) );
			caseList.Add( "path order properties: only the changed field of the selected paths is written",
				() => CheckPathProperties( session ) );
			caseList.Add( "path order: the cylinder axis is preselected from the tube direction",
				() => CheckCylinderAxis( session ) );
			caseList.Add( "path order end: the selection limit and the display pause are restored",
				() => CheckEndRestores( session ) );
			caseList.Add( "path order flag: Move after flag is disabled once the flag path is removed",
				() => CheckFlagPathRemoved( session ) );
			caseList.Add( "path order properties: the tree and the canvas show the written paths at once",
				() => CheckPropertyDisplay( session ) );
			caseList.Add( "path order end: a machining change alone is optimized once, a layer or nothing is not",
				() => CheckProcessOptimize( session ) );

			// last, since it empties the path list for a while
			caseList.Add( "path order: without a path the list is empty, the operations are disabled, Complete ends",
				() => CheckNoPath( session ) );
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
					CheckListSelection( driver, GetList( dialog ), selectedIDArray, szStep );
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

		// TEST-9: the cylinder sort skips a path without its cache, so its result lacks one of the selected paths
		private static void CheckSortWithoutSelectedPath( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			TestPathFactory.TestPathSet pathSet = session.RequirePathSet();
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			string[] selectedIDArray = { pathSet.OpenIDList[ 0 ], pathSet.ClosedIDList[ 1 ], pathSet.OpenIDList[ 1 ] };
			string szNoCacheID = pathSet.ClosedIDList[ 1 ];
			CaseList.Check( DataGettingHelper.GetPathObject( szNoCacheID, out IPathObject pathObject ),
				"no path object of " + szNoCacheID );
			object cache = Reflect.GetField<object>( pathObject, CONTOUR_CACHE_FIELD );
			try {
				PathOrderDlg dialog = StartPathOrder( driver, selectedIDArray );
				Reflect.SetField( pathObject, CONTOUR_CACHE_FIELD, null );
				Reflect.GetField<ComboBox>( dialog, "m_cmbSortMethod" ).SelectedIndex = CYLINDER_VERTICAL_INDEX;
				int nLogCount = driver.LogCount;
				PressButton( dialog, "m_btnApply" );
				CheckOrder( driver, orderBeforeList, "a sort result without " + szNoCacheID );
				CaseList.Check( driver.LogCount > nLogCount, "a sort result without a selected path showed no hint" );
				CaseList.Check( driver.CurrentCAMAction is PathOrderAction,
					"a sort result without a selected path ended the action" );
			}
			finally {
				Reflect.SetField( pathObject, CONTOUR_CACHE_FIELD, cache );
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

				// with the second and the fourth path selected, the mouse drags them to the lower half of the first
				RestoreOrder( driver, orderBeforeList );
				dialog = StartPathOrder( driver, selectedIDArray );
				list = GetList( dialog );
				Rectangle firstBounds = list.GetRowDisplayRectangle( 0, false );
				Point lowerPoint = new Point( firstBounds.Left + firstBounds.Width / 2, firstBounds.Bottom - 3 );
				DragRow( list, 3, lowerPoint );
				expectedIDList = new List<string> {
					orderBeforeList[ 0 ], orderBeforeList[ 1 ], orderBeforeList[ 3 ], orderBeforeList[ 2 ] };
				expectedIDList.AddRange( orderBeforeList.Skip( 4 ) );
				CheckOrder( driver, expectedIDList, "a drag to the lower half of the first row" );
				CheckListSelection( driver, list, selectedIDArray, "a drag to the lower half of the first row" );
			}
			finally {
				RestoreOrder( driver, orderBeforeList );
			}
		}

		// TEST-10: P4, then P2 with Ctrl as the anchor, dropped before P5; the same paths are then on other rows
		private static void CheckAnchorAfterDrop( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			try {
				PathOrderDlg dialog = StartPathOrder( driver );
				ThemedDataGridView list = GetList( dialog );
				ClickListRow( list, 3, false, false );
				ClickListRow( list, 1, true, false );
				Drop( dialog, list, new[] { 1, 3 }, 4 );
				List<string> expectedIDList = new List<string> {
					orderBeforeList[ 0 ], orderBeforeList[ 2 ], orderBeforeList[ 1 ], orderBeforeList[ 3 ] };
				expectedIDList.AddRange( orderBeforeList.Skip( 4 ) );
				CheckOrder( driver, expectedIDList, "the drop" );
				CaseList.Check( list.GetAnchorRowIndex() == 2,
					"after the drop the anchor is row " + list.GetAnchorRowIndex() + " instead of the row of P2" );

				// Shift on P5 takes the range from P2 in the new order
				ClickListRow( list, 4, false, true );
				string[] rangeIDArray = { orderBeforeList[ 1 ], orderBeforeList[ 3 ], orderBeforeList[ 4 ] };
				CheckListSelection( driver, list, rangeIDArray, "Shift on P5 after the drop" );
			}
			finally {
				RestoreOrder( driver, orderBeforeList );
			}
		}

		// TEST-10: a list shorter than its paths, scrolled past the selected path
		private static void CheckRebuildKeepsScroll( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			Dictionary<string, int> layerBeforeMap = GetLayerMap( orderBeforeList );
			try {
				// not the first row, which the rebuilt rows make the current cell anyway
				string szSelectedID = orderBeforeList[ 1 ];
				PathOrderDlg dialog = StartPathOrder( driver, szSelectedID );
				ThemedDataGridView list = GetList( dialog );
				list.Height = list.ColumnHeadersHeight + list.Rows[ 0 ].Height * SHOWN_ROW_COUNT;
				list.FirstDisplayedScrollingRowIndex = SCROLLED_ROW_INDEX;
				MainWindowDriver.Wait( 100 );
				CaseList.Check( list.FirstDisplayedScrollingRowIndex == SCROLLED_ROW_INDEX,
					"the list cannot be scrolled to row " + SCROLLED_ROW_INDEX );

				// a layer rebuilds the rows in the same order
				ComboBox layer = Reflect.GetField<ComboBox>( dialog, "m_cmbLayer" );
				layer.SelectedIndex = layer.SelectedIndex == 0 ? 1 : 0;
				MainWindowDriver.Wait( 100 );
				CaseList.Check( list.FirstDisplayedScrollingRowIndex == SCROLLED_ROW_INDEX,
					"a layer scrolled the list to row " + list.FirstDisplayedScrollingRowIndex );
				CheckListSelection( driver, list, new[] { szSelectedID }, "a layer on a long list" );

				// a shown path moved to a shown row keeps the shown rows too
				driver.SelectPaths( orderBeforeList[ SCROLLED_ROW_INDEX ] );
				PressButton( dialog, "m_btnMoveDown" );
				CaseList.Check( list.FirstDisplayedScrollingRowIndex == SCROLLED_ROW_INDEX,
					"a move down of a shown path scrolled the list to row " + list.FirstDisplayedScrollingRowIndex );
			}
			finally {
				driver.ResetCAM();
				RestoreLayer( layerBeforeMap );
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
				RestoreLayer( layerBeforeMap );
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

		// TEST-10: several paths selected at the entry stay selected through the end
		private static void CheckEndRestores( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			SelectPathComponent selection =
				Reflect.GetField<SelectPathComponent>( driver.CAMEditor, "m_SelectionComponent" );
			object mainPathRenderer = Reflect.GetField<object>( driver.CAMEditor, "m_MainPathRenderer" );
			object toolVecRenderer = Reflect.GetField<object>( driver.CAMEditor, "m_ToolVecRenderer" );
			try {
				string[] selectedIDArray = { orderBeforeList[ 1 ], orderBeforeList[ 3 ] };
				PathOrderDlg dialog = StartPathOrder( driver, selectedIDArray );
				CheckSelectionSet( driver, selectedIDArray, "the entry" );
				CaseList.Check( Reflect.GetField<bool>( mainPathRenderer, "m_IsPauseRefresh" ),
					"the main paths are not paused" );
				CaseList.Check( Reflect.GetField<bool>( toolVecRenderer, "m_IsPauseRefreshAndHide" ),
					"the tool vectors are not hidden" );
				PressButton( dialog, "m_btnComplete" );
				CaseList.Check( driver.CurrentCAMAction == null, "Complete did not end the path order" );
				CaseList.Check( Reflect.GetField<object>( selection, "m_Constraint" ) == null,
					"a selection constraint is left after the end" );
				CaseList.Check( Reflect.GetField<bool>( mainPathRenderer, "m_IsPauseRefresh" ) == false,
					"the main paths are still paused after the end" );
				CaseList.Check( Reflect.GetField<bool>( toolVecRenderer, "m_IsPauseRefreshAndHide" ) == false,
					"the tool vectors are still hidden after the end" );
				CheckSelectionSet( driver, selectedIDArray, "the end" );
			}
			finally {
				RestoreOrder( driver, orderBeforeList );
			}
		}

		// TEST-12
		private static void CheckFlagPathRemoved( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			string szFlagID = TestPathFactory.AddDisposablePath( driver.DataManager );
			MainWindowDriver.Wait( 100 );
			bool isRemoved = false;
			try {
				PathOrderDlg dialog = StartPathOrder( driver, szFlagID );
				PathOrderAction action = (PathOrderAction)driver.CurrentCAMAction;
				PressButton( dialog, "m_btnSetFlag" );
				CaseList.Check( GetFlagPathID( action ) == szFlagID, "Set flag did not put the flag on the path" );
				driver.SelectPaths( orderBeforeList[ 2 ] );
				ThemedButton moveAfterFlag = Reflect.GetField<ThemedButton>( dialog, "m_btnMoveAfterFlag" );
				CaseList.Check( moveAfterFlag.Enabled, "Move after flag is disabled with a flag path" );

				driver.DataManager.RemovePath( szFlagID );
				isRemoved = true;
				MainWindowDriver.Wait( 100 );
				CaseList.Check( GetFlagPathID( action ) == null, "the flag stays on the removed path" );
				CaseList.Check( moveAfterFlag.Enabled == false, "Move after flag is enabled without the flag path" );
				CheckRows( driver, dialog, null, "the removal of the flag path" );

				// Enter has no flag to move the path after
				List<string> orderList = driver.DataManager.PathIDList.ToList();
				int nLogCount = driver.LogCount;
				driver.PressCanvasKey( Keys.Enter );
				CheckOrder( driver, orderList, "Enter without the flag path" );
				CaseList.Check( driver.LogCount > nLogCount, "Enter without the flag path showed no hint" );
				CaseList.Check( driver.CurrentCAMAction == action, "the removal of the flag path ended the action" );
			}
			finally {
				driver.ResetCAM();
				if( isRemoved == false ) {
					driver.DataManager.RemovePath( szFlagID );
				}
				RestoreOrder( driver, orderBeforeList );
			}
		}

		// TEST-13: the flag is on a path that is not machined, which the flag mark hides while the path order runs
		private static void CheckPropertyDisplay( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			Dictionary<string, bool> processBeforeMap = GetProcessMap( orderBeforeList );
			Dictionary<string, int> layerBeforeMap = GetLayerMap( orderBeforeList );
			string szFlagID = orderBeforeList[ 0 ];
			string[] selectedIDArray = { orderBeforeList[ 1 ], orderBeforeList[ 2 ] };
			object mainPathRenderer = Reflect.GetField<object>( driver.CAMEditor, "m_MainPathRenderer" );
			try {
				foreach( string szPathID in selectedIDArray ) {
					GetCraftData( szPathID ).ProcessPath = true;
					GetCraftData( szPathID ).TechLayer = 1;
				}
				GetCraftData( szFlagID ).ProcessPath = false;
				PathOrderDlg dialog = StartPathOrder( driver, selectedIDArray );
				PressButton( dialog, "m_btnNoProcess" );
				CheckPathDisplay( driver, selectedIDArray, NONE_PROCESS_COLOR_INDEX, ThemeColors.TEXT_DISABLED,
					"No process" );
				CaseList.Check( Reflect.GetField<bool>( mainPathRenderer, "m_IsPauseRefresh" ),
					"the main paths are not paused again after No process" );

				// "Process", then a layer
				PressButton( dialog, "m_btnProcess" );
				Reflect.GetField<ComboBox>( dialog, "m_cmbLayer" ).SelectedIndex = 2;
				MainWindowDriver.Wait( 100 );
				CaseList.Check( selectedIDArray.All( szPathID => GetCraftData( szPathID ).TechLayer == 3 ),
					"the layer was not written to the selected paths" );
				CheckPathDisplay( driver, selectedIDArray, 3, ThemeColors.TEXT, "Process and the layer" );
				CaseList.Check( Reflect.GetField<bool>( mainPathRenderer, "m_IsPauseRefresh" ),
					"the main paths are not paused again after the layer" );

				driver.CAMEditor.EndCurrentAction();
				MainWindowDriver.Wait( 100 );
				CaseList.Check( driver.GetTreeNode( szFlagID ).ForeColor == ThemeColors.TEXT_DISABLED,
					"after the end the tree does not show that the flag path is not machined" );
			}
			finally {
				driver.ResetCAM();
				RestoreProcess( processBeforeMap );
				RestoreLayer( layerBeforeMap );
				RestoreOrder( driver, orderBeforeList );
			}
		}

		// TEST-13
		private static void CheckProcessOptimize( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			Dictionary<string, bool> processBeforeMap = GetProcessMap( orderBeforeList );
			Dictionary<string, int> layerBeforeMap = GetLayerMap( orderBeforeList );
			string szPathID = orderBeforeList[ 1 ];
			try {
				GetCraftData( szPathID ).ProcessPath = true;
				GetCraftData( szPathID ).TechLayer = 1;
				int nOptimizeCount = CountOptimizeLogs( driver );
				PathOrderDlg dialog = StartPathOrder( driver, szPathID );
				PathOrderAction action = (PathOrderAction)driver.CurrentCAMAction;
				PressButton( dialog, "m_btnNoProcess" );
				CaseList.Check( CountOptimizeLogs( driver ) == nOptimizeCount, "No process was optimized at once" );
				CaseList.Check( action.IsOrderChanged == false, "No process counts as an order change" );
				PressButton( dialog, "m_btnComplete" );
				CaseList.Check( CountOptimizeLogs( driver ) == nOptimizeCount + 1,
					"a changed machining state alone was not optimized once at the end" );

				// a layer does not take part in the axes
				nOptimizeCount = CountOptimizeLogs( driver );
				dialog = StartPathOrder( driver, szPathID );
				Reflect.GetField<ComboBox>( dialog, "m_cmbLayer" ).SelectedIndex = 2;
				MainWindowDriver.Wait( 100 );
				CaseList.Check( GetCraftData( szPathID ).TechLayer == 3, "the layer was not written" );
				PressButton( dialog, "m_btnComplete" );
				CaseList.Check( CountOptimizeLogs( driver ) == nOptimizeCount, "a changed layer was optimized" );

				dialog = StartPathOrder( driver, szPathID );
				PressButton( dialog, "m_btnComplete" );
				CaseList.Check( CountOptimizeLogs( driver ) == nOptimizeCount, "a path order without change was "
					+ "optimized" );
			}
			finally {
				driver.ResetCAM();
				RestoreProcess( processBeforeMap );
				RestoreLayer( layerBeforeMap );
				RestoreOrder( driver, orderBeforeList );
			}
		}

		// TEST-10: the paths stay in the data, only the path list is empty for a while
		private static void CheckNoPath( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			try {
				driver.ResetCAM();
				driver.DataManager.SetSortedPathIDList( new List<string>() );
				MainWindowDriver.Wait( 100 );
				int nLogCount = driver.LogCount;
				PathOrderDlg dialog = StartPathOrder( driver );
				PathOrderAction action = (PathOrderAction)driver.CurrentCAMAction;
				CaseList.Check( GetList( dialog ).Rows.Count == 0, "the list has rows without a path" );
				CaseList.Check( GetFlagPathID( action ) == null, "the flag is set without a path" );
				List<string> enabledList = OPERATION_NAME_ARRAY
					.Where( szName => Reflect.GetField<Control>( dialog, szName ).Enabled ).ToList();
				CaseList.Check( enabledList.Count == 0, "enabled without a path: " + string.Join( ", ", enabledList ) );
				CaseList.Check( driver.LogCount == nLogCount, "the entry without a path showed a message" );
				PressButton( dialog, "m_btnComplete" );
				CaseList.Check( driver.CurrentCAMAction == null, "Complete did not end the path order without a path" );
			}
			finally {
				RestoreOrder( driver, orderBeforeList );
			}
			List<string> missingIDList = orderBeforeList
				.Where( szPathID => driver.ViewManager.TreeNodeMap.ContainsKey( szPathID ) == false
					|| driver.ViewManager.ViewObjectMap.ContainsKey( szPathID ) == false ).ToList();
			CaseList.Check( missingIDList.Count == 0, "the paths did not come back: " + string.Join( ", ",
				missingIDList ) );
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

		private static void RestoreLayer( Dictionary<string, int> layerMap )
		{
			foreach( KeyValuePair<string, int> layer in layerMap ) {
				GetCraftData( layer.Key ).TechLayer = layer.Value;
			}
		}

		private static void PressButton( PathOrderDlg dialog, string szName )
		{
			Reflect.GetField<ThemedButton>( dialog, szName ).PerformClick();
			MainWindowDriver.Wait( 100 );
		}

		// a click with the modifiers as the mouse handler of the list passes it to the selection rule
		private static void ClickListRow( ThemedDataGridView list, int nRowIndex, bool isCtrl, bool isShift )
		{
			Reflect.Invoke( list, "ClickRow", nRowIndex, isCtrl, isShift );
			MainWindowDriver.Wait( 100 );
		}

		// the list raises the drop of the dragged rows to the dialog
		private static void Drop( PathOrderDlg dialog, ThemedDataGridView list, int[] rowIndexArray, int nInsertIndex )
		{
			Reflect.Invoke( dialog, "OnPathListRowMoveRequested", list,
				new RowMoveRequestedEventArgs( rowIndexArray, nInsertIndex ) );
			MainWindowDriver.Wait( 100 );
		}

		// press on the row, move past the drag size and release, as the mouse handler of the list sees it
		private static void DragRow( ThemedDataGridView list, int nRowIndex, Point dropPoint )
		{
			Point pressPoint = GetRowCenter( list, nRowIndex );
			Reflect.Invoke( list, "OnMouseDown", new MouseEventArgs( MouseButtons.Left, 1, pressPoint.X,
				pressPoint.Y, 0 ) );
			Reflect.Invoke( list, "OnMouseMove", new MouseEventArgs( MouseButtons.Left, 0, dropPoint.X,
				dropPoint.Y, 0 ) );
			Reflect.Invoke( list, "OnMouseUp", new MouseEventArgs( MouseButtons.Left, 1, dropPoint.X,
				dropPoint.Y, 0 ) );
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

		// the canvas draws the paths in the color of the index, the tree writes them in the color
		private static void CheckPathDisplay( MainWindowDriver driver, string[] szPathIDArray, int nColorIndex,
			Color treeColor, string szStep )
		{
			Quantity_Color expectedColor = PathLayerColor.GetPathColor( nColorIndex );
			foreach( string szPathID in szPathIDArray ) {
				AIS_Shape pathAIS = driver.ViewManager.ViewObjectMap[ szPathID ].AISHandle as AIS_Shape;
				Quantity_Color canvasColor = new Quantity_Color();
				pathAIS.Color( ref canvasColor );
				CaseList.Check( canvasColor.IsEqual( expectedColor ), "after " + szStep + " the canvas draws "
					+ szPathID + " in " + canvasColor.Name() + ", expected " + expectedColor.Name() );
				Color nodeColor = driver.GetTreeNode( szPathID ).ForeColor;
				CaseList.Check( nodeColor == treeColor, "after " + szStep + " the tree writes " + szPathID + " in "
					+ nodeColor.Name + ", expected " + treeColor.Name );
			}
		}

		private static int CountOptimizeLogs( MainWindowDriver driver )
		{
			return driver.GetLogTexts().Count( szText => szText.Contains( OPTIMIZE_LOG_TEXT ) );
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
		private const string OPTIMIZE_LOG_TEXT = "已完成起點旋轉軸自動優化";

		// the color index of a path that is not machined
		private const int NONE_PROCESS_COLOR_INDEX = 0;
		private const int WM_KEYDOWN = 0x0100;
		private const int WM_LBUTTONDOWN = 0x0201;
		private const int WM_LBUTTONUP = 0x0202;
		private const int WM_LBUTTONDBLCLK = 0x0203;
		private const int MK_LBUTTON = 0x0001;

		// no sort method has this value
		private const int UNKNOWN_SORT_METHOD = 99;

		// the cylinder vertical item of the sort methods, and the cache field the cylinder sort reads
		private const int CYLINDER_VERTICAL_INDEX = 1;
		private const string CONTOUR_CACHE_FIELD = "m_ContourCache";

		// rows of a page and the first shown row of the scrolled list
		private const int SHOWN_ROW_COUNT = 3;
		private const int SCROLLED_ROW_INDEX = 3;

		private static readonly string[] OPERATION_NAME_ARRAY = { "m_cmbLayer", "m_btnProcess", "m_btnNoProcess",
			"m_btnMoveToTop", "m_btnMoveUp", "m_btnMoveDown", "m_btnSetFlag", "m_btnMoveAfterFlag", "m_btnApply" };

		[DllImport( "user32.dll" )]
		private static extern IntPtr SendMessage( IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam );
	}
}
