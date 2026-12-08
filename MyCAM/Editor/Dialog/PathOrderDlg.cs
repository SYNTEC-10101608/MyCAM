using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using CommonUI.Controls;

namespace MyCAM.Editor.Dialog
{
	/// <summary>
	/// The path list, the path properties and the manual and automatic path order; every operation reorders or writes
	/// at once and the dialog stays open. The list shows the rows the action fills and raises the user's selection and
	/// drops; the operations work on the paths selected at that moment.
	/// </summary>
	internal partial class PathOrderDlg : ActionDialogBase
	{
		/// <summary>
		/// The user changed the selected rows of the path list; not raised while the dialog is being filled.
		/// </summary>
		public event Action<IReadOnlyList<int>> SelectedRowsChanged;

		/// <summary>
		/// The user dropped the dragged rows: 0-based row indexes in ascending order and the index of the row they go
		/// before (the row count for the end), counted before the move. The list does not move the rows.
		/// </summary>
		public event Action<IReadOnlyList<int>, int> MoveRowsRequested;

		/// <summary>
		/// "Move up" was clicked: move the path selected at that moment up one place. The move, flag and property
		/// events carry no path, and none is raised while the dialog is being filled.
		/// </summary>
		public event Action MoveUpRequested;

		/// <summary>
		/// "Move down" was clicked: move the selected path down one place.
		/// </summary>
		public event Action MoveDownRequested;

		/// <summary>
		/// "Move to top" was clicked: move the selected path to the first place.
		/// </summary>
		public event Action MoveToTopRequested;

		/// <summary>
		/// "Set flag" was clicked or a row of the list double-clicked: put the flag on the selected path.
		/// </summary>
		public event Action SetFlagRequested;

		/// <summary>
		/// "Move after flag" was clicked, or Enter pressed in the dialog outside the drop-down lists and numeric
		/// inputs, which keep their own Enter: move the selected path right after the flag path.
		/// </summary>
		public event Action MoveAfterFlagRequested;

		/// <summary>
		/// A tech layer button was clicked: write the layer to the selected paths.
		/// </summary>
		public event Action<int> LayerChangeRequested;

		/// <summary>
		/// "Process" (true) or "No process" (false) was clicked: write it to the selected paths.
		/// </summary>
		public event Action<bool> ProcessChangeRequested;

		/// <summary>
		/// "Apply" was clicked: sort the selected paths by these settings, read from the dialog at the click.
		/// </summary>
		public event Action<SortParams> ApplyRequested;

		public PathOrderDlg()
		{
			InitializeComponent();
			ApplyLanguage();
			m_numExtrusionBandwidth.SilentSetValue = (decimal)SortParams.DEFAULT_EXTRUSION_BANDWIDTH_MM;
			m_numRotationBandwidth.SilentSetValue = (decimal)SortParams.DEFAULT_ROTATION_BANDWIDTH_DEG;
			LoadImages();
			InitLocalizedTexts();
			InitLayerToolBar();
			UpdateSortMethodState();
			InitPathList();
			KeyPreview = true;
			KeyDown += OnDialogKeyDown;
		}

		/// <summary>
		/// Rebuild the rows of the path list, one per path in the path order; the selection and the flag are set
		/// again afterwards. The first shown row stays where it was, or the last row when the list became shorter.
		/// Raises no event.
		/// </summary>
		/// <param name="rowList">The rows in the path order.</param>
		public void SetPathRows( IReadOnlyList<PathOrderRow> rowList )
		{
			using( BeginFill() )
			using( m_dgvPathList.BeginFill() ) {
				int nFirstShownIndex = m_dgvPathList.FirstDisplayedScrollingRowIndex;
				m_dgvPathList.Rows.Clear();
				for( int i = 0; i < rowList.Count; i++ ) {
					int nTechLayer = rowList[ i ].TechLayer;
					bool isProcess = rowList[ i ].IsProcess;
					string szProcessText = isProcess ? m_tsbProcess.Text : m_tsbNoProcess.Text;
					int nRowIndex = m_dgvPathList.Rows.Add( ( i + 1 ).ToString(), nTechLayer.ToString(),
						szProcessText, string.Empty );

					// the cells draw the layer swatch beside the number and the icon of the tool bar button
					m_dgvPathList.Rows[ nRowIndex ].Cells[ m_colLayer.Index ].Tag = nTechLayer;
					m_dgvPathList.Rows[ nRowIndex ].Cells[ m_colProcess.Index ].Tag = isProcess;
				}
				RestoreFirstShownRow( nFirstShownIndex );
			}
		}

		/// <summary>
		/// Mark the row of the flag path.
		/// </summary>
		/// <param name="nRowIndex">0-based row index of the flag path; -1 for no flag path.</param>
		public void SetFlagRow( int nRowIndex )
		{
			using( BeginFill() )
			using( m_dgvPathList.BeginFill() ) {
				foreach( DataGridViewRow row in m_dgvPathList.Rows ) {
					row.Cells[ m_colFlag.Index ].Value = row.Index == nRowIndex ? FLAG_MARK : string.Empty;
				}
			}
		}

		/// <summary>
		/// Get the row Shift selects the range from on the path list.
		/// </summary>
		/// <returns>0-based row index; -1 for none.</returns>
		public int GetAnchorRow()
		{
			return m_dgvPathList.GetAnchorRowIndex();
		}

		/// <summary>
		/// Select exactly these rows of the path list. Raises no event.
		/// </summary>
		/// <param name="rowIndexes">0-based row indexes; indexes out of range are ignored.</param>
		/// <param name="nAnchorRowIndex">0-based index of the row Shift selects the range from, e.g. the row the
		/// anchor path has after a rebuild, also when it is not selected; -1 leaves it to the list.</param>
		public void SetSelectedRows( IEnumerable<int> rowIndexes, int nAnchorRowIndex = -1 )
		{
			using( BeginFill() )
			using( m_dgvPathList.BeginFill() ) {
				m_dgvPathList.SetSelectedRowIndexes( rowIndexes, nAnchorRowIndex );
			}
		}

		/// <summary>
		/// Enable the tool bar of the tech layers and the machining state, which needs at least one selected path.
		/// </summary>
		public void SetPropertyEnabled( bool isEnabled )
		{
			m_tsLayer.Enabled = isEnabled;
		}

		/// <summary>
		/// Enable the manual buttons.
		/// </summary>
		/// <param name="isMoveUpEnabled">"Move up" and "Move to top".</param>
		/// <param name="isMoveDownEnabled">"Move down".</param>
		/// <param name="isSetFlagEnabled">"Set flag".</param>
		/// <param name="isMoveAfterFlagEnabled">"Move after flag".</param>
		public void SetManualEnabled( bool isMoveUpEnabled, bool isMoveDownEnabled, bool isSetFlagEnabled,
			bool isMoveAfterFlagEnabled )
		{
			m_btnMoveUp.Enabled = m_btnMoveToTop.Enabled = isMoveUpEnabled;
			m_btnMoveDown.Enabled = isMoveDownEnabled;
			m_btnSetFlag.Enabled = isSetFlagEnabled;
			m_btnMoveAfterFlag.Enabled = isMoveAfterFlagEnabled;
		}

		/// <summary>
		/// Enable "Apply", which needs at least two selected paths.
		/// </summary>
		public void SetApplyEnabled( bool isEnabled )
		{
			m_btnApply.Enabled = isEnabled;
		}

		/// <summary>
		/// Preselect the cylinder axis of the cylinder sorts. Raises no event.
		/// </summary>
		public void SetCylinderAxis( CylinderAxisType axisType )
		{
			using( BeginFill() ) {
				switch( axisType ) {
					case CylinderAxisType.X:
						m_cmbCylinderAxis.SelectedIndex = 0;
						break;
					case CylinderAxisType.Y:
						m_cmbCylinderAxis.SelectedIndex = 1;
						break;
					case CylinderAxisType.Z:
						m_cmbCylinderAxis.SelectedIndex = 2;
						break;
					default:
						m_cmbCylinderAxis.SelectedIndex = 2;
						break;
				}
			}
		}

		// the rows are selected and dragged by the selection rule; the short values and the marks are centered
		private void InitPathList()
		{
			m_dgvPathList.IsSelectionRuleEnabled = true;
			m_dgvPathList.IsDragReorderEnabled = true;
			m_dgvPathList.SelectedRowsChanged += OnPathListSelectedRowsChanged;
			m_dgvPathList.RowMoveRequested += OnPathListRowMoveRequested;
			m_dgvPathList.CellPainting += OnPathListCellPainting;
			foreach( DataGridViewColumn column in m_dgvPathList.Columns ) {
				column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
				column.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
			}
		}

		// the rebuilt list keeps showing the rows the user looked at
		private void RestoreFirstShownRow( int nFirstShownIndex )
		{
			int nRowCount = m_dgvPathList.Rows.Count;

			// no row was shown before or is shown now
			if( nFirstShownIndex < 0 || nRowCount == 0 ) {
				return;
			}
			m_dgvPathList.FirstDisplayedScrollingRowIndex = Math.Min( nFirstShownIndex, nRowCount - 1 );
		}

		// combo box items, localized at runtime
		void InitLocalizedTexts()
		{
			FillItems( m_cmbSortMethod, 0,
				m_LanguageManager.TryGetString( "SortMethod_ShortestPath", SORT_METHOD_SHORTEST_PATH ),
				m_LanguageManager.TryGetString( "SortMethod_CylinderVertical", SORT_METHOD_CYLINDER_VERTICAL ),
				m_LanguageManager.TryGetString( "SortMethod_CylinderHorizontal", SORT_METHOD_CYLINDER_HORIZONTAL ) );
			FillItems( m_cmbCylinderAxis, 2,
				m_LanguageManager.TryGetString( "Axis_X", AXIS_X ),
				m_LanguageManager.TryGetString( "Axis_Y", AXIS_Y ),
				m_LanguageManager.TryGetString( "Axis_Z", AXIS_Z ) );
			FillItems( m_cmbExtrusionDir, 0,
				m_LanguageManager.TryGetString( "ExtrusionDir_FromTop", EXTRUSION_DIR_FROM_TOP ),
				m_LanguageManager.TryGetString( "ExtrusionDir_FromBottom", EXTRUSION_DIR_FROM_BOTTOM ) );
			FillItems( m_cmbRotationDir, 0,
				m_LanguageManager.TryGetString( "RotationDir_Clockwise", ROTATION_DIR_CLOCKWISE ),
				m_LanguageManager.TryGetString( "RotationDir_Counterclockwise", ROTATION_DIR_COUNTERCLOCKWISE ) );
		}

		// the tool bar looks like the one of the main window: the same swatches and icons; the base gives it the font
		private void InitLayerToolBar()
		{
			ToolStripButton[] layerButtonArray = GetLayerButtons();
			PathLayerColor.ApplySwatchColors( layerButtonArray );
			for( int i = 0; i < layerButtonArray.Length; i++ ) {
				layerButtonArray[ i ].ToolTipText = string.Format( m_LanguageManager.TryGetString( "Layer", LAYER ),
					i + 1 );
			}
		}

		// the buttons of tech layer 1 to 10 in order
		private ToolStripButton[] GetLayerButtons()
		{
			return new ToolStripButton[] { m_tsbLayer1, m_tsbLayer2, m_tsbLayer3, m_tsbLayer4, m_tsbLayer5,
				m_tsbLayer6, m_tsbLayer7, m_tsbLayer8, m_tsbLayer9, m_tsbLayer10 };
		}

		static void FillItems( ComboBox comboBox, int nDefaultIndex, params string[] itemArray )
		{
			comboBox.Items.Clear();
			comboBox.Items.AddRange( itemArray );
			comboBox.SelectedIndex = nDefaultIndex;
		}

		void LoadImages()
		{
			m_imgExtrusionFirst_FromTop_Counterclockwise =
				Properties.Resources.Sort_ExtrusionFirst_FromTop_Counterclockwise;
			m_imgExtrusionFirst_FromBottom_Counterclockwise =
				Properties.Resources.Sort_ExtrusionFirst_FromBottom_Counterclockwise;
			m_imgRotationFirst_FromTop_Clockwise = Properties.Resources.Sort_RotationFirst_FromTop_Clockwise;
			m_imgRotationFirst_FromTop_Counterclockwise =
				Properties.Resources.Sort_RotationFirst_FromTop_Counterclockwise;
		}

		void UpdateSortMethodState()
		{
			SortMethod method = GetSelectedSortMethod();
			bool isVertical = method == SortMethod.CylinderVertical;
			bool isHorizontal = method == SortMethod.CylinderHorizontal;
			bool isCylinder = isVertical || isHorizontal;

			// the shortest path starts at the first selected path in the order; the cylinder sorts need an axis
			m_lblStartPath.Visible = !isCylinder;
			m_lblCylinderAxis.Visible = m_cmbCylinderAxis.Visible = isCylinder;

			// the vertical sort always extrudes from the top, the horizontal one always rotates counterclockwise
			m_lblExtrusionDir.Visible = m_cmbExtrusionDir.Visible = isHorizontal;
			m_lblRotationDir.Visible = m_cmbRotationDir.Visible = isVertical;

			// the horizontal sort groups by extrusion (mm), the vertical one by rotation (degree)
			m_lblExtrusionBandwidth.Visible = m_numExtrusionBandwidth.Visible = isHorizontal;
			m_lblExtrusionUnit.Visible = isHorizontal;
			m_lblRotationBandwidth.Visible = m_numRotationBandwidth.Visible = m_lblRotationUnit.Visible = isVertical;
			m_picPreview.Visible = isCylinder;
			UpdateImage();
		}

		void UpdateImage()
		{
			SortMethod method = GetSelectedSortMethod();
			if( method == SortMethod.CylinderHorizontal ) {
				bool isFromTop = m_cmbExtrusionDir.SelectedIndex == 0;
				m_picPreview.Image = isFromTop ? m_imgExtrusionFirst_FromTop_Counterclockwise
					: m_imgExtrusionFirst_FromBottom_Counterclockwise;
			}
			else if( method == SortMethod.CylinderVertical ) {
				bool isClockwise = m_cmbRotationDir.SelectedIndex == 0;
				m_picPreview.Image = isClockwise ? m_imgRotationFirst_FromTop_Clockwise
					: m_imgRotationFirst_FromTop_Counterclockwise;
			}
			else {
				m_picPreview.Image = null;
			}
		}

		SortMethod GetSelectedSortMethod()
		{
			switch( m_cmbSortMethod.SelectedIndex ) {
				case 1:
					return SortMethod.CylinderVertical;
				case 2:
					return SortMethod.CylinderHorizontal;
				default:
					return SortMethod.ShortestPath;
			}
		}

		CylinderAxisType GetSelectedCylinderAxis()
		{
			switch( m_cmbCylinderAxis.SelectedIndex ) {
				case 0:
					return CylinderAxisType.X;
				case 1:
					return CylinderAxisType.Y;
				default:
					return CylinderAxisType.Z;
			}
		}

		SortParams GetSortParams()
		{
			SortMethod method = GetSelectedSortMethod();
			bool isFromTop = m_cmbExtrusionDir.SelectedIndex == 0;
			bool isClockwise = m_cmbRotationDir.SelectedIndex == 0;
			SortParams sortParams = new SortParams
			{
				Method = method,
				CylinderAxis = GetSelectedCylinderAxis(),
				ExtrusionBandwidth_mm = (double)m_numExtrusionBandwidth.Value,
				RotationBandwidth_deg = (double)m_numRotationBandwidth.Value
			};

			// the vertical sort always extrudes from the top, the horizontal one always rotates counterclockwise
			switch( method ) {
				case SortMethod.CylinderVertical:
					sortParams.IsExtrusionDescending = true;
					sortParams.IsRotationDescending = isClockwise;
					break;
				case SortMethod.CylinderHorizontal:
					sortParams.IsExtrusionDescending = isFromTop;
					sortParams.IsRotationDescending = false;
					break;
				default:
					sortParams.IsExtrusionDescending = isFromTop;
					sortParams.IsRotationDescending = isClockwise;
					break;
			}
			return sortParams;
		}

		void m_cmbSortMethod_SelectedIndexChanged( object sender, EventArgs e )
		{
			UpdateSortMethodState();
		}

		void m_cmbExtrusionDir_SelectedIndexChanged( object sender, EventArgs e )
		{
			UpdateImage();
		}

		void m_cmbRotationDir_SelectedIndexChanged( object sender, EventArgs e )
		{
			UpdateImage();
		}

		void m_btnMoveUp_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => MoveUpRequested?.Invoke() );
		}

		void m_btnMoveDown_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => MoveDownRequested?.Invoke() );
		}

		void m_btnMoveToTop_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => MoveToTopRequested?.Invoke() );
		}

		private void m_btnSetFlag_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => SetFlagRequested?.Invoke() );
		}

		private void m_btnMoveAfterFlag_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => MoveAfterFlagRequested?.Invoke() );
		}

		private void m_tsbLayer_Click( object sender, EventArgs e )
		{
			int nTechLayer = Array.IndexOf( GetLayerButtons(), sender ) + 1;

			// not a layer button
			if( nTechLayer <= 0 ) {
				return;
			}
			RaiseToAction( () => LayerChangeRequested?.Invoke( nTechLayer ) );
		}

		private void m_tsbProcess_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => ProcessChangeRequested?.Invoke( true ) );
		}

		private void m_tsbNoProcess_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => ProcessChangeRequested?.Invoke( false ) );
		}

		// the layer shows a small swatch of its color beside its number and the machining state the icon of its tool
		// bar button, both centered in the cell, as in the original path order list
		private void OnPathListCellPainting( object sender, DataGridViewCellPaintingEventArgs e )
		{
			// the header or a column of plain text
			bool isLayer = e.ColumnIndex == m_colLayer.Index;
			bool isProcessColumn = e.ColumnIndex == m_colProcess.Index;
			if( e.RowIndex < 0 || ( isLayer == false && isProcessColumn == false ) ) {
				return;
			}
			object cellTag = m_dgvPathList.Rows[ e.RowIndex ].Cells[ e.ColumnIndex ].Tag;
			if( isLayer && cellTag is int nTechLayer ) {
				e.Paint( e.CellBounds, DataGridViewPaintParts.All & ~DataGridViewPaintParts.ContentForeground );
				PaintLayerSwatch( e, nTechLayer );
				e.Handled = true;
				return;
			}
			if( isProcessColumn && cellTag is bool isProcess ) {
				e.Paint( e.CellBounds, DataGridViewPaintParts.All & ~DataGridViewPaintParts.ContentForeground );
				Image icon = isProcess ? m_tsbProcess.Image : m_tsbNoProcess.Image;
				int nSize = Math.Min( PROCESS_ICON_SIZE, e.CellBounds.Height - 2 );
				Rectangle iconBounds = new Rectangle( e.CellBounds.Left + ( e.CellBounds.Width - nSize ) / 2,
					e.CellBounds.Top + ( e.CellBounds.Height - nSize ) / 2, nSize, nSize );
				e.Graphics.DrawImage( icon, iconBounds );
				e.Handled = true;
			}

			// a row without a layer or a machining state draws as usual
		}

		// the swatch and the number side by side, in the text color of the row, also when it is selected
		private void PaintLayerSwatch( DataGridViewCellPaintingEventArgs e, int nTechLayer )
		{
			string szNumber = nTechLayer.ToString();
			bool isSelected = ( e.State & DataGridViewElementStates.Selected ) != 0;
			Color textColor = isSelected ? e.CellStyle.SelectionForeColor : e.CellStyle.ForeColor;
			Size textSize = TextRenderer.MeasureText( e.Graphics, szNumber, e.CellStyle.Font, Size.Empty,
				TextFormatFlags.NoPadding );
			int nSwatchSize = Math.Min( LAYER_SWATCH_SIZE, e.CellBounds.Height - 4 );
			int nTotalWidth = nSwatchSize + LAYER_SWATCH_GAP + textSize.Width;
			int nLeft = e.CellBounds.Left + ( e.CellBounds.Width - nTotalWidth ) / 2;
			Rectangle swatchBounds = new Rectangle( nLeft, e.CellBounds.Top + ( e.CellBounds.Height - nSwatchSize ) / 2,
				nSwatchSize, nSwatchSize );
			using( SolidBrush brush = new SolidBrush( PathLayerColor.GetSwatchColor( nTechLayer ) ) ) {
				e.Graphics.FillRectangle( brush, swatchBounds );
			}
			Rectangle textBounds = new Rectangle( swatchBounds.Right + LAYER_SWATCH_GAP, e.CellBounds.Top,
				textSize.Width, e.CellBounds.Height );
			TextRenderer.DrawText( e.Graphics, szNumber, e.CellStyle.Font, textBounds, textColor,
				TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.Left );
		}

		// a double click on a row selects it first, then puts the flag on it
		private void m_dgvPathList_CellDoubleClick( object sender, DataGridViewCellEventArgs e )
		{
			// the column header
			if( e.RowIndex < 0 ) {
				return;
			}
			RaiseToAction( () => SetFlagRequested?.Invoke() );
		}

		private void OnPathListSelectedRowsChanged( object sender, EventArgs e )
		{
			IReadOnlyList<int> rowIndexList = m_dgvPathList.GetSelectedRowIndexList();
			RaiseToAction( () => SelectedRowsChanged?.Invoke( rowIndexList ) );
		}

		private void OnPathListRowMoveRequested( object sender, RowMoveRequestedEventArgs e )
		{
			RaiseToAction( () => MoveRowsRequested?.Invoke( e.RowIndexList, e.InsertIndex ) );
		}

		void m_btnApply_Click( object sender, EventArgs e )
		{
			SortParams sortParams = GetSortParams();
			RaiseToAction( () => ApplyRequested?.Invoke( sortParams ) );
		}

		void m_btnComplete_Click( object sender, EventArgs e )
		{
			RequestClose();
		}

		// Enter moves the selected path after the flag, except in the inputs, where it belongs to the input
		void OnDialogKeyDown( object sender, KeyEventArgs e )
		{
			bool isInInput = ActiveControl is ComboBox || ActiveControl is NumericUpDown;
			if( e.KeyCode != Keys.Enter || isInInput ) {
				return;
			}
			e.Handled = true;
			e.SuppressKeyPress = true;
			RaiseToAction( () => MoveAfterFlagRequested?.Invoke() );
		}

		Image m_imgExtrusionFirst_FromTop_Counterclockwise;
		Image m_imgExtrusionFirst_FromBottom_Counterclockwise;
		Image m_imgRotationFirst_FromTop_Clockwise;
		Image m_imgRotationFirst_FromTop_Counterclockwise;
		readonly LanguageManager.LanguageManager m_LanguageManager =
			new LanguageManager.LanguageManager( "PathOrderDlg" );

		private const string LAYER = "圖層{0}";

		// in pixels, as the main window tool bar scales its images
		private const int PROCESS_ICON_SIZE = 20;

		// in pixels: the swatch of the layer column and its gap to the number
		private const int LAYER_SWATCH_SIZE = 12;
		private const int LAYER_SWATCH_GAP = 4;
		private const string FLAG_MARK = "🚩";
		const string SORT_METHOD_SHORTEST_PATH = "最短路徑";
		const string SORT_METHOD_CYLINDER_VERTICAL = "圓管直排";
		const string SORT_METHOD_CYLINDER_HORIZONTAL = "圓管橫排";
		const string AXIS_X = "X 軸";
		const string AXIS_Y = "Y 軸";
		const string AXIS_Z = "Z 軸";
		const string EXTRUSION_DIR_FROM_TOP = "從上往下";
		const string EXTRUSION_DIR_FROM_BOTTOM = "從下往上";
		const string ROTATION_DIR_CLOCKWISE = "順時針";
		const string ROTATION_DIR_COUNTERCLOCKWISE = "逆時針";
	}
}
