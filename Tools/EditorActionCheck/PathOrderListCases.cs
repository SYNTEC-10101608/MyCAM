using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using CommonUI.Controls;
using CommonUI.Theme;
using MyCAM.Data;
using MyCAM.Editor.Dialog;
using MyCAM.Helper;

namespace EditorActionCheck
{
	// AUTO-22189 TEST-11 (list part): the path order list is a ThemedDataGridView with the selection rule and drag
	// reordering on. Dropping on the upper / lower half of a row requests inserting the selected rows before / after
	// it; dropping on a selected row, outside the list, on the scroll bar or the empty area of the list, Esc and a lost
	// mouse capture raise no move and clear the drag; a press on a selected row without a drag selects only that row
	// on release, and a press with Ctrl or Shift only selects and never drags; Ctrl or Shift held down after a plain
	// press and before the drag size cancels the press without a move or a click. The rows follow the shared
	// selection rule with one event per operation and none while the owner fills the list; without a current row the
	// arrow keys start from the first visible row, as in the tree; with both off the list handles the mouse and the
	// keys as a plain DataGridView. A frozen row selected by code is shown without scrolling the list, and a
	// selection set apart from the anchor is scrolled into view below the frozen rows; a row below a hidden one is
	// scrolled into view whole. A selection set by code that changed from the whole one before, also by a row dropped
	// with fewer rows, and has no row in view is shown by the visible selected row nearest to the current row;
	// otherwise, also with every selected row hidden, a current row that moved out of view is shown. The list control
	// on its own needs no main window state. The tool bar of the dialogs takes the click that activates its window,
	// which a plain tool strip drops.
	// AUTO-22189 TEST-8: the order calculations of the path ordering gather the selected paths into one block in their
	// current order and keep the order of the other paths; an insert index on a selected path puts the block before
	// the next other path; one selected path moves as PathOrderAction moves it, and a move that cannot be done keeps
	// the order. The tube direction of the machine gives the cylinder axis, Z without
	// one. The calculations are pure functions and need no main window state.
	internal static class PathOrderListCases
	{
		public static void Add( CaseList caseList )
		{
			caseList.Add( "path order list: off by default the list selects as a plain DataGridView",
				CheckDefaultOff );
			caseList.Add( "path order list: clicks and keys with Ctrl and Shift follow the selection rule",
				CheckSelectionRule );
			caseList.Add( "path order list: without a current row the arrow keys start from the first visible row",
				CheckMoveFromFirstShown );
			caseList.Add( "path order list: a frozen row selected by code is shown without scrolling to it",
				CheckFrozenRowSelected );
			caseList.Add( "path order list: a row out of view below a hidden row is scrolled into view whole",
				CheckShownPastHiddenRow );
			caseList.Add( "path order list: a selection that loses a row to fewer rows is shown",
				CheckShownAfterFewerRows );
			caseList.Add( "path order list: the selected row nearest to the current row is shown, hidden ones skipped",
				CheckNearestSelectedShown );
			caseList.Add( "path order list: a selection with a row in view shows the current row that moved",
				CheckCurrentShownWithSelectionInView );
			caseList.Add( "path order list: the selection of the default handling is undone", CheckDefaultUndone );
			caseList.Add( "path order list: Home, End, PageUp, PageDown and Space do nothing", CheckDeniedKeys );
			caseList.Add( "path order list: one selection event per operation, none inside BeginFill",
				CheckSelectionEvent );
			caseList.Add( "path order list drag: the upper / lower half of a row inserts before / after it",
				CheckDropHalf );
			caseList.Add( "path order list drag: a selected row, outside the list, Esc and a lost capture move nothing",
				CheckDropRejected );
			caseList.Add( "path order list drag: the scroll bar and the empty area of the list move nothing",
				CheckDropOffRows );
			caseList.Add( "path order list drag: a press on a selected row without a drag selects only that row",
				CheckPressWithoutDrag );
			caseList.Add( "path order list drag: a press with Ctrl or Shift only selects and does not drag",
				CheckModifierPressNoDrag );
			caseList.Add( "path order list drag: Ctrl or Shift pressed before the drag size cancels a plain press",
				CheckModifierBeforeDrag );
			caseList.Add( "path order list drag: the wheel and the bottom edge scroll and the insert position follows",
				CheckDragScroll );
			caseList.Add( "path order list drag: the auto scroll steps over hidden rows and stops at frozen ones",
				CheckDragScrollSkipsRows );
			caseList.Add( "path order list drag: the insert line is drawn in the accent color", CheckInsertLine );
			caseList.Add( "path order tool bar: a click on an item of an inactive window is not dropped",
				CheckToolBarClickThrough );
			caseList.Add( "path order calculation: a block move keeps the current order inside the block",
				CheckBlockMove );
			caseList.Add( "path order calculation: an insert index on a selected path goes before the next other path",
				CheckBlockMoveOnSelected );
			caseList.Add( "path order calculation: a move it cannot do keeps the order", CheckOrderKept );
			caseList.Add( "path order calculation: the sorted paths merge at the first selected path",
				CheckMergeSorted );
			caseList.Add( "path order calculation: one selected path moves as PathOrderAction moves it",
				CheckSingleAsAction );
			caseList.Add( "path order calculation: several selected paths gather into one block", CheckSeveralGather );
			caseList.Add( "path order calculation: the tube direction gives the cylinder axis, Z without one",
				CheckCylinderAxis );
		}

		// the same mouse and key input on a plain DataGridView and on the list with both options off
		private static void CheckDefaultOff()
		{
			using( ListFixture fixture = new ListFixture( ROW_COUNT, false ) )
			using( ListFixture plainFixture = new ListFixture( ROW_COUNT, false, new DataGridView() ) ) {
				ThemedDataGridView list = fixture.List;
				CaseList.Check( list.IsSelectionRuleEnabled == false && list.IsDragReorderEnabled == false,
					"the selection rule or the drag reordering is on by default" );
				foreach( ListFixture each in new ListFixture[] { fixture, plainFixture } ) {
					each.MouseDown( 2 );
					each.MouseMove( each.GetUpperPoint( 0 ) );
					each.MouseUp( each.GetUpperPoint( 0 ) );
					each.Press( Keys.Down );
					each.Press( Keys.Control | Keys.R );
				}
				List<int> plainIndexList = plainFixture.GetShownSelection();
				List<int> actualIndexList = fixture.GetShownSelection();
				CaseList.Check( actualIndexList.SequenceEqual( plainIndexList ), "expected the selection ["
					+ string.Join( ", ", plainIndexList ) + "] of a plain list, actual ["
					+ string.Join( ", ", actualIndexList ) + "]" );
				fixture.CheckEventCount( "input with both options off", 0, 0 );
			}
		}

		private static void CheckSelectionRule()
		{
			using( ListFixture fixture = new ListFixture( ROW_COUNT, true ) ) {
				fixture.MouseDown( 1 );
				fixture.MouseUp( fixture.GetCenterPoint( 1 ) );
				fixture.CheckSelection( "click 1", 1 );
				fixture.Click( 4, true, false );
				fixture.CheckSelection( "Ctrl+click 4", 1, 4 );
				fixture.Click( 2, true, true );
				fixture.CheckSelection( "Ctrl+Shift+click 2 adds the range from the anchor 4", 1, 2, 3, 4 );
				fixture.Click( 5, false, true );
				fixture.CheckSelection( "Shift+click 5 replaces by the range from the anchor 4", 4, 5 );
				fixture.Press( Keys.Shift | Keys.Up );
				fixture.Press( Keys.Shift | Keys.Up );
				fixture.CheckSelection( "Shift+Up twice from 5", 3, 4 );
				fixture.Press( Keys.Control | Keys.Up );
				fixture.CheckSelection( "Ctrl+Up to 2", 2, 3, 4 );
				fixture.Press( Keys.Down );
				fixture.CheckSelection( "Down", 3 );
				fixture.Press( Keys.Alt | Keys.Down );
				fixture.CheckSelection( "Alt+Down keeps the selection", 3 );
				fixture.Press( Keys.Control | Keys.A );
				fixture.CheckSelection( "Ctrl+A", 0, 1, 2, 3, 4, 5 );
				fixture.Press( Keys.Control | Keys.R );
				fixture.CheckSelection( "Ctrl+R on all" );

				// a selection set by code moves the arrow keys to its last row, as in the tree
				fixture.List.SetSelectedRowIndexes( new int[] { 1, 2 } );
				fixture.Press( Keys.Down );
				fixture.CheckSelection( "Down after selecting 1 and 2 by code", 3 );
			}
		}

		// the same as the tree: a list scrolled to the middle starts from its first visible row, not from the first row
		private static void CheckMoveFromFirstShown()
		{
			using( ListFixture fixture = new ListFixture( LONG_ROW_COUNT, true ) ) {
				ThemedDataGridView list = fixture.List;
				foreach( Keys keyData in new Keys[] { Keys.Down, Keys.Up, Keys.Control | Keys.Down,
					Keys.Shift | Keys.Down } ) {
					list.SetSelectedRowIndexes( new int[ 0 ] );
					list.FirstDisplayedScrollingRowIndex = MIDDLE_ROW_INDEX;
					fixture.Press( keyData );
					fixture.CheckSelection( keyData + " without a current row", MIDDLE_ROW_INDEX );
					CaseList.Check( list.FirstDisplayedScrollingRowIndex == MIDDLE_ROW_INDEX, keyData
						+ ": expected the first visible row " + MIDDLE_ROW_INDEX + ", actual "
						+ list.FirstDisplayedScrollingRowIndex );
				}
				fixture.Press( Keys.Down );
				fixture.CheckSelection( "Down after starting from the first visible row", MIDDLE_ROW_INDEX + 1 );
			}
		}

		// a frozen row stays in view above the scrolling rows, which a DataGridView cannot scroll to; the scrolling
		// rows are shown below the frozen ones, also by a selection apart from the anchor
		private static void CheckFrozenRowSelected()
		{
			using( ListFixture fixture = new ListFixture( LONG_ROW_COUNT, true ) ) {
				ThemedDataGridView list = fixture.List;
				list.Rows[ 0 ].Frozen = true;
				list.SetSelectedRowIndexes( new int[] { MIDDLE_ROW_INDEX } );
				list.FirstDisplayedScrollingRowIndex = MIDDLE_ROW_INDEX;
				foreach( int nRowIndex in new int[] { 0, 1, MIDDLE_ROW_INDEX, LONG_ROW_COUNT - 1, 0 } ) {
					string szOperation = "selecting row " + nRowIndex + " by code";
					int nFirstShownBefore = list.FirstDisplayedScrollingRowIndex;
					try {
						list.SetSelectedRowIndexes( new int[] { nRowIndex } );
					}
					catch( InvalidOperationException ex ) {
						CaseList.Check( false, szOperation + " threw " + ex.Message );
					}
					fixture.CheckSelection( szOperation, nRowIndex );
					fixture.CheckRowShown( szOperation, nRowIndex );

					// the frozen row is in view already, so the scrolling rows stay
					if( nRowIndex == 0 ) {
						CaseList.Check( list.FirstDisplayedScrollingRowIndex == nFirstShownBefore, szOperation
							+ " scrolled the first scrolling row from " + nFirstShownBefore + " to "
							+ list.FirstDisplayedScrollingRowIndex );
					}
				}

				// the anchor and the current row stay on row 1 while the selection goes below the shown rows, which
				// the list scrolls to by itself, without a new current cell
				list.SetSelectedRowIndexes( new int[] { 1 } );
				list.SetSelectedRowIndexes( new int[] { MIDDLE_ROW_INDEX }, 1 );
				string szApartOperation = "selecting a row below the shown rows apart from the anchor";
				fixture.CheckSelection( szApartOperation, MIDDLE_ROW_INDEX );
				fixture.CheckRowShown( szApartOperation, MIDDLE_ROW_INDEX );
				CaseList.Check( list.GetAnchorRowIndex() == 1, "the anchor moved to row " + list.GetAnchorRowIndex() );
			}
		}

		// the shown rows are counted as rows, not as indexes: with a hidden row the row that would start the view by
		// index is the hidden one, which a DataGridView cannot scroll to
		private static void CheckShownPastHiddenRow()
		{
			using( ListFixture fixture = new ListFixture( LONG_ROW_COUNT, true ) ) {
				ThemedDataGridView list = fixture.List;
				list.SetSelectedRowIndexes( new int[] { 1 } );
				list.FirstDisplayedScrollingRowIndex = 1;
				Application.DoEvents();
				int nShownCount = list.DisplayedRowCount( false );
				int nTargetIndex = nShownCount * 2 + 5;
				int nHiddenIndex = nTargetIndex - nShownCount + 1;
				CaseList.Check( nTargetIndex < LONG_ROW_COUNT, "the list shows " + nShownCount + " rows, too many for "
					+ "a hidden row below them" );
				list.Rows[ nHiddenIndex ].Visible = false;

				// the anchor stays on row 1, so the selection alone is scrolled to
				list.SetSelectedRowIndexes( new int[] { nTargetIndex }, 1 );
				string szOperation = "selecting row " + nTargetIndex + " below the hidden row " + nHiddenIndex;
				fixture.CheckSelection( szOperation, nTargetIndex );
				fixture.CheckRowShown( szOperation, nTargetIndex );
			}
		}

		// rows rebuilt fewer drop a selected row: the selection set again is compared with the whole one before, not
		// with the part left in the fewer rows, so the selected row left out of view is shown; the same selection set
		// again on the same rows keeps the shown rows
		private static void CheckShownAfterFewerRows()
		{
			using( ListFixture fixture = new ListFixture( FEWER_ROW_COUNT + 1, true ) ) {
				ThemedDataGridView list = fixture.List;
				fixture.ShowFewRows();
				int[] selectedIndexArray = { FEWER_SELECTED_INDEX, FEWER_ROW_COUNT };
				list.SetSelectedRowIndexes( selectedIndexArray, FEWER_SELECTED_INDEX );
				fixture.ScrollTo( 0 );

				// the same rows and selection, e.g. after a layer
				using( list.BeginFill() ) {
					fixture.FillRows( FEWER_ROW_COUNT + 1 );
					list.SetSelectedRowIndexes( selectedIndexArray, FEWER_SELECTED_INDEX );
				}
				CaseList.Check( list.FirstDisplayedScrollingRowIndex == 0, "the same selection on the same rows "
					+ "scrolled the list to row " + list.FirstDisplayedScrollingRowIndex );

				// the last selected row goes away with the last row
				using( list.BeginFill() ) {
					fixture.FillRows( FEWER_ROW_COUNT );
					list.SetSelectedRowIndexes( new int[] { FEWER_SELECTED_INDEX }, FEWER_SELECTED_INDEX );
				}
				string szOperation = "one row fewer without the selected row " + FEWER_ROW_COUNT;
				fixture.CheckSelection( szOperation, FEWER_SELECTED_INDEX );
				fixture.CheckRowShown( szOperation, FEWER_SELECTED_INDEX );
			}
		}

		// selected rows out of view are shown by the one nearest to the current row, here the unselected anchor given
		// with them; a hidden row cannot be shown and is left out, and with every selected row hidden the current row
		// that moved is shown instead
		private static void CheckNearestSelectedShown()
		{
			using( ListFixture fixture = new ListFixture( LONG_ROW_COUNT, true ) ) {
				ThemedDataGridView list = fixture.List;
				fixture.ShowFewRows();
				int[][] selectionArray = { new[] { 5, 15 }, new[] { 5, 15 }, new[] { 8, 12 }, new[] { 8 } };
				int[] currentArray = { 12, 10, 9, 12 };
				int[] expectedArray = { 15, 5, 12, 12 };
				for( int i = 0; i < selectionArray.Length; i++ ) {
					fixture.ResetToFirstRow();
					list.Rows[ HIDDEN_ROW_INDEX ].Visible = i < 2;
					list.SetSelectedRowIndexes( selectionArray[ i ], currentArray[ i ] );
					string szOperation = "selecting [" + string.Join( ", ", selectionArray[ i ] )
						+ "] with the current row " + currentArray[ i ]
						+ ( i < 2 ? string.Empty : " and row " + HIDDEN_ROW_INDEX + " hidden" );
					fixture.CheckSelection( szOperation, selectionArray[ i ] );
					fixture.CheckRowShown( szOperation, expectedArray[ i ] );
				}
			}
		}

		// a selected row already in view leaves the selected rows as they are, so the current row that moved out of
		// view is shown instead of a selected row
		private static void CheckCurrentShownWithSelectionInView()
		{
			using( ListFixture fixture = new ListFixture( LONG_ROW_COUNT, true ) ) {
				ThemedDataGridView list = fixture.List;
				fixture.ShowFewRows();
				fixture.ResetToFirstRow();
				list.SetSelectedRowIndexes( new int[] { 1, 15 }, 12 );
				string szOperation = "selecting [1, 15] with the current row moved to 12";
				fixture.CheckSelection( szOperation, 1, 15 );
				fixture.CheckRowShown( szOperation, 12 );
			}
		}

		// focus, navigation keys and adding rows select rows in a DataGridView by itself
		private static void CheckDefaultUndone()
		{
			using( ListFixture fixture = new ListFixture( ROW_COUNT, true ) ) {
				fixture.List.SetSelectedRowIndexes( new int[] { 1, 3 } );
				fixture.ResetEventCount();
				fixture.List.Focus();
				foreach( Keys keyData in new Keys[] { Keys.Home, Keys.End, Keys.PageUp, Keys.Right, Keys.Space } ) {
					fixture.Press( keyData );
					fixture.CheckSelection( keyData.ToString(), 1, 3 );
				}
				fixture.List.Rows.Add( "added" );
				fixture.CheckSelection( "a row added", 1, 3 );
				fixture.List.ClearSelection();
				fixture.CheckSelection( "ClearSelection of the base", 1, 3 );
				fixture.CheckEventCount( "selection of the default handling", 0, 0 );
			}
		}

		// AUTO-22189: the keys the rule does not define neither select nor move the current cell
		private static void CheckDeniedKeys()
		{
			Keys[] deniedKeys = new Keys[] { Keys.Home, Keys.End, Keys.PageUp, Keys.PageDown, Keys.Space };
			Keys[] modifiers = new Keys[] { Keys.None, Keys.Control, Keys.Shift, Keys.Control | Keys.Shift };
			using( ListFixture fixture = new ListFixture( ROW_COUNT, true ) ) {
				ThemedDataGridView list = fixture.List;
				list.Focus();
				fixture.Click( 2, false, false );
				fixture.ResetEventCount();
				foreach( Keys keyCode in deniedKeys ) {
					foreach( Keys modifier in modifiers ) {
						Keys keyData = keyCode | modifier;
						fixture.Press( keyData );
						fixture.CheckSelection( keyData.ToString(), 2 );
						int nCurrentRowIndex = list.CurrentCell == null ? -1 : list.CurrentCell.RowIndex;
						CaseList.Check( nCurrentRowIndex == 2, "after " + keyData
							+ " expected the current row 2, actual " + nCurrentRowIndex );
					}
				}
				fixture.CheckEventCount( "keys the rule does not define", 0, 0 );
				fixture.Press( Keys.Down );
				fixture.CheckSelection( "Down after those keys moves on from row 2", 3 );
			}
		}

		private static void CheckSelectionEvent()
		{
			using( ListFixture fixture = new ListFixture( ROW_COUNT, true ) ) {
				fixture.Click( 1, false, false );
				fixture.CheckEventCount( "click", 1, 0 );
				fixture.Click( 1, false, false );
				fixture.CheckEventCount( "click the only selected row", 0, 0 );
				fixture.Click( 4, false, true );
				fixture.CheckEventCount( "Shift+click", 1, 0 );
				fixture.Press( Keys.Control | Keys.A );
				fixture.CheckEventCount( "Ctrl+A", 1, 0 );
				fixture.List.SetSelectedRowIndexes( new int[] { 0, 1, 2, 3, 4, 5 } );
				fixture.CheckEventCount( "setting the same selection", 0, 0 );
				fixture.List.SetSelectedRowIndexes( new int[] { 2 } );
				fixture.CheckEventCount( "setting another selection", 1, 0 );

				// the owner rebuilds the rows and sets the same selection: no event, and the anchor 1 stays
				fixture.Click( 3, false, false );
				fixture.Click( 1, true, false );
				fixture.ResetEventCount();
				using( fixture.List.BeginFill() ) {
					using( fixture.List.BeginFill() ) {
						fixture.FillRows( ROW_COUNT );
					}
					fixture.List.SetSelectedRowIndexes( new int[] { 3, 1 } );
				}
				fixture.CheckEventCount( "rebuilding and selecting the same rows inside BeginFill", 0, 0 );
				fixture.CheckSelection( "after the fill", 1, 3 );
				fixture.Click( 5, false, true );
				fixture.CheckSelection( "Shift+click 5 after the fill keeps the anchor 1", 1, 2, 3, 4, 5 );
				fixture.ResetEventCount();
				using( fixture.List.BeginFill() ) {
					fixture.List.SetSelectedRowIndexes( new int[] { 0 } );
				}
				fixture.CheckEventCount( "selecting other rows inside BeginFill", 0, 0 );
				fixture.CheckSelection( "after selecting other rows inside BeginFill", 0 );

				// a fill that sets no selection shows the one before it; disposing twice ends it once
				fixture.Click( 2, false, false );
				IDisposable fill = fixture.List.BeginFill();
				fixture.FillRows( ROW_COUNT );
				fill.Dispose();
				fill.Dispose();
				fixture.CheckSelection( "after a fill setting no selection", 2 );
				fixture.ResetEventCount();
				fixture.Click( 4, false, false );
				fixture.CheckEventCount( "click after the fill was disposed twice", 1, 0 );
			}
		}

		private static void CheckDropHalf()
		{
			using( ListFixture fixture = new ListFixture( ROW_COUNT, true ) ) {
				fixture.Click( 2, false, false );
				fixture.ResetEventCount();
				fixture.Drag( 2, fixture.GetUpperPoint( 0 ) );
				fixture.CheckDrag( "upper half of 0", 0, Cursors.Default );
				fixture.Drop( fixture.GetUpperPoint( 0 ) );
				fixture.CheckMove( "upper half of 0", new int[] { 2 }, 0 );
				fixture.Drag( 2, fixture.GetLowerPoint( 4 ) );
				fixture.CheckDrag( "lower half of 4", 5, Cursors.Default );
				fixture.Drop( fixture.GetLowerPoint( 4 ) );
				fixture.CheckMove( "lower half of 4", new int[] { 2 }, 5 );
				fixture.Drag( 2, fixture.GetLowerPoint( ROW_COUNT - 1 ) );
				fixture.Drop( fixture.GetLowerPoint( ROW_COUNT - 1 ) );
				fixture.CheckMove( "lower half of the last row", new int[] { 2 }, ROW_COUNT );

				// dragging a selected row of several moves them all, in ascending order
				fixture.Click( 3, false, false );
				fixture.Click( 1, true, false );
				fixture.ResetEventCount();
				fixture.Drag( 3, fixture.GetLowerPoint( 0 ) );
				fixture.CheckDrag( "lower half of 0 with 3 and 1 selected", 1, Cursors.Default );
				fixture.Drop( fixture.GetLowerPoint( 0 ) );
				fixture.CheckMove( "lower half of 0 with 3 and 1 selected", new int[] { 1, 3 }, 1 );
				fixture.CheckSelection( "after the drop", 1, 3 );
				fixture.CheckCleared( "after the drop" );
			}
		}

		private static void CheckDropRejected()
		{
			using( ListFixture fixture = new ListFixture( ROW_COUNT, true ) ) {
				fixture.Click( 1, false, false );
				fixture.Click( 3, true, false );
				fixture.ResetEventCount();

				// on a selected row
				fixture.Drag( 3, fixture.GetLowerPoint( 1 ) );
				fixture.CheckDrag( "on the selected 1", SelectionRule.NO_INDEX, Cursors.No );
				fixture.Drop( fixture.GetLowerPoint( 1 ) );
				fixture.CheckMove( "on the selected 1", null, 0 );
				fixture.CheckCleared( "after a drop on a selected row" );

				// outside the list, after the insert line was shown
				Point outsidePoint = new Point( fixture.List.Width + 20, fixture.GetUpperPoint( 4 ).Y );
				fixture.Drag( 3, fixture.GetUpperPoint( 4 ) );
				fixture.MouseMove( outsidePoint );
				fixture.CheckDrag( "outside the list", SelectionRule.NO_INDEX, Cursors.No );
				fixture.Drop( outsidePoint );
				fixture.CheckMove( "outside the list", null, 0 );
				fixture.CheckCleared( "after a drop outside the list" );

				// Esc before the release
				fixture.Drag( 3, fixture.GetUpperPoint( 4 ) );
				bool isHandled = Reflect.Invoke<bool>( fixture.List, "ProcessDialogKey", Keys.Escape );
				CaseList.Check( isHandled, "Esc during the drag was left to the dialog" );
				fixture.CheckCleared( "after Esc" );
				fixture.MouseMove( fixture.GetUpperPoint( 5 ) );
				fixture.Drop( fixture.GetUpperPoint( 5 ) );
				fixture.CheckMove( "release after Esc", null, 0 );
				fixture.CheckSelection( "after Esc", 1, 3 );
				isHandled = Reflect.Invoke<bool>( fixture.List, "ProcessDialogKey", Keys.Escape );
				CaseList.Check( isHandled == false, "Esc without a drag was not left to the dialog" );

				// another window takes the mouse
				fixture.Drag( 3, fixture.GetUpperPoint( 4 ) );
				fixture.List.Capture = false;
				Reflect.Invoke( fixture.List, "OnMouseCaptureChanged", EventArgs.Empty );
				fixture.CheckCleared( "after the capture was lost" );
				fixture.Drop( fixture.GetUpperPoint( 4 ) );
				fixture.CheckMove( "release after the capture was lost", null, 0 );

				// the drag can start again
				fixture.Drag( 3, fixture.GetUpperPoint( 5 ) );
				fixture.Drop( fixture.GetUpperPoint( 5 ) );
				fixture.CheckMove( "drag again", new int[] { 1, 3 }, 5 );
			}
		}

		// only the cells and the header of a row take a drop, so the scroll bar and the empty area right of the columns
		// and below the last row do not
		private static void CheckDropOffRows()
		{
			using( ListFixture fixture = new ListFixture( LONG_ROW_COUNT, true ) ) {
				ThemedDataGridView list = fixture.List;
				fixture.Click( 0, false, false );
				fixture.ResetEventCount();
				Point rowPoint = fixture.GetUpperPoint( 3 );
				bool isOnScrollBar = list.Controls.OfType<VScrollBar>()
					.Any( scrollBar => scrollBar.Visible && scrollBar.Bounds.Contains( SCROLL_BAR_X, rowPoint.Y ) );
				CaseList.Check( isOnScrollBar, "the point " + SCROLL_BAR_X + " is not on the vertical scroll bar" );
				foreach( int nX in new int[] { SCROLL_BAR_X, EMPTY_AREA_X } ) {
					string szLabel = nX == SCROLL_BAR_X ? "on the vertical scroll bar" : "right of the columns";
					Point offRowPoint = new Point( nX, rowPoint.Y );
					fixture.Drag( 0, rowPoint );
					fixture.MouseMove( offRowPoint );
					fixture.CheckDrag( szLabel, SelectionRule.NO_INDEX, Cursors.No );
					fixture.Drop( offRowPoint );
					fixture.CheckMove( szLabel, null, 0 );
					fixture.CheckCleared( "after a drop " + szLabel );
				}
			}
			using( ListFixture fixture = new ListFixture( ROW_COUNT, true ) ) {
				fixture.Click( 0, false, false );
				fixture.ResetEventCount();
				Point belowPoint = new Point( POINT_X, fixture.GetLowerPoint( ROW_COUNT - 1 ).Y + 10 );
				fixture.Drag( 0, belowPoint );
				fixture.CheckDrag( "below the last row", SelectionRule.NO_INDEX, Cursors.No );
				fixture.Drop( belowPoint );
				fixture.CheckMove( "below the last row", null, 0 );
				fixture.CheckCleared( "after a drop below the last row" );
			}
		}

		private static void CheckPressWithoutDrag()
		{
			using( ListFixture fixture = new ListFixture( ROW_COUNT, true ) ) {
				fixture.Click( 1, false, false );
				fixture.Click( 3, true, false );
				fixture.ResetEventCount();
				fixture.MouseDown( 3 );
				fixture.CheckSelection( "pressing the selected 3", 1, 3 );

				// within the drag size the press stays a click
				Point centerPoint = fixture.GetCenterPoint( 3 );
				fixture.MouseMove( new Point( centerPoint.X + 1, centerPoint.Y + 1 ) );
				fixture.MouseUp( centerPoint );
				fixture.CheckSelection( "releasing the selected 3", 3 );
				fixture.CheckEventCount( "press and release on the selected 3", 1, 0 );

				// a press on an unselected row selects it at once
				fixture.MouseDown( 0 );
				fixture.CheckSelection( "pressing the unselected 0", 0 );
				fixture.MouseUp( fixture.GetCenterPoint( 0 ) );
				fixture.CheckEventCount( "press and release on the unselected 0", 1, 0 );
			}

			// without the drag reordering a press on a selected row selects only that row at once
			using( ListFixture fixture = new ListFixture( ROW_COUNT, true ) ) {
				fixture.List.IsDragReorderEnabled = false;
				fixture.Click( 1, false, false );
				fixture.Click( 3, true, false );
				fixture.MouseDown( 3 );
				fixture.CheckSelection( "pressing the selected 3 without the drag reordering", 3 );
				fixture.MouseUp( fixture.GetCenterPoint( 3 ) );
			}
		}

		// the mouse handler only adds the modifier keys, which a program cannot press on the hidden desktop; the mouse
		// stays off the row borders, where the default handling of the move shows the row resize cursor
		private static void CheckModifierPressNoDrag()
		{
			using( ListFixture fixture = new ListFixture( ROW_COUNT, true ) ) {
				fixture.Click( 1, false, false );
				fixture.ResetEventCount();
				fixture.PressWithModifier( 3, true, false );
				fixture.CheckSelection( "Ctrl+press 3", 1, 3 );
				fixture.MouseMove( fixture.GetCenterPoint( 0 ) );
				CaseList.Check( Reflect.GetField<bool>( fixture.List, "m_isDragging" ) == false,
					"a move after Ctrl+press 3 started a drag" );
				fixture.Drop( fixture.GetCenterPoint( 0 ) );
				fixture.CheckMove( "release after Ctrl+press 3", null, 0 );
				fixture.CheckSelection( "after the release of Ctrl+press 3", 1, 3 );
				fixture.CheckCleared( "after the release of Ctrl+press 3" );
				fixture.PressWithModifier( 4, false, true );
				fixture.CheckSelection( "Shift+press 4", 3, 4 );
				fixture.MouseMove( fixture.GetCenterPoint( 0 ) );
				fixture.Drop( fixture.GetCenterPoint( 0 ) );
				fixture.CheckMove( "release after Shift+press 4", null, 0 );
				fixture.CheckSelection( "after the release of Shift+press 4", 3, 4 );
				fixture.CheckCleared( "after the release of Shift+press 4" );

				// a plain press drags the rows selected so far
				fixture.Drag( 4, fixture.GetUpperPoint( 0 ) );
				fixture.Drop( fixture.GetUpperPoint( 0 ) );
				fixture.CheckMove( "a plain drag after them", new int[] { 3, 4 }, 0 );
			}
		}

		// a plain press on a selected row of a multiple selection, then Ctrl or Shift held down while the mouse passes
		// the drag size; the mouse handler only adds the modifier keys, which a program cannot press on the hidden
		// desktop
		private static void CheckModifierBeforeDrag()
		{
			using( ListFixture fixture = new ListFixture( ROW_COUNT, true ) ) {
				fixture.Click( 1, false, false );
				fixture.Click( 3, true, false );
				fixture.ResetEventCount();
				CheckModifierCancelsPress( fixture, true, false, "Ctrl" );
				CheckModifierCancelsPress( fixture, false, true, "Shift" );

				// a plain press still drags the rows selected so far
				fixture.Drag( 3, fixture.GetUpperPoint( 0 ) );
				fixture.Drop( fixture.GetUpperPoint( 0 ) );
				fixture.CheckMove( "a plain drag after them", new int[] { 1, 3 }, 0 );
			}
		}

		private static void CheckModifierCancelsPress( ListFixture fixture, bool isCtrl, bool isShift, string szKey )
		{
			string szOperation = szKey + " before the drag size";

			// off the row borders, where the default handling of the move after the press shows the row resize cursor
			Point dropPoint = fixture.GetCenterPoint( 0 );
			fixture.MouseDown( 3 );
			fixture.MoveWithModifier( dropPoint, isCtrl, isShift );
			fixture.CheckCleared( szOperation );

			// the rest of the gesture is not a drag either, and the release is no click on the pressed row
			fixture.MouseMove( dropPoint );
			fixture.Drop( dropPoint );
			fixture.CheckMove( "release after " + szOperation, null, 0 );
			fixture.CheckSelection( "after the release of " + szOperation, 1, 3 );
			fixture.CheckEventCount( "the gesture with " + szOperation, 0, 0 );
			fixture.CheckCleared( "after the release of " + szOperation );
		}

		private static void CheckDragScroll()
		{
			using( ListFixture fixture = new ListFixture( LONG_ROW_COUNT, true ) ) {
				ThemedDataGridView list = fixture.List;
				fixture.Click( 0, false, false );
				Point middlePoint = fixture.GetUpperPoint( 3 );
				fixture.Drag( 0, middlePoint );
				fixture.CheckDrag( "upper half of 3", 3, Cursors.Default );
				int nFirstIndex = list.FirstDisplayedScrollingRowIndex;
				Reflect.Invoke( list, "OnMouseWheel", new MouseEventArgs( MouseButtons.Left, 0,
					middlePoint.X, middlePoint.Y, -WHEEL_DELTA ) );
				int nScrolledIndex = list.FirstDisplayedScrollingRowIndex;
				CaseList.Check( nScrolledIndex > nFirstIndex, "the wheel did not scroll from the first row "
					+ nFirstIndex );
				int nExpectedIndex = list.HitTest( middlePoint.X, middlePoint.Y ).RowIndex;
				fixture.CheckDrag( "after the wheel", nExpectedIndex, Cursors.Default );

				// at the bottom edge the timer scrolls one row per tick
				Point bottomPoint = new Point( middlePoint.X, list.ClientSize.Height - 1 );
				fixture.MouseMove( bottomPoint );
				Timer timer = Reflect.GetField<Timer>( list, "m_AutoScrollTimer" );
				CaseList.Check( timer.Enabled, "the auto scroll did not start at the bottom edge" );
				Reflect.Invoke( list, "AutoScrollTimer_Tick", timer, EventArgs.Empty );
				CaseList.Check( list.FirstDisplayedScrollingRowIndex == nScrolledIndex + 1, "expected the first row "
					+ ( nScrolledIndex + 1 ) + " after a tick, actual " + list.FirstDisplayedScrollingRowIndex );
				fixture.MouseMove( middlePoint );
				CaseList.Check( timer.Enabled == false, "the auto scroll did not stop away from the edges" );
				nExpectedIndex = list.HitTest( middlePoint.X, middlePoint.Y ).RowIndex;
				fixture.Drop( middlePoint );
				fixture.CheckMove( "after scrolling", new int[] { 0 }, nExpectedIndex );
				CaseList.Check( timer.Enabled == false, "the auto scroll runs after the drop" );
			}
		}

		// a frozen or hidden row cannot start the view, so the auto scroll steps over the hidden rows and stops at the
		// frozen ones
		private static void CheckDragScrollSkipsRows()
		{
			using( ListFixture fixture = new ListFixture( LONG_ROW_COUNT, true ) ) {
				ThemedDataGridView list = fixture.List;
				list.Rows[ 0 ].Frozen = true;
				list.FirstDisplayedScrollingRowIndex = MIDDLE_ROW_INDEX;
				Application.DoEvents();
				int nHiddenIndex = MIDDLE_ROW_INDEX + 1;
				list.Rows[ nHiddenIndex ].Visible = false;
				int nDraggedIndex = MIDDLE_ROW_INDEX + 3;
				fixture.Click( nDraggedIndex, false, false );
				Point middlePoint = fixture.GetUpperPoint( nDraggedIndex + 1 );
				fixture.Drag( nDraggedIndex, middlePoint );
				Timer timer = Reflect.GetField<Timer>( list, "m_AutoScrollTimer" );

				// down over the hidden row
				fixture.MouseMove( new Point( middlePoint.X, list.ClientSize.Height - 1 ) );
				TickAutoScroll( list, timer, "over the hidden row" );
				CaseList.Check( list.FirstDisplayedScrollingRowIndex == nHiddenIndex + 1, "expected the first row "
					+ ( nHiddenIndex + 1 ) + " after a tick over the hidden row " + nHiddenIndex + ", actual "
					+ list.FirstDisplayedScrollingRowIndex );

				// up to the frozen row, which the scrolling rows cannot start at
				list.FirstDisplayedScrollingRowIndex = 1;
				Application.DoEvents();
				fixture.MouseMove( new Point( middlePoint.X, list.ColumnHeadersHeight + 1 ) );
				TickAutoScroll( list, timer, "at the frozen row" );
				CaseList.Check( list.FirstDisplayedScrollingRowIndex == 1, "expected the first row 1 below the frozen "
					+ "row, actual " + list.FirstDisplayedScrollingRowIndex );
				fixture.Drop( new Point( middlePoint.X, list.ClientSize.Height + 10 ) );
				fixture.CheckCleared( "the drop after the auto scroll" );
			}
		}

		private static void TickAutoScroll( ThemedDataGridView list, Timer timer, string szOperation )
		{
			CaseList.Check( timer.Enabled, "the auto scroll did not start " + szOperation );
			try {
				Reflect.Invoke( list, "AutoScrollTimer_Tick", timer, EventArgs.Empty );
			}
			catch( Exception ex ) {
				Exception innerException = ex.InnerException ?? ex;
				CaseList.Check( false, "the auto scroll " + szOperation + " threw " + innerException.Message );
			}
		}

		private static void CheckInsertLine()
		{
			using( ListFixture fixture = new ListFixture( ROW_COUNT, true ) ) {
				ThemedDataGridView list = fixture.List;
				fixture.Click( 0, false, false );
				fixture.Drag( 0, fixture.GetUpperPoint( 3 ) );
				int nLineY = list.GetRowDisplayRectangle( 3, false ).Top;
				int nX = list.ClientSize.Width / 2;
				Color lineColor = GetPixel( list, nX, nLineY );
				CaseList.Check( lineColor.ToArgb() == ThemeColors.ACCENT.ToArgb(),
					"expected the insert line in the accent color, actual " + lineColor );
				fixture.Drop( fixture.GetUpperPoint( 3 ) );
				lineColor = GetPixel( list, nX, nLineY );
				CaseList.Check( lineColor.ToArgb() != ThemeColors.ACCENT.ToArgb(),
					"the insert line stays after the drop" );
			}
		}

		// the spec example: P4 and P2 selected in this order and dropped before P5 keep their current order
		private static void CheckBlockMove()
		{
			CheckOrder( "the spec example", PathOrderHelper.MoveBlock( PATH_ID_ARRAY, IDs( "P4", "P2" ), 4 ),
				"P1", "P3", "P2", "P4", "P5", "P6" );
			CheckOrder( "P3 and P5 before the first path",
				PathOrderHelper.MoveBlock( PATH_ID_ARRAY, IDs( "P5", "P3" ), 0 ),
				"P3", "P5", "P1", "P2", "P4", "P6" );
			CheckOrder( "P1 and P2 after the last path",
				PathOrderHelper.MoveBlock( PATH_ID_ARRAY, IDs( "P1", "P2" ), PATH_ID_ARRAY.Length ),
				"P3", "P4", "P5", "P6", "P1", "P2" );
			CheckOrder( "P2 and P3 right after themselves",
				PathOrderHelper.MoveBlock( PATH_ID_ARRAY, IDs( "P2", "P3" ), 3 ),
				PATH_ID_ARRAY );
			CheckOrder( "all paths after the last path",
				PathOrderHelper.MoveBlock( PATH_ID_ARRAY, PATH_ID_ARRAY, PATH_ID_ARRAY.Length ), PATH_ID_ARRAY );
		}

		// the selected paths leave their places, so the block goes before the first other path from the index on
		private static void CheckBlockMoveOnSelected()
		{
			CheckOrder( "P2 and P4 on the lower half of P1, before the selected P2",
				PathOrderHelper.MoveBlock( PATH_ID_ARRAY, IDs( "P4", "P2" ), 1 ),
				"P1", "P2", "P4", "P3", "P5", "P6" );
			CheckOrder( "P2 and P4 on the lower half of P3, before the selected P4",
				PathOrderHelper.MoveBlock( PATH_ID_ARRAY, IDs( "P2", "P4" ), 3 ),
				"P1", "P3", "P2", "P4", "P5", "P6" );
			CheckOrder( "P2 and P6 before the selected P6, no other path after it",
				PathOrderHelper.MoveBlock( PATH_ID_ARRAY, IDs( "P6", "P2" ), 5 ),
				"P1", "P3", "P4", "P5", "P2", "P6" );
			CheckOrder( "P1 and P2 before the selected P1",
				PathOrderHelper.MoveBlock( PATH_ID_ARRAY, IDs( "P1", "P2" ), 0 ), PATH_ID_ARRAY );
		}

		// every calculation returns the current order for a move it cannot do
		private static void CheckOrderKept()
		{
			CheckOrder( "insert index -1", PathOrderHelper.MoveBlock( PATH_ID_ARRAY, IDs( "P2" ), -1 ), PATH_ID_ARRAY );
			CheckOrder( "insert index past the end",
				PathOrderHelper.MoveBlock( PATH_ID_ARRAY, IDs( "P2" ), PATH_ID_ARRAY.Length + 1 ), PATH_ID_ARRAY );
			CheckOrder( "an empty order", PathOrderHelper.MoveToTop( new string[ 0 ], IDs( "P1" ) ) );
			foreach( string[] selectedIDArray in new string[][] { null, IDs(), IDs( "P3", "X" ) } ) {
				string szLabel = selectedIDArray == null ? "null selection"
					: "selection [" + string.Join( ", ", selectedIDArray ) + "]";
				CheckOrder( szLabel + ", block move", PathOrderHelper.MoveBlock( PATH_ID_ARRAY, selectedIDArray, 0 ),
					PATH_ID_ARRAY );
				CheckOrder( szLabel + ", up", PathOrderHelper.MoveUp( PATH_ID_ARRAY, selectedIDArray ), PATH_ID_ARRAY );
				CheckOrder( szLabel + ", down", PathOrderHelper.MoveDown( PATH_ID_ARRAY, selectedIDArray ),
					PATH_ID_ARRAY );
				CheckOrder( szLabel + ", top", PathOrderHelper.MoveToTop( PATH_ID_ARRAY, selectedIDArray ),
					PATH_ID_ARRAY );
				CheckOrder( szLabel + ", after the flag",
					PathOrderHelper.MoveAfterFlag( PATH_ID_ARRAY, selectedIDArray, "P1" ), PATH_ID_ARRAY );
				CheckOrder( szLabel + ", merge", PathOrderHelper.MergeSorted( PATH_ID_ARRAY, selectedIDArray ),
					PATH_ID_ARRAY );
			}
			CheckOrder( "merge repeating P2", PathOrderHelper.MergeSorted( PATH_ID_ARRAY, IDs( "P4", "P2", "P2" ) ),
				PATH_ID_ARRAY );
			CheckOrder( "after the unknown flag X", PathOrderHelper.MoveAfterFlag( PATH_ID_ARRAY, IDs( "P5" ), "X" ),
				PATH_ID_ARRAY );
			CheckOrder( "after no flag", PathOrderHelper.MoveAfterFlag( PATH_ID_ARRAY, IDs( "P5" ), null ),
				PATH_ID_ARRAY );
			CheckOrder( "after the selected flag P3",
				PathOrderHelper.MoveAfterFlag( PATH_ID_ARRAY, IDs( "P5", "P3" ), "P3" ), PATH_ID_ARRAY );
		}

		// the sorted paths go to the place of the first selected path, the other paths keep their order
		private static void CheckMergeSorted()
		{
			CheckOrder( "the spec example", PathOrderHelper.MergeSorted( PATH_ID_ARRAY, IDs( "P5", "P2", "P4" ) ),
				"P1", "P5", "P2", "P4", "P3", "P6" );
			CheckOrder( "adjacent P3 and P4", PathOrderHelper.MergeSorted( PATH_ID_ARRAY, IDs( "P4", "P3" ) ),
				"P1", "P2", "P4", "P3", "P5", "P6" );
			CheckOrder( "with the first path", PathOrderHelper.MergeSorted( PATH_ID_ARRAY, IDs( "P4", "P1" ) ),
				"P4", "P1", "P2", "P3", "P5", "P6" );
			CheckOrder( "with the last path", PathOrderHelper.MergeSorted( PATH_ID_ARRAY, IDs( "P6", "P2" ) ),
				"P1", "P6", "P2", "P3", "P4", "P5" );
			string[] reversedIDArray = PATH_ID_ARRAY.Reverse().ToArray();
			CheckOrder( "all paths", PathOrderHelper.MergeSorted( PATH_ID_ARRAY, reversedIDArray ), reversedIDArray );
		}

		// one selected path at each place, with the flag at each place, gives the order of the PathOrderAction moves
		private static void CheckSingleAsAction()
		{
			foreach( string szPathID in PATH_ID_ARRAY ) {
				string[] selectedIDArray = IDs( szPathID );
				int nIndex = Array.IndexOf( PATH_ID_ARRAY, szPathID );
				CheckOrder( "up " + szPathID, PathOrderHelper.MoveUp( PATH_ID_ARRAY, selectedIDArray ),
					MoveAsAction( szPathID, nIndex == 0 ? nIndex : nIndex - 1 ) );
				CheckOrder( "down " + szPathID, PathOrderHelper.MoveDown( PATH_ID_ARRAY, selectedIDArray ),
					MoveAsAction( szPathID, nIndex == PATH_ID_ARRAY.Length - 1 ? nIndex : nIndex + 1 ) );
				CheckOrder( "top " + szPathID, PathOrderHelper.MoveToTop( PATH_ID_ARRAY, selectedIDArray ),
					MoveAsAction( szPathID, 0 ) );
				foreach( string szFlagPathID in PATH_ID_ARRAY ) {
					int nFlagIndex = Array.IndexOf( PATH_ID_ARRAY, szFlagPathID );
					int nTargetIndex = nIndex <= nFlagIndex ? nFlagIndex : nFlagIndex + 1;
					CheckOrder( szPathID + " after the flag " + szFlagPathID,
						PathOrderHelper.MoveAfterFlag( PATH_ID_ARRAY, selectedIDArray, szFlagPathID ),
						MoveAsAction( szPathID, nTargetIndex ) );
				}
			}

			// the ends, written out
			CheckOrder( "up P1", PathOrderHelper.MoveUp( PATH_ID_ARRAY, IDs( "P1" ) ), PATH_ID_ARRAY );
			CheckOrder( "down P6", PathOrderHelper.MoveDown( PATH_ID_ARRAY, IDs( "P6" ) ), PATH_ID_ARRAY );
			CheckOrder( "P2 after the flag P5", PathOrderHelper.MoveAfterFlag( PATH_ID_ARRAY, IDs( "P2" ), "P5" ),
				"P1", "P3", "P4", "P5", "P2", "P6" );
			CheckOrder( "P5 after the flag P2", PathOrderHelper.MoveAfterFlag( PATH_ID_ARRAY, IDs( "P5" ), "P2" ),
				"P1", "P2", "P5", "P3", "P4", "P6" );
		}

		// several selected paths gather into one block in their current order
		private static void CheckSeveralGather()
		{
			CheckOrder( "up P3 and P5", PathOrderHelper.MoveUp( PATH_ID_ARRAY, IDs( "P5", "P3" ) ),
				"P1", "P3", "P5", "P2", "P4", "P6" );
			CheckOrder( "up P1 and P3", PathOrderHelper.MoveUp( PATH_ID_ARRAY, IDs( "P1", "P3" ) ), PATH_ID_ARRAY );
			CheckOrder( "down P2 and P4", PathOrderHelper.MoveDown( PATH_ID_ARRAY, IDs( "P2", "P4" ) ),
				"P1", "P3", "P5", "P2", "P4", "P6" );
			CheckOrder( "down P4 and P6", PathOrderHelper.MoveDown( PATH_ID_ARRAY, IDs( "P4", "P6" ) ), PATH_ID_ARRAY );
			CheckOrder( "top P2 and P5", PathOrderHelper.MoveToTop( PATH_ID_ARRAY, IDs( "P5", "P2" ) ),
				"P2", "P5", "P1", "P3", "P4", "P6" );
			CheckOrder( "P2 and P4 after the flag P5",
				PathOrderHelper.MoveAfterFlag( PATH_ID_ARRAY, IDs( "P4", "P2" ), "P5" ),
				"P1", "P3", "P5", "P2", "P4", "P6" );
			CheckOrder( "P3 and P6 after the flag P1",
				PathOrderHelper.MoveAfterFlag( PATH_ID_ARRAY, IDs( "P6", "P3" ), "P1" ),
				"P1", "P3", "P6", "P2", "P4", "P5" );
			foreach( Func<IReadOnlyList<string>, IEnumerable<string>, List<string>> move
				in new Func<IReadOnlyList<string>, IEnumerable<string>, List<string>>[] {
					PathOrderHelper.MoveUp, PathOrderHelper.MoveDown, PathOrderHelper.MoveToTop } ) {
				CheckOrder( "all paths by " + move.Method.Name, move( PATH_ID_ARRAY, PATH_ID_ARRAY ), PATH_ID_ARRAY );
			}
		}

		private static void CheckCylinderAxis()
		{
			SpindleTypeMachineData machineData = MachineDataFactory.CreateDefaultSpindle();
			RotaryAxis[] tubeDirArray = new RotaryAxis[] { RotaryAxis.X, RotaryAxis.Y, RotaryAxis.Z, RotaryAxis.None };
			CylinderAxisType[] expectedAxisArray = new CylinderAxisType[] {
				CylinderAxisType.X, CylinderAxisType.Y, CylinderAxisType.Z, CylinderAxisType.Z };
			for( int i = 0; i < tubeDirArray.Length; i++ ) {
				machineData.TubeDir = tubeDirArray[ i ];
				CheckAxis( "tube direction " + tubeDirArray[ i ], PathOrderHelper.GetCylinderAxis( machineData ),
					expectedAxisArray[ i ] );
			}
			CheckAxis( "no machine data", PathOrderHelper.GetCylinderAxis( null ), CylinderAxisType.Z );
			CheckAxis( "an articulated robot", PathOrderHelper.GetCylinderAxis(
				MachineDataFactory.CreateDefaultArticRobot() ), CylinderAxisType.Z );
		}

		private static void CheckAxis( string szLabel, CylinderAxisType actualAxis, CylinderAxisType expectedAxis )
		{
			CaseList.Check( actualAxis == expectedAxis,
				szLabel + ": expected the axis " + expectedAxis + ", actual " + actualAxis );
		}

		private static string[] IDs( params string[] pathIDArray )
		{
			return pathIDArray;
		}

		// the single path move of PathOrderAction: remove the path and insert it at the target index
		private static string[] MoveAsAction( string szPathID, int nTargetIndex )
		{
			List<string> pathIDList = PATH_ID_ARRAY.ToList();
			pathIDList.Remove( szPathID );
			pathIDList.Insert( nTargetIndex, szPathID );
			return pathIDList.ToArray();
		}

		private static void CheckOrder( string szLabel, List<string> actualIDList, params string[] expectedIDArray )
		{
			CaseList.Check( actualIDList.SequenceEqual( expectedIDArray ), szLabel + ": expected ["
				+ string.Join( ", ", expectedIDArray ) + "], actual [" + string.Join( ", ", actualIDList ) + "]" );
		}

		private static MouseEventArgs CreateMouseEventArgs( int nClickCount, Point point )
		{
			return new MouseEventArgs( MouseButtons.Left, nClickCount, point.X, point.Y, 0 );
		}

		private static Color GetPixel( Control control, int nX, int nY )
		{
			using( Bitmap bitmap = new Bitmap( control.Width, control.Height ) ) {
				control.DrawToBitmap( bitmap, new Rectangle( 0, 0, control.Width, control.Height ) );
				return bitmap.GetPixel( nX, nY );
			}
		}

		// a list on a host window that is shown without activation, so the layout gives the rows their bounds
		private sealed class ListFixture : IDisposable
		{
			public ListFixture( int nRowCount, bool isRuleEnabled, DataGridView list = null )
			{
				m_List = list ?? new ThemedDataGridView();
				m_List.Location = Point.Empty;
				m_List.Size = new Size( LIST_WIDTH, LIST_HEIGHT );
				m_List.AllowUserToAddRows = false;
				m_List.AllowUserToDeleteRows = false;
				m_List.ReadOnly = true;
				m_List.RowHeadersVisible = false;
				m_List.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
				m_List.Columns.Add( new DataGridViewTextBoxColumn() { HeaderText = "Path", Width = LIST_WIDTH - 40 } );
				if( isRuleEnabled ) {
					List.IsSelectionRuleEnabled = true;
					List.IsDragReorderEnabled = true;
				}
				FillRows( nRowCount );
				if( List != null ) {
					List.SelectedRowsChanged += ( sender, e ) => m_nSelectionEventCount++;
					List.RowMoveRequested += ( sender, e ) =>
					{
						m_nMoveEventCount++;
						m_LastMove = e;
					};
				}
				m_Host.Controls.Add( m_List );
				m_Host.Show();
				Application.DoEvents();
				m_List.ClearSelection();
			}

			// null for the plain DataGridView
			public ThemedDataGridView List => m_List as ThemedDataGridView;

			public void FillRows( int nRowCount )
			{
				m_List.Rows.Clear();
				for( int i = 0; i < nRowCount; i++ ) {
					m_List.Rows.Add( "P" + ( i + 1 ) );
				}
			}

			// a list that shows only the first few rows whole
			public void ShowFewRows()
			{
				m_List.Height = m_List.ColumnHeadersHeight + m_List.Rows[ 0 ].Height * FEW_SHOWN_ROW_COUNT;
				Application.DoEvents();
			}

			public void ScrollTo( int nFirstRowIndex )
			{
				m_List.FirstDisplayedScrollingRowIndex = nFirstRowIndex;
				Application.DoEvents();
			}

			// row 1 selected, the anchor and the current row on it, and the list scrolled to the first row
			public void ResetToFirstRow()
			{
				List.SetSelectedRowIndexes( new int[] { 1 }, 1 );
				ScrollTo( 0 );
			}

			public Point GetCenterPoint( int nRowIndex )
			{
				Rectangle bounds = m_List.GetRowDisplayRectangle( nRowIndex, false );
				return new Point( POINT_X, bounds.Top + bounds.Height / 2 );
			}

			public Point GetUpperPoint( int nRowIndex )
			{
				return new Point( POINT_X, m_List.GetRowDisplayRectangle( nRowIndex, false ).Top + 2 );
			}

			public Point GetLowerPoint( int nRowIndex )
			{
				return new Point( POINT_X, m_List.GetRowDisplayRectangle( nRowIndex, false ).Bottom - 3 );
			}

			public void MouseDown( int nRowIndex )
			{
				Point point = GetCenterPoint( nRowIndex );
				Reflect.Invoke( m_List, "OnMouseDown", CreateMouseEventArgs( 1, point ) );
			}

			public void MouseMove( Point point )
			{
				Reflect.Invoke( m_List, "OnMouseMove", CreateMouseEventArgs( 0, point ) );
			}

			public void MouseUp( Point point )
			{
				Reflect.Invoke( m_List, "OnMouseUp", CreateMouseEventArgs( 1, point ) );
			}

			// press on the row and move past the drag size to the point
			public void Drag( int nRowIndex, Point point )
			{
				MouseDown( nRowIndex );
				MouseMove( point );
			}

			public void Drop( Point point )
			{
				MouseUp( point );
			}

			// the press of the mouse handler with the modifier keys it would read
			public void PressWithModifier( int nRowIndex, bool isCtrl, bool isShift )
			{
				Reflect.Invoke( m_List, "PressRow", nRowIndex, GetCenterPoint( nRowIndex ), isCtrl, isShift );
			}

			// the move of the mouse handler during a press with the modifier keys it would read
			public void MoveWithModifier( Point point, bool isCtrl, bool isShift )
			{
				Reflect.Invoke( m_List, "MovePress", point, isCtrl, isShift );
			}

			// the mouse handler only adds the modifier keys, which a program cannot press on the hidden desktop
			public void Click( int nRowIndex, bool isCtrl, bool isShift )
			{
				Reflect.Invoke( m_List, "ClickRow", nRowIndex, isCtrl, isShift );
			}

			public void Press( Keys keyData )
			{
				Reflect.Invoke( m_List, "OnKeyDown", new KeyEventArgs( keyData ) );
			}

			public List<int> GetShownSelection()
			{
				return m_List.SelectedRows.Cast<DataGridViewRow>()
					.Select( row => row.Index )
					.OrderBy( nIndex => nIndex )
					.ToList();
			}

			// the selection of the list and the one its rows show
			public void CheckSelection( string szOperation, params int[] expectedIndexArray )
			{
				int[] actualIndexArray = List.GetSelectedRowIndexList().ToArray();
				CaseList.Check( actualIndexArray.SequenceEqual( expectedIndexArray ), szOperation + ": expected ["
					+ string.Join( ", ", expectedIndexArray ) + "], actual [" + string.Join( ", ", actualIndexArray )
					+ "]" );
				List<int> shownIndexList = GetShownSelection();
				CaseList.Check( shownIndexList.SequenceEqual( expectedIndexArray ), szOperation + ": the rows show ["
					+ string.Join( ", ", shownIndexList ) + "] for [" + string.Join( ", ", expectedIndexArray ) + "]" );
			}

			// the whole row is in view
			public void CheckRowShown( string szOperation, int nRowIndex )
			{
				Rectangle bounds = m_List.GetRowDisplayRectangle( nRowIndex, true );
				int nRowHeight = m_List.Rows[ nRowIndex ].Height;
				CaseList.Check( bounds.Height == nRowHeight, szOperation + ": row " + nRowIndex + " shows "
					+ bounds.Height + " of " + nRowHeight + " pixels, the first scrolling row is "
					+ m_List.FirstDisplayedScrollingRowIndex );
			}

			public void CheckDrag( string szOperation, int nExpectedInsertIndex, Cursor expectedCursor )
			{
				CaseList.Check( Reflect.GetField<bool>( m_List, "m_isDragging" ), szOperation + ": no drag started" );
				int nInsertIndex = Reflect.GetField<int>( m_List, "m_nInsertIndex" );
				CaseList.Check( nInsertIndex == nExpectedInsertIndex, szOperation + ": expected the insert index "
					+ nExpectedInsertIndex + ", actual " + nInsertIndex );
				CaseList.Check( m_List.Cursor == expectedCursor, szOperation + ": expected the cursor "
					+ expectedCursor + ", actual " + m_List.Cursor );
			}

			// a null row array expects no move event
			public void CheckMove( string szOperation, int[] expectedIndexArray, int nExpectedInsertIndex )
			{
				int nExpectedCount = expectedIndexArray == null ? 0 : 1;
				int nCount = m_nMoveEventCount;
				RowMoveRequestedEventArgs move = m_LastMove;
				m_nMoveEventCount = 0;
				m_LastMove = null;
				CaseList.Check( nCount == nExpectedCount, szOperation + ": expected " + nExpectedCount
					+ " move events, actual " + nCount );
				if( expectedIndexArray == null ) {
					return;
				}
				bool isSame = move.RowIndexList.SequenceEqual( expectedIndexArray )
					&& move.InsertIndex == nExpectedInsertIndex;
				CaseList.Check( isSame, szOperation + ": expected the rows [" + string.Join( ", ", expectedIndexArray )
					+ "] before " + nExpectedInsertIndex + ", actual [" + string.Join( ", ", move.RowIndexList )
					+ "] before " + move.InsertIndex );
			}

			// no press, drag, insert line, auto scroll or forbidden cursor is left
			public void CheckCleared( string szOperation )
			{
				bool isPressed = Reflect.GetField<bool>( m_List, "m_isPressed" );
				bool isDragging = Reflect.GetField<bool>( m_List, "m_isDragging" );
				int nInsertIndex = Reflect.GetField<int>( m_List, "m_nInsertIndex" );
				Timer timer = Reflect.GetField<Timer>( m_List, "m_AutoScrollTimer" );
				bool isScrolling = timer != null && timer.Enabled;
				CaseList.Check( isPressed == false && isDragging == false && nInsertIndex == SelectionRule.NO_INDEX
					&& isScrolling == false, szOperation + ": the drag state is left (pressed " + isPressed
					+ ", dragging " + isDragging + ", insert index " + nInsertIndex + ", scrolling " + isScrolling
					+ ")" );
				CaseList.Check( m_List.Cursor == Cursors.Default, szOperation + ": the cursor is " + m_List.Cursor );
				CaseList.Check( m_List.Capture == false, szOperation + ": the list keeps the mouse capture" );
			}

			// the events since the last check
			public void CheckEventCount( string szOperation, int nExpectedSelectionCount, int nExpectedMoveCount )
			{
				int nSelectionCount = m_nSelectionEventCount;
				int nMoveCount = m_nMoveEventCount;
				ResetEventCount();
				CaseList.Check( nSelectionCount == nExpectedSelectionCount && nMoveCount == nExpectedMoveCount,
					szOperation + ": expected " + nExpectedSelectionCount + " selection and " + nExpectedMoveCount
					+ " move events, actual " + nSelectionCount + " and " + nMoveCount );
			}

			public void ResetEventCount()
			{
				m_nSelectionEventCount = 0;
				m_nMoveEventCount = 0;
				m_LastMove = null;
			}

			public void Dispose()
			{
				m_Host.Dispose();
			}

			private readonly HostForm m_Host = new HostForm();
			private readonly DataGridView m_List;
			private int m_nSelectionEventCount = 0;
			private int m_nMoveEventCount = 0;
			private RowMoveRequestedEventArgs m_LastMove = null;
		}

		// the window stays inactive and the mouse is on the first item, where a plain tool strip drops the click that
		// activates the window; the tool strip reads the mouse of the last message, which on the hidden desktop is not
		// Cursor.Position, so the item is put there
		private static void CheckToolBarClickThrough()
		{
			foreach( bool isClickThrough in new bool[] { false, true } ) {
				using( HostForm host = new HostForm() ) {
					ToolStrip toolStrip = isClickThrough ? new ClickThroughToolStrip() : new ToolStrip();
					toolStrip.Items.Add( new ToolStripButton( "1" ) );
					host.Controls.Add( toolStrip );
					host.Show();
					Application.DoEvents();

					// the window moves so that the center of the item is under the mouse
					Rectangle itemBounds = toolStrip.Items[ 0 ].Bounds;
					Point itemCenter = toolStrip.PointToScreen( new Point( itemBounds.Left + itemBounds.Width / 2,
						itemBounds.Top + itemBounds.Height / 2 ) );
					Point cursorPoint = GetLastMessagePoint();
					host.Location = new Point( host.Left + cursorPoint.X - itemCenter.X,
						host.Top + cursorPoint.Y - itemCenter.Y );
					Application.DoEvents();
					string szToolBar = isClickThrough ? "the tool bar of the dialogs" : "a plain tool strip";
					bool isOnItem = toolStrip.GetItemAt( toolStrip.PointToClient( GetLastMessagePoint() ) ) != null;
					CaseList.Check( isOnItem, "the mouse is not on the item of " + szToolBar );
					CaseList.Check( Form.ActiveForm != host, "the window of " + szToolBar + " is active" );
					IntPtr lParam = (IntPtr)( ( WM_LBUTTONDOWN << 16 ) | HTCLIENT );
					int nResult = SendMessage( toolStrip.Handle, WM_MOUSEACTIVATE, host.Handle, lParam ).ToInt32();

					// a plain tool strip drops the click, which is the case the tool bar of the dialogs fixes
					int nExpected = isClickThrough ? MA_ACTIVATE : MA_ACTIVATEANDEAT;
					CaseList.Check( nResult == nExpected, szToolBar + ": expected the mouse activation result "
						+ nExpected + ", actual " + nResult );
				}
			}
		}

		// the mouse position of the last message, in screen coordinates
		private static Point GetLastMessagePoint()
		{
			int nPosition = GetMessagePos();
			return new Point( (short)( nPosition & 0xFFFF ), (short)( ( nPosition >> 16 ) & 0xFFFF ) );
		}

		[DllImport( "user32.dll" )]
		private static extern IntPtr SendMessage( IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam );

		[DllImport( "user32.dll" )]
		private static extern int GetMessagePos();

		// shown without taking the activation from the main window
		private sealed class HostForm : Form
		{
			public HostForm()
			{
				ShowInTaskbar = false;
				StartPosition = FormStartPosition.Manual;
				Location = Point.Empty;
				ClientSize = new Size( LIST_WIDTH, LIST_HEIGHT );
			}

			protected override bool ShowWithoutActivation => true;
		}

		private static readonly string[] PATH_ID_ARRAY = new string[] { "P1", "P2", "P3", "P4", "P5", "P6" };
		private const int ROW_COUNT = 6;
		private const int LONG_ROW_COUNT = 30;
		private const int MIDDLE_ROW_INDEX = 12;

		// ShowFewRows shows rows 0 to 2 at the first row, so the selected and the hidden rows below are out of view
		private const int FEW_SHOWN_ROW_COUNT = 3;
		private const int FEWER_ROW_COUNT = 39;
		private const int FEWER_SELECTED_INDEX = 10;
		private const int HIDDEN_ROW_INDEX = 8;
		private const int LIST_WIDTH = 240;

		// shows all rows of ROW_COUNT, but not of LONG_ROW_COUNT
		private const int LIST_HEIGHT = 200;
		private const int POINT_X = 20;

		// the column ends 40 pixels before the right side, where a long list shows its vertical scroll bar
		private const int EMPTY_AREA_X = LIST_WIDTH - 35;
		private const int SCROLL_BAR_X = LIST_WIDTH - 3;
		private const int WHEEL_DELTA = 120;

		// Win32 mouse activation: the message, its hit test and button, and its results
		private const int WM_MOUSEACTIVATE = 0x0021;
		private const int WM_LBUTTONDOWN = 0x0201;
		private const int HTCLIENT = 1;
		private const int MA_ACTIVATE = 1;
		private const int MA_ACTIVATEANDEAT = 2;
	}
}
