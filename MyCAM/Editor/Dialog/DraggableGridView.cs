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

		public List<int> GetSelectedRowIndices()
		{
			return Rows.Cast<DataGridViewRow>().Where( row => row.Selected )
				.Select( row => row.Index ).ToList();
		}

		public void SetSelectedRowIndices( IReadOnlyList<int> rowIndices )
		{
			// Block selection events during row updates
			m_SelectionUpdateDepth++;
			try {
				HashSet<int> selectedIndices = new HashSet<int>( rowIndices );
				ClearSelection();
				foreach( DataGridViewRow row in Rows ) {
					row.Selected = selectedIndices.Contains( row.Index );
				}
			}
			finally {
				// Restore event handling even if selection fails
				m_SelectionUpdateDepth--;
			}
		}

		public void BeginRowsUpdate()
		{
			m_SelectionUpdateDepth++;
			CancelGesture();
			AnchorRowIndex = INVALID_ROW_INDEX;
		}

		public void EndRowsUpdate()
		{
			m_SelectionUpdateDepth--;
		}

		protected override void OnSelectionChanged( EventArgs e )
		{
			base.OnSelectionChanged( e );
			if( m_SelectionUpdateDepth == 0 ) {
				SelectedRowsChanged?.Invoke( GetSelectedRowIndices() );
			}
		}

		protected override void OnMouseDown( MouseEventArgs e )
		{
			if( e.Button == MouseButtons.Left && HitTest( e.X, e.Y ).RowIndex >= 0 ) {
				Focus();
				Capture = true;
				m_IsRowGesture = true;
				HandleRowMouseDown( e );
				return;
			}
			base.OnMouseDown( e );
		}

		protected override void OnMouseMove( MouseEventArgs e )
		{
			if( m_IsRowGesture ) {
				HandleRowMouseMove( e );
				return;
			}
			base.OnMouseMove( e );
		}

		protected override void OnMouseUp( MouseEventArgs e )
		{
			if( m_IsRowGesture && e.Button == MouseButtons.Left ) {
				List<int> draggedRows = null;
				int targetIndex = INVALID_ROW_INDEX;
				bool after = false;
				int clickedIndex = INVALID_ROW_INDEX;
				// Separate a completed drag from a single click
				if( m_ActiveDrag != null && UpdateDropTarget( e.Location ) ) {
					draggedRows = m_ActiveDrag;
					targetIndex = m_DropRowIndex;
					after = m_DropAfter;
				}
				else if( m_ActiveDrag == null && m_ClickPending
					&& m_DragRowIndex >= 0 && m_DragRowIndex < Rows.Count ) {
					clickedIndex = m_DragRowIndex;
				}
				CancelGesture();
				if( draggedRows != null ) {
					MoveRequested?.Invoke( draggedRows, targetIndex, after );
				}
				else if( clickedIndex >= 0 ) {
					SetSelectedRowIndices( new[] { clickedIndex } );
					SelectedRowsChanged?.Invoke( GetSelectedRowIndices() );
				}
				return;
			}
			base.OnMouseUp( e );
		}

		protected override void OnMouseCaptureChanged( EventArgs e )
		{
			if( !Capture && m_IsRowGesture ) {
				CancelGesture();
			}
			base.OnMouseCaptureChanged( e );
		}

		protected override bool ProcessCmdKey( ref Message msg, Keys keyData )
		{
			if( keyData == Keys.Escape && m_IsRowGesture ) {
				CancelGesture();
				return true;
			}
			return base.ProcessCmdKey( ref msg, keyData );
		}

		protected override void OnMouseWheel( MouseEventArgs e )
		{
			if( m_ActiveDrag != null ) {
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
			m_DragArmed = false;
			m_ClickPending = false;
			m_MouseDownPoint = e.Location;
			m_DragRowIndex = HitTest( e.X, e.Y ).RowIndex;
			bool ctrl = ( ModifierKeys & Keys.Control ) != 0;
			bool shift = ( ModifierKeys & Keys.Shift ) != 0;
			List<int> selectedIndices = GetSelectedRowIndices();
			// Select rows between the anchor and clicked row
			if( shift ) {
				if( AnchorRowIndex < 0 || AnchorRowIndex >= Rows.Count ) {
					AnchorRowIndex = m_DragRowIndex;
				}
				if( !ctrl ) {
					selectedIndices.Clear();
				}
				for( int i = Math.Min( AnchorRowIndex, m_DragRowIndex ); i <= Math.Max( AnchorRowIndex, m_DragRowIndex ); i++ ) {
					if( !selectedIndices.Contains( i ) ) {
						selectedIndices.Add( i );
					}
				}
			}
			else if( ctrl ) {
				// Toggle the clicked row in the selection
				if( !selectedIndices.Remove( m_DragRowIndex ) ) {
					selectedIndices.Add( m_DragRowIndex );
				}
				AnchorRowIndex = m_DragRowIndex;
			}
			else {
				if( !selectedIndices.Contains( m_DragRowIndex ) ) {
					selectedIndices = new List<int> { m_DragRowIndex };
				}
				AnchorRowIndex = m_DragRowIndex;
				// Delay clearing other selected rows until mouse release
				m_ClickPending = true;
				m_DragArmed = true;
			}
			m_SelectionUpdateDepth++;
			try {
				CurrentCell = Rows[ m_DragRowIndex ].Cells[ 0 ];
				SetSelectedRowIndices( selectedIndices );
			}
			finally {
				// Restore event handling even if selection fails
				m_SelectionUpdateDepth--;
			}
			SelectedRowsChanged?.Invoke( GetSelectedRowIndices() );
		}

		void HandleRowMouseMove( MouseEventArgs e )
		{
			if( ( e.Button & MouseButtons.Left ) == 0 ) {
				CancelGesture();
				return;
			}
			if( m_ActiveDrag != null ) {
				UpdateDropTarget( e.Location );
				return;
			}
			if( !m_DragArmed ) {
				return;
			}
			if( ( ModifierKeys & ( Keys.Control | Keys.Shift ) ) != 0 ) {
				m_DragArmed = false;
				return;
			}
			// Start dragging only after passing the mouse threshold
			Size dragSize = SystemInformation.DragSize;
			Rectangle threshold = new Rectangle( m_MouseDownPoint.X - dragSize.Width / 2,
				m_MouseDownPoint.Y - dragSize.Height / 2, dragSize.Width, dragSize.Height );
			if( threshold.Contains( e.Location ) ) {
				return;
			}
			m_DragArmed = false;
			List<int> selectedIndices = GetSelectedRowIndices();
			if( m_DragRowIndex < 0 || m_DragRowIndex >= Rows.Count
				|| !selectedIndices.Contains( m_DragRowIndex ) ) {
				return;
			}
			m_ClickPending = false;
			m_ActiveDrag = selectedIndices;
			m_PreDragCursor = Cursor;
			m_WheelDelta = 0;
			UpdateDropTarget( e.Location );
		}

		protected override void OnPaint( PaintEventArgs e )
		{
			base.OnPaint( e );
			if( m_DropRowIndex < 0 || m_DropRowIndex >= Rows.Count ) {
				return;
			}
			Rectangle bounds = GetRowDisplayRectangle( m_DropRowIndex, false );
			int y = m_DropAfter ? bounds.Bottom - 1 : bounds.Top;
			using( Pen pen = new Pen( Color.DodgerBlue, INSERTION_MARK_PEN_WIDTH ) ) {
				e.Graphics.DrawLine( pen, bounds.Left, y, bounds.Right - 1, y );
			}
		}

		protected override void OnScroll( ScrollEventArgs e )
		{
			ClearInsertionMark();
			base.OnScroll( e );
			if( m_ActiveDrag != null ) {
				// Update the drop target after scrolling
				UpdateDropTarget( PointToClient( MousePosition ) );
			}
		}

		bool UpdateDropTarget( Point point )
		{
			int index = ClientRectangle.Contains( point ) ? HitTest( point.X, point.Y ).RowIndex : INVALID_ROW_INDEX;
			// Reject drops outside rows or on selected rows
			if( m_ActiveDrag == null || index < 0 || m_ActiveDrag.Contains( index ) ) {
				ClearInsertionMark();
				if( m_ActiveDrag != null ) {
					Cursor = Cursors.No;
				}
				return false;
			}
			Cursor = Cursors.Hand;
			Rectangle bounds = GetRowDisplayRectangle( index, false );
			// Use the row midpoint to choose before or after
			bool after = point.Y >= bounds.Top + bounds.Height / 2;
			int y = after ? bounds.Bottom - 1 : bounds.Top;
			Rectangle insertionBounds = new Rectangle( bounds.Left, y - INSERTION_MARK_VERTICAL_OFFSET,
				bounds.Width, INSERTION_MARK_INVALIDATE_HEIGHT );
			if( m_DropRowIndex == index && m_DropAfter == after && m_InsertionMarkBounds == insertionBounds ) {
				return true;
			}
			// Redraw the old and new insertion marks
			Rectangle oldBounds = m_InsertionMarkBounds;
			m_DropRowIndex = index;
			m_DropAfter = after;
			m_InsertionMarkBounds = insertionBounds;
			InvalidateInsertionMark( oldBounds );
			InvalidateInsertionMark( insertionBounds );
			return true;
		}

		void ClearInsertionMark()
		{
			if( m_DropRowIndex < 0 ) {
				return;
			}
			Rectangle oldBounds = m_InsertionMarkBounds;
			m_DropRowIndex = INVALID_ROW_INDEX;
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
			bool releaseCapture = m_IsRowGesture;
			if( m_ActiveDrag != null ) {
				Cursor = m_PreDragCursor;
				m_PreDragCursor = null;
			}
			m_IsRowGesture = false;
			m_DragArmed = false;
			m_ClickPending = false;
			m_DragRowIndex = INVALID_ROW_INDEX;
			m_ActiveDrag = null;
			m_WheelDelta = 0;
			ClearInsertionMark();
			if( releaseCapture && IsHandleCreated && Capture ) {
				Capture = false;
			}
		}

		void ScrollDuringDrag( int delta, Point point )
		{
			int lines = SystemInformation.MouseWheelScrollLines;
			if( lines == 0 || FirstDisplayedScrollingRowIndex < 0 ) {
				return;
			}
			// Accumulate partial wheel movement into full steps
			m_WheelDelta += delta;
			int notches = m_WheelDelta / WHEEL_DELTA;
			m_WheelDelta %= WHEEL_DELTA;
			if( notches == 0 ) {
				return;
			}
			// Use page height when wheel scrolling is by page
			int count = lines < 0 ? Math.Max( 1, DisplayedRowCount( false ) ) : lines;
			int steps = Math.Abs( notches ) * count;
			int index = FirstDisplayedScrollingRowIndex;
			int maxFirst = GetLastScrollingStart();
			// Scroll visible rows without passing the last start
			for( int i = 0; i < steps; i++ ) {
				int next = notches > 0 ? Rows.GetPreviousRow( index, DataGridViewElementStates.Visible )
					: Rows.GetNextRow( index, DataGridViewElementStates.Visible );
				if( next < 0 || ( notches < 0 && next > maxFirst ) || Rows[ next ].Frozen ) {
					break;
				}
				index = next;
			}
			ClearInsertionMark();
			m_SelectionUpdateDepth++;
			try {
				if( index != FirstDisplayedScrollingRowIndex ) {
					FirstDisplayedScrollingRowIndex = index;
				}
			}
			finally {
				// Restore event handling even if scrolling fails
				m_SelectionUpdateDepth--;
			}
			UpdateDropTarget( point );
		}

		int GetLastScrollingStart()
		{
			// Find the height available for rows
			int height = ClientSize.Height - ( ColumnHeadersVisible ? ColumnHeadersHeight : 0 );
			if( BorderStyle == BorderStyle.Fixed3D ) {
				height -= 2 * SystemInformation.Border3DSize.Height;
			}
			else if( BorderStyle == BorderStyle.FixedSingle ) {
				height -= 2 * SystemInformation.BorderSize.Height;
			}
			foreach( HScrollBar bar in Controls.OfType<HScrollBar>() ) {
				if( bar.Visible ) {
					height -= bar.Height;
				}
			}
			int total = 0;
			int first = INVALID_ROW_INDEX;
			// Fit bottom rows to find the last scroll start
			for( int i = Rows.Count - 1; i >= 0; i-- ) {
				if( !Rows[ i ].Visible || Rows[ i ].Frozen ) {
					continue;
				}
				if( first >= 0 && total + Rows[ i ].Height > height ) {
					break;
				}
				first = i;
				total += Rows[ i ].Height;
			}
			return first >= 0 ? first : FirstDisplayedScrollingRowIndex;
		}

		protected override void OnHandleDestroyed( EventArgs e )
		{
			CancelGesture();
			base.OnHandleDestroyed( e );
		}

		protected override void Dispose( bool disposing )
		{
			if( disposing ) {
				CancelGesture();
			}
			base.Dispose( disposing );
		}

		const int WHEEL_DELTA = 120;
		const int INSERTION_MARK_INVALIDATE_HEIGHT = 5;
		const int INSERTION_MARK_VERTICAL_OFFSET = 2;
		const int INSERTION_MARK_PEN_WIDTH = 2;
		const int INVALID_ROW_INDEX = -1;
		int m_WheelDelta;
		int m_SelectionUpdateDepth;
		bool m_IsRowGesture;
		bool m_ClickPending;
		bool m_DragArmed;
		Point m_MouseDownPoint;
		int m_DragRowIndex = INVALID_ROW_INDEX;
		List<int> m_ActiveDrag;
		Cursor m_PreDragCursor;
		int m_DropRowIndex = INVALID_ROW_INDEX;
		bool m_DropAfter;
		Rectangle m_InsertionMarkBounds;
	}
}
