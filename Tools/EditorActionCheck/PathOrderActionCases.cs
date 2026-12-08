using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using CommonUI.Controls;
using CommonUI.Theme;
using MyCAM.Data;
using MyCAM.Editor;
using MyCAM.Editor.Dialog;
using MyCAM.PathCache;
using OCC.AIS;
using OCC.gp;
using OCC.Quantity;

namespace EditorActionCheck
{
	// AUTO-22189 TEST-9: the sort orders only the selected paths and puts them back as one block where the first of
	// them was; the other paths keep their order, the shortest path starts at the first selected path, and the
	// selection, the flag, the layers and the machining states stay. The sort needs two selected paths, and a sort
	// result that is not exactly the selected paths, such as no result or one without a path, keeps the order with a
	// hint. Each cylinder direction reaches the sort and orders the paths the way it names, clockwise round the axis
	// or from the top along it; switching the sort shows only its own inputs, the label naming its bandwidth, and
	// each cylinder sort keeps and sends its own bandwidth. The label reads as expected in zh-TW and in zh-CN.
	// AUTO-22189 TEST-10: the dialog list shows one row per path with its layer, machining state and flag, and its
	// selection follows the shared selection from the tree, the canvas and the list without raising events of its
	// own; the user's selection on the list goes to the shared selection. A rebuild keeps the anchor of Shift on its
	// path, also one Ctrl left unselected, and the first shown row of a long list, and shows a path a button moved
	// out of the shown rows, also while the anchor stays on an unselected path. The selection is not limited while the
	// path order runs, and the selection limit and the display pause are gone after the end. Without a path the list
	// is empty, every operation is disabled and Complete ends the path order.
	// AUTO-22189 TEST-11 (action part): a drop on the list moves the selected paths as one block, also a drag with the
	// mouse to the lower half of the row right above a selected row, whose insert index is that selected row; a path
	// set to No process stays so when dragged before the first path.
	// AUTO-22189 TEST-12: the manual buttons follow the enable table; "Set flag" and "Move after flag" move the flag
	// and the path, and the flag stays on its path through drops and sorts; once the flag path is removed nothing
	// moves after the flag; on the path right after the flag "Move after flag" keeps the order and moves the flag. On
	// the list a double click sets the flag and Enter moves after it, although the selection rule takes the mouse
	// press and the list has keys of its own; Esc during a drag ends only the drag. A path that is not machined shows
	// its color again in the tree once "Set flag" moves the flag off it, and the new flag keeps the flag style; the
	// editor is told of the path the flag left only on such a move, not when the flag is set again on its path, moved
	// by a reorder that rebuilds the tree, or the path order ends.
	// AUTO-22189 TEST-13: the tech layer and the machining state are written only to the selected paths whose value
	// differs, with one data event, and the action keeps running; the machining state counts as changed only when
	// it differs from the start. The tree and the canvas show the written paths at once, while the other paths stay
	// paused, and the tree shows the machining state of the flag path again after the end. A changed machining
	// state alone is optimized once at the end; a changed layer or no change is not. The tech layer and machining
	// buttons of the main window end the path order once, keeping its order, and write only the selected paths, or
	// only ask for a selection without one.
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
			caseList.Add( "path order sort: each cylinder direction orders the paths the way it names",
				() => CheckCylinderDirections( session ) );
			caseList.Add( "path order sort: each cylinder sort keeps its own bandwidth and shows its own inputs",
				() => CheckCylinderModeSwitch( session ) );
			caseList.Add( "path order sort: each cylinder sort labels its bandwidth in zh-TW and in zh-CN",
				() => CheckBandwidthLabels( session ) );
			caseList.Add( "path order list: rows and selection follow the tree, the canvas and the list",
				() => CheckListFollowsSelection( session ) );
			caseList.Add( "path order list: a drop moves the selected paths as one block",
				() => CheckDropMove( session ) );
			caseList.Add( "path order list: a path set to No process keeps it when dragged before the first path",
				() => CheckDropNoProcessPath( session ) );
			caseList.Add( "path order list: after a drop Shift selects from the anchor path on its new row",
				() => CheckAnchorAfterDrop( session ) );
			caseList.Add( "path order list: after a drop Shift selects from an unselected anchor path on its new row",
				() => CheckUnselectedAnchorAfterDrop( session ) );
			caseList.Add( "path order list: a rebuild keeps the first shown row of a long list",
				() => CheckRebuildKeepsScroll( session ) );
			caseList.Add( "path order list: a path a button moves out of the shown rows is scrolled into view",
				() => CheckMovedPathShown( session ) );
			caseList.Add( "path order list: a path moved out of the shown rows apart from its anchor is scrolled into "
				+ "view", () => CheckMovedPathShownApartFromAnchor( session ) );
			caseList.Add( "path order list: a path moved out of the shown rows apart from an anchor before it is "
				+ "scrolled into view", () => CheckMovedPathShownAfterAnchor( session ) );
			caseList.Add( "path order manual: the buttons follow the enable table, the flag stays on its path",
				() => CheckManualAndFlag( session ) );
			caseList.Add( "path order flag: Move after flag on the path right after the flag keeps the order, the flag "
				+ "follows", () => CheckMoveAfterFlagInPlace( session ) );
			caseList.Add( "path order flag: a path that is not machined gets its color back when the flag leaves it",
				() => CheckFlagLeavesNoProcessPath( session ) );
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
			caseList.Add( "path order: the layer and process buttons of the main window end it first, keep the order",
				() => CheckMainWindowOneShot( session ) );
			caseList.Add( "path order: the layer and process buttons of the main window without a selection only hint",
				() => CheckMainWindowOneShotWithoutSelection( session ) );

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

		// TEST-9: the test paths lie side by side along X, so around Z each has its own angle and along X its own
		// place; with the smallest bandwidth every path is a group of its own
		private static void CheckCylinderDirections( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			TestPathFactory.TestPathSet pathSet = session.RequirePathSet();
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			string[] selectedIDArray = { pathSet.ClosedIDList[ 0 ], pathSet.OpenIDList[ 0 ], pathSet.ClosedIDList[ 1 ],
				pathSet.OpenIDList[ 1 ] };
			try {
				PathOrderDlg dialog = StartPathOrder( driver, selectedIDArray );
				List<SortParams> sentList = new List<SortParams>();
				dialog.ApplyRequested += sortParams => sentList.Add( sortParams );

				// vertical around Z: both directions start at the same path and go round the other ways
				SelectCylinderSort( dialog, CYLINDER_VERTICAL_INDEX, AXIS_Z_INDEX );
				Reflect.GetField<NumericUpDown>( dialog, "m_numRotationBandwidth" ).Value = MIN_BANDWIDTH;
				List<string> clockwiseList = SortInDirection( driver, dialog, "m_cmbRotationDir", CLOCKWISE_INDEX,
					selectedIDArray, "clockwise" );
				CheckSent( sentList, 1, SortMethod.CylinderVertical, CylinderAxisType.Z, true, true, "clockwise" );
				List<string> counterclockwiseList = SortInDirection( driver, dialog, "m_cmbRotationDir",
					COUNTERCLOCKWISE_INDEX, selectedIDArray, "counterclockwise" );
				CheckSent( sentList, 2, SortMethod.CylinderVertical, CylinderAxisType.Z, true, false,
					"counterclockwise" );

				// all the paths lie at Z = 0, so the height leaves the start path open; whichever it is, both
				// directions start there and clockwise, seen from +Z down the axis, goes round by the falling angle
				// atan2( Y, X ) of the centers, counterclockwise by the rising one
				string szStartID = clockwiseList[ 0 ];
				CheckSortedAs( clockwiseList, GetRoundOrder( szStartID, selectedIDArray, true ), "clockwise" );
				CheckSortedAs( counterclockwiseList, GetRoundOrder( szStartID, selectedIDArray, false ),
					"counterclockwise" );

				// horizontal along X: the axis points up, so from the top is the highest X first, from the bottom
				// the lowest
				SelectCylinderSort( dialog, CYLINDER_HORIZONTAL_INDEX, AXIS_X_INDEX );
				Reflect.GetField<NumericUpDown>( dialog, "m_numExtrusionBandwidth" ).Value = MIN_BANDWIDTH;
				List<string> fromTopList = SortInDirection( driver, dialog, "m_cmbExtrusionDir", FROM_TOP_INDEX,
					selectedIDArray, "from the top" );
				CheckSent( sentList, 3, SortMethod.CylinderHorizontal, CylinderAxisType.X, true, false,
					"from the top" );
				List<string> fromBottomList = SortInDirection( driver, dialog, "m_cmbExtrusionDir", FROM_BOTTOM_INDEX,
					selectedIDArray, "from the bottom" );
				CheckSent( sentList, 4, SortMethod.CylinderHorizontal, CylinderAxisType.X, false, false,
					"from the bottom" );
				CheckSortedAs( fromTopList, selectedIDArray.OrderByDescending( szPathID => GetCenter( szPathID ).X() )
					.ToList(), "from the top" );
				CheckSortedAs( fromBottomList, selectedIDArray.OrderBy( szPathID => GetCenter( szPathID ).X() )
					.ToList(), "from the bottom" );
			}
			finally {
				RestoreOrder( driver, orderBeforeList );
			}
		}

		// TEST-9: the vertical sort groups by an angle, the horizontal one by a spacing; switching the sort shows the
		// inputs of the chosen one under its own label, which keep what was typed and go to the action
		private static void CheckCylinderModeSwitch( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			try {
				PathOrderDlg dialog = StartPathOrder( driver, orderBeforeList[ 0 ], orderBeforeList[ 2 ] );
				List<SortParams> sentList = new List<SortParams>();
				dialog.ApplyRequested += sortParams => sentList.Add( sortParams );
				NumericUpDown rotationBandwidth = Reflect.GetField<NumericUpDown>( dialog, "m_numRotationBandwidth" );
				NumericUpDown extrusionBandwidth = Reflect.GetField<NumericUpDown>( dialog, "m_numExtrusionBandwidth" );
				SelectSortMethod( dialog, CYLINDER_VERTICAL_INDEX, "the vertical sort" );
				rotationBandwidth.Value = ROTATION_BANDWIDTH;
				SelectSortMethod( dialog, CYLINDER_HORIZONTAL_INDEX, "the horizontal sort" );
				extrusionBandwidth.Value = EXTRUSION_BANDWIDTH;

				// back and forth, each sort sends its own bandwidth
				SelectSortMethod( dialog, CYLINDER_VERTICAL_INDEX, "back to the vertical sort" );
				CaseList.Check( rotationBandwidth.Value == ROTATION_BANDWIDTH,
					"the vertical sort lost its angle: " + rotationBandwidth.Value );
				PressButton( dialog, "m_btnApply" );
				CaseList.Check( sentList.Count == 1 && sentList[ 0 ].Method == SortMethod.CylinderVertical
					&& sentList[ 0 ].RotationBandwidth_deg == (double)ROTATION_BANDWIDTH,
					"the vertical sort did not send its angle" );
				SelectSortMethod( dialog, CYLINDER_HORIZONTAL_INDEX, "back to the horizontal sort" );
				CaseList.Check( extrusionBandwidth.Value == EXTRUSION_BANDWIDTH,
					"the horizontal sort lost its spacing: " + extrusionBandwidth.Value );
				PressButton( dialog, "m_btnApply" );
				CaseList.Check( sentList.Count == 2 && sentList[ 1 ].Method == SortMethod.CylinderHorizontal
					&& sentList[ 1 ].ExtrusionBandwidth_mm == (double)EXTRUSION_BANDWIDTH,
					"the horizontal sort did not send its spacing" );
				SelectSortMethod( dialog, SHORTEST_PATH_INDEX, "the shortest path" );
			}
			finally {
				RestoreOrder( driver, orderBeforeList );
			}
		}

		// TEST-9: the shown label names the bandwidth of the chosen sort in each acceptance language; the language is
		// set in this process only, apart from the one saved in the settings, and each language gets a dialog of its
		// own
		private static void CheckBandwidthLabels( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			PropertyInfo languageProperty = CheckRunner.GetUILanguageProperty();
			object languageBefore = languageProperty.GetValue( null );
			try {
				foreach( string[] labelTextArray in BANDWIDTH_LABEL_TEXT_ARRAY ) {
					string szLanguage = labelTextArray[ 0 ];
					languageProperty.SetValue( null, szLanguage );
					CaseList.Check( (string)languageProperty.GetValue( null ) == szLanguage,
						"the UI language cannot be set to " + szLanguage );
					PathOrderDlg dialog = StartPathOrder( driver, orderBeforeList[ 0 ], orderBeforeList[ 2 ] );
					SelectSortMethod( dialog, CYLINDER_VERTICAL_INDEX, "the vertical sort in " + szLanguage );
					CheckLabelText( dialog, "m_lblRotationBandwidth", labelTextArray[ 1 ],
						"the vertical sort in " + szLanguage );
					SelectSortMethod( dialog, CYLINDER_HORIZONTAL_INDEX, "the horizontal sort in " + szLanguage );
					CheckLabelText( dialog, "m_lblExtrusionBandwidth", labelTextArray[ 2 ],
						"the horizontal sort in " + szLanguage );
					SelectSortMethod( dialog, SHORTEST_PATH_INDEX, "the shortest path in " + szLanguage );
					driver.ResetCAM();
				}
			}
			finally {
				// the language comes back also when the reset throws, whose error still fails the case
				try {
					driver.ResetCAM();
				}
				finally {
					languageProperty.SetValue( null, languageBefore );
				}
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

		// TEST-11 (action part): the example "4 set to No process, then dragged before 1", 4 being the path on the
		// fourth row at the start
		private static void CheckDropNoProcessPath( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			Dictionary<string, bool> processBeforeMap = GetProcessMap( orderBeforeList );
			string szMovedID = orderBeforeList[ 3 ];
			try {
				GetCraftData( szMovedID ).ProcessPath = true;
				PathOrderDlg dialog = StartPathOrder( driver, szMovedID );
				PathOrderAction action = (PathOrderAction)driver.CurrentCAMAction;
				PressToolButton( dialog, "m_tsbNoProcess" );
				CaseList.Check( GetCraftData( szMovedID ).ProcessPath == false, "No process was not written" );
				Dictionary<string, bool> processMap = GetProcessMap( orderBeforeList );

				// the mouse drags the fourth row to the upper half of the first
				ThemedDataGridView list = GetList( dialog );
				Rectangle firstBounds = list.GetRowDisplayRectangle( 0, false );
				Point upperPoint = new Point( firstBounds.Left + firstBounds.Width / 2, firstBounds.Top + 3 );
				DragRow( list, 3, upperPoint );
				List<string> expectedIDList = new List<string> { szMovedID };
				expectedIDList.AddRange( orderBeforeList.Where( szPathID => szPathID != szMovedID ) );
				string szStep = "the drag of the path set to No process";
				CheckOrder( driver, expectedIDList, szStep );
				CaseList.Check( GetCraftData( szMovedID ).ProcessPath == false,
					"after " + szStep + " the path is machined again" );
				CaseList.Check( GetProcessMap( orderBeforeList ).SequenceEqual( processMap ),
					szStep + " changed a machining state" );
				CheckRows( driver, dialog, GetFlagPathID( action ), szStep );
				CheckListSelection( driver, list, new[] { szMovedID }, szStep );
			}
			finally {
				driver.ResetCAM();
				RestoreProcess( processBeforeMap );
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

		// TEST-10: P4, then P2 with Ctrl twice, which leaves P2 the anchor without selecting it; P4 dropped before P1
		private static void CheckUnselectedAnchorAfterDrop( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			try {
				PathOrderDlg dialog = StartPathOrder( driver );
				ThemedDataGridView list = GetList( dialog );
				ClickListRow( list, 3, false, false );
				ClickListRow( list, 1, true, false );
				ClickListRow( list, 1, true, false );
				CheckListSelection( driver, list, new[] { orderBeforeList[ 3 ] }, "Ctrl on P2 twice" );
				Drop( dialog, list, new[] { 3 }, 0 );
				List<string> expectedIDList = new List<string> { orderBeforeList[ 3 ] };
				expectedIDList.AddRange( orderBeforeList.Take( 3 ) );
				expectedIDList.AddRange( orderBeforeList.Skip( 4 ) );
				CheckOrder( driver, expectedIDList, "the drop" );
				CaseList.Check( list.GetAnchorRowIndex() == 2,
					"after the drop the anchor is row " + list.GetAnchorRowIndex() + " instead of the row of P2" );

				// Shift on P5 takes the range from P2 in the new order
				ClickListRow( list, 4, false, true );
				string[] rangeIDArray = { orderBeforeList[ 1 ], orderBeforeList[ 2 ], orderBeforeList[ 4 ] };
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
				PressOtherLayer( dialog, szSelectedID );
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

		// TEST-10: the rebuilt rows make the first row the current cell before the list scrolls back, so a path moved
		// to the first row is already on the current cell while that row is out of view
		private static void CheckMovedPathShown( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			try {
				PathOrderDlg dialog = StartPathOrder( driver, orderBeforeList[ SCROLLED_ROW_INDEX + 1 ] );
				ThemedDataGridView list = GetList( dialog );
				list.Height = list.ColumnHeadersHeight + list.Rows[ 0 ].Height * SHOWN_ROW_COUNT;
				ScrollList( list, SCROLLED_ROW_INDEX );
				PressButton( dialog, "m_btnMoveToTop" );
				CheckRowShown( list, 0, "a move to the top" );

				// a move down past the last shown row
				ScrollList( list, 0 );
				driver.SelectPaths( driver.DataManager.PathIDList[ SHOWN_ROW_COUNT - 1 ] );
				PressButton( dialog, "m_btnMoveDown" );
				CheckRowShown( list, SHOWN_ROW_COUNT, "a move down past the last shown row" );

				// a move up past the first shown row
				ScrollList( list, SCROLLED_ROW_INDEX );
				driver.SelectPaths( driver.DataManager.PathIDList[ SCROLLED_ROW_INDEX ] );
				PressButton( dialog, "m_btnMoveUp" );
				CheckRowShown( list, SCROLLED_ROW_INDEX - 1, "a move up past the first shown row" );
			}
			finally {
				RestoreOrder( driver, orderBeforeList );
			}
		}

		// TEST-10: the anchor stays on an unselected path whose row a move to the top leaves where it was, so the
		// current row does not move while the selected path leaves the shown rows
		private static void CheckMovedPathShownApartFromAnchor( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			Dictionary<string, int> layerBeforeMap = GetLayerMap( orderBeforeList );
			int nSelectedIndex = SCROLLED_ROW_INDEX;
			int nAnchorIndex = SCROLLED_ROW_INDEX + SHOWN_ROW_COUNT - 1;
			try {
				PathOrderDlg dialog = StartPathOrder( driver );
				ThemedDataGridView list = GetList( dialog );
				list.Height = list.ColumnHeadersHeight + list.Rows[ 0 ].Height * SHOWN_ROW_COUNT;
				ScrollList( list, SCROLLED_ROW_INDEX );
				ClickListRow( list, nSelectedIndex, false, false );
				ClickListRow( list, nAnchorIndex, true, false );
				ClickListRow( list, nAnchorIndex, true, false );
				CheckListSelection( driver, list, new[] { orderBeforeList[ nSelectedIndex ] },
					"Ctrl on the anchor twice" );

				// a layer keeps the selection and the anchor, and so the shown rows, also with both out of view
				ScrollList( list, 0 );
				PressOtherLayer( dialog, orderBeforeList[ nSelectedIndex ] );
				CaseList.Check( list.FirstDisplayedScrollingRowIndex == 0,
					"a layer scrolled the list to row " + list.FirstDisplayedScrollingRowIndex );

				// the selected path goes to the first row, out of the shown rows
				ScrollList( list, SCROLLED_ROW_INDEX );
				PressButton( dialog, "m_btnMoveToTop" );
				CheckRowShown( list, 0, "a move to the top apart from the anchor" );
				CaseList.Check( list.GetAnchorRowIndex() == nAnchorIndex, "after the move to the top the anchor is row "
					+ list.GetAnchorRowIndex() + " instead of " + nAnchorIndex );

				// Shift on the row above the anchor takes the range from the anchor path
				ClickListRow( list, nAnchorIndex - 1, false, true );
				string[] rangeIDArray = { orderBeforeList[ nAnchorIndex - 1 ], orderBeforeList[ nAnchorIndex ] };
				CheckListSelection( driver, list, rangeIDArray, "Shift after the move to the top" );
			}
			finally {
				driver.ResetCAM();
				RestoreLayer( layerBeforeMap );
				RestoreOrder( driver, orderBeforeList );
			}
		}

		// TEST-10: the anchor stays on an unselected path before the selected one, so a move to the top moves the
		// anchor row one row down while it stays in view; the selected path that leaves the shown rows is shown first
		private static void CheckMovedPathShownAfterAnchor( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			int nSelectedIndex = SCROLLED_ROW_INDEX + SHOWN_ROW_COUNT - 1;
			int nAnchorIndex = SCROLLED_ROW_INDEX;
			try {
				PathOrderDlg dialog = StartPathOrder( driver );
				ThemedDataGridView list = GetList( dialog );
				list.Height = list.ColumnHeadersHeight + list.Rows[ 0 ].Height * SHOWN_ROW_COUNT;
				ScrollList( list, SCROLLED_ROW_INDEX );
				ClickListRow( list, nSelectedIndex, false, false );
				ClickListRow( list, nAnchorIndex, true, false );
				ClickListRow( list, nAnchorIndex, true, false );
				CheckListSelection( driver, list, new[] { orderBeforeList[ nSelectedIndex ] },
					"Ctrl on the anchor before the selected path twice" );

				// the selected path goes to the first row, and the anchor path one row down
				PressButton( dialog, "m_btnMoveToTop" );
				CheckRowShown( list, 0, "a move to the top after the anchor" );
				CaseList.Check( list.GetAnchorRowIndex() == nAnchorIndex + 1, "after the move to the top the anchor is "
					+ "row " + list.GetAnchorRowIndex() + " instead of " + ( nAnchorIndex + 1 ) );

				// Shift on the row below the anchor takes the range from the anchor path
				ClickListRow( list, nAnchorIndex + 2, false, true );
				string[] rangeIDArray = { orderBeforeList[ nAnchorIndex ], orderBeforeList[ nAnchorIndex + 1 ] };
				CheckListSelection( driver, list, rangeIDArray, "Shift after the move to the top after the anchor" );
			}
			finally {
				driver.ResetCAM();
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

		// TEST-12: the example "flag on 2, Move after flag on 3", 3 being already right after the flag
		private static void CheckMoveAfterFlagInPlace( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			string szFlagID = orderBeforeList[ 1 ];
			string szMovedID = orderBeforeList[ 2 ];
			try {
				PathOrderDlg dialog = StartPathOrder( driver, szFlagID );
				PathOrderAction action = (PathOrderAction)driver.CurrentCAMAction;
				PressButton( dialog, "m_btnSetFlag" );
				CheckFlag( driver, dialog, action, szFlagID, "Set flag on the second path" );
				driver.SelectPaths( szMovedID );
				int nLogCount = driver.LogCount;
				PressButton( dialog, "m_btnMoveAfterFlag" );
				string szStep = "Move after flag on the path right after the flag";
				CheckOrder( driver, orderBeforeList, szStep );
				CheckFlag( driver, dialog, action, szMovedID, szStep );
				CheckListSelection( driver, GetList( dialog ), new[] { szMovedID }, szStep );
				CaseList.Check( driver.LogCount == nLogCount, szStep + " showed a message" );
				CaseList.Check( action.IsOrderChanged == false, szStep + " counts as an order change" );
			}
			finally {
				RestoreOrder( driver, orderBeforeList );
			}
		}

		// TEST-12: the flag moved by "Set flag" off a path that is not machined, without a reorder that rebuilds the
		// tree; the old flag path is compared with another path set to No process, which the editor colored, and the
		// data events tell only the path the flag left
		private static void CheckFlagLeavesNoProcessPath( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			Dictionary<string, bool> processBeforeMap = GetProcessMap( orderBeforeList );
			string szOldFlagID = orderBeforeList[ 1 ];
			string szOtherNoProcessID = orderBeforeList[ 2 ];
			string szNewFlagID = orderBeforeList[ 3 ];
			string szProcessID = orderBeforeList[ 4 ];
			try {
				foreach( string szPathID in new[] { szOldFlagID, szOtherNoProcessID, szNewFlagID, szProcessID } ) {
					GetCraftData( szPathID ).ProcessPath = true;
				}
				PathOrderDlg dialog = StartPathOrder( driver, szOldFlagID, szOtherNoProcessID );
				PathOrderAction action = (PathOrderAction)driver.CurrentCAMAction;
				string szStartFlagID = GetFlagPathID( action );
				PressToolButton( dialog, "m_tsbNoProcess" );

				// each move of the flag tells the editor only the path the flag left; setting it again on its path
				// tells nothing
				List<List<string>> eventList = new List<List<string>>();
				action.PathDataChanged += pathIDList => eventList.Add( pathIDList.ToList() );
				driver.SelectPaths( szOldFlagID );
				PressButton( dialog, "m_btnSetFlag" );
				CheckFlag( driver, dialog, action, szOldFlagID, "Set flag on a path that is not machined" );
				CheckEvents( eventList, 1, new[] { szStartFlagID }, "Set flag off the first path" );
				PressButton( dialog, "m_btnSetFlag" );
				CaseList.Check( eventList.Count == 1, "Set flag again on the flag path raised a data event" );
				driver.SelectPaths( szNewFlagID );
				PressButton( dialog, "m_btnSetFlag" );
				string szStep = "Set flag on another path";
				CheckOrder( driver, orderBeforeList, szStep );
				CheckFlag( driver, dialog, action, szNewFlagID, szStep );
				CheckEvents( eventList, 2, new[] { szOldFlagID }, szStep );
				CaseList.Check( driver.GetTreeNode( szNewFlagID ).ForeColor == ThemeColors.ERROR,
					"after " + szStep + " the new flag path lost the color of the flag" );

				// the old flag path is written like the other path that is not machined, unlike a machined one
				TreeNode oldFlagNode = driver.GetTreeNode( szOldFlagID );
				Color expectedColor = driver.GetTreeNode( szOtherNoProcessID ).ForeColor;
				CaseList.Check( expectedColor != driver.GetTreeNode( szProcessID ).ForeColor,
					"the tree writes a path that is not machined like a machined one" );
				CaseList.Check( oldFlagNode.Text.EndsWith( FLAG_MARK ) == false,
					"after " + szStep + " the old flag path keeps the flag mark" );
				CaseList.Check( oldFlagNode.ForeColor == expectedColor, "after " + szStep + " the tree writes the old "
					+ "flag path in " + oldFlagNode.ForeColor.Name + ", expected " + expectedColor.Name );

				// a reorder rebuilds the tree, which colors every path, and the end leaves the colors to the editor
				string szMovedID = orderBeforeList[ 6 ];
				driver.SelectPaths( szMovedID );
				PressButton( dialog, "m_btnMoveAfterFlag" );
				szStep = "Move after flag";
				CaseList.Check( driver.DataManager.PathIndexOf( szMovedID )
					== driver.DataManager.PathIndexOf( szNewFlagID ) + 1, szStep + " did not move the path" );
				CheckFlag( driver, dialog, action, szMovedID, szStep );
				CaseList.Check( eventList.Count == 2, szStep + " that rebuilds the tree raised a data event" );
				driver.CAMEditor.EndCurrentAction();
				MainWindowDriver.Wait( 100 );
				CaseList.Check( eventList.Count == 2, "the end raised a data event" );
			}
			finally {
				driver.ResetCAM();
				RestoreProcess( processBeforeMap );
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
				// a layer is written to the selected paths only
				PressToolButton( dialog, "m_tsbLayer3" );
				CaseList.Check( selectedIDArray.All( szPathID => GetCraftData( szPathID ).TechLayer == 3 ),
					"the layer was not written to the selected paths" );
				CaseList.Check( otherIDList.All( szPathID => GetCraftData( szPathID ).TechLayer
					== layerMap[ szPathID ] ), "the layer was written to a path that is not selected" );
				CaseList.Check( GetProcessMap( orderBeforeList ).SequenceEqual( processMap ),
					"writing the layer changed a machining state" );
				CheckEvents( eventList, 1, selectedIDArray, "the layer" );
				CheckRows( driver, dialog, GetFlagPathID( action ), "the layer" );
				CaseList.Check( action.IsProcessChanged == false, "the layer counts as a machining change" );

				// "No process" is written once; writing the same state again writes nothing
				PressToolButton( dialog, "m_tsbNoProcess" );
				CaseList.Check( selectedIDArray.All( szPathID => GetCraftData( szPathID ).ProcessPath == false ),
					"No process was not written to the selected paths" );
				CaseList.Check( otherIDList.All( szPathID => GetCraftData( szPathID ).ProcessPath
					== processMap[ szPathID ] ), "No process was written to a path that is not selected" );
				CaseList.Check( selectedIDArray.All( szPathID => GetCraftData( szPathID ).TechLayer == 3 ),
					"No process changed the layer" );
				CheckEvents( eventList, 2, selectedIDArray, "No process" );
				CheckRows( driver, dialog, GetFlagPathID( action ), "No process" );
				PressToolButton( dialog, "m_tsbNoProcess" );
				CaseList.Check( eventList.Count == 2, "No process again raised a data event" );
				CaseList.Check( action.IsProcessChanged, "No process does not count as a machining change" );
				CaseList.Check( action.IsOrderChanged == false, "No process counts as an order change" );

				// back to the start state is no change
				PressToolButton( dialog, "m_tsbProcess" );
				CheckEvents( eventList, 3, selectedIDArray, "Process" );
				CaseList.Check( action.IsProcessChanged == false, "the start state counts as a machining change" );
				CaseList.Check( driver.CurrentCAMAction == action, "writing a property ended the action" );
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
				PressToolButton( dialog, "m_tsbNoProcess" );
				CheckPathDisplay( driver, selectedIDArray, NONE_PROCESS_COLOR_INDEX, ThemeColors.TEXT_DISABLED,
					"No process" );
				CaseList.Check( Reflect.GetField<bool>( mainPathRenderer, "m_IsPauseRefresh" ),
					"the main paths are not paused again after No process" );

				// "Process", then a layer
				PressToolButton( dialog, "m_tsbProcess" );
				PressToolButton( dialog, "m_tsbLayer3" );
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
				PressToolButton( dialog, "m_tsbNoProcess" );
				CaseList.Check( CountOptimizeLogs( driver ) == nOptimizeCount, "No process was optimized at once" );
				CaseList.Check( action.IsOrderChanged == false, "No process counts as an order change" );
				PressButton( dialog, "m_btnComplete" );
				CaseList.Check( CountOptimizeLogs( driver ) == nOptimizeCount + 1,
					"a changed machining state alone was not optimized once at the end" );

				// a layer does not take part in the axes
				nOptimizeCount = CountOptimizeLogs( driver );
				dialog = StartPathOrder( driver, szPathID );
				PressToolButton( dialog, "m_tsbLayer3" );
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

		// TEST-13: the tech layer and the machining buttons of the main window are one shots, not path properties of
		// the path order
		private static void CheckMainWindowOneShot( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			Dictionary<string, bool> processBeforeMap = GetProcessMap( orderBeforeList );
			Dictionary<string, int> layerBeforeMap = GetLayerMap( orderBeforeList );
			string[] selectedIDArray = { orderBeforeList[ 1 ], orderBeforeList[ 4 ] };
			List<string> otherIDList = orderBeforeList.Except( selectedIDArray ).ToList();
			try {
				foreach( string szPathID in selectedIDArray ) {
					GetCraftData( szPathID ).ProcessPath = true;
					GetCraftData( szPathID ).TechLayer = 1;
				}
				Dictionary<string, bool> processMap = GetProcessMap( orderBeforeList );
				Dictionary<string, int> layerMap = GetLayerMap( orderBeforeList );

				// a tech layer
				RunOneShotInPathOrder( driver, selectedIDArray, "m_tsbLayer3" );
				CaseList.Check( selectedIDArray.All( szPathID => GetCraftData( szPathID ).TechLayer == 3 ),
					"m_tsbLayer3 did not write the layer to the selected paths" );
				CaseList.Check( otherIDList.All( szPathID => GetCraftData( szPathID ).TechLayer
					== layerMap[ szPathID ] ), "m_tsbLayer3 wrote the layer to a path that is not selected" );
				CaseList.Check( GetProcessMap( orderBeforeList ).SequenceEqual( processMap ),
					"m_tsbLayer3 changed a machining state" );

				// "No process", then "Process"
				foreach( bool isProcess in new[] { false, true } ) {
					string szItemName = isProcess ? "m_tsbNeedProcess" : "m_tsbLayerNone";
					RunOneShotInPathOrder( driver, selectedIDArray, szItemName );
					CaseList.Check( selectedIDArray.All( szPathID => GetCraftData( szPathID ).ProcessPath
						== isProcess ), szItemName + " did not write the machining state to the selected paths" );
					CaseList.Check( otherIDList.All( szPathID => GetCraftData( szPathID ).ProcessPath
						== processMap[ szPathID ] ), szItemName + " wrote the machining state to a path that is not "
						+ "selected" );
				}
			}
			finally {
				driver.ResetCAM();
				RestoreProcess( processBeforeMap );
				RestoreLayer( layerBeforeMap );
				RestoreOrder( driver, orderBeforeList );
			}
		}

		// TEST-13: without a selection the button ends the path order all the same, then only asks for a selection
		private static void CheckMainWindowOneShotWithoutSelection( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			Dictionary<string, bool> processBeforeMap = GetProcessMap( orderBeforeList );
			Dictionary<string, int> layerBeforeMap = GetLayerMap( orderBeforeList );
			try {
				foreach( string szItemName in new[] { "m_tsbLayer3", "m_tsbLayerNone", "m_tsbNeedProcess" } ) {
					StartPathOrder( driver );
					EndCounter endCounter = CountEnds( driver.CurrentCAMAction );
					int nLogCount = driver.LogCount;
					driver.Click( szItemName );
					CaseList.Check( endCounter.Count == 1 && driver.CurrentCAMAction == null, szItemName + " without "
						+ "a selection left the path order running or ended it " + endCounter.Count + " times" );
					string szLastText = driver.GetLogTexts().LastOrDefault() ?? string.Empty;

					// a message starts with its time
					bool isAsked = driver.LogCount > nLogCount && szLastText.EndsWith( SELECT_FIRST_HINT_TEXT );
					CaseList.Check( isAsked, szItemName + " without a selection did not ask for one; the last message "
						+ "is " + szLastText );
					CheckOrder( driver, orderBeforeList, szItemName + " without a selection" );
					CaseList.Check( GetProcessMap( orderBeforeList ).SequenceEqual( processBeforeMap )
						&& GetLayerMap( orderBeforeList ).SequenceEqual( layerBeforeMap ),
						szItemName + " without a selection wrote a path" );
				}
			}
			finally {
				driver.ResetCAM();
				RestoreProcess( processBeforeMap );
				RestoreLayer( layerBeforeMap );
				RestoreOrder( driver, orderBeforeList );
			}
		}

		// the path order moves the first of the paths down once; then the paths are selected and the button of the
		// main window pressed, which ends the path order once and keeps the moved order
		private static void RunOneShotInPathOrder( MainWindowDriver driver, string[] selectedIDArray,
			string szItemName )
		{
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			PathOrderDlg dialog = StartPathOrder( driver, selectedIDArray[ 0 ] );
			PressButton( dialog, "m_btnMoveDown" );
			List<string> movedIDList = driver.DataManager.PathIDList.ToList();
			CaseList.Check( movedIDList.SequenceEqual( orderBeforeList ) == false, "Move down did not move the path" );
			driver.SelectPaths( selectedIDArray );
			EndCounter endCounter = CountEnds( driver.CurrentCAMAction );
			driver.Click( szItemName );
			CaseList.Check( endCounter.Count == 1 && driver.CurrentCAMAction == null,
				szItemName + " left the path order running or ended it " + endCounter.Count + " times" );
			CheckOrder( driver, movedIDList, szItemName + " after a move" );
		}

		private static EndCounter CountEnds( IEditorAction action )
		{
			CaseList.Check( action is PathOrderAction, "the path order is not running" );
			EndCounter counter = new EndCounter();
			action.EndAction += endedAction => counter.Count++;
			return counter;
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

		// a button of the tool bar of the tech layers and the machining state
		private static void PressToolButton( PathOrderDlg dialog, string szName )
		{
			Reflect.GetField<ToolStripButton>( dialog, szName ).PerformClick();
			MainWindowDriver.Wait( 100 );
		}

		// a layer other than the one of the path, so that the layer is written
		private static void PressOtherLayer( PathOrderDlg dialog, string szPathID )
		{
			int nTechLayer = GetCraftData( szPathID ).TechLayer == 1 ? 2 : 1;
			PressToolButton( dialog, "m_tsbLayer" + nTechLayer );
		}

		private static void SelectCylinderSort( PathOrderDlg dialog, int nMethodIndex, int nAxisIndex )
		{
			Reflect.GetField<ComboBox>( dialog, "m_cmbSortMethod" ).SelectedIndex = nMethodIndex;
			Reflect.GetField<ComboBox>( dialog, "m_cmbCylinderAxis" ).SelectedIndex = nAxisIndex;
			MainWindowDriver.Wait( 100 );
		}

		// choose the sort; only the inputs of the chosen sort are shown: the start hint of the shortest path, the
		// angle and the rotation direction of the vertical sort, the spacing and the extrusion direction of the
		// horizontal one
		private static void SelectSortMethod( PathOrderDlg dialog, int nMethodIndex, string szStep )
		{
			Reflect.GetField<ComboBox>( dialog, "m_cmbSortMethod" ).SelectedIndex = nMethodIndex;
			MainWindowDriver.Wait( 100 );
			bool isVertical = nMethodIndex == CYLINDER_VERTICAL_INDEX;
			bool isHorizontal = nMethodIndex == CYLINDER_HORIZONTAL_INDEX;
			Dictionary<string, bool> expectedMap = new Dictionary<string, bool> {
				{ "m_lblStartPath", isVertical == false && isHorizontal == false },
				{ "m_cmbCylinderAxis", isVertical || isHorizontal },
				{ "m_lblRotationDir", isVertical }, { "m_cmbRotationDir", isVertical },
				{ "m_lblRotationBandwidth", isVertical }, { "m_numRotationBandwidth", isVertical },
				{ "m_lblRotationUnit", isVertical },
				{ "m_lblExtrusionDir", isHorizontal }, { "m_cmbExtrusionDir", isHorizontal },
				{ "m_lblExtrusionBandwidth", isHorizontal }, { "m_numExtrusionBandwidth", isHorizontal },
				{ "m_lblExtrusionUnit", isHorizontal } };
			List<string> wrongList = expectedMap
				.Where( expected => Reflect.GetField<Control>( dialog, expected.Key ).Visible != expected.Value )
				.Select( expected => expected.Key + ( expected.Value ? " hidden" : " shown" ) ).ToList();
			CaseList.Check( wrongList.Count == 0, "with " + szStep + ": " + string.Join( ", ", wrongList ) );
		}

		// the shown label of the chosen sort tells what its bandwidth is
		private static void CheckLabelText( PathOrderDlg dialog, string szLabelName, string szExpectedText,
			string szStep )
		{
			string szText = Reflect.GetField<Label>( dialog, szLabelName ).Text;
			CaseList.Check( szText == szExpectedText, "with " + szStep + " " + szLabelName + " reads \"" + szText
				+ "\", expected \"" + szExpectedText + "\"" );
		}

		// the center the cylinder sorts place the path by
		private static gp_Pnt GetCenter( string szPathID )
		{
			CaseList.Check( DataGettingHelper.GetPathCacheByID( szPathID, out IPathCache pathCache ),
				"no path cache of " + szPathID );
			return pathCache.ComputeRefCenterDir.Location();
		}

		// the paths in turn round the Z axis from the start path, seen from +Z: clockwise by the falling angle of the
		// centers, counterclockwise by the rising one
		private static List<string> GetRoundOrder( string szStartID, string[] pathIDArray, bool isClockwise )
		{
			double dStartAngle = GetAngleAroundZ( szStartID );
			return pathIDArray.OrderBy( szPathID => GetTurn( dStartAngle, GetAngleAroundZ( szPathID ), isClockwise ) )
				.ToList();
		}

		// the angle from +X toward +Y, as the right hand turns round +Z
		private static double GetAngleAroundZ( string szPathID )
		{
			gp_Pnt center = GetCenter( szPathID );
			return Math.Atan2( center.Y(), center.X() );
		}

		// the turn from the start angle to the angle in the direction, in [0, 2PI)
		private static double GetTurn( double dStartAngle, double dAngle, bool isClockwise )
		{
			double dTurn = isClockwise ? dStartAngle - dAngle : dAngle - dStartAngle;
			return ( dTurn % FULL_TURN + FULL_TURN ) % FULL_TURN;
		}

		private static void CheckSortedAs( List<string> sortedIDList, List<string> expectedIDList, string szStep )
		{
			CaseList.Check( sortedIDList.SequenceEqual( expectedIDList ), "the sort " + szStep + " gave ["
				+ string.Join( ", ", sortedIDList ) + "], expected [" + string.Join( ", ", expectedIDList ) + "]" );
		}

		// choose the direction and sort; returns the selected paths in their new order
		private static List<string> SortInDirection( MainWindowDriver driver, PathOrderDlg dialog, string szDirName,
			int nDirIndex, string[] selectedIDArray, string szStep )
		{
			Reflect.GetField<ComboBox>( dialog, szDirName ).SelectedIndex = nDirIndex;
			int nLogCount = driver.LogCount;
			PressButton( dialog, "m_btnApply" );
			CaseList.Check( driver.LogCount == nLogCount, "the sort " + szStep + " showed a message" );
			return driver.DataManager.PathIDList.Where( selectedIDArray.Contains ).ToList();
		}

		// the parameters the dialog sent for the sort just pressed
		private static void CheckSent( List<SortParams> sentList, int nSortCount, SortMethod method,
			CylinderAxisType axisType, bool isExtrusionDescending, bool isRotationDescending, string szStep )
		{
			CaseList.Check( sentList.Count == nSortCount, "the sort " + szStep + " was sent " + sentList.Count
				+ " times in all, expected " + nSortCount );
			SortParams sortParams = sentList.Last();
			bool isRight = sortParams.Method == method && sortParams.CylinderAxis == axisType
				&& sortParams.IsExtrusionDescending == isExtrusionDescending
				&& sortParams.IsRotationDescending == isRotationDescending;
			CaseList.Check( isRight, "the sort " + szStep + " sent " + sortParams.Method + ", axis "
				+ sortParams.CylinderAxis + ", extrusion descending " + sortParams.IsExtrusionDescending
				+ ", rotation descending " + sortParams.IsRotationDescending );
		}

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

		private static void ScrollList( ThemedDataGridView list, int nFirstShownIndex )
		{
			list.FirstDisplayedScrollingRowIndex = nFirstShownIndex;
			MainWindowDriver.Wait( 100 );
			CaseList.Check( list.FirstDisplayedScrollingRowIndex == nFirstShownIndex,
				"the list cannot be scrolled to row " + nFirstShownIndex );
		}

		// the whole row is in view, as the arrow keys show the current row
		private static void CheckRowShown( ThemedDataGridView list, int nRowIndex, string szStep )
		{
			int nFirstShownIndex = list.FirstDisplayedScrollingRowIndex;
			int nShownCount = list.DisplayedRowCount( false );
			bool isShown = nRowIndex >= nFirstShownIndex && nRowIndex < nFirstShownIndex + nShownCount;
			CaseList.Check( isShown, "after " + szStep + " row " + nRowIndex + " is out of the shown rows "
				+ nFirstShownIndex + " to " + ( nFirstShownIndex + nShownCount - 1 ) );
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

		// one row per path in the path order: order number, layer, one text and icon per machining state, the flag mark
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
				bool isSwatchOfLayer = rows[ i ].Cells[ 1 ].Tag is int nSwatchLayer && nSwatchLayer == craftData.TechLayer;
				CaseList.Check( isSwatchOfLayer, szRow + " draws the swatch of another layer" );
				processMarkMap[ craftData.ProcessPath ].Add( Convert.ToString( rows[ i ].Cells[ 2 ].Value ) );

				// the cell draws the icon of the tool bar button of its state
				bool isIconOfState = rows[ i ].Cells[ 2 ].Tag is bool isProcessIcon
					&& isProcessIcon == craftData.ProcessPath;
				CaseList.Check( isIconOfState, szRow + " draws the icon of the other machining state" );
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
			foreach( string szName in new[] { "m_tsLayer" } ) {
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

		// the hint of the main window entries without a selection
		private const string SELECT_FIRST_HINT_TEXT = "[操作提醒]請先選擇路徑";

		// no sort method has this value
		private const int UNKNOWN_SORT_METHOD = 99;

		// the items of the sort methods, the axes and the directions; the cache field the cylinder sort reads
		private const int SHORTEST_PATH_INDEX = 0;
		private const int CYLINDER_VERTICAL_INDEX = 1;
		private const int CYLINDER_HORIZONTAL_INDEX = 2;
		private const int AXIS_X_INDEX = 0;
		private const int AXIS_Z_INDEX = 2;
		private const int CLOCKWISE_INDEX = 0;
		private const int COUNTERCLOCKWISE_INDEX = 1;
		private const int FROM_TOP_INDEX = 0;
		private const int FROM_BOTTOM_INDEX = 1;
		private const string CONTOUR_CACHE_FIELD = "m_ContourCache";

		// the smallest bandwidth of both cylinder sorts, and a typed angle and spacing apart from the defaults
		private const decimal MIN_BANDWIDTH = 0.1m;
		private const decimal ROTATION_BANDWIDTH = 7.5m;
		private const decimal EXTRUSION_BANDWIDTH = 12.5m;
		private const double FULL_TURN = 2 * Math.PI;

		// the labels of the angle and the spacing in each acceptance language: the language, then the texts; not read
		// from the language files, so that a mix-up there shows
		private static readonly string[][] BANDWIDTH_LABEL_TEXT_ARRAY = {
			new string[] { "zh-TW", "分組角度:", "分組間距:" },
			new string[] { "zh-CN", "分组角度:", "分组间距:" } };

		// rows of a page and the first shown row of the scrolled list
		private const int SHOWN_ROW_COUNT = 3;
		private const int SCROLLED_ROW_INDEX = 3;

		private static readonly string[] OPERATION_NAME_ARRAY = { "m_tsLayer", "m_btnMoveToTop", "m_btnMoveUp", "m_btnMoveDown", "m_btnSetFlag", "m_btnMoveAfterFlag", "m_btnApply" };

		[DllImport( "user32.dll" )]
		private static extern IntPtr SendMessage( IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam );

		private sealed class EndCounter
		{
			public int Count
			{
				get;
				set;
			}
		}
	}
}
