using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace CommonUI.Controls
{
	/// <summary>
	/// Multi selection rule shared by the selectable controls: a click or an arrow key selects one item, Ctrl toggles
	/// it, Shift takes the range from the anchor, Ctrl+Shift adds that range. Items are identified by their 0-based
	/// index in display order, so each control only maps its items to the indexes.
	/// </summary>
	internal static class SelectionRule
	{
		/// <summary>
		/// Index of a missing anchor or current item.
		/// </summary>
		public const int NO_INDEX = -1;

		/// <summary>
		/// Direction the arrow keys move the current item.
		/// </summary>
		public enum MoveDirection
		{
			Up,
			Down
		}

		/// <summary>
		/// Selection command of a key.
		/// </summary>
		public enum KeyCommand
		{
			None,
			MoveUp,
			MoveDown,
			SelectAll,
			Reverse
		}

		/// <summary>
		/// Selected items, anchor of the range selection and current item of the arrow keys.
		/// </summary>
		public sealed class State
		{
			/// <summary>
			/// Create a state; the selected indexes are kept ascending without duplicates.
			/// </summary>
			/// <param name="selectedIndexes">0-based indexes of the selected items.</param>
			/// <param name="nAnchorIndex">Anchor of the range selection, or <see cref="NO_INDEX"/>.</param>
			/// <param name="nCurrentIndex">Item the arrow keys move from, or <see cref="NO_INDEX"/>.</param>
			public State( IEnumerable<int> selectedIndexes, int nAnchorIndex, int nCurrentIndex )
			{
				SelectedIndexList = selectedIndexes.Distinct().OrderBy( nIndex => nIndex ).ToList().AsReadOnly();
				AnchorIndex = nAnchorIndex;
				CurrentIndex = nCurrentIndex;
			}

			/// <summary>
			/// 0-based indexes of the selected items in ascending order.
			/// </summary>
			public IReadOnlyList<int> SelectedIndexList
			{
				get;
			}

			/// <summary>
			/// Anchor of the range selection: the last item clicked or moved to without Shift.
			/// </summary>
			public int AnchorIndex
			{
				get;
			}

			/// <summary>
			/// Item the arrow keys move from: the last item clicked or moved to.
			/// </summary>
			public int CurrentIndex
			{
				get;
			}
		}

		/// <summary>
		/// Get the selection command of a key; the modifiers of the arrow keys are passed to <see cref="Move"/>.
		/// </summary>
		/// <param name="keyData">Key code with modifiers.</param>
		/// <returns>None for keys the selection does not handle, including every key with Alt.</returns>
		public static KeyCommand GetKeyCommand( Keys keyData )
		{
			// keys with Alt are not in the rule and keep the default handling of the control
			bool isAlt = ( keyData & Keys.Alt ) == Keys.Alt;
			if( isAlt ) {
				return KeyCommand.None;
			}
			Keys keyCode = keyData & Keys.KeyCode;
			bool isCtrl = ( keyData & Keys.Control ) == Keys.Control;
			switch( keyCode ) {
				case Keys.Up:
					return KeyCommand.MoveUp;
				case Keys.Down:
					return KeyCommand.MoveDown;
				case Keys.A:
					return isCtrl ? KeyCommand.SelectAll : KeyCommand.None;
				case Keys.R:
					return isCtrl ? KeyCommand.Reverse : KeyCommand.None;
				default:

					// other keys keep the default handling of the control
					return KeyCommand.None;
			}
		}

		/// <summary>
		/// Select by clicking an item.
		/// </summary>
		/// <param name="nItemCount">Number of items.</param>
		/// <param name="state">Current state; null means nothing selected.</param>
		/// <param name="nClickedIndex">0-based index of the clicked item.</param>
		/// <param name="isCtrl">Ctrl is pressed.</param>
		/// <param name="isShift">Shift is pressed.</param>
		/// <param name="isAllowMultiSelect">False treats every modifier as a plain click.</param>
		/// <returns>New state; the valid part of the current state when the index is out of range.</returns>
		public static State Click( int nItemCount, State state, int nClickedIndex,
			bool isCtrl, bool isShift, bool isAllowMultiSelect )
		{
			State validState = GetValidState( nItemCount, state );

			// a click outside the items changes nothing
			if( IsInRange( nClickedIndex, nItemCount ) == false ) {
				return validState;
			}
			return SelectTarget( validState, nClickedIndex, isCtrl, isShift, isAllowMultiSelect );
		}

		/// <summary>
		/// Select by moving the current item with an arrow key; without a current item the first item is moved to.
		/// </summary>
		/// <param name="nItemCount">Number of items.</param>
		/// <param name="state">Current state; null means nothing selected.</param>
		/// <param name="direction">Arrow key.</param>
		/// <param name="isCtrl">Ctrl is pressed.</param>
		/// <param name="isShift">Shift is pressed.</param>
		/// <param name="isAllowMultiSelect">False treats every modifier as a plain arrow key.</param>
		/// <returns>New state; the valid part of the current state when there is no item to move to.</returns>
		public static State Move( int nItemCount, State state, MoveDirection direction,
			bool isCtrl, bool isShift, bool isAllowMultiSelect )
		{
			State validState = GetValidState( nItemCount, state );
			int nTargetIndex = GetMoveTarget( validState.CurrentIndex, direction );

			// before the first or after the last item
			if( IsInRange( nTargetIndex, nItemCount ) == false ) {
				return validState;
			}
			return SelectTarget( validState, nTargetIndex, isCtrl, isShift, isAllowMultiSelect );
		}

		/// <summary>
		/// Select all items (Ctrl+A); the anchor and the current item are kept.
		/// </summary>
		/// <param name="nItemCount">Number of items.</param>
		/// <param name="state">Current state; null means nothing selected.</param>
		/// <param name="isAllowMultiSelect">False leaves the selection unchanged.</param>
		/// <returns>New state.</returns>
		public static State SelectAll( int nItemCount, State state, bool isAllowMultiSelect )
		{
			State validState = GetValidState( nItemCount, state );
			if( isAllowMultiSelect == false ) {
				return validState;
			}
			return new State( GetAllIndexes( nItemCount ), validState.AnchorIndex, validState.CurrentIndex );
		}

		/// <summary>
		/// Select the unselected items and unselect the selected ones (Ctrl+R); the anchor and the current item are
		/// kept.
		/// </summary>
		/// <param name="nItemCount">Number of items.</param>
		/// <param name="state">Current state; null means nothing selected.</param>
		/// <param name="isAllowMultiSelect">False leaves the selection unchanged.</param>
		/// <returns>New state.</returns>
		public static State Reverse( int nItemCount, State state, bool isAllowMultiSelect )
		{
			State validState = GetValidState( nItemCount, state );
			if( isAllowMultiSelect == false ) {
				return validState;
			}
			IEnumerable<int> reversedIndexes = GetAllIndexes( nItemCount ).Except( validState.SelectedIndexList );
			return new State( reversedIndexes, validState.AnchorIndex, validState.CurrentIndex );
		}

		private static State SelectTarget( State state, int nTargetIndex,
			bool isCtrl, bool isShift, bool isAllowMultiSelect )
		{
			// single selection treats every modifier as a plain click
			bool isCtrlActive = isAllowMultiSelect && isCtrl;
			bool isShiftActive = isAllowMultiSelect && isShift;
			if( isShiftActive ) {
				return SelectRange( state, nTargetIndex, isCtrlActive );
			}
			if( isCtrlActive ) {
				return Toggle( state, nTargetIndex );
			}
			return new State( new int[] { nTargetIndex }, nTargetIndex, nTargetIndex );
		}

		private static State SelectRange( State state, int nTargetIndex, bool isAdding )
		{
			// without an anchor the range is the target alone, which becomes the anchor
			int nAnchorIndex = state.AnchorIndex == NO_INDEX ? nTargetIndex : state.AnchorIndex;
			int nStartIndex = Math.Min( nAnchorIndex, nTargetIndex );
			int nEndIndex = Math.Max( nAnchorIndex, nTargetIndex );
			List<int> selectedIndexList = isAdding ? state.SelectedIndexList.ToList() : new List<int>();
			for( int i = nStartIndex; i <= nEndIndex; i++ ) {
				selectedIndexList.Add( i );
			}
			return new State( selectedIndexList, nAnchorIndex, nTargetIndex );
		}

		private static State Toggle( State state, int nTargetIndex )
		{
			List<int> selectedIndexList = state.SelectedIndexList.ToList();
			bool isSelected = selectedIndexList.Contains( nTargetIndex );
			if( isSelected ) {
				selectedIndexList.Remove( nTargetIndex );
			}
			else {
				selectedIndexList.Add( nTargetIndex );
			}
			return new State( selectedIndexList, nTargetIndex, nTargetIndex );
		}

		private static int GetMoveTarget( int nCurrentIndex, MoveDirection direction )
		{
			// without a current item the first item is the one to move to
			if( nCurrentIndex == NO_INDEX ) {
				return 0;
			}
			switch( direction ) {
				case MoveDirection.Up:
					return nCurrentIndex - 1;
				case MoveDirection.Down:
					return nCurrentIndex + 1;
				default:

					// unknown direction moves nowhere
					return NO_INDEX;
			}
		}

		// drops the indexes outside the items, e.g. after the items are rebuilt with fewer ones
		private static State GetValidState( int nItemCount, State state )
		{
			if( state == null ) {
				return new State( new int[ 0 ], NO_INDEX, NO_INDEX );
			}
			IEnumerable<int> validIndexes = state.SelectedIndexList.Where( nIndex => IsInRange( nIndex, nItemCount ) );
			int nAnchorIndex = IsInRange( state.AnchorIndex, nItemCount ) ? state.AnchorIndex : NO_INDEX;
			int nCurrentIndex = IsInRange( state.CurrentIndex, nItemCount ) ? state.CurrentIndex : NO_INDEX;
			return new State( validIndexes, nAnchorIndex, nCurrentIndex );
		}

		private static IEnumerable<int> GetAllIndexes( int nItemCount )
		{
			return Enumerable.Range( 0, Math.Max( 0, nItemCount ) );
		}

		private static bool IsInRange( int nIndex, int nItemCount )
		{
			return nIndex >= 0 && nIndex < nItemCount;
		}
	}
}
