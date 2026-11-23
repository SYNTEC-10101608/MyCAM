using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace MyCAM.Editor
{
	public class DraggableGridView : DataGridView
	{
		public DraggableGridView()
		{
			DoubleBuffered = true;
		}

		public event Action<List<int>> SelectedRowsChanged;
		public event Action<List<int>, int, bool> MoveRequested;

		[Browsable( false )]
		[DesignerSerializationVisibility( DesignerSerializationVisibility.Hidden )]
		public int AnchorRowIndex { get; set; } = INVALID_ROW_INDEX;

		private int CurrentRowIndex => CurrentCell == null ? INVALID_ROW_INDEX : CurrentCell.RowIndex;

		public List<int> GetSelectedRowIndices()
		{
			return Rows.Cast<DataGridViewRow>().Where( row => row.Selected )
				.Select( row => row.Index ).ToList();
		}

		public void SetSelectedRowIndices( IReadOnlyList<int> rowIndexList )
		{
			HashSet<int> selectedIndexSet = new HashSet<int>( rowIndexList );
			m_nSelectionUpdateDepth++;
			try {
				List<DataGridViewRow> selectableRowList = Rows.Cast<DataGridViewRow>()
					.Where( row => selectedIndexSet.Contains( row.Index ) && row.Visible && !row.IsNewRow
						&& row.Cells.Cast<DataGridViewCell>().Any( cell => cell.Visible ) ).ToList();
				DataGridViewRow current = selectableRowList.FirstOrDefault( row => row.Index == CurrentRowIndex )
					?? selectableRowList.FirstOrDefault();
				if( current != null ) {
					if( CurrentRowIndex != current.Index ) {
						CurrentCell = current.Cells.Cast<DataGridViewCell>().First( cell => cell.Visible );
					}
					if( AnchorRowIndex < 0 || AnchorRowIndex >= Rows.Count ) {
						AnchorRowIndex = current.Index;
					}
				}
				ApplySelectedRows( selectedIndexSet );
			}
			finally {
				m_nSelectionUpdateDepth--;
			}
		}

		public void BeginRowsUpdate()
		{
			m_nSelectionUpdateDepth++;
			CancelGesture();
			AnchorRowIndex = INVALID_ROW_INDEX;
		}

		public void EndRowsUpdate()
		{
			m_nSelectionUpdateDepth--;
		}

		protected override void OnSelectionChanged( EventArgs e )
		{
			base.OnSelectionChanged( e );
			if( m_nSelectionUpdateDepth == 0 ) {
				SelectedRowsChanged?.Invoke( GetSelectedRowIndices() );
			}
		}

		protected override void OnMouseDown( MouseEventArgs e )
		{
			if( e.Button == MouseButtons.Left && HitTest( e.X, e.Y ).RowIndex >= 0 ) {
				Focus();
				Capture = true;
				m_isRowGesture = true;
				HandleRowMouseDown( e );
				return;
			}
			base.OnMouseDown( e );
		}

		protected override void OnMouseMove( MouseEventArgs e )
		{
			if( m_isRowGesture ) {
				HandleRowMouseMove( e );
				return;
			}
			base.OnMouseMove( e );
		}

		protected override void OnMouseUp( MouseEventArgs e )
		{
			if( m_isRowGesture && e.Button == MouseButtons.Left ) {
				List<int> draggedRowIndexList = null;
				int nTargetIndex = INVALID_ROW_INDEX;
				bool isAfter = false;
				int nClickedIndex = INVALID_ROW_INDEX;

				// Separate a completed drag from a single click
				if( m_ActiveDragRowIndexList != null && UpdateDropTarget( e.Location ) ) {
					draggedRowIndexList = m_ActiveDragRowIndexList;
					nTargetIndex = m_nDropRowIndex;
					isAfter = m_isDropAfter;
				}
				else if( m_ActiveDragRowIndexList == null && m_isClickPending
					&& m_nDragRowIndex >= 0 && m_nDragRowIndex < Rows.Count ) {
					nClickedIndex = m_nDragRowIndex;
				}
				CancelGesture();
				if( draggedRowIndexList != null ) {
					MoveRequested?.Invoke( draggedRowIndexList, nTargetIndex, isAfter );
				}
				else if( nClickedIndex >= 0 ) {
					ApplySelectedRows( new[] { nClickedIndex } );
					SelectedRowsChanged?.Invoke( GetSelectedRowIndices() );
				}
				return;
			}
			base.OnMouseUp( e );
		}

		protected override void OnMouseCaptureChanged( EventArgs e )
		{
			if( !Capture && m_isRowGesture ) {
				CancelGesture();
			}
			base.OnMouseCaptureChanged( e );
		}

		protected override bool ProcessCmdKey( ref Message msg, Keys keyData )
		{
			if( keyData == Keys.Escape && m_isRowGesture ) {
				CancelGesture();
				return true;
			}
			if( HandleSelectionKey( keyData ) ) {
				return true;
			}
			return base.ProcessCmdKey( ref msg, keyData );
		}

		protected override bool ProcessDialogKey( Keys keyData )
		{
			return HandleSelectionKey( keyData ) || base.ProcessDialogKey( keyData );
		}

		protected override bool ProcessDataGridViewKey( KeyEventArgs e )
		{
			return HandleSelectionKey( e.KeyData ) || base.ProcessDataGridViewKey( e );
		}

		protected override void OnMouseWheel( MouseEventArgs e )
		{
			if( m_ActiveDragRowIndexList != null ) {
				Point point = PointToClient( MousePosition );
				if( ClientRectangle.Contains( point ) ) {
					ScrollDuringDrag( e.Delta, point );
				}
				return;
			}
			base.OnMouseWheel( e );
		}

		void HandleRowMouseDown( MouseEventArgs e )
		{
			m_isDragArmed = false;
			m_isClickPending = false;
			m_MouseDownPoint = e.Location;
			m_nDragRowIndex = HitTest( e.X, e.Y ).RowIndex;
			List<int> selectedIndexList = GetSelectedRowIndices();
			SelectionController.SelectionMode mode =
				SelectionController.GetMode( ModifierKeys, MultiSelect );

			int nAnchorIndex = AnchorRowIndex;
			List<int> nextSelectionList = GetRowSelection( selectedIndexList, m_nDragRowIndex, ref nAnchorIndex, mode );
			AnchorRowIndex = nAnchorIndex;
			if( mode != SelectionController.SelectionMode.Replace || !selectedIndexList.Contains( m_nDragRowIndex ) ) {
				selectedIndexList = nextSelectionList;
			}
			if( mode == SelectionController.SelectionMode.Replace ) {
				// Delay clearing other selected rows until mouse release
				m_isClickPending = true;
				m_isDragArmed = true;
			}
			m_nSelectionUpdateDepth++;
			try {
				CurrentCell = Rows[ m_nDragRowIndex ].Cells[ 0 ];
				ApplySelectedRows( selectedIndexList );
			}
			finally {
				// Restore event handling even if selection fails
				m_nSelectionUpdateDepth--;
			}
			SelectedRowsChanged?.Invoke( GetSelectedRowIndices() );
		}

		void HandleRowMouseMove( MouseEventArgs e )
		{
			if( ( e.Button & MouseButtons.Left ) == 0 ) {
				CancelGesture();
				return;
			}
			if( m_ActiveDragRowIndexList != null ) {
				UpdateDropTarget( e.Location );
				return;
			}
			if( !m_isDragArmed ) {
				return;
			}
			if( ( ModifierKeys & ( Keys.Control | Keys.Shift ) ) != 0 ) {
				m_isDragArmed = false;
				return;
			}
			// Start dragging only after passing the mouse threshold
			if( !SelectionController.IsDragThresholdExceeded(
				m_MouseDownPoint, e.Location, SystemInformation.DragSize ) ) {
				return;
			}
			m_isDragArmed = false;
			List<int> selectedIndexList = GetSelectedRowIndices();
			if( m_nDragRowIndex < 0 || m_nDragRowIndex >= Rows.Count
				|| !selectedIndexList.Contains( m_nDragRowIndex ) ) {
				return;
			}
			m_isClickPending = false;
			m_ActiveDragRowIndexList = selectedIndexList;
			m_PreDragCursor = Cursor;
			m_nWheelDelta = 0;
			UpdateDropTarget( e.Location );
		}

		protected override void OnPaint( PaintEventArgs e )
		{
			base.OnPaint( e );
			if( m_nDropRowIndex < 0 || m_nDropRowIndex >= Rows.Count ) {
				return;
			}
			Rectangle bounds = GetRowDisplayRectangle( m_nDropRowIndex, false );
			int nY = m_isDropAfter ? bounds.Bottom - 1 : bounds.Top;
			using( Pen pen = new Pen( Color.DodgerBlue, INSERTION_MARK_PEN_WIDTH ) ) {
				e.Graphics.DrawLine( pen, bounds.Left, nY, bounds.Right - 1, nY );
			}
		}

		protected override void OnScroll( ScrollEventArgs e )
		{
			ClearInsertionMark();
			base.OnScroll( e );
			if( m_ActiveDragRowIndexList != null ) {
				// Update the drop target after scrolling
				UpdateDropTarget( PointToClient( MousePosition ) );
			}
		}

		private bool HandleSelectionKey( Keys keyData )
		{
			SelectionController.KeyboardAction action = SelectionController.GetKeyboardAction( keyData );
			if( action == SelectionController.KeyboardAction.None ) {
				return false;
			}
			List<DataGridViewRow> rowList = GetSelectableRows();
			List<int> selectedIndexList = GetSelectedRowIndices();
			HashSet<int> oldSet = new HashSet<int>( selectedIndexList );
			int nCurrentIndex = CurrentRowIndex;
			int nAnchorIndex = AnchorRowIndex;
			if( action == SelectionController.KeyboardAction.Previous
				|| action == SelectionController.KeyboardAction.Next ) {
				int nPosition = rowList.FindIndex( row => row.Index == nCurrentIndex );
				if( nPosition < 0 ) {
					nPosition = rowList.FindIndex( row => row.Displayed );
					if( nPosition < 0 && rowList.Count > 0 ) {
						nPosition = 0;
					}
				}
				else {
					nPosition += action == SelectionController.KeyboardAction.Previous ? -1 : 1;
				}
				if( nPosition < 0 || nPosition >= rowList.Count ) {
					return true;
				}
				nCurrentIndex = rowList[ nPosition ].Index;
				SelectionController.SelectionMode mode = SelectionController.GetMode( keyData, MultiSelect );
				selectedIndexList = GetRowSelection( selectedIndexList, nCurrentIndex, ref nAnchorIndex, mode );
			}
			else if( MultiSelect && action == SelectionController.KeyboardAction.SelectAll ) {
				selectedIndexList = Rows.Cast<DataGridViewRow>().Where( row => !row.IsNewRow )
					.Select( row => row.Index ).ToList();
			}
			else if( MultiSelect && action == SelectionController.KeyboardAction.ReverseSelection ) {
				foreach( DataGridViewRow row in Rows ) {
					if( !row.IsNewRow ) {
						SelectionController.Toggle( selectedIndexList, row.Index );
					}
				}
			}
			else {
				return true;
			}
			m_nSelectionUpdateDepth++;
			try {
				if( nCurrentIndex >= 0 && nCurrentIndex < Rows.Count && Rows[ nCurrentIndex ].Visible
					&& Rows[ nCurrentIndex ].Cells.Count > 0 ) {
					CurrentCell = Rows[ nCurrentIndex ].Cells[ 0 ];
				}
				AnchorRowIndex = nAnchorIndex;
				ApplySelectedRows( selectedIndexList );
			}
			finally {
				m_nSelectionUpdateDepth--;
			}
			List<int> newSelectedIndexList = GetSelectedRowIndices();
			if( !oldSet.SetEquals( newSelectedIndexList ) ) {
				SelectedRowsChanged?.Invoke( newSelectedIndexList );
			}
			return true;
		}

		private List<int> GetRowSelection( List<int> selectedIndexList, int nIndex, ref int nAnchorIndex,
			SelectionController.SelectionMode mode )
		{
			List<int> rowIndexList = Enumerable.Range( 0, Rows.Count ).ToList();
			return SelectionController.GetSelection( rowIndexList, selectedIndexList, ref nAnchorIndex, nIndex, mode );
		}

		private void ApplySelectedRows( IEnumerable<int> rowIndexList )
		{
			HashSet<int> selectedIndexSet = new HashSet<int>( rowIndexList );
			m_nSelectionUpdateDepth++;
			try {
				ClearSelection();
				foreach( DataGridViewRow row in Rows ) {
					row.Selected = selectedIndexSet.Contains( row.Index );
				}
			}
			finally {
				m_nSelectionUpdateDepth--;
			}
		}

		private List<DataGridViewRow> GetSelectableRows()
		{
			return Rows.Cast<DataGridViewRow>().Where( row => row.Visible && !row.IsNewRow ).ToList();
		}

		bool UpdateDropTarget( Point point )
		{
			int nIndex = ClientRectangle.Contains( point ) ? HitTest( point.X, point.Y ).RowIndex : INVALID_ROW_INDEX;

			// Reject drops outside rows or on selected rows
			if( m_ActiveDragRowIndexList == null || nIndex < 0 || m_ActiveDragRowIndexList.Contains( nIndex ) ) {
				ClearInsertionMark();
				if( m_ActiveDragRowIndexList != null ) {
					Cursor = Cursors.No;
				}
				return false;
			}
			Cursor = Cursors.Hand;
			Rectangle bounds = GetRowDisplayRectangle( nIndex, false );

			// Use the row midpoint to choose before or after
			bool isAfter = SelectionController.IsDropAfter( bounds, point );
			int nY = isAfter ? bounds.Bottom - 1 : bounds.Top;
			Rectangle insertionBounds = new Rectangle( bounds.Left, nY - INSERTION_MARK_VERTICAL_OFFSET,
				bounds.Width, INSERTION_MARK_INVALIDATE_HEIGHT );
			if( m_nDropRowIndex == nIndex && m_isDropAfter == isAfter && m_InsertionMarkBounds == insertionBounds ) {
				return true;
			}

			// Redraw the old and new insertion marks
			Rectangle oldBounds = m_InsertionMarkBounds;
			m_nDropRowIndex = nIndex;
			m_isDropAfter = isAfter;
			m_InsertionMarkBounds = insertionBounds;
			InvalidateInsertionMark( oldBounds );
			InvalidateInsertionMark( insertionBounds );
			return true;
		}

		void ClearInsertionMark()
		{
			if( m_nDropRowIndex < 0 ) {
				return;
			}
			Rectangle oldBounds = m_InsertionMarkBounds;
			m_nDropRowIndex = INVALID_ROW_INDEX;
			m_InsertionMarkBounds = Rectangle.Empty;
			InvalidateInsertionMark( oldBounds );
		}

		void InvalidateInsertionMark( Rectangle bounds )
		{
			Rectangle visibleBounds = Rectangle.Intersect( bounds, ClientRectangle );
			if( visibleBounds.Width > 0 && visibleBounds.Height > 0 ) {
				Invalidate( visibleBounds );
			}
		}

		void CancelGesture()
		{
			bool isCaptureReleaseNeeded = m_isRowGesture;
			if( m_ActiveDragRowIndexList != null ) {
				Cursor = m_PreDragCursor;
				m_PreDragCursor = null;
			}
			m_isRowGesture = false;
			m_isDragArmed = false;
			m_isClickPending = false;
			m_nDragRowIndex = INVALID_ROW_INDEX;
			m_ActiveDragRowIndexList = null;
			m_nWheelDelta = 0;
			ClearInsertionMark();
			if( isCaptureReleaseNeeded && IsHandleCreated && Capture ) {
				Capture = false;
			}
		}

		void ScrollDuringDrag( int nDelta, Point point )
		{
			int nLines = SystemInformation.MouseWheelScrollLines;
			if( nLines == 0 || FirstDisplayedScrollingRowIndex < 0 ) {
				return;
			}
			// Accumulate partial wheel movement into full steps
			int nSteps = SelectionController.GetWheelSteps(
				ref m_nWheelDelta, nDelta, nLines, DisplayedRowCount( false ) );
			if( nSteps == 0 ) {
				return;
			}
			int nIndex = FirstDisplayedScrollingRowIndex;
			int nMaxFirstIndex = GetLastScrollingStart();

			// Scroll visible rows without passing the last start
			for( int i = 0; i < Math.Abs( nSteps ); i++ ) {
				int nNextIndex = nSteps > 0 ? Rows.GetPreviousRow( nIndex, DataGridViewElementStates.Visible )
					: Rows.GetNextRow( nIndex, DataGridViewElementStates.Visible );
				if( nNextIndex < 0 || ( nSteps < 0 && nNextIndex > nMaxFirstIndex ) || Rows[ nNextIndex ].Frozen ) {
					break;
				}
				nIndex = nNextIndex;
			}
			ClearInsertionMark();
			m_nSelectionUpdateDepth++;
			try {
				if( nIndex != FirstDisplayedScrollingRowIndex ) {
					FirstDisplayedScrollingRowIndex = nIndex;
				}
			}
			finally {
				// Restore event handling even if scrolling fails
				m_nSelectionUpdateDepth--;
			}
			UpdateDropTarget( point );
		}

		int GetLastScrollingStart()
		{
			// Find the height available for rows
			int nHeight = ClientSize.Height - ( ColumnHeadersVisible ? ColumnHeadersHeight : 0 );
			if( BorderStyle == BorderStyle.Fixed3D ) {
				nHeight -= 2 * SystemInformation.Border3DSize.Height;
			}
			else if( BorderStyle == BorderStyle.FixedSingle ) {
				nHeight -= 2 * SystemInformation.BorderSize.Height;
			}
			foreach( HScrollBar bar in Controls.OfType<HScrollBar>() ) {
				if( bar.Visible ) {
					nHeight -= bar.Height;
				}
			}
			int nTotalHeight = 0;
			int nFirstIndex = INVALID_ROW_INDEX;

			// Fit bottom rows to find the last scroll start
			for( int i = Rows.Count - 1; i >= 0; i-- ) {
				if( !Rows[ i ].Visible || Rows[ i ].Frozen ) {
					continue;
				}
				if( nFirstIndex >= 0 && nTotalHeight + Rows[ i ].Height > nHeight ) {
					break;
				}
				nFirstIndex = i;
				nTotalHeight += Rows[ i ].Height;
			}
			return nFirstIndex >= 0 ? nFirstIndex : FirstDisplayedScrollingRowIndex;
		}

		protected override void OnHandleDestroyed( EventArgs e )
		{
			CancelGesture();
			base.OnHandleDestroyed( e );
		}

		protected override void Dispose( bool isDisposing )
		{
			if( isDisposing ) {
				CancelGesture();
			}
			base.Dispose( isDisposing );
		}

		const int INSERTION_MARK_INVALIDATE_HEIGHT = 5;
		const int INSERTION_MARK_VERTICAL_OFFSET = 2;
		const int INSERTION_MARK_PEN_WIDTH = 2;
		const int INVALID_ROW_INDEX = -1;
		int m_nWheelDelta;
		int m_nSelectionUpdateDepth;
		bool m_isRowGesture;
		bool m_isClickPending;
		bool m_isDragArmed;
		Point m_MouseDownPoint;
		int m_nDragRowIndex = INVALID_ROW_INDEX;
		List<int> m_ActiveDragRowIndexList;
		Cursor m_PreDragCursor;
		int m_nDropRowIndex = INVALID_ROW_INDEX;
		bool m_isDropAfter;
		Rectangle m_InsertionMarkBounds;
	}
}
