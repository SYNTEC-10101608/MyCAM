using System.Linq;
using System.Windows.Forms;
using CommonUI.Controls;
using State = CommonUI.Controls.SelectionRule.State;

namespace EditorActionCheck
{
	// AUTO-22189 TEST-6, TEST-7 (rule part): the selection rule shared by the path list and the path tree gives the
	// result of each row of the selection table (click, arrow keys, Ctrl, Shift, Ctrl+Shift, Ctrl+A, Ctrl+R), and
	// without multi selection every modifier acts as a plain click or arrow key and Ctrl+A, Ctrl+R change nothing.
	// The rule is a pure function, so the cases need no main window state.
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
			caseList.Add( "selection rule: without multi selection every modifier acts as a plain click or arrow key",
				CheckSingleSelectModifier );
			caseList.Add( "selection rule: without multi selection Ctrl+A and Ctrl+R change nothing",
				CheckSingleSelectAllAndReverse );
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
		private const SelectionRule.MoveDirection UP = SelectionRule.MoveDirection.Up;
		private const SelectionRule.MoveDirection DOWN = SelectionRule.MoveDirection.Down;
		private static readonly bool[] BOOL_ARRAY = new bool[] { false, true };
	}
}
