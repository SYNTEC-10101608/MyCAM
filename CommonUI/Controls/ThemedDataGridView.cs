using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using CommonUI.Theme;

namespace CommonUI.Controls
{
	/// <summary>
	/// List with the theme colors: white surface, divider grid lines, flat header. The colors are fixed here and not
	/// written to the designer file. Optionally the rows are selected by <see cref="SelectionRule"/> and the selected
	/// rows can be dragged to request a move (<see cref="IsSelectionRuleEnabled"/>,
	/// <see cref="IsDragReorderEnabled"/>); both are off by default and leave the list as before.
	/// </summary>
	public class ThemedDataGridView : DataGridView
	{
		/// <summary>
		/// Occurs when the selection rule or <see cref="SetSelectedRowIndexes"/> changes the selected rows, once per
		/// operation; not raised inside <see cref="BeginFill"/>.
		/// </summary>
		public event EventHandler SelectedRowsChanged;

		/// <summary>
		/// Occurs when the user drops the selected rows at an insert position; the rows are not moved, the owner
		/// rebuilds them. Not raised inside <see cref="BeginFill"/>.
		/// </summary>
		public event EventHandler<RowMoveRequestedEventArgs> RowMoveRequested;

		/// <summary>
		/// Create a read-only list in the theme colors and fonts.
		/// </summary>
		public ThemedDataGridView()
		{
			base.BackgroundColor = ThemeColors.SURFACE;
			base.BorderStyle = BorderStyle.None;
			base.GridColor = ThemeColors.DIVIDER;
			EnableHeadersVisualStyles = false;
			ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
			ColumnHeadersDefaultCellStyle.BackColor = ThemeColors.SURFACE_ALT;
			ColumnHeadersDefaultCellStyle.ForeColor = ThemeColors.TEXT_SECONDARY;
			ColumnHeadersDefaultCellStyle.SelectionBackColor = ThemeColors.SURFACE_ALT;
			DefaultCellStyle.BackColor = ThemeColors.SURFACE;
			DefaultCellStyle.SelectionBackColor = ThemeColors.ACCENT_TINT_STRONG;
			DefaultCellStyle.SelectionForeColor = ThemeColors.TEXT;
		}

		/// <summary>
		/// Text role of the cells, e.g. Error for current alarms.
		/// </summary>
		[Category( "Appearance" )]
		[DefaultValue( TextRole.Body )]
		public TextRole CellRole
		{
			get => m_CellRole;
			set
			{
				m_CellRole = value;
				DefaultCellStyle.ForeColor = ThemeText.GetColor( value );
				Invalidate();
			}
		}

		/// <summary>
		/// True to select whole rows by <see cref="SelectionRule"/>: click and Up / Down with Ctrl / Shift, Ctrl+A,
		/// Ctrl+R. Turning it on sets <see cref="DataGridView.MultiSelect"/> and full row selection; the rows then show
		/// only the selection of the rule and <see cref="SetSelectedRowIndexes"/>. A left press on a row is handled
		/// here: it raises no MouseDown or cell mouse down event, and with <see cref="IsDragReorderEnabled"/> a press
		/// without Ctrl and Shift raises no MouseMove until the press ends.
		/// </summary>
		[Category( "Behavior" )]
		[DefaultValue( false )]
		public bool IsSelectionRuleEnabled
		{
			get => m_isSelectionRuleEnabled;
			set
			{
				if( value == m_isSelectionRuleEnabled ) {
					return;
				}

				// the rule starts from the rows selected so far
				m_SelectedIndexList = GetRowsSelectedIndexList();
				m_nAnchorIndex = SelectionRule.NO_INDEX;
				m_nCurrentIndex = SelectionRule.NO_INDEX;
				m_isSelectionRuleEnabled = value;
				if( value ) {
					MultiSelect = true;
					SelectionMode = DataGridViewSelectionMode.FullRowSelect;
				}
			}
		}

		/// <summary>
		/// True to let the user drag the selected rows and drop them before or after another row, which raises
		/// <see cref="RowMoveRequested"/>. Takes effect only with <see cref="IsSelectionRuleEnabled"/>; only a press
		/// without Ctrl and Shift drags, and such a press on a selected row then selects only that row on release when
		/// the mouse did not drag. Ctrl or Shift held down before the mouse passes the drag size cancels the press: it
		/// neither drags nor selects on release.
		/// </summary>
		[Category( "Behavior" )]
		[DefaultValue( false )]
		public bool IsDragReorderEnabled
		{
			get => m_isDragReorderEnabled;
			set
			{
				if( value == false ) {
					EndPress();
				}
				m_isDragReorderEnabled = value;
			}
		}

		[Browsable( false )]
		[EditorBrowsable( EditorBrowsableState.Never )]
		[DesignerSerializationVisibility( DesignerSerializationVisibility.Hidden )]
		public new Color BackgroundColor
		{
			get => base.BackgroundColor;
			set => base.BackgroundColor = value;
		}

		[Browsable( false )]
		[EditorBrowsable( EditorBrowsableState.Never )]
		[DesignerSerializationVisibility( DesignerSerializationVisibility.Hidden )]
		public new BorderStyle BorderStyle
		{
			get => base.BorderStyle;
			set => base.BorderStyle = value;
		}

		[Browsable( false )]
		[EditorBrowsable( EditorBrowsableState.Never )]
		[DesignerSerializationVisibility( DesignerSerializationVisibility.Hidden )]
		public new Color GridColor
		{
			get => base.GridColor;
			set => base.GridColor = value;
		}

		/// <summary>
		/// Get the selected rows.
		/// </summary>
		/// <returns>0-based indexes of the selected rows in ascending order.</returns>
		public IReadOnlyList<int> GetSelectedRowIndexList()
		{
			if( m_isSelectionRuleEnabled ) {
				int nRowCount = Rows.Count;
				return m_SelectedIndexList.Where( nIndex => nIndex < nRowCount ).ToList().AsReadOnly();
			}
			return GetRowsSelectedIndexList().AsReadOnly();
		}

		/// <summary>
		/// Get the anchor of Shift of the selection rule, e.g. to set it again on the same item after the rows are
		/// rebuilt in another order.
		/// </summary>
		/// <returns>0-based index of the anchor row; -1 without the selection rule or an anchor.</returns>
		public int GetAnchorRowIndex()
		{
			bool isAnchorInRange = m_nAnchorIndex >= 0 && m_nAnchorIndex < Rows.Count;
			if( m_isSelectionRuleEnabled == false || isAnchorInRange == false ) {
				return SelectionRule.NO_INDEX;
			}
			return m_nAnchorIndex;
		}

		/// <summary>
		/// Select exactly the given rows. With the selection rule, a different selection moves the anchor of Shift
		/// and the row the arrow keys move from to its last row, and the same selection (e.g. set again after the rows
		/// are rebuilt) keeps them. Raises <see cref="SelectedRowsChanged"/> when the selection changes.
		/// </summary>
		/// <param name="rowIndexes">0-based indexes of the rows to select; indexes out of range and null are
		/// ignored.</param>
		public void SetSelectedRowIndexes( IEnumerable<int> rowIndexes )
		{
			SetSelectedRowIndexes( rowIndexes, SelectionRule.NO_INDEX );
		}

		/// <summary>
		/// Select exactly the given rows and put the anchor of Shift on the given row, e.g. on the row of the anchor
		/// item after the rows are rebuilt in another order. With the selection rule, an anchor row in range that
		/// differs from the anchor so far becomes the anchor and the row the arrow keys move from, also when it is not
		/// selected, as after Ctrl clicks a selected row off; without an anchor row in range they are left to
		/// <see cref="SetSelectedRowIndexes(IEnumerable{int})"/>. When the selected rows change from all the ones
		/// before, also from those dropped with fewer rows, and none of them is shown, the list scrolls to show the
		/// visible selected row nearest to the row the arrow keys move from; otherwise it scrolls to show that row when
		/// it moves out of view. Raises <see cref="SelectedRowsChanged"/> when the selection changes.
		/// </summary>
		/// <param name="rowIndexes">0-based indexes of the rows to select; indexes out of range and null are
		/// ignored.</param>
		/// <param name="nAnchorRowIndex">0-based index of the anchor row; -1 or out of range for none.</param>
		public void SetSelectedRowIndexes( IEnumerable<int> rowIndexes, int nAnchorRowIndex )
		{
			int nRowCount = Rows.Count;
			List<int> newIndexList = ( rowIndexes ?? Enumerable.Empty<int>() )
				.Where( nIndex => nIndex >= 0 && nIndex < nRowCount )
				.Distinct()
				.OrderBy( nIndex => nIndex )
				.ToList();
			bool isChanged = newIndexList.SequenceEqual( GetSelectedRowIndexList() ) == false;
			if( m_isSelectionRuleEnabled ) {
				// compared with the whole selection before, as fewer rows rebuilt may have dropped a selected row that
				// the selected rows left are then shown without
				bool isRowSetChanged = newIndexList.SequenceEqual( m_SelectedIndexList ) == false;
				int nCurrentIndexBefore = m_nCurrentIndex;
				SetAnchorOfSelection( newIndexList, nAnchorRowIndex, isRowSetChanged );
				m_SelectedIndexList = newIndexList;
				ShowSetSelection( nCurrentIndexBefore, isRowSetChanged );
			}
			ApplySelectionToRows( newIndexList );
			if( isChanged ) {
				RaiseSelectedRowsChanged();
			}
		}

		/// <summary>
		/// Start filling the rows and the selection by code: until the returned object is disposed no
		/// <see cref="SelectedRowsChanged"/> or <see cref="RowMoveRequested"/> is raised. Fills may nest; when the
		/// outermost one ends, the rows show the selection set inside it, or the one before it.
		/// </summary>
		/// <returns>Dispose it to end the fill, e.g. with a using statement; disposing again does nothing.</returns>
		public IDisposable BeginFill()
		{
			m_nFillDepth++;
			return new FillScope( this );
		}

		protected override void OnMouseDown( MouseEventArgs e )
		{
			int nRowIndex = GetRowIndexAt( e.Location );
			bool isRuleClick = m_isSelectionRuleEnabled && e.Button == MouseButtons.Left
				&& nRowIndex != SelectionRule.NO_INDEX;

			// other buttons, the headers and the empty area keep the default handling
			if( isRuleClick == false ) {
				base.OnMouseDown( e );
				return;
			}

			// the default handling would select by itself and track the mouse for a range selection
			if( Focused == false ) {
				Focus();
			}
			bool isCtrl = ( ModifierKeys & Keys.Control ) == Keys.Control;
			bool isShift = ( ModifierKeys & Keys.Shift ) == Keys.Shift;
			PressRow( nRowIndex, e.Location, isCtrl, isShift );
		}

		protected override void OnMouseMove( MouseEventArgs e )
		{
			// the default handling of a press it did not see would set the row resize cursor over the row borders
			if( m_isPressed == false ) {
				base.OnMouseMove( e );
				return;
			}
			bool isCtrl = ( ModifierKeys & Keys.Control ) == Keys.Control;
			bool isShift = ( ModifierKeys & Keys.Shift ) == Keys.Shift;
			MovePress( e.Location, isCtrl, isShift );
		}

		protected override void OnMouseUp( MouseEventArgs e )
		{
			if( m_isPressed && e.Button == MouseButtons.Left ) {
				ReleasePress( e.Location );
			}
			base.OnMouseUp( e );
		}

		protected override void OnMouseWheel( MouseEventArgs e )
		{
			base.OnMouseWheel( e );

			// the rows under the mouse changed
			if( m_isDragging ) {
				UpdateDrag( m_LastDragPoint );
			}
		}

		protected override void OnMouseCaptureChanged( EventArgs e )
		{
			// another window took the mouse, e.g. a message box: the press ends without a move or a click
			if( m_isPressed && Capture == false ) {
				EndPress();
			}
			base.OnMouseCaptureChanged( e );
		}

		protected override bool ProcessDialogKey( Keys keyData )
		{
			// Esc ends the press or the drag without a move; the selection already changed stays
			bool isEscape = ( keyData & Keys.KeyCode ) == Keys.Escape;
			if( m_isPressed && isEscape ) {
				EndPress();
				return true;
			}
			return base.ProcessDialogKey( keyData );
		}

		protected override void OnKeyDown( KeyEventArgs e )
		{
			base.OnKeyDown( e );

			// the default handling passes only its own keys to ProcessDataGridViewKey, which leaves out Ctrl+R
			if( e.Handled == false && ProcessSelectionKey( e ) ) {
				e.Handled = true;
			}
		}

		protected override bool ProcessDataGridViewKey( KeyEventArgs e )
		{
			// other keys keep the default handling; a selection it makes is undone
			if( ProcessSelectionKey( e ) ) {
				return true;
			}
			return base.ProcessDataGridViewKey( e );
		}

		protected override void OnSelectionChanged( EventArgs e )
		{
			// the default handling selects rows by itself on focus, navigation keys and added rows; the rows show
			// the selection of the rule only
			if( m_isSelectionRuleEnabled && m_isApplyingSelection == false ) {
				ApplySelectionToRows( m_SelectedIndexList );
			}
			base.OnSelectionChanged( e );
		}

		protected override void OnPaint( PaintEventArgs e )
		{
			base.OnPaint( e );
			if( m_isDragging == false || m_nInsertIndex == SelectionRule.NO_INDEX ) {
				return;
			}
			if( TryGetInsertLineY( m_nInsertIndex, out int nLineY ) == false ) {
				return;
			}
			using( SolidBrush brush = new SolidBrush( ThemeColors.ACCENT ) ) {
				e.Graphics.FillRectangle( brush, 0, nLineY - INSERT_LINE_WIDTH / 2, ClientSize.Width,
					INSERT_LINE_WIDTH );
			}
		}

		protected override void Dispose( bool disposing )
		{
			if( disposing ) {
				m_AutoScrollTimer?.Dispose();
				m_AutoScrollTimer = null;
			}
			base.Dispose( disposing );
		}

		// true when the key is a command of the selection rule
		private bool ProcessSelectionKey( KeyEventArgs e )
		{
			if( m_isSelectionRuleEnabled == false ) {
				return false;
			}

			// AUTO-22189: keys the rule does not define do nothing, so the list has no behavior outside the rule
			if( IsDeniedKey( e.KeyCode ) ) {
				return true;
			}
			SelectionRule.KeyCommand command = SelectionRule.GetKeyCommand( e.KeyData );

			// the selection stays as it is while the mouse holds the rows
			if( m_isPressed && command != SelectionRule.KeyCommand.None ) {
				return true;
			}
			switch( command ) {
				case SelectionRule.KeyCommand.MoveUp:
					MoveCurrentRow( SelectionRule.MoveDirection.Up, e.Control, e.Shift );
					return true;
				case SelectionRule.KeyCommand.MoveDown:
					MoveCurrentRow( SelectionRule.MoveDirection.Down, e.Control, e.Shift );
					return true;
				case SelectionRule.KeyCommand.SelectAll:
					ApplyState( SelectionRule.SelectAll( Rows.Count, GetState(), true ) );
					return true;
				case SelectionRule.KeyCommand.Reverse:
					ApplyState( SelectionRule.Reverse( Rows.Count, GetState(), true ) );
					return true;
				case SelectionRule.KeyCommand.None:
					return false;
				default:

					// an unknown command keeps the default handling
					return false;
			}
		}

		// navigation keys of the default handling that move the current cell or select a row
		private static bool IsDeniedKey( Keys keyCode )
		{
			switch( keyCode ) {
				case Keys.Home:
				case Keys.End:
				case Keys.PageUp:
				case Keys.PageDown:
				case Keys.Space:
					return true;
				default:

					// other keys go on to the rule or the default handling
					return false;
			}
		}

		// a plain press on a selected row of a draggable list keeps the selection so that it can be dragged; the
		// release without a drag then selects only that row
		private void PressRow( int nRowIndex, Point location, bool isCtrl, bool isShift )
		{
			bool isPlainPress = isCtrl == false && isShift == false;
			bool isRowSelected = GetSelectedRowIndexList().Contains( nRowIndex );
			bool isClickDeferred = m_isDragReorderEnabled && isRowSelected && isPlainPress;
			if( isClickDeferred == false ) {
				ClickRow( nRowIndex, isCtrl, isShift );
			}

			// a press with Ctrl or Shift only changes the selection, so moving the mouse after it reorders nothing
			if( m_isDragReorderEnabled == false || isPlainPress == false ) {
				return;
			}
			m_isPressed = true;
			m_isClickPending = isClickDeferred;
			m_nPressRowIndex = nRowIndex;
			m_PressPoint = location;

			// the mouse moves and the release outside the list still come here
			Capture = true;
		}

		// the press becomes a drag once the mouse passes the drag size
		private void MovePress( Point location, bool isCtrl, bool isShift )
		{
			if( m_isDragging == false ) {
				if( IsBeyondDragSize( location ) == false ) {
					return;
				}

				// Ctrl or Shift held down before the drag starts makes the press a selection with the modifier, which
				// never drags; the selection stays as it is, without the click deferred to the release
				bool isPlainPress = isCtrl == false && isShift == false;
				if( isPlainPress == false ) {
					EndPress();
					return;
				}

				// the owner set a selection without the pressed row during the press: nothing to drag
				if( GetSelectedRowIndexList().Contains( m_nPressRowIndex ) == false ) {
					return;
				}
				StartDrag();
			}
			UpdateDrag( location );
		}

		private void ReleasePress( Point location )
		{
			if( m_isDragging ) {
				UpdateDrag( location );
			}
			bool isDropped = m_isDragging && m_nInsertIndex != SelectionRule.NO_INDEX;
			int nInsertIndex = m_nInsertIndex;
			bool isClickPending = m_isClickPending;
			int nPressRowIndex = m_nPressRowIndex;
			EndPress();
			if( isDropped ) {
				RaiseRowMoveRequested( new RowMoveRequestedEventArgs( GetSelectedRowIndexList(), nInsertIndex ) );
			}
			else if( isClickPending ) {
				ClickRow( nPressRowIndex, false, false );
			}
		}

		private void StartDrag()
		{
			m_isDragging = true;
			m_isClickPending = false;
			if( m_AutoScrollTimer == null ) {
				m_AutoScrollTimer = new Timer();
				m_AutoScrollTimer.Interval = AUTO_SCROLL_INTERVAL;
				m_AutoScrollTimer.Tick += AutoScrollTimer_Tick;
			}
		}

		private void UpdateDrag( Point location )
		{
			m_LastDragPoint = location;
			int nInsertIndex = GetInsertIndex( location );
			if( nInsertIndex != m_nInsertIndex ) {
				m_nInsertIndex = nInsertIndex;
				Invalidate();
			}
			Cursor = nInsertIndex == SelectionRule.NO_INDEX ? Cursors.No : Cursors.Default;
			m_AutoScrollTimer.Enabled = GetAutoScrollStep( location ) != 0;
		}

		// clears the press and the drag; a release, Esc and a lost capture all end here
		private void EndPress()
		{
			bool isDragging = m_isDragging;
			m_isPressed = false;
			m_isDragging = false;
			m_isClickPending = false;
			m_nPressRowIndex = SelectionRule.NO_INDEX;
			m_nInsertIndex = SelectionRule.NO_INDEX;
			m_AutoScrollTimer?.Stop();
			if( isDragging ) {
				Cursor = Cursors.Default;
				Invalidate();
			}
			if( Capture ) {
				Capture = false;
			}
		}

		private bool IsBeyondDragSize( Point location )
		{
			Size dragSize = SystemInformation.DragSize;
			Rectangle dragBounds = new Rectangle( m_PressPoint.X - dragSize.Width / 2,
				m_PressPoint.Y - dragSize.Height / 2, dragSize.Width, dragSize.Height );
			return dragBounds.Contains( location ) == false;
		}

		// index of the row the dragged rows would go before (the row count for after the last row), or NO_INDEX
		// when the mouse is outside the list, not on the cells or the header of a row (e.g. on a scroll bar or the
		// empty area) or on a dragged row
		private int GetInsertIndex( Point location )
		{
			if( ClientRectangle.Contains( location ) == false ) {
				return SelectionRule.NO_INDEX;
			}
			int nRowIndex = GetRowIndexAt( location );
			if( nRowIndex == SelectionRule.NO_INDEX ) {
				return SelectionRule.NO_INDEX;
			}
			if( GetSelectedRowIndexList().Contains( nRowIndex ) ) {
				return SelectionRule.NO_INDEX;
			}
			Rectangle rowBounds = GetRowDisplayRectangle( nRowIndex, false );
			bool isUpperHalf = location.Y < rowBounds.Top + rowBounds.Height / 2;
			return isUpperHalf ? nRowIndex : nRowIndex + 1;
		}

		private bool TryGetInsertLineY( int nInsertIndex, out int nLineY )
		{
			nLineY = 0;
			Rectangle rowBounds;

			// between two rows the line is on the top of the next one, after the last row on its bottom
			if( nInsertIndex < Rows.Count ) {
				rowBounds = GetRowDisplayRectangle( nInsertIndex, false );
				nLineY = rowBounds.Top;
			}
			else {
				rowBounds = GetRowDisplayRectangle( nInsertIndex - 1, false );
				nLineY = rowBounds.Bottom - 1;
			}

			// the row is scrolled out of view
			return rowBounds.Height > 0;
		}

		// -1 scrolls up, 1 down, 0 not: the mouse is within half a row of the top or the bottom of the rows, or beyond
		private int GetAutoScrollStep( Point location )
		{
			int nZoneHeight = RowTemplate.Height / 2;
			int nRowsTop = ColumnHeadersVisible ? ColumnHeadersHeight : 0;
			int nScrollBarHeight = HorizontalScrollBar.Visible ? HorizontalScrollBar.Height : 0;
			int nRowsBottom = ClientSize.Height - nScrollBarHeight;
			if( location.Y < nRowsTop + nZoneHeight ) {
				return -1;
			}
			if( location.Y >= nRowsBottom - nZoneHeight ) {
				return 1;
			}
			return 0;
		}

		private void AutoScrollTimer_Tick( object sender, EventArgs e )
		{
			int nStep = GetAutoScrollStep( m_LastDragPoint );
			int nFirstIndex = FirstDisplayedScrollingRowIndex;

			// no rows, or nothing to scroll toward
			if( nStep == 0 || nFirstIndex < 0 ) {
				return;
			}

			// one visible scrolling row, as a frozen or hidden row cannot start the view
			bool isDown = nStep > 0;
			int nNewFirstIndex = StepScrollingRows( nFirstIndex, 1, isDown );
			bool isLastRowShown = IsRowShown( Rows.GetLastRow( DataGridViewElementStates.Visible ) );
			bool isAtEnd = nNewFirstIndex == nFirstIndex || ( isDown && isLastRowShown );
			if( isAtEnd ) {
				return;
			}
			FirstDisplayedScrollingRowIndex = nNewFirstIndex;
			UpdateDrag( m_LastDragPoint );
		}

		private void ClickRow( int nRowIndex, bool isCtrl, bool isShift )
		{
			ApplyState( SelectionRule.Click( Rows.Count, GetState(), nRowIndex, isCtrl, isShift, true ) );
		}

		private void MoveCurrentRow( SelectionRule.MoveDirection direction, bool isCtrl, bool isShift )
		{
			SelectionRule.State state = GetState();
			SelectionRule.State newState;

			// without a current row the arrow keys start from the first visible row, as a click on it, the same as
			// the tree; a list without a shown row starts from the first one
			bool isCurrentValid = m_nCurrentIndex >= 0 && m_nCurrentIndex < Rows.Count;
			int nFirstShownIndex = FirstDisplayedScrollingRowIndex;
			bool isFromFirstShown = isCurrentValid == false && nFirstShownIndex >= 0;
			if( isFromFirstShown ) {
				newState = SelectionRule.Click( Rows.Count, state, nFirstShownIndex, isCtrl, isShift, true );
			}
			else {
				newState = SelectionRule.Move( Rows.Count, state, direction, isCtrl, isShift, true );
			}

			// before the first or after the last row nothing moves and no event is raised
			bool isMoved = newState.CurrentIndex != state.CurrentIndex;
			if( isMoved == false ) {
				return;
			}
			ApplyState( newState );
		}

		private SelectionRule.State GetState()
		{
			return new SelectionRule.State( GetSelectedRowIndexList(), m_nAnchorIndex, m_nCurrentIndex );
		}

		// the anchor is set before the event, so a handler mirroring the same selection back keeps it
		private void ApplyState( SelectionRule.State newState )
		{
			bool isChanged = newState.SelectedIndexList.SequenceEqual( GetSelectedRowIndexList() ) == false;
			m_SelectedIndexList = newState.SelectedIndexList.ToList();
			m_nAnchorIndex = newState.AnchorIndex;
			m_nCurrentIndex = newState.CurrentIndex;
			SetCurrentRow( m_nCurrentIndex );
			ApplySelectionToRows( m_SelectedIndexList );
			if( isChanged ) {
				RaiseSelectedRowsChanged();
			}
		}

		// an anchor row given by the owner wins, selected or not, and the current row follows it as after a click with
		// Ctrl; otherwise the same selection keeps the anchor and the current row, and a different one moves them to
		// its last row
		private void SetAnchorOfSelection( List<int> newIndexList, int nAnchorRowIndex, bool isSelectionChanged )
		{
			bool isAnchorInRange = nAnchorRowIndex >= 0 && nAnchorRowIndex < Rows.Count;
			bool isAnchorMoved = isAnchorInRange && nAnchorRowIndex != m_nAnchorIndex;
			if( isSelectionChanged == false && isAnchorMoved == false ) {
				return;
			}
			int nLastIndex = newIndexList.Count > 0 ? newIndexList.Last() : SelectionRule.NO_INDEX;
			int nNewAnchorIndex = isAnchorInRange ? nAnchorRowIndex : nLastIndex;
			m_nAnchorIndex = nNewAnchorIndex;
			m_nCurrentIndex = nNewAnchorIndex;
		}

		// two checks in order: selected rows that changed with none of them in view are shown by the visible one
		// nearest to the current row (of two as near, the one with the smaller index), as the anchor may stay on an
		// unselected row apart from them and a hidden row cannot be shown; otherwise, also when every selected row is
		// hidden, a current row that moved out of view is shown, although the rebuilt rows may already have it as the
		// current cell; the same selection and current row keep where the user scrolled, e.g. after the rows are
		// rebuilt
		private void ShowSetSelection( int nCurrentIndexBefore, bool isSelectionChanged )
		{
			List<int> visibleSelectedIndexList = m_SelectedIndexList
				.Where( nIndex => Rows[ nIndex ].Visible )
				.ToList();
			bool isSelectionShown = visibleSelectedIndexList.Count == 0 || visibleSelectedIndexList.Any( IsRowShown );
			if( isSelectionChanged && isSelectionShown == false ) {
				SetCurrentRowKeepingScroll( m_nCurrentIndex );
				int nNearestIndex = visibleSelectedIndexList
					.OrderBy( nIndex => Math.Abs( nIndex - m_nCurrentIndex ) )
					.ThenBy( nIndex => nIndex )
					.First();
				ShowRow( nNearestIndex );
				return;
			}
			bool isCurrentMoved = m_nCurrentIndex != nCurrentIndexBefore;
			if( isCurrentMoved && IsRowShown( m_nCurrentIndex ) == false ) {
				SetCurrentRow( m_nCurrentIndex );
				ShowRow( m_nCurrentIndex );
				return;
			}
			SetCurrentRowKeepingScroll( m_nCurrentIndex );
		}

		// the current cell is set again without scrolling the list away from the rows the user looks at
		private void SetCurrentRowKeepingScroll( int nRowIndex )
		{
			int nFirstRowIndex = FirstDisplayedScrollingRowIndex;
			SetCurrentRow( nRowIndex );
			bool isFirstRowValid = nFirstRowIndex >= 0 && nFirstRowIndex < Rows.Count;
			bool isScrolled = FirstDisplayedScrollingRowIndex != nFirstRowIndex;

			// no row was shown, or the current cell did not scroll
			if( isFirstRowValid == false || isScrolled == false ) {
				return;
			}
			FirstDisplayedScrollingRowIndex = nFirstRowIndex;
		}

		// scrolls the least to bring the whole row into view, as a new current cell does; a frozen row is always in
		// view above the scrolling rows, which cannot start at it; the shown rows are counted over the visible
		// scrolling rows, so a hidden row neither takes a place in view nor becomes the first row to scroll to
		private void ShowRow( int nRowIndex )
		{
			// no current row, a hidden one, or a frozen one
			if( nRowIndex < 0 || nRowIndex >= Rows.Count || Rows[ nRowIndex ].Visible == false
				|| Rows[ nRowIndex ].Frozen ) {
				return;
			}
			int nFirstShownIndex = FirstDisplayedScrollingRowIndex;

			// no row is shown to scroll from
			if( nFirstShownIndex < 0 ) {
				return;
			}
			int nShownCount = GetShownScrollingRowCount();
			int nLastShownIndex = StepScrollingRows( nFirstShownIndex, nShownCount - 1, true );
			int nNewFirstIndex = nFirstShownIndex;
			if( nRowIndex < nFirstShownIndex ) {
				nNewFirstIndex = nRowIndex;
			}
			else if( nRowIndex > nLastShownIndex ) {
				nNewFirstIndex = StepScrollingRows( nRowIndex, nShownCount - 1, false );
			}

			// the row is already in view
			if( nNewFirstIndex == nFirstShownIndex ) {
				return;
			}
			FirstDisplayedScrollingRowIndex = nNewFirstIndex;
		}

		// the visible scrolling row the given number of such rows after or before the start row, or the last one there
		// is on the way
		private int StepScrollingRows( int nStartIndex, int nStepCount, bool isForward )
		{
			int nIndex = nStartIndex;
			for( int i = 0; i < nStepCount; i++ ) {
				int nNextIndex = isForward
					? Rows.GetNextRow( nIndex, DataGridViewElementStates.Visible, DataGridViewElementStates.Frozen )
					: Rows.GetPreviousRow( nIndex, DataGridViewElementStates.Visible, DataGridViewElementStates.Frozen );

				// no more visible scrolling rows that way
				if( nNextIndex < 0 ) {
					break;
				}
				nIndex = nNextIndex;
			}
			return nIndex;
		}

		// the whole row is in view: a visible frozen row, or one of the scrolling rows shown whole
		private bool IsRowShown( int nRowIndex )
		{
			// out of range, or a hidden row
			if( nRowIndex < 0 || nRowIndex >= Rows.Count || Rows[ nRowIndex ].Visible == false ) {
				return false;
			}
			if( Rows[ nRowIndex ].Frozen ) {
				return true;
			}
			int nFirstShownIndex = FirstDisplayedScrollingRowIndex;

			// no scrolling row is shown
			if( nFirstShownIndex < 0 ) {
				return false;
			}
			int nLastShownIndex = StepScrollingRows( nFirstShownIndex, GetShownScrollingRowCount() - 1, true );
			return nRowIndex >= nFirstShownIndex && nRowIndex <= nLastShownIndex;
		}

		// the rows shown whole below the frozen rows, at least one so that a list lower than a row still scrolls
		private int GetShownScrollingRowCount()
		{
			int nFrozenCount = Rows.GetRowCount( DataGridViewElementStates.Visible | DataGridViewElementStates.Frozen );
			return Math.Max( 1, DisplayedRowCount( false ) - nFrozenCount );
		}

		// the current cell follows the current row, so the focus cue and the scrolling follow the arrow keys
		private void SetCurrentRow( int nRowIndex )
		{
			// no current row, or a hidden one
			if( nRowIndex < 0 || nRowIndex >= Rows.Count || Rows[ nRowIndex ].Visible == false ) {
				return;
			}
			DataGridViewColumn column = Columns.GetFirstColumn( DataGridViewElementStates.Visible );

			// no column to hold the current cell
			if( column == null ) {
				return;
			}
			bool isCurrent = CurrentCellAddress.Y == nRowIndex && CurrentCellAddress.X == column.Index;
			if( isCurrent ) {
				return;
			}
			CurrentCell = Rows[ nRowIndex ].Cells[ column.Index ];
		}

		private void ApplySelectionToRows( IEnumerable<int> selectedIndexes )
		{
			HashSet<int> selectedSet = new HashSet<int>( selectedIndexes );
			m_isApplyingSelection = true;
			try {
				for( int i = 0; i < Rows.Count; i++ ) {
					bool isSelected = selectedSet.Contains( i );
					bool isShownSelected = ( Rows.GetRowState( i ) & DataGridViewElementStates.Selected ) != 0;
					if( isSelected != isShownSelected ) {
						Rows[ i ].Selected = isSelected;
					}
				}
			}
			finally {
				m_isApplyingSelection = false;
			}
		}

		private List<int> GetRowsSelectedIndexList()
		{
			return SelectedRows.Cast<DataGridViewRow>().Select( row => row.Index ).OrderBy( nIndex => nIndex ).ToList();
		}

		private int GetRowIndexAt( Point location )
		{
			HitTestInfo hitInfo = HitTest( location.X, location.Y );
			bool isOnRow = hitInfo.Type == DataGridViewHitTestType.Cell
				|| hitInfo.Type == DataGridViewHitTestType.RowHeader;
			if( isOnRow == false || hitInfo.RowIndex < 0 ) {
				return SelectionRule.NO_INDEX;
			}
			return hitInfo.RowIndex;
		}

		private void EndFill()
		{
			// disposed more often than begun
			if( m_nFillDepth == 0 ) {
				return;
			}
			m_nFillDepth--;
			if( m_nFillDepth == 0 && m_isSelectionRuleEnabled ) {
				ApplySelectionToRows( m_SelectedIndexList );
			}
		}

		private void RaiseSelectedRowsChanged()
		{
			if( m_nFillDepth > 0 ) {
				return;
			}
			SelectedRowsChanged?.Invoke( this, EventArgs.Empty );
		}

		private void RaiseRowMoveRequested( RowMoveRequestedEventArgs e )
		{
			if( m_nFillDepth > 0 ) {
				return;
			}
			RowMoveRequested?.Invoke( this, e );
		}

		// ends one fill when disposed
		private sealed class FillScope : IDisposable
		{
			public FillScope( ThemedDataGridView owner )
			{
				m_Owner = owner;
			}

			public void Dispose()
			{
				if( m_isDisposed ) {
					return;
				}
				m_isDisposed = true;
				m_Owner.EndFill();
			}

			private readonly ThemedDataGridView m_Owner;
			private bool m_isDisposed = false;
		}

		// in pixels, as SectionPanel draws its accent line
		private const int INSERT_LINE_WIDTH = 2;

		// in milliseconds: one row per tick while the mouse is at the top or the bottom of the rows
		private const int AUTO_SCROLL_INTERVAL = 50;

		TextRole m_CellRole = TextRole.Body;
		private bool m_isSelectionRuleEnabled = false;
		private bool m_isDragReorderEnabled = false;

		// the selection of the rule: the rows show it, and other selection of the default handling is undone
		private List<int> m_SelectedIndexList = new List<int>();
		private int m_nAnchorIndex = SelectionRule.NO_INDEX;
		private int m_nCurrentIndex = SelectionRule.NO_INDEX;
		private bool m_isApplyingSelection = false;
		private int m_nFillDepth = 0;

		// the left button is down on a row of a draggable list
		private bool m_isPressed = false;

		// a plain press on a selected row: the release without a drag selects only that row
		private bool m_isClickPending = false;
		private int m_nPressRowIndex = SelectionRule.NO_INDEX;
		private Point m_PressPoint;
		private bool m_isDragging = false;
		private Point m_LastDragPoint;
		private int m_nInsertIndex = SelectionRule.NO_INDEX;
		private Timer m_AutoScrollTimer;
	}
}
