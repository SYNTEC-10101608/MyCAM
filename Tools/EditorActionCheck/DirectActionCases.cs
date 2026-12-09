using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using CommonUI.Controls;
using MyCAM.Data;
using MyCAM.Editor;
using MyCAM.Editor.Dialog;

namespace EditorActionCheck
{
	// Actions that derive from EditActionBase directly.
	// TEST-3: entry and exit writes each change at once and keeps it however it ends; sewing closed halfway writes
	// nothing.
	// TEST-9: path order reorders at once, keeps the selection and the flag path, needs one selected path for the
	// manual buttons, pauses the display while it runs and optimizes the axes once at the end after a change.
	// AUTO-22189 (Plan 1.3): the shortest path starts at the first selected path, the sort needs two selected paths
	// and several paths selected at the entry show no hint.
	internal static class DirectActionCases
	{
		public static void Add( CaseList caseList, TestSession session )
		{
			caseList.Add( "entry and exit: a change is written at once and kept on closing",
				() => CheckEntryAndExit( session ) );
			caseList.Add( "sewing: closing writes nothing", () => CheckSewClose( session ) );
			caseList.Add( "path order: move up, down and to top; nothing moves at the ends",
				() => CheckManualMoves( session ) );
			caseList.Add( "path order: the flag moves by double click, Enter inserts after it",
				() => CheckFlagInsert( session ) );
			caseList.Add( "path order: the automatic sorts keep the flag and the selection, the shortest path "
				+ "starts at the first selected path", () => CheckAutoSort( session ) );
			caseList.Add( "path order: the manual buttons need exactly one selected path, several show no hint",
				() => CheckManualNeedsOnePath( session ) );
			caseList.Add( "path order: the display pauses, the axes are optimized at the end after a change only",
				() => CheckDisplayAndOptimize( session ) );
			caseList.Add( "path order: several paths selected at the entry stay selected through reorders",
				() => CheckReorderKeepsSeveral( session ) );
			caseList.Add( "path order: an order back where it started is not optimized at the end",
				() => CheckOrderBackNotOptimized( session ) );
		}

		// TEST-3: no explicit end
		private static void CheckEntryAndExit( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			driver.ResetCAM();
			EntryAndExitData before = driver.DataManager.EntryAndExitData.Clone();
			try {
				driver.CAMEditor.SetEntryAndExitParam();
				ActionDialogBase dialog = GetDialog( driver.CurrentCAMAction );
				DebouncedNumericUpDown entryDistance =
					Reflect.GetField<DebouncedNumericUpDown>( dialog, "m_numEntryDistance" );
				decimal changedDistance = entryDistance.Value + 1;
				entryDistance.Value = changedDistance;
				MainWindowDriver.Wait( DEBOUNCE_WAIT_MS );
				CaseList.Check( (decimal)driver.DataManager.EntryAndExitData.EntryDistance == changedDistance,
					"the change was not written at once" );

				dialog.Close();
				MainWindowDriver.Wait( 100 );
				CaseList.Check( driver.CurrentCAMAction == null, "closing did not end the action" );
				CaseList.Check( (decimal)driver.DataManager.EntryAndExitData.EntryDistance == changedDistance,
					"closing did not keep the change" );
			}
			finally {
				driver.CAMEditor.EndCurrentAction();
				driver.DataManager.EntryAndExitData = before;
			}
		}

		// TEST-3: explicit end; sewing the test part hangs (see the support bracket case), so Done is tested by hand
		private static void CheckSewClose( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			TestPathFactory.TestPathSet pathSet = session.RequirePathSet();
			driver.ResetCAM();
			driver.Click( "m_tsmiCAD" );
			driver.TreeView.SelectNode( driver.GetTreeNode( pathSet.PartID ) );
			MainWindowDriver.Wait( 100 );
			DataGettingHelper.GetShapeObject( pathSet.PartID, out IShapeObject part );
			OCC.TopoDS.TopoDS_Shape shapeBefore = part.Shape;
			try {
				driver.CADEditor.SewPart();
				IEditorAction action = driver.CADEditor.CurrentAction;
				CaseList.Check( action != null && action.ActionType == EditActionType.SewPart,
					"sewing did not start" );
				ActionDialogBase dialog = GetDialog( action );
				dialog.Close();
				MainWindowDriver.Wait( 100 );
				CaseList.Check( driver.CADEditor.CurrentAction == null && dialog.IsDisposed,
					"closing did not end sewing" );
				CaseList.Check( ReferenceEquals( part.Shape, shapeBefore ), "closing sewed the part" );
			}
			finally {
				driver.CADEditor.EndCurrentAction();
				driver.Click( "m_tsmiCAM" );
				MainWindowDriver.Wait( 100 );
			}
		}

		// TEST-9
		private static void CheckManualMoves( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			try {
				string szPathID = orderBeforeList[ 2 ];
				ActionDialogBase dialog = StartPathOrder( driver, szPathID );
				PressButton( dialog, "m_btnMoveUp" );
				CheckIndex( driver, szPathID, 1, "move up" );
				PressButton( dialog, "m_btnMoveDown" );
				CheckIndex( driver, szPathID, 2, "move down" );
				PressButton( dialog, "m_btnMoveToTop" );
				CheckIndex( driver, szPathID, 0, "move to top" );
				PressButton( dialog, "m_btnMoveUp" );
				CheckIndex( driver, szPathID, 0, "move up at the top" );
				PressButton( dialog, "m_btnMoveToTop" );
				CheckIndex( driver, szPathID, 0, "move to top at the top" );
				CheckSelection( driver, szPathID );

				// the last path does not move down
				string szLastID = driver.DataManager.PathIDList.Last();
				int nLastIndex = driver.DataManager.PathIDList.Count - 1;
				driver.SelectPaths( szLastID );
				PressButton( dialog, "m_btnMoveDown" );
				CheckIndex( driver, szLastID, nLastIndex, "move down at the bottom" );
				CheckSelection( driver, szLastID );
				CaseList.Check( driver.CurrentCAMAction != null, "a move ended the action" );
			}
			finally {
				RestoreOrder( driver, orderBeforeList );
			}
		}

		// TEST-9
		private static void CheckFlagInsert( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			try {
				StartPathOrder( driver );
				IEditorAction action = driver.CurrentCAMAction;
				CaseList.Check( GetFlagPathID( action ) == orderBeforeList[ 0 ], "the flag is not on the first path" );
				CheckFlagMark( driver, orderBeforeList[ 0 ] );

				// a double click in the tree puts the flag on the path
				string szFlagID = orderBeforeList[ 3 ];
				DoubleClickTreeNode( driver, szFlagID );
				CaseList.Check( GetFlagPathID( action ) == szFlagID, "the double click did not move the flag" );
				CheckFlagMark( driver, szFlagID );

				// Enter on the canvas inserts a later path after the flag and the flag follows it
				string szLaterID = orderBeforeList[ 6 ];
				driver.SelectPaths( szLaterID );
				driver.PressCanvasKey( Keys.Enter );
				CheckIndex( driver, szLaterID, driver.DataManager.PathIndexOf( szFlagID ) + 1, "Enter on the canvas" );
				CaseList.Check( GetFlagPathID( action ) == szLaterID, "the flag did not follow the inserted path" );
				CheckFlagMark( driver, szLaterID );
				CheckSelection( driver, szLaterID );

				// Enter in the tree inserts an earlier path after the flag
				string szEarlierID = orderBeforeList[ 1 ];
				driver.SelectPaths( szEarlierID );
				Reflect.Invoke( driver.TreeView, "OnKeyDown", new KeyEventArgs( Keys.Enter ) );
				MainWindowDriver.Wait( 100 );
				CheckIndex( driver, szEarlierID, driver.DataManager.PathIndexOf( szLaterID ) + 1, "Enter in the tree" );
				CaseList.Check( GetFlagPathID( action ) == szEarlierID, "the flag did not follow the second insert" );
				CheckSelection( driver, szEarlierID );
			}
			finally {
				RestoreOrder( driver, orderBeforeList );
			}
		}

		// TEST-9
		private static void CheckAutoSort( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			try {
				string[] selectedIDArray = orderBeforeList.ToArray();
				ActionDialogBase dialog = StartPathOrder( driver );
				IEditorAction action = driver.CurrentCAMAction;

				// the shortest path starts at the first selected path, not at the flag path
				string szFlagID = orderBeforeList[ 4 ];
				DoubleClickTreeNode( driver, szFlagID );
				driver.SelectPaths( selectedIDArray );
				CaseList.Check( Reflect.GetField<ThemedButton>( dialog, "m_btnApply" ).Enabled,
					"Apply is disabled with all paths selected" );
				ComboBox sortMethod = Reflect.GetField<ComboBox>( dialog, "m_cmbSortMethod" );
				for( int nMethod = 0; nMethod < sortMethod.Items.Count; nMethod++ ) {
					sortMethod.SelectedIndex = nMethod;
					PressButton( dialog, "m_btnApply" );
					List<string> sortedIDList = driver.DataManager.PathIDList.ToList();
					CaseList.Check( new HashSet<string>( sortedIDList ).SetEquals( orderBeforeList ),
						"sort " + nMethod + " changed the paths" );
					if( nMethod == 0 ) {
						CaseList.Check( sortedIDList[ 0 ] == orderBeforeList[ 0 ],
							"the shortest path did not start at the first selected path" );
					}
					CaseList.Check( GetFlagPathID( action ) == szFlagID, "sort " + nMethod + " moved the flag" );
					CheckFlagMark( driver, szFlagID );
					CheckSelectionSet( driver, selectedIDArray, "sort " + nMethod );
					CaseList.Check( driver.CurrentCAMAction == action, "sort " + nMethod + " ended the action" );
				}
			}
			finally {
				RestoreOrder( driver, orderBeforeList );
			}
		}

		// TEST-9
		private static void CheckManualNeedsOnePath( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			try {
				driver.ResetCAM();
				driver.SelectPaths( orderBeforeList[ 1 ], orderBeforeList[ 2 ] );
				int nLogCount = driver.LogCount;
				driver.CAMEditor.StartPathOrder();
				MainWindowDriver.Wait( 100 );
				ActionDialogBase dialog = GetDialog( driver.CurrentCAMAction );
				CaseList.Check( driver.GetSelectedPathIDList().Count == 2, "the entry changed the selection" );
				CheckManualEnabled( dialog, false, "two selected paths" );
				CaseList.Check( driver.LogCount == nLogCount, "two selected paths at the entry showed a hint" );

				// with nothing selected neither the buttons nor Enter move anything
				driver.TreeView.ClearSelection();
				MainWindowDriver.Wait( 100 );
				CheckManualEnabled( dialog, false, "nothing selected" );
				nLogCount = driver.LogCount;
				driver.PressCanvasKey( Keys.Enter );
				CaseList.Check( driver.LogCount > nLogCount, "Enter with nothing selected showed no hint" );
				CaseList.Check( driver.DataManager.PathIDList.SequenceEqual( orderBeforeList ),
					"Enter with nothing selected moved a path" );

				driver.SelectPaths( orderBeforeList[ 1 ] );
				CheckManualEnabled( dialog, true, "one selected path" );
			}
			finally {
				RestoreOrder( driver, orderBeforeList );
			}
		}

		// TEST-9
		private static void CheckDisplayAndOptimize( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			object traverseRenderer = Reflect.GetField<object>( driver.CAMEditor, "m_TraverseRenderer" );
			try {
				StartPathOrder( driver );
				CaseList.Check( Reflect.GetField<bool>( traverseRenderer, "m_IsPauseRefreshAndHide" ),
					"the traverse display is not paused" );
				int nOptimizeCount = CountOptimizeLogs( driver );
				driver.CAMEditor.EndCurrentAction();
				MainWindowDriver.Wait( 100 );
				CaseList.Check( Reflect.GetField<bool>( traverseRenderer, "m_IsPauseRefreshAndHide" ) == false,
					"the traverse display is still paused" );
				CaseList.Check( CountOptimizeLogs( driver ) == nOptimizeCount, "an unchanged order was optimized" );

				ActionDialogBase dialog = StartPathOrder( driver, orderBeforeList[ 2 ] );
				PressButton( dialog, "m_btnMoveUp" );
				PressButton( dialog, "m_btnMoveUp" );
				CaseList.Check( CountOptimizeLogs( driver ) == nOptimizeCount, "a move was optimized at once" );
				dialog.Close();
				MainWindowDriver.Wait( 100 );
				CaseList.Check( CountOptimizeLogs( driver ) == nOptimizeCount + 1,
					"a changed order was not optimized once at the end" );
			}
			finally {
				RestoreOrder( driver, orderBeforeList );
			}
		}

		// TEST-9: the single select limit of the manual buttons does not cut the selection kept from the entry
		private static void CheckReorderKeepsSeveral( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			try {
				string[] selectedIDArray = { orderBeforeList[ 1 ], orderBeforeList[ 3 ] };
				ActionDialogBase dialog = StartPathOrder( driver, selectedIDArray );
				ComboBox sortMethod = Reflect.GetField<ComboBox>( dialog, "m_cmbSortMethod" );
				for( int nMethod = 0; nMethod < sortMethod.Items.Count; nMethod++ ) {
					sortMethod.SelectedIndex = nMethod;
					PressButton( dialog, "m_btnApply" );
					CheckSelectionSet( driver, selectedIDArray, "sort " + nMethod );
				}

				// a reorder that surely changes the order, as moving up does
				driver.DataManager.MovePath( selectedIDArray[ 1 ], 0 );
				MainWindowDriver.Wait( 100 );
				CaseList.Check( driver.DataManager.PathIndexOf( selectedIDArray[ 1 ] ) == 0, "the path did not move" );
				CheckSelectionSet( driver, selectedIDArray, "a move" );
			}
			finally {
				RestoreOrder( driver, orderBeforeList );
			}
		}

		// TEST-9: the sort applied to a sorted list, and a move undone by the opposite move, leave the start order
		private static void CheckOrderBackNotOptimized( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> orderBeforeList = driver.DataManager.PathIDList.ToList();
			try {
				// sort all paths once, so that the same sort from the same first path gives the same order again
				string[] allIDArray = orderBeforeList.ToArray();
				ActionDialogBase dialog = StartPathOrder( driver, allIDArray );
				CaseList.Check( Reflect.GetField<ThemedButton>( dialog, "m_btnApply" ).Enabled,
					"Apply is disabled with all paths selected" );
				PressButton( dialog, "m_btnApply" );
				driver.CAMEditor.EndCurrentAction();
				MainWindowDriver.Wait( 100 );

				int nOptimizeCount = CountOptimizeLogs( driver );
				dialog = StartPathOrder( driver, allIDArray );
				PathOrderAction action = (PathOrderAction)driver.CurrentCAMAction;
				List<string> sortedIDList = driver.DataManager.PathIDList.ToList();
				PressButton( dialog, "m_btnApply" );
				CaseList.Check( driver.DataManager.PathIDList.SequenceEqual( sortedIDList ),
					"the same sort changed a sorted order" );
				CaseList.Check( action.IsOrderChanged == false, "the same sort counts as an order change" );
				dialog.Close();
				MainWindowDriver.Wait( 100 );
				CaseList.Check( CountOptimizeLogs( driver ) == nOptimizeCount, "the same sort was optimized" );

				dialog = StartPathOrder( driver, sortedIDList[ 2 ] );
				action = (PathOrderAction)driver.CurrentCAMAction;
				PressButton( dialog, "m_btnMoveUp" );
				CaseList.Check( action.IsOrderChanged, "a move up does not count as an order change" );
				PressButton( dialog, "m_btnMoveDown" );
				CheckIndex( driver, sortedIDList[ 2 ], 2, "move up then down" );
				CaseList.Check( action.IsOrderChanged == false, "a move undone counts as an order change" );
				dialog.Close();
				MainWindowDriver.Wait( 100 );
				CaseList.Check( CountOptimizeLogs( driver ) == nOptimizeCount, "a move undone was optimized" );
			}
			finally {
				RestoreOrder( driver, orderBeforeList );
			}
		}

		// start the path order with these paths selected; returns its dialog
		private static ActionDialogBase StartPathOrder( MainWindowDriver driver, params string[] szSelectedIDArray )
		{
			driver.ResetCAM();
			driver.SelectPaths( szSelectedIDArray );
			driver.CAMEditor.StartPathOrder();
			MainWindowDriver.Wait( 100 );
			IEditorAction action = driver.CurrentCAMAction;
			CaseList.Check( action != null && action.ActionType == EditActionType.PathOrder,
				"the path order did not start" );
			return GetDialog( action );
		}

		private static void RestoreOrder( MainWindowDriver driver, List<string> orderList )
		{
			driver.ResetCAM();
			if( driver.DataManager.PathIDList.SequenceEqual( orderList ) == false ) {
				driver.DataManager.SetSortedPathIDList( orderList );
			}
			MainWindowDriver.Wait( 100 );
		}

		private static void PressButton( ActionDialogBase dialog, string szName )
		{
			Reflect.GetField<ThemedButton>( dialog, szName ).PerformClick();
			MainWindowDriver.Wait( 100 );
		}

		private static void DoubleClickTreeNode( MainWindowDriver driver, string szPathID )
		{
			driver.SelectPaths( szPathID );
			TreeNode node = driver.GetTreeNode( szPathID );
			Reflect.Invoke( driver.TreeView, "OnNodeMouseDoubleClick",
				new TreeNodeMouseClickEventArgs( node, MouseButtons.Left, 2, 0, 0 ) );
			MainWindowDriver.Wait( 100 );
		}

		private static void CheckIndex( MainWindowDriver driver, string szPathID, int nExpectedIndex, string szStep )
		{
			int nIndex = driver.DataManager.PathIndexOf( szPathID );
			CaseList.Check( nIndex == nExpectedIndex,
				szStep + " left the path at " + nIndex + ", not " + nExpectedIndex );
		}

		private static void CheckSelection( MainWindowDriver driver, string szPathID )
		{
			List<string> selectedIDList = driver.GetSelectedPathIDList();
			CaseList.Check( selectedIDList.Count == 1 && selectedIDList[ 0 ] == szPathID,
				"the selection changed to " + string.Join( ", ", selectedIDList ) );
		}

		private static void CheckSelectionSet( MainWindowDriver driver, string[] szExpectedIDArray, string szStep )
		{
			List<string> selectedIDList = driver.GetSelectedPathIDList();
			CaseList.Check( new HashSet<string>( selectedIDList ).SetEquals( szExpectedIDArray ),
				szStep + " changed the selection to " + string.Join( ", ", selectedIDList ) );
		}

		private static void CheckManualEnabled( ActionDialogBase dialog, bool isEnabled, string szState )
		{
			foreach( string szName in new[] { "m_btnMoveUp", "m_btnMoveDown", "m_btnMoveToTop" } ) {
				CaseList.Check( Reflect.GetField<ThemedButton>( dialog, szName ).Enabled == isEnabled,
					szName + ( isEnabled ? " is disabled with " : " is enabled with " ) + szState );
			}
		}

		// the tree marks the flag path, which the tree rebuild after a reorder must not lose
		private static void CheckFlagMark( MainWindowDriver driver, string szPathID )
		{
			CaseList.Check( driver.GetTreeNode( szPathID ).Text.EndsWith( FLAG_MARK ), "the tree lost the flag mark" );
		}

		private static string GetFlagPathID( IEditorAction action )
		{
			return Reflect.GetField<string>( action, "m_FlagPathID" );
		}

		private static int CountOptimizeLogs( MainWindowDriver driver )
		{
			return driver.GetLogTexts().Count( szText => szText.Contains( OPTIMIZE_LOG_TEXT ) );
		}

		private static ActionDialogBase GetDialog( IEditorAction action )
		{
			return Reflect.GetField<ActionDialogBase>( action, "m_Dialog" );
		}

		private const string FLAG_MARK = " 🚩";
		private const string OPTIMIZE_LOG_TEXT = "已完成起點旋轉軸自動優化";

		// longer than the numeric inputs' debounce
		private const int DEBOUNCE_WAIT_MS = 400;
	}
}
