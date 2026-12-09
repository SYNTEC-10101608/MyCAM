using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using CommonUI.Controls;
using MyCAM.Editor;
using State = CommonUI.Controls.SelectionRule.State;

namespace EditorActionCheck
{
	// AUTO-22189 TEST-6, TEST-7 (rule part): the selection rule shared by the path list and the path tree gives the
	// result of each row of the selection table (click, arrow keys, Ctrl, Shift, Ctrl+Shift, Ctrl+A, Ctrl+R), and
	// without multi selection every modifier acts as a plain click or arrow key and Ctrl+A, Ctrl+R change nothing.
	// The path tree applies the rule to its nodes in traversal order, keeps SelectedNodes in the selecting order and
	// raises one selection event per operation; without multi selection, in a single select action and in the
	// simulation, it selects as before the rule. Keys with Alt are not selection commands. Without a current node the
	// arrow keys of the tree start from the first visible node, and the node moved to is scrolled into view, as before
	// the rule. The rule and the tree control on its own need no main window state;
	// the main tree cases need the test paths.
	internal static class SelectionRuleCases
	{
		public static void Add( CaseList caseList )
		{
			caseList.Add( "selection rule: a click selects only the clicked item", CheckClick );
			caseList.Add( "selection rule: Ctrl+click toggles the clicked item and keeps the others", CheckCtrlClick );
			caseList.Add( "selection rule: Shift+click replaces the selection by the range from the anchor",
				CheckShiftClick );
			caseList.Add( "selection rule: Ctrl+Shift+click adds the range from the anchor", CheckCtrlShiftClick );
			caseList.Add( "selection rule: Up/Down selects only the previous/next item", CheckMove );
			caseList.Add( "selection rule: Ctrl+Up/Down moves and toggles the item, keeping the others",
				CheckCtrlMove );
			caseList.Add( "selection rule: Shift+Up/Down replaces the selection by the range from the anchor",
				CheckShiftMove );
			caseList.Add( "selection rule: Ctrl+Shift+Up/Down adds the range from the anchor", CheckCtrlShiftMove );
			caseList.Add( "selection rule: Ctrl+A selects all, Ctrl+R reverses", CheckSelectAllAndReverse );
			caseList.Add( "selection rule: Shift without an anchor acts as a plain click and sets the anchor",
				CheckShiftWithoutAnchor );
			caseList.Add( "selection rule: arrow keys at the first/last item or without a current item",
				CheckMoveBoundary );
			caseList.Add( "selection rule: no items, a null state and indexes out of range throw nothing",
				CheckNoItem );
			caseList.Add( "selection rule: keys are read as selection commands", CheckKeyCommand );
			caseList.Add( "selection rule: keys with Alt are not selection commands", CheckAltKeyCommand );
			caseList.Add( "selection rule: without multi selection every modifier acts as a plain click or arrow key",
				CheckSingleSelectModifier );
			caseList.Add( "selection rule: without multi selection Ctrl+A and Ctrl+R change nothing",
				CheckSingleSelectAllAndReverse );
			caseList.Add( "path tree control: clicks with Ctrl, Shift and Ctrl+Shift follow the rule", CheckTreeClick );
			caseList.Add( "path tree control: arrow keys with Ctrl and Shift follow the rule from the current node",
				CheckTreeMove );
			caseList.Add( "path tree control: without a current node the arrow keys start from the first visible node",
				CheckTreeMoveFromTopNode );
			caseList.Add( "path tree control: the node an arrow key moves to is scrolled into view",
				CheckTreeMoveScroll );
			caseList.Add( "path tree control: Ctrl+A, Ctrl+R and the selected nodes in the selecting order",
				CheckTreeSelectAllAndReverse );
			caseList.Add( "path tree control: one selection event per operation, none when nothing is done",
				CheckTreeEvent );
			caseList.Add( "path tree control: without multi selection the selection is as before the rule",
				CheckTreeSingleSelect );
		}

		/// <summary>
		/// Cases on the main tree, after the test paths are added.
		/// </summary>
		public static void AddMainTree( CaseList caseList, TestSession session )
		{
			caseList.Add( "main tree: Ctrl+Shift+click adds the range to the shared selection",
				() => CheckCAMTreeCtrlShiftClick( session ) );
			caseList.Add( "main tree in a single select action: modifiers act as plain, Ctrl+A and Ctrl+R do nothing",
				() => CheckSingleSelectAction( session ) );
			caseList.Add( "main tree in the simulation: modifiers act as plain, Ctrl+A and Ctrl+R do nothing",
				() => CheckSimulation( session ) );
		}

		private static void CheckClick()
		{
			State state = CreateState( new int[] { 1, 3 }, 1, 3 );
			CheckState( "click 4", SelectionRule.Click( ITEM_COUNT, state, 4, false, false, true ),
				new int[] { 4 }, 4, 4 );
			CheckState( "click the selected 3", SelectionRule.Click( ITEM_COUNT, state, 3, false, false, true ),
				new int[] { 3 }, 3, 3 );
		}

		private static void CheckCtrlClick()
		{
			State state = CreateState( new int[] { 1, 3 }, 1, 1 );
			CheckState( "Ctrl+click the unselected 4", SelectionRule.Click( ITEM_COUNT, state, 4, true, false, true ),
				new int[] { 1, 3, 4 }, 4, 4 );
			CheckState( "Ctrl+click the selected 3", SelectionRule.Click( ITEM_COUNT, state, 3, true, false, true ),
				new int[] { 1 }, 3, 3 );
		}

		private static void CheckShiftClick()
		{
			State state = CreateState( new int[] { 0, 5 }, 2, 2 );
			CheckState( "Shift+click 4 after the anchor",
				SelectionRule.Click( ITEM_COUNT, state, 4, false, true, true ),
				new int[] { 2, 3, 4 }, 2, 4 );
			CheckState( "Shift+click 0 before the anchor",
				SelectionRule.Click( ITEM_COUNT, state, 0, false, true, true ),
				new int[] { 0, 1, 2 }, 2, 0 );
		}

		private static void CheckCtrlShiftClick()
		{
			State state = CreateState( new int[] { 5 }, 1, 1 );
			CheckState( "Ctrl+Shift+click 3", SelectionRule.Click( ITEM_COUNT, state, 3, true, true, true ),
				new int[] { 1, 2, 3, 5 }, 1, 3 );
		}

		private static void CheckMove()
		{
			State state = CreateState( new int[] { 1, 3 }, 1, 3 );
			CheckState( "Down", SelectionRule.Move( ITEM_COUNT, state, DOWN, false, false, true ),
				new int[] { 4 }, 4, 4 );
			CheckState( "Up", SelectionRule.Move( ITEM_COUNT, state, UP, false, false, true ),
				new int[] { 2 }, 2, 2 );
		}

		private static void CheckCtrlMove()
		{
			State state = CreateState( new int[] { 1, 3 }, 3, 3 );
			CheckState( "Ctrl+Down to the unselected 4",
				SelectionRule.Move( ITEM_COUNT, state, DOWN, true, false, true ),
				new int[] { 1, 3, 4 }, 4, 4 );
			State selectedNextState = CreateState( new int[] { 1, 2 }, 1, 1 );
			CheckState( "Ctrl+Down to the selected 2",
				SelectionRule.Move( ITEM_COUNT, selectedNextState, DOWN, true, false, true ),
				new int[] { 1 }, 2, 2 );
		}

		// passing back over the anchor shrinks the range on one side and grows it on the other
		private static void CheckShiftMove()
		{
			State state = CreateState( new int[] { 2 }, 2, 2 );
			state = SelectionRule.Move( ITEM_COUNT, state, DOWN, false, true, true );
			CheckState( "Shift+Down from the anchor 2", state, new int[] { 2, 3 }, 2, 3 );
			state = SelectionRule.Move( ITEM_COUNT, state, DOWN, false, true, true );
			CheckState( "Shift+Down again", state, new int[] { 2, 3, 4 }, 2, 4 );
			state = SelectionRule.Move( ITEM_COUNT, state, UP, false, true, true );
			state = SelectionRule.Move( ITEM_COUNT, state, UP, false, true, true );
			state = SelectionRule.Move( ITEM_COUNT, state, UP, false, true, true );
			CheckState( "Shift+Up three times", state, new int[] { 1, 2 }, 2, 1 );
		}

		private static void CheckCtrlShiftMove()
		{
			State state = CreateState( new int[] { 5 }, 1, 1 );
			CheckState( "Ctrl+Shift+Down", SelectionRule.Move( ITEM_COUNT, state, DOWN, true, true, true ),
				new int[] { 1, 2, 5 }, 1, 2 );
			CheckState( "Ctrl+Shift+Up", SelectionRule.Move( ITEM_COUNT, state, UP, true, true, true ),
				new int[] { 0, 1, 5 }, 1, 0 );
		}

		private static void CheckSelectAllAndReverse()
		{
			State partState = CreateState( new int[] { 0, 2 }, 2, 2 );
			CheckState( "Ctrl+A", SelectionRule.SelectAll( ITEM_COUNT, partState, true ),
				new int[] { 0, 1, 2, 3, 4, 5 }, 2, 2 );
			CheckState( "Ctrl+R on a part", SelectionRule.Reverse( ITEM_COUNT, partState, true ),
				new int[] { 1, 3, 4, 5 }, 2, 2 );
			State allState = CreateState( new int[] { 0, 1, 2, 3, 4, 5 }, 0, 0 );
			CheckState( "Ctrl+R on all", SelectionRule.Reverse( ITEM_COUNT, allState, true ),
				new int[ 0 ], 0, 0 );
			State noneState = CreateState( new int[ 0 ], SelectionRule.NO_INDEX, SelectionRule.NO_INDEX );
			CheckState( "Ctrl+R on none", SelectionRule.Reverse( ITEM_COUNT, noneState, true ),
				new int[] { 0, 1, 2, 3, 4, 5 }, SelectionRule.NO_INDEX, SelectionRule.NO_INDEX );
		}

		private static void CheckShiftWithoutAnchor()
		{
			State state = CreateState( new int[] { 0, 5 }, SelectionRule.NO_INDEX, SelectionRule.NO_INDEX );
			CheckState( "Shift+click 3", SelectionRule.Click( ITEM_COUNT, state, 3, false, true, true ),
				new int[] { 3 }, 3, 3 );
			CheckState( "Ctrl+Shift+click 3", SelectionRule.Click( ITEM_COUNT, state, 3, true, true, true ),
				new int[] { 0, 3, 5 }, 3, 3 );
			State currentState = CreateState( new int[] { 0, 5 }, SelectionRule.NO_INDEX, 2 );
			CheckState( "Shift+Down from 2", SelectionRule.Move( ITEM_COUNT, currentState, DOWN, false, true, true ),
				new int[] { 3 }, 3, 3 );
		}

		private static void CheckMoveBoundary()
		{
			State firstState = CreateState( new int[] { 0, 2 }, 0, 0 );
			CheckState( "Up at the first item", SelectionRule.Move( ITEM_COUNT, firstState, UP, false, false, true ),
				new int[] { 0, 2 }, 0, 0 );
			State lastState = CreateState( new int[] { 2, 5 }, 5, 5 );
			CheckState( "Ctrl+Shift+Down at the last item",
				SelectionRule.Move( ITEM_COUNT, lastState, DOWN, true, true, true ),
				new int[] { 2, 5 }, 5, 5 );
			State noCurrentState = CreateState( new int[ 0 ], SelectionRule.NO_INDEX, SelectionRule.NO_INDEX );
			CheckState( "Down without a current item",
				SelectionRule.Move( ITEM_COUNT, noCurrentState, DOWN, false, false, true ),
				new int[] { 0 }, 0, 0 );
			CheckState( "Up without a current item",
				SelectionRule.Move( ITEM_COUNT, noCurrentState, UP, false, false, true ),
				new int[] { 0 }, 0, 0 );
		}

		private static void CheckNoItem()
		{
			int[] noIndexArray = new int[ 0 ];
			int nNo = SelectionRule.NO_INDEX;
			State state = CreateState( new int[] { 1 }, 1, 1 );
			CheckState( "click with no items", SelectionRule.Click( 0, state, 0, false, false, true ),
				noIndexArray, nNo, nNo );
			CheckState( "Down with no items", SelectionRule.Move( 0, state, DOWN, false, false, true ),
				noIndexArray, nNo, nNo );
			CheckState( "Ctrl+A with no items", SelectionRule.SelectAll( 0, state, true ), noIndexArray, nNo, nNo );
			CheckState( "Ctrl+R with no items", SelectionRule.Reverse( 0, state, true ), noIndexArray, nNo, nNo );
			CheckState( "click with a null state", SelectionRule.Click( ITEM_COUNT, null, 2, true, true, true ),
				new int[] { 2 }, 2, 2 );
			CheckState( "Ctrl+R with a null state", SelectionRule.Reverse( ITEM_COUNT, null, true ),
				new int[] { 0, 1, 2, 3, 4, 5 }, nNo, nNo );

			// the items were rebuilt with fewer ones than the state refers to
			State outOfRangeState = CreateState( new int[] { 1, 7 }, 8, 9 );
			CheckState( "click out of range", SelectionRule.Click( ITEM_COUNT, outOfRangeState, 6, false, false, true ),
				new int[] { 1 }, nNo, nNo );
			CheckState( "Shift+click with the anchor out of range",
				SelectionRule.Click( ITEM_COUNT, outOfRangeState, 4, false, true, true ),
				new int[] { 4 }, 4, 4 );
		}

		private static void CheckKeyCommand()
		{
			CheckKey( Keys.Up, SelectionRule.KeyCommand.MoveUp );
			CheckKey( Keys.Down | Keys.Control | Keys.Shift, SelectionRule.KeyCommand.MoveDown );
			CheckKey( Keys.A | Keys.Control, SelectionRule.KeyCommand.SelectAll );
			CheckKey( Keys.R | Keys.Control, SelectionRule.KeyCommand.Reverse );
			CheckKey( Keys.A, SelectionRule.KeyCommand.None );
			CheckKey( Keys.R | Keys.Shift, SelectionRule.KeyCommand.None );
			CheckKey( Keys.Left, SelectionRule.KeyCommand.None );
		}

		// keys with Alt keep the default handling of the control
		private static void CheckAltKeyCommand()
		{
			CheckKey( Keys.Up | Keys.Alt, SelectionRule.KeyCommand.None );
			CheckKey( Keys.Down | Keys.Alt, SelectionRule.KeyCommand.None );
			CheckKey( Keys.Down | Keys.Control | Keys.Shift | Keys.Alt, SelectionRule.KeyCommand.None );
			CheckKey( Keys.A | Keys.Control | Keys.Alt, SelectionRule.KeyCommand.None );
			CheckKey( Keys.R | Keys.Control | Keys.Alt, SelectionRule.KeyCommand.None );
			CheckKey( Keys.R | Keys.Alt, SelectionRule.KeyCommand.None );
		}

		// every modifier gives the same result as the plain operation: only the target is selected and anchored
		private static void CheckSingleSelectModifier()
		{
			State state = CreateState( new int[] { 1, 3 }, 1, 3 );
			foreach( bool isCtrl in BOOL_ARRAY ) {
				foreach( bool isShift in BOOL_ARRAY ) {
					string szModifier = "Ctrl " + isCtrl + ", Shift " + isShift + ": ";
					CheckState( szModifier + "click the selected 3",
						SelectionRule.Click( ITEM_COUNT, state, 3, isCtrl, isShift, false ), new int[] { 3 }, 3, 3 );
					CheckState( szModifier + "click 5",
						SelectionRule.Click( ITEM_COUNT, state, 5, isCtrl, isShift, false ), new int[] { 5 }, 5, 5 );
					CheckState( szModifier + "Down",
						SelectionRule.Move( ITEM_COUNT, state, DOWN, isCtrl, isShift, false ), new int[] { 4 }, 4, 4 );
					CheckState( szModifier + "Up",
						SelectionRule.Move( ITEM_COUNT, state, UP, isCtrl, isShift, false ), new int[] { 2 }, 2, 2 );
				}
			}
		}

		private static void CheckSingleSelectAllAndReverse()
		{
			State state = CreateState( new int[] { 2 }, 2, 2 );
			CheckState( "Ctrl+A", SelectionRule.SelectAll( ITEM_COUNT, state, false ), new int[] { 2 }, 2, 2 );
			CheckState( "Ctrl+R", SelectionRule.Reverse( ITEM_COUNT, state, false ), new int[] { 2 }, 2, 2 );
		}

		// the tree control applies the rule to its nodes in traversal order, keeps the selecting order and raises one
		// event per operation
		private static void CheckTreeClick()
		{
			TreeFixture fixture = new TreeFixture();
			using( fixture.Tree ) {
				fixture.Click( 1, false, false );
				fixture.CheckSelection( "click 1", 1 );
				fixture.Click( 4, true, false );
				fixture.CheckSelection( "Ctrl+click 4", 1, 4 );
				fixture.Click( 2, true, true );
				fixture.CheckSelection( "Ctrl+Shift+click 2 adds the range from the anchor 4", 1, 4, 2, 3 );
				fixture.Click( 5, false, true );
				fixture.CheckSelection( "Shift+click 5 replaces by the range from the anchor 4", 4, 5 );
				fixture.Click( 4, true, false );
				fixture.CheckSelection( "Ctrl+click the selected 4", 5 );
			}
		}

		private static void CheckTreeMove()
		{
			TreeFixture fixture = new TreeFixture();
			using( fixture.Tree ) {
				fixture.Press( Keys.Down );
				fixture.CheckSelection( "Down without a selection", 0 );
				fixture.Click( 3, false, false );
				fixture.Press( Keys.Shift | Keys.Down );
				fixture.CheckSelection( "Shift+Down from the anchor 3", 3, 4 );

				// back over the anchor the range follows the current node instead of the last selected one
				fixture.Press( Keys.Shift | Keys.Up );
				fixture.Press( Keys.Shift | Keys.Up );
				fixture.Press( Keys.Shift | Keys.Up );
				fixture.CheckSelection( "Shift+Up three times", 3, 2, 1 );
				fixture.Press( Keys.Control | Keys.Down );
				fixture.CheckSelection( "Ctrl+Down to the selected 2", 3, 1 );
				fixture.Press( Keys.Control | Keys.Shift | Keys.Down );
				fixture.CheckSelection( "Ctrl+Shift+Down adds the range from the anchor 2", 3, 1, 2 );
				fixture.Press( Keys.Alt | Keys.Down );
				fixture.CheckSelection( "Alt+Down keeps the selection", 3, 1, 2 );

				// a selection set by code moves the arrow keys to its last node, as before
				fixture.Tree.ClearSelection();
				fixture.Tree.SelectNode( fixture.NodeList[ 2 ] );
				fixture.Press( Keys.Down );
				fixture.CheckSelection( "Down after selecting 2 by code", 3 );
				fixture.Tree.ClearSelection();
				fixture.Press( Keys.Down );
				fixture.CheckSelection( "Down after clearing by code", 0 );
			}
		}

		// as before the rule: a tree scrolled to the middle starts from its first visible node, not from the first node
		private static void CheckTreeMoveFromTopNode()
		{
			using( ShownTreeFixture fixture = new ShownTreeFixture() ) {
				MultiSelectTreeView tree = fixture.Tree;
				foreach( Keys keyData in new Keys[] { Keys.Down, Keys.Up, Keys.Control | Keys.Down,
					Keys.Shift | Keys.Down } ) {
					fixture.ScrollTo( MIDDLE_NODE_INDEX );
					tree.ClearSelection();
					PressTreeKey( tree, keyData );
					fixture.CheckSelection( keyData + " without a current node", MIDDLE_NODE_INDEX );
					int nTopIndex = fixture.NodeList.IndexOf( tree.TopNode );
					CaseList.Check( nTopIndex == MIDDLE_NODE_INDEX, keyData + ": expected the first visible node "
						+ MIDDLE_NODE_INDEX + ", actual " + nTopIndex );
				}
				PressTreeKey( tree, Keys.Down );
				fixture.CheckSelection( "Down after starting from the first visible node", MIDDLE_NODE_INDEX + 1 );
			}
		}

		private static void CheckTreeMoveScroll()
		{
			using( ShownTreeFixture fixture = new ShownTreeFixture() ) {
				MultiSelectTreeView tree = fixture.Tree;
				List<TreeNode> nodeList = fixture.NodeList;

				// the current node above the visible nodes
				ClickTree( tree, nodeList[ MIDDLE_NODE_INDEX ], false, false );
				fixture.ScrollTo( LONG_NODE_COUNT - 1 );
				foreach( Keys keyData in new Keys[] { Keys.Up, Keys.Control | Keys.Up, Keys.Shift | Keys.Up,
					Keys.Control | Keys.Shift | Keys.Up } ) {
					TreeNode currentNode = Reflect.GetField<TreeNode>( tree, "m_CurrentNode" );
					TreeNode targetNode = currentNode.PrevNode;
					CaseList.Check( targetNode.IsVisible == false, keyData + ": node "
						+ nodeList.IndexOf( targetNode ) + " is already visible before the key" );
					PressTreeKey( tree, keyData );
					CaseList.Check( targetNode.IsVisible, keyData + ": node " + nodeList.IndexOf( targetNode )
						+ " is not scrolled into view" );
					fixture.ScrollTo( LONG_NODE_COUNT - 1 );
				}

				// the current node at the bottom of the visible nodes
				fixture.ScrollTo( 0 );
				TreeNode lastShownNode = nodeList.Last( node => node.IsVisible );
				ClickTree( tree, lastShownNode, false, false );
				TreeNode nextNode = lastShownNode.NextNode;
				PressTreeKey( tree, Keys.Down );
				fixture.CheckSelection( "Down from the last visible node", nodeList.IndexOf( nextNode ) );
				CaseList.Check( nextNode.IsVisible, "Down: node " + nodeList.IndexOf( nextNode )
					+ " is not scrolled into view" );
			}
		}

		private static void CheckTreeSelectAllAndReverse()
		{
			TreeFixture fixture = new TreeFixture();
			using( fixture.Tree ) {
				fixture.Click( 4, false, false );
				fixture.Click( 1, true, false );
				fixture.Click( 3, true, false );
				fixture.CheckSelection( "Ctrl+click 1 and 3 after 4", 4, 1, 3 );
				fixture.Press( Keys.Control | Keys.A );
				fixture.CheckSelection( "Ctrl+A", 4, 1, 3, 0, 2, 5 );
				fixture.Press( Keys.Control | Keys.R );
				fixture.CheckSelection( "Ctrl+R on all" );
				fixture.Press( Keys.Control | Keys.R );
				fixture.CheckSelection( "Ctrl+R on none", 0, 1, 2, 3, 4, 5 );
			}
		}

		private static void CheckTreeEvent()
		{
			TreeFixture fixture = new TreeFixture();
			using( fixture.Tree ) {
				fixture.Click( 1, false, false );
				fixture.CheckEventCount( "click", 1 );
				fixture.Click( 3, false, true );
				fixture.CheckEventCount( "Shift+click", 1 );
				fixture.Click( 5, true, true );
				fixture.CheckEventCount( "Ctrl+Shift+click", 1 );
				fixture.Press( Keys.Down );
				fixture.CheckEventCount( "Down at the last node", 0 );
				fixture.Press( Keys.Up );
				fixture.CheckEventCount( "Up", 1 );
				fixture.Press( Keys.Shift | Keys.Up );
				fixture.CheckEventCount( "Shift+Up", 1 );
				fixture.Press( Keys.Control | Keys.A );
				fixture.CheckEventCount( "Ctrl+A", 1 );
				fixture.Press( Keys.Control | Keys.R );
				fixture.CheckEventCount( "Ctrl+R", 1 );
				fixture.Tree.isAllowMultiSelect = false;
				fixture.Press( Keys.Control | Keys.A );
				fixture.CheckEventCount( "Ctrl+A without multi selection", 0 );
				fixture.Press( Keys.Control | Keys.R );
				fixture.CheckEventCount( "Ctrl+R without multi selection", 0 );
			}
		}

		// as before the change: only the clicked or moved to node is selected, Ctrl+A and Ctrl+R do nothing
		private static void CheckTreeSingleSelect()
		{
			TreeFixture fixture = new TreeFixture();
			using( fixture.Tree ) {
				fixture.Tree.isAllowMultiSelect = false;
				foreach( bool isCtrl in BOOL_ARRAY ) {
					foreach( bool isShift in BOOL_ARRAY ) {
						string szModifier = "Ctrl " + isCtrl + ", Shift " + isShift + ": ";
						Keys ctrlKey = isCtrl ? Keys.Control : Keys.None;
						Keys modifierKeys = ctrlKey | ( isShift ? Keys.Shift : Keys.None );
						fixture.Click( 3, false, false );
						fixture.Click( 1, isCtrl, isShift );
						fixture.CheckSelection( szModifier + "click 1 after 3", 1 );
						fixture.Click( 1, isCtrl, isShift );
						fixture.CheckSelection( szModifier + "click the selected 1", 1 );
						fixture.Click( 3, false, false );
						fixture.Press( modifierKeys | Keys.Down );
						fixture.CheckSelection( szModifier + "Down from 3", 4 );
						fixture.Press( modifierKeys | Keys.Up );
						fixture.CheckSelection( szModifier + "Up from 4", 3 );
					}
				}
				fixture.Press( Keys.Control | Keys.A );
				fixture.CheckSelection( "Ctrl+A", 3 );
				fixture.Press( Keys.Control | Keys.R );
				fixture.CheckSelection( "Ctrl+R", 3 );
			}
		}

		// the shared selection follows the tree: a click, then a Ctrl+click and a Ctrl+Shift+click on path nodes
		private static void CheckCAMTreeCtrlShiftClick( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			session.RequirePathSet();
			driver.ResetCAM();
			try {
				List<TreeNode> pathNodeList = GetPathNodeList( driver );
				ClickTree( driver.TreeView, pathNodeList[ 0 ], false, false );
				ClickTree( driver.TreeView, pathNodeList[ 4 ], true, false );
				ClickTree( driver.TreeView, pathNodeList[ 2 ], true, true );
				MainWindowDriver.Wait( 100 );
				HashSet<string> expectedIDSet = new HashSet<string>( new int[] { 0, 2, 3, 4 }
					.Select( nIndex => pathNodeList[ nIndex ].Tag as string ) );
				List<string> selectedIDList = driver.GetSelectedPathIDList();
				CaseList.Check( expectedIDSet.SetEquals( selectedIDList ), "expected the paths ["
					+ string.Join( ",", expectedIDSet ) + "], actual [" + string.Join( ",", selectedIDList ) + "]" );
				List<string> treeIDList = GetTreeIDList( driver.TreeView );
				CaseList.Check( expectedIDSet.SetEquals( treeIDList ), "the tree shows ["
					+ string.Join( ",", treeIDList ) + "] for [" + string.Join( ",", expectedIDSet ) + "]" );
			}
			finally {
				driver.ResetCAM();
			}
		}

		// a single select action: the start point
		private static void CheckSingleSelectAction( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			ActionEntry entry = ActionEntry.CreateCAMEntries()
				.First( candidate => candidate.ActionType == EditActionType.StartPoint );
			driver.ResetCAM();
			try {
				entry.SelectOnly( session );
				entry.Invoke( session );
				IEditorAction action = driver.CurrentCAMAction;
				CaseList.Check( action != null && action.ActionType == EditActionType.StartPoint,
					"the start point did not start" );
				CaseList.Check( driver.TreeView.isAllowMultiSelect == false, "the tree allows multi selection" );
				CheckSingleSelectTree( driver, session.PathSet.ClosedIDList );
				CaseList.Check( driver.CurrentCAMAction == action, "the keys or clicks ended the action" );
			}
			finally {
				driver.ResetCAM();
			}
		}

		private static void CheckSimulation( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> closedIDList = session.RequirePathSet().ClosedIDList;
			driver.ResetCAM();

			// the entry is disabled when the machine model fails to load, as it does here; the tree is set up by the
			// simulation page whether the model is shown or not
			Reflect.Invoke( driver.MainForm, "m_tsmiSimulation_Click", null, EventArgs.Empty );
			MainWindowDriver.Wait( 100 );
			try {
				CaseList.Check( driver.CurrentEditor.Type == EEditorType.Simulation, "the simulation did not start" );
				CaseList.Check( driver.TreeView.isAllowMultiSelect == false, "the tree allows multi selection" );
				CheckSingleSelectTree( driver, closedIDList );
			}
			finally {
				driver.Click( "m_tsmiCAM" );
				driver.ResetCAM();
			}
		}

		// every modifier gives the result of the plain click or arrow key, and Ctrl+A, Ctrl+R keep the selection
		private static void CheckSingleSelectTree( MainWindowDriver driver, List<string> closedIDList )
		{
			string szFirstID = closedIDList[ 0 ];
			string szSecondID = closedIDList[ 1 ];
			MultiSelectTreeView tree = driver.TreeView;
			driver.SelectPaths( szFirstID );
			PressTreeKey( tree, Keys.Control | Keys.A );
			CheckTreeIDs( driver, "Ctrl+A", new List<string> { szFirstID } );
			PressTreeKey( tree, Keys.Control | Keys.R );
			CheckTreeIDs( driver, "Ctrl+R", new List<string> { szFirstID } );
			foreach( Keys arrowKey in new Keys[] { Keys.Down, Keys.Up } ) {
				driver.SelectPaths( szFirstID );
				PressTreeKey( tree, arrowKey );
				List<string> plainIDList = GetTreeIDList( tree );
				foreach( Keys modifierKeys in MODIFIER_KEYS_ARRAY ) {
					driver.SelectPaths( szFirstID );
					PressTreeKey( tree, modifierKeys | arrowKey );
					CheckTreeIDs( driver, ( modifierKeys | arrowKey ).ToString(), plainIDList );
				}
			}
			foreach( Keys modifierKeys in MODIFIER_KEYS_ARRAY ) {
				driver.SelectPaths( szFirstID );
				bool isCtrl = ( modifierKeys & Keys.Control ) == Keys.Control;
				bool isShift = ( modifierKeys & Keys.Shift ) == Keys.Shift;
				ClickTree( tree, driver.GetTreeNode( szSecondID ), isCtrl, isShift );
				MainWindowDriver.Wait( 100 );
				CheckTreeIDs( driver, modifierKeys + " click", new List<string> { szSecondID } );
			}
		}

		private static void CheckTreeIDs( MainWindowDriver driver, string szOperation, List<string> expectedIDList )
		{
			List<string> treeIDList = GetTreeIDList( driver.TreeView );
			CaseList.Check( treeIDList.SequenceEqual( expectedIDList ), szOperation + ": expected the tree ["
				+ string.Join( ",", expectedIDList ) + "], actual [" + string.Join( ",", treeIDList ) + "]" );
		}

		private static List<TreeNode> GetPathNodeList( MainWindowDriver driver )
		{
			return driver.ViewManager.PathNode.Nodes.Cast<TreeNode>().ToList();
		}

		private static List<string> GetTreeIDList( MultiSelectTreeView tree )
		{
			return tree.SelectedNodes.Select( node => node.Tag as string ).ToList();
		}

		// the mouse handler only adds the modifier keys, which a program cannot press on the hidden desktop
		private static void ClickTree( MultiSelectTreeView tree, TreeNode node, bool isCtrl, bool isShift )
		{
			Reflect.Invoke( tree, "ClickNode", node, isCtrl, isShift );
		}

		private static void PressTreeKey( MultiSelectTreeView tree, Keys keyData )
		{
			Reflect.Invoke( tree, "OnKeyDown", new KeyEventArgs( keyData ) );
			MainWindowDriver.Wait( 100 );
		}

		// a tree of its own, so the selected nodes and the events are the control's alone; node 1 has node 2 as its
		// child, so the traversal order is the order of the indexes
		private sealed class TreeFixture
		{
			public TreeFixture()
			{
				for( int i = 0; i < ITEM_COUNT; i++ ) {
					NodeList.Add( new TreeNode( i.ToString() ) );
				}
				Tree.Nodes.Add( NodeList[ 0 ] );
				Tree.Nodes.Add( NodeList[ 1 ] );
				NodeList[ 1 ].Nodes.Add( NodeList[ 2 ] );
				for( int i = 3; i < ITEM_COUNT; i++ ) {
					Tree.Nodes.Add( NodeList[ i ] );
				}
				Tree.SelectionChanged += ( sender, e ) => m_nEventCount++;
			}

			public MultiSelectTreeView Tree
			{
				get;
			} = new MultiSelectTreeView();

			public List<TreeNode> NodeList
			{
				get;
			} = new List<TreeNode>();

			public void Click( int nIndex, bool isCtrl, bool isShift )
			{
				ClickTree( Tree, NodeList[ nIndex ], isCtrl, isShift );
			}

			public void Press( Keys keyData )
			{
				Reflect.Invoke( Tree, "OnKeyDown", new KeyEventArgs( keyData ) );
			}

			// the expected indexes are in the order the nodes were selected
			public void CheckSelection( string szOperation, params int[] expectedIndexArray )
			{
				int[] actualIndexArray = Tree.SelectedNodes.Select( node => NodeList.IndexOf( node ) ).ToArray();
				CaseList.Check( actualIndexArray.SequenceEqual( expectedIndexArray ), szOperation + ": expected ["
					+ string.Join( ", ", expectedIndexArray ) + "], actual [" + string.Join( ", ", actualIndexArray )
					+ "]" );
			}

			// the events since the last check
			public void CheckEventCount( string szOperation, int nExpectedCount )
			{
				int nActualCount = m_nEventCount;
				m_nEventCount = 0;
				CaseList.Check( nActualCount == nExpectedCount, szOperation + ": expected " + nExpectedCount
					+ " selection events, actual " + nActualCount );
			}

			private int m_nEventCount = 0;
		}

		// a long flat tree shown in a window smaller than the tree, so that it scrolls
		private sealed class ShownTreeFixture : IDisposable
		{
			public ShownTreeFixture()
			{
				for( int i = 0; i < LONG_NODE_COUNT; i++ ) {
					TreeNode node = new TreeNode( "P" + ( i + 1 ) );
					NodeList.Add( node );
					Tree.Nodes.Add( node );
				}
				Tree.Dock = DockStyle.Fill;
				m_Host.Controls.Add( Tree );
				m_Host.Show();
				Application.DoEvents();
			}

			public MultiSelectTreeView Tree
			{
				get;
			} = new MultiSelectTreeView();

			public List<TreeNode> NodeList
			{
				get;
			} = new List<TreeNode>();

			// the tree shows the node at the top, or as near the top as the end of the tree allows
			public void ScrollTo( int nIndex )
			{
				Tree.TopNode = NodeList[ nIndex ];
				Application.DoEvents();
			}

			public void CheckSelection( string szOperation, params int[] expectedIndexArray )
			{
				int[] actualIndexArray = Tree.SelectedNodes.Select( node => NodeList.IndexOf( node ) ).ToArray();
				CaseList.Check( actualIndexArray.SequenceEqual( expectedIndexArray ), szOperation + ": expected ["
					+ string.Join( ", ", expectedIndexArray ) + "], actual [" + string.Join( ", ", actualIndexArray )
					+ "]" );
			}

			public void Dispose()
			{
				m_Host.Dispose();
			}

			private readonly TreeHostForm m_Host = new TreeHostForm();
		}

		// shown without taking the activation from the main window
		private sealed class TreeHostForm : Form
		{
			public TreeHostForm()
			{
				ShowInTaskbar = false;
				StartPosition = FormStartPosition.Manual;
				Location = Point.Empty;
				ClientSize = new Size( TREE_WIDTH, TREE_HEIGHT );
			}

			protected override bool ShowWithoutActivation => true;
		}

		private static State CreateState( int[] selectedIndexArray, int nAnchorIndex, int nCurrentIndex )
		{
			return new State( selectedIndexArray, nAnchorIndex, nCurrentIndex );
		}

		private static void CheckState( string szOperation, State actual,
			int[] expectedIndexArray, int nExpectedAnchorIndex, int nExpectedCurrentIndex )
		{
			bool isSame = actual.SelectedIndexList.SequenceEqual( expectedIndexArray )
				&& actual.AnchorIndex == nExpectedAnchorIndex
				&& actual.CurrentIndex == nExpectedCurrentIndex;
			CaseList.Check( isSame, szOperation + ": expected "
				+ Describe( expectedIndexArray, nExpectedAnchorIndex, nExpectedCurrentIndex )
				+ ", actual "
				+ Describe( actual.SelectedIndexList.ToArray(), actual.AnchorIndex, actual.CurrentIndex ) );
		}

		private static void CheckKey( Keys keyData, SelectionRule.KeyCommand expected )
		{
			SelectionRule.KeyCommand actual = SelectionRule.GetKeyCommand( keyData );
			CaseList.Check( actual == expected, keyData + ": expected " + expected + ", actual " + actual );
		}

		private static string Describe( int[] selectedIndexArray, int nAnchorIndex, int nCurrentIndex )
		{
			return string.Format( "selected [{0}] anchor {1} current {2}",
				string.Join( ", ", selectedIndexArray ), nAnchorIndex, nCurrentIndex );
		}

		private const int ITEM_COUNT = 6;

		// a tree of TREE_HEIGHT shows about ten of LONG_NODE_COUNT nodes
		private const int LONG_NODE_COUNT = 30;
		private const int MIDDLE_NODE_INDEX = 12;
		private const int TREE_WIDTH = 240;
		private const int TREE_HEIGHT = 200;
		private const SelectionRule.MoveDirection UP = SelectionRule.MoveDirection.Up;
		private const SelectionRule.MoveDirection DOWN = SelectionRule.MoveDirection.Down;
		private static readonly bool[] BOOL_ARRAY = new bool[] { false, true };
		private static readonly Keys[] MODIFIER_KEYS_ARRAY =
			new Keys[] { Keys.Control, Keys.Shift, Keys.Control | Keys.Shift };
	}
}
