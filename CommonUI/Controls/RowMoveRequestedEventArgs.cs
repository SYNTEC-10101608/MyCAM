using System;
using System.Collections.Generic;
using System.Linq;

namespace CommonUI.Controls
{
	/// <summary>
	/// Arguments of <see cref="ThemedDataGridView.RowMoveRequested"/>: the user dropped the selected rows at an insert
	/// position; the list itself does not move them.
	/// </summary>
	public class RowMoveRequestedEventArgs : EventArgs
	{
		/// <summary>
		/// 0-based indexes of the dragged rows in ascending order.
		/// </summary>
		public IReadOnlyList<int> RowIndexList
		{
			get;
		}

		/// <summary>
		/// Insert position, counted in the row order before the move: the dragged rows go before the row of this
		/// 0-based index, or after the last row when it equals the row count. It is never the index of a dragged
		/// row, but it may be the index right after one (e.g. 4 for the dragged rows 2 and 3 dropped on row 4's upper
		/// half), which leaves the order unchanged.
		/// </summary>
		public int InsertIndex
		{
			get;
		}

		/// <summary>
		/// Create the arguments of a drop.
		/// </summary>
		/// <param name="rowIndexes">0-based indexes of the dragged rows.</param>
		/// <param name="nInsertIndex">Index of the row the dragged rows go before; the row count for the end.</param>
		public RowMoveRequestedEventArgs( IEnumerable<int> rowIndexes, int nInsertIndex )
		{
			RowIndexList = rowIndexes.Distinct().OrderBy( nIndex => nIndex ).ToList().AsReadOnly();
			InsertIndex = nInsertIndex;
		}
	}
}
