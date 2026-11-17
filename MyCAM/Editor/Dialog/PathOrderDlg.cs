using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace MyCAM.Editor
{
	internal partial class PathOrderDlg : FormBase
	{
		// Match the main-window layer buttons, not the OCC viewport palette.
		static readonly List<Color> TECH_LAYER_BUTTON_COLOR_LIST = new List<Color> {
			Color.FromArgb( 127, 127, 127 ),
			Color.Blue,
			Color.Orange,
			Color.Purple,
			Color.Yellow,
			Color.Green,
			Color.Tomato,
			Color.GreenYellow,
			Color.Sienna,
			Color.Fuchsia,
			Color.Cyan,
		};

		const int DEFAULT_TECH_LAYER_COLOR_INDEX = 1;

		public PathOrderDlg()
		{
			InitializeComponent();
			m_dgvPaths.AutoGenerateColumns = false;
			m_dgvPaths.MultiSelect = true;
			m_dgvPaths.SelectedRowsChanged += OnSelectedRowsChanged;
			m_dgvPaths.MoveRequested += OnMoveRequested;
			m_dgvPaths.CellFormatting += m_dgvPaths_CellFormatting;
			m_dgvPaths.CellPainting += m_dgvPaths_CellPainting;
			m_IsInitializing = true;
			m_tbxBandWidth.Minimum = 0.001m;
			m_rbtnManual.Checked = true;
			m_rbtnVertical.Checked = true;
			m_rbtnZCoord.Checked = true;
			m_rbtnUpORClockWise.Checked = true;
			m_tbxBandWidth.Value = m_RotationBandwidth;
			m_IsInitializing = false;
			ApplyResourcesToUI();
			UpdateCylinderLabels();
			UpdateSortMode();
			UpdateOperationButtons();
		}

		public void SetCylinderAxis( CylinderAxisType axis )
		{
			m_rbtnXCoord.Checked = axis == CylinderAxisType.X;
			m_rbtnYCoord.Checked = axis == CylinderAxisType.Y;
			m_rbtnZCoord.Checked = axis == CylinderAxisType.Z;
		}

		void ApplyResourcesToUI()
		{
			Text = m_LanguageManager.TryGetString( "FormTitle", Text );
			m_colNewOrder.HeaderText = m_LanguageManager.TryGetString( "m_colNewOrder", m_colNewOrder.HeaderText );
			m_colTechLayer.HeaderText = m_LanguageManager.TryGetString( "m_colTechLayer", m_colTechLayer.HeaderText );
			m_colProcessPath.HeaderText = m_LanguageManager.TryGetString( "m_colProcessPath", m_colProcessPath.HeaderText );
			m_gbxSortingMethod.Text = m_LanguageManager.TryGetString( "m_gbxSortingMethod", m_gbxSortingMethod.Text );
			m_rbtnManual.Text = m_LanguageManager.TryGetString( "m_rbtnManual", m_rbtnManual.Text );
			m_rbtnShorterstDistance.Text = m_LanguageManager.TryGetString( "m_rbtnShorterstDistance", m_rbtnShorterstDistance.Text );
			m_rbtnCylinderSort.Text = m_LanguageManager.TryGetString( "m_rbtnCylinderSort", m_rbtnCylinderSort.Text );
			m_btnMoveToTop.Text = m_LanguageManager.TryGetString( "m_btnMoveToTop", m_btnMoveToTop.Text );
			m_btnMoveUp.Text = m_LanguageManager.TryGetString( "m_btnMoveUp", m_btnMoveUp.Text );
			m_btnMoveDown.Text = m_LanguageManager.TryGetString( "m_btnMoveDown", m_btnMoveDown.Text );
			m_btnSort.Text = m_LanguageManager.TryGetString( "m_btnSort", m_btnSort.Text );
			m_btnSetFlag.Text = m_LanguageManager.TryGetString( "m_btnSetFlag", m_btnSetFlag.Text );
			m_btnMoveAfterFlag.Text = m_LanguageManager.TryGetString( "m_btnMoveAfterFlag", m_btnMoveAfterFlag.Text );
			m_lblDirection.Text = m_LanguageManager.TryGetString( "m_lblDirection", m_lblDirection.Text );
			m_rbtnVertical.Text = m_LanguageManager.TryGetString( "m_rbtnVertical", m_rbtnVertical.Text );
			m_rbtnHorizontal.Text = m_LanguageManager.TryGetString( "m_rbtnHorizontal", m_rbtnHorizontal.Text );
			m_lblTubeDirection.Text = m_LanguageManager.TryGetString( "m_lblTubeDirection", m_lblTubeDirection.Text );
			m_rbtnXCoord.Text = m_LanguageManager.TryGetString( "Axis_X", m_rbtnXCoord.Text );
			m_rbtnYCoord.Text = m_LanguageManager.TryGetString( "Axis_Y", m_rbtnYCoord.Text );
			m_rbtnZCoord.Text = m_LanguageManager.TryGetString( "Axis_Z", m_rbtnZCoord.Text );
			m_lblFlagPath.Text = m_LanguageManager.TryGetString( "Flag_NotSet", FLAG_NOT_SET );
		}

		public Action<List<string>> SelectedPathIDsChanged;
		public Action<List<string>, string, bool> MoveRequested;
		public Action CloseRequested;
		public Action<SortParams> SortRequested;
		public Action<int> ManualMoveRequested;
		public Action SetFlagRequested;
		public Action MoveAfterFlagRequested;
		public Action<bool> ManualModeChanged;

		void OnSelectedRowsChanged( List<int> rowIndices )
		{
			SelectedPathIDsChanged?.Invoke( rowIndices.Select( GetPathID ).ToList() );
		}

		void OnMoveRequested( List<int> rowIndices, int targetIndex, bool after )
		{
			List<string> pathIDs = rowIndices.Select( GetPathID ).ToList();
			string targetID = GetPathID( targetIndex );
			MoveRequested?.Invoke( pathIDs, targetID, after );
		}

		string GetPathID( int rowIndex )
		{
			return (string)m_dgvPaths.Rows[ rowIndex ].Tag;
		}

		public void SetOperationState( IReadOnlyList<string> draftIDs, IReadOnlyList<string> selectedIDs,
			string flagID, string flagName )
		{
			m_OperationDraftIDs = draftIDs.ToList();
			m_OperationSelectedIDs = selectedIDs.ToList();
			bool flagChanged = m_FlagID != flagID;
			m_FlagID = flagID;
			m_lblFlagPath.Text = flagName == null
				? m_LanguageManager.TryGetString( "Flag_NotSet", FLAG_NOT_SET )
				: string.Format( m_LanguageManager.TryGetString( "Flag_Current", FLAG_CURRENT ), flagName );
			UpdateOperationButtons();
			if( flagChanged ) {
				m_dgvPaths.InvalidateColumn( m_colNewOrder.Index );
			}
		}

		private void m_dgvPaths_CellFormatting( object sender, DataGridViewCellFormattingEventArgs e )
		{
			if( e.RowIndex >= 0 && e.ColumnIndex == m_colProcessPath.Index ) {
				bool isProcessing = m_dgvPaths.Rows[ e.RowIndex ].Cells[ e.ColumnIndex ].Tag is bool processPath && processPath;
				e.CellStyle.ForeColor = isProcessing ? PROCESS_ENABLED_COLOR : PROCESS_DISABLED_COLOR;
				e.CellStyle.SelectionForeColor = isProcessing ? PROCESS_ENABLED_SELECTION_COLOR : PROCESS_DISABLED_SELECTION_COLOR;
			}
			if( e.RowIndex >= 0 && e.ColumnIndex == m_colNewOrder.Index && m_rbtnManual.Checked
				&& m_FlagID != null && (string)m_dgvPaths.Rows[ e.RowIndex ].Tag == m_FlagID ) {
				e.Value = Convert.ToString( e.Value ) + FLAG_SUFFIX;
				e.FormattingApplied = true;
			}
		}

		void m_dgvPaths_CellPainting( object sender, DataGridViewCellPaintingEventArgs e )
		{
			if( e.Handled || e.RowIndex < 0 || e.ColumnIndex != m_colTechLayer.Index ) {
				return;
			}
			DataGridViewCell cell = m_dgvPaths.Rows[ e.RowIndex ].Cells[ e.ColumnIndex ];
			if( !( cell.Tag is Color layerColor ) ) {
				return;
			}
			e.Paint( e.ClipBounds, e.PaintParts & ~DataGridViewPaintParts.ContentForeground );
			if( ( e.PaintParts & DataGridViewPaintParts.ContentForeground ) != 0 ) {
				PaintLayerCellContent( e, layerColor );
			}
			e.Handled = true;
		}

		void PaintLayerCellContent( DataGridViewCellPaintingEventArgs e, Color layerColor )
		{
			bool selected = ( e.State & DataGridViewElementStates.Selected ) != 0;
			Color textColor = selected ? e.CellStyle.SelectionForeColor : e.CellStyle.ForeColor;
			int size = Math.Max( 1, (int)( LAYER_SWATCH_SIZE * e.Graphics.DpiX / DEFAULT_DPI ) );
			int padding = Math.Max( 1, (int)( LAYER_SWATCH_PADDING * e.Graphics.DpiX / DEFAULT_DPI ) );
			Rectangle swatch = new Rectangle( e.CellBounds.Left + padding,
				e.CellBounds.Top + ( e.CellBounds.Height - size ) / 2, size, size );
			Rectangle textBounds = new Rectangle( swatch.Right + padding, e.CellBounds.Top,
				Math.Max( 0, e.CellBounds.Right - swatch.Right - padding ), e.CellBounds.Height );
			System.Drawing.Drawing2D.GraphicsState state = e.Graphics.Save();
			// Limit drawing to the visible cell area
			try {
				e.Graphics.SetClip( Rectangle.Intersect( e.CellBounds, e.ClipBounds ) );
				using( SolidBrush brush = new SolidBrush( layerColor ) )
				using( Pen border = new Pen( LAYER_SWATCH_BORDER_COLOR ) ) {
					e.Graphics.FillRectangle( brush, swatch );
					e.Graphics.DrawRectangle( border, swatch );
				}
				TextRenderer.DrawText( e.Graphics, Convert.ToString( e.FormattedValue ),
					e.CellStyle.Font, textBounds, textColor,
					TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
					| TextFormatFlags.NoPrefix | TextFormatFlags.PreserveGraphicsClipping );
			}
			finally {
				// Restore graphics state even if drawing fails
				e.Graphics.Restore( state );
			}
		}

		void UpdateOperationButtons()
		{
			int index = m_OperationSelectedIDs.Count == 1
				? m_OperationDraftIDs.IndexOf( m_OperationSelectedIDs[ 0 ] ) : -1;
			m_btnMoveToTop.Enabled = index > 0;
			m_btnMoveUp.Enabled = index > 0;
			m_btnMoveDown.Enabled = index >= 0 && index < m_OperationDraftIDs.Count - 1;
			m_btnSetFlag.Enabled = index >= 0;
			m_btnMoveAfterFlag.Enabled = index >= 0 && m_FlagID != null
				&& m_OperationSelectedIDs[ 0 ] != m_FlagID;
			int count = m_OperationSelectedIDs.Count;
			m_btnSort.Enabled = !m_rbtnManual.Checked && count >= 2;
		}

		void UpdateSortMode()
		{
			if( m_IsInitializing ) {
				return;
			}
			m_pnlManual.Visible = m_rbtnManual.Checked;
			m_pnlCylinderSort.Visible = m_rbtnCylinderSort.Checked;
			m_btnSort.Visible = !m_rbtnManual.Checked;
			UpdateOperationButtons();
			m_dgvPaths.InvalidateColumn( m_colNewOrder.Index );
			ManualModeChanged?.Invoke( m_rbtnManual.Checked );
		}

		public void SetRows( IReadOnlyList<PathOrderRow> rows )
		{
			int firstVisibleRow = m_dgvPaths.FirstDisplayedScrollingRowIndex;
			int anchorIndex = m_dgvPaths.AnchorRowIndex;
			// Keep the selection anchor by path ID
			string anchorID = anchorIndex >= 0 && anchorIndex < m_dgvPaths.Rows.Count
				? GetPathID( anchorIndex ) : null;
			m_dgvPaths.BeginRowsUpdate();
			// Rebuild rows without sending selection events
			try {
				m_dgvPaths.Rows.Clear();
				foreach( PathOrderRow row in rows ) {
					int index = m_dgvPaths.Rows.Add();
					DataGridViewRow gridRow = m_dgvPaths.Rows[ index ];
					gridRow.Tag = row.PathID;
					gridRow.Cells[ m_colNewOrder.Index ].Value = row.NewOrder;
					gridRow.Cells[ m_colTechLayer.Index ].Value = row.TechLayer;
					int techLayerColorIndex = row.TechLayer;
					if( techLayerColorIndex < 0 || techLayerColorIndex >= TECH_LAYER_BUTTON_COLOR_LIST.Count ) {
						techLayerColorIndex = DEFAULT_TECH_LAYER_COLOR_INDEX;
					}
					gridRow.Cells[ m_colTechLayer.Index ].Tag = TECH_LAYER_BUTTON_COLOR_LIST[ techLayerColorIndex ];
					gridRow.Cells[ m_colProcessPath.Index ].Value = row.ProcessPath ? PROCESS_ENABLED_SYMBOL : PROCESS_DISABLED_SYMBOL;
					gridRow.Cells[ m_colProcessPath.Index ].Tag = row.ProcessPath;
					if( anchorID != null && row.PathID == anchorID ) {
						m_dgvPaths.AnchorRowIndex = index;
					}
				}
				m_dgvPaths.ClearSelection();
				if( firstVisibleRow >= 0 && firstVisibleRow < m_dgvPaths.Rows.Count ) {
					m_dgvPaths.FirstDisplayedScrollingRowIndex = firstVisibleRow;
				}
			}
			finally {
				// End row update even if rebuilding fails
				m_dgvPaths.EndRowsUpdate();
			}
		}

		public void SetSelectedPathIDs( IReadOnlyList<string> pathIDs )
		{
			HashSet<string> selectedIDs = new HashSet<string>( pathIDs );
			List<int> rowIndices = m_dgvPaths.Rows.Cast<DataGridViewRow>()
				.Where( row => selectedIDs.Contains( (string)row.Tag ) )
				.Select( row => row.Index ).ToList();
			m_dgvPaths.SetSelectedRowIndices( rowIndices );
		}

		private void PathOrderDlg_FormClosing( object sender, FormClosingEventArgs e )
		{
			if( CloseRequested != null ) {
				// Let the action close and release the dialog
				e.Cancel = true;
				CloseRequested.Invoke();
			}
		}

		private void m_btnMoveToTop_Click( object sender, EventArgs e )
		{
			ManualMoveRequested?.Invoke( 0 );
		}

		private void m_btnMoveUp_Click( object sender, EventArgs e )
		{
			ManualMoveRequested?.Invoke( -1 );
		}

		private void m_btnMoveDown_Click( object sender, EventArgs e )
		{
			ManualMoveRequested?.Invoke( 1 );
		}

		private void m_btnSetFlag_Click( object sender, EventArgs e )
		{
			SetFlagRequested?.Invoke();
		}

		private void m_btnMoveAfterFlag_Click( object sender, EventArgs e )
		{
			MoveAfterFlagRequested?.Invoke();
		}

		private void m_rbtnManual_CheckedChanged( object sender, EventArgs e )
		{
			UpdateSortMode();
		}

		private void m_rbtnShorterstDistance_CheckedChanged( object sender, EventArgs e )
		{
			UpdateSortMode();
		}

		private void m_rbtnCylinderSort_CheckedChanged( object sender, EventArgs e )
		{
			UpdateSortMode();
		}

		private void m_btnSort_Click( object sender, EventArgs e )
		{
			if( m_rbtnManual.Checked ) {
				return;
			}
			SortParams parameters = new SortParams {
				Method = m_rbtnShorterstDistance.Checked ? SortMethod.ShortestPath
					: m_rbtnVertical.Checked ? SortMethod.CylinderVertical : SortMethod.CylinderHorizontal,
				CylinderAxis = m_rbtnXCoord.Checked ? CylinderAxisType.X
					: m_rbtnYCoord.Checked ? CylinderAxisType.Y : CylinderAxisType.Z,
				IsExtrusionDescending = m_rbtnVertical.Checked || m_rbtnUpORClockWise.Checked,
				IsRotationDescending = m_rbtnVertical.Checked && m_rbtnUpORClockWise.Checked
			};
			if( m_rbtnVertical.Checked ) {
				parameters.RotationBandwidth_deg = (double)m_tbxBandWidth.Value;
			}
			else {
				parameters.ExtrusionBandwidth_mm = (double)m_tbxBandWidth.Value;
			}
			SortRequested?.Invoke( parameters );
		}

		private void m_rbtnVertical_CheckedChanged( object sender, EventArgs e )
		{
			if( m_rbtnVertical.Checked ) {
				UpdateBandwidth( true );
			}
		}

		private void m_rbtnHorizontal_CheckedChanged( object sender, EventArgs e )
		{
			if( m_rbtnHorizontal.Checked ) {
				UpdateBandwidth( false );
			}
		}

		void UpdateBandwidth( bool vertical )
		{
			if( m_IsInitializing ) {
				return;
			}
			// Keep separate bandwidth values for each direction
			if( m_IsVerticalBandwidth ) {
				m_RotationBandwidth = m_tbxBandWidth.Value;
			}
			else {
				m_ExtrusionBandwidth = m_tbxBandWidth.Value;
			}
			m_IsVerticalBandwidth = vertical;
			m_tbxBandWidth.Value = vertical ? m_RotationBandwidth : m_ExtrusionBandwidth;
			UpdateCylinderLabels();
		}

		void UpdateCylinderLabels()
		{
			bool vertical = m_rbtnVertical.Checked;
			m_lblBandWidth.Text = vertical
				? m_LanguageManager.TryGetString( "Bandwidth_Rotation", BANDWIDTH_ROTATION )
				: m_LanguageManager.TryGetString( "Bandwidth_Extrusion", BANDWIDTH_EXTRUSION );
			m_pnlOrder.Text = vertical
				? m_LanguageManager.TryGetString( "Order_Rotation", ORDER_ROTATION )
				: m_LanguageManager.TryGetString( "Order_Extrusion", ORDER_EXTRUSION );
			m_rbtnUpORClockWise.Text = vertical
				? m_LanguageManager.TryGetString( "RotationDir_Clockwise", ROTATION_CLOCKWISE )
				: m_LanguageManager.TryGetString( "ExtrusionDir_FromTop", EXTRUSION_FROM_TOP );
			m_rbtnDownOrUnderClockWise.Text = vertical
				? m_LanguageManager.TryGetString( "RotationDir_Counterclockwise", ROTATION_COUNTERCLOCKWISE )
				: m_LanguageManager.TryGetString( "ExtrusionDir_FromBottom", EXTRUSION_FROM_BOTTOM );
		}

		readonly LanguageManager.LanguageManager m_LanguageManager = new LanguageManager.LanguageManager( "PathOrderDlg" );
		static readonly Color LAYER_SWATCH_BORDER_COLOR = Color.DimGray;
		static readonly Color PROCESS_ENABLED_COLOR = Color.DarkGreen;
		static readonly Color PROCESS_DISABLED_COLOR = Color.Gray;
		static readonly Color PROCESS_ENABLED_SELECTION_COLOR = Color.LightGreen;
		static readonly Color PROCESS_DISABLED_SELECTION_COLOR = Color.LightGray;
		const int LAYER_SWATCH_SIZE = 12;
		const int LAYER_SWATCH_PADDING = 6;
		const int DEFAULT_DPI = 96;
		const string BANDWIDTH_ROTATION = "分組角度";
		const string BANDWIDTH_EXTRUSION = "分組間距";
		const string ORDER_ROTATION = "旋轉方向";
		const string ORDER_EXTRUSION = "軸向順序";
		const string ROTATION_CLOCKWISE = "順時針";
		const string ROTATION_COUNTERCLOCKWISE = "逆時針";
		const string EXTRUSION_FROM_TOP = "從上往下";
		const string EXTRUSION_FROM_BOTTOM = "從下往上";
		const string FLAG_NOT_SET = "目前旗標：未設定";
		const string FLAG_CURRENT = "目前旗標：{0}";
		const string FLAG_SUFFIX = " 🚩";
		const string PROCESS_ENABLED_SYMBOL = "✓";
		const string PROCESS_DISABLED_SYMBOL = "—";
		bool m_IsInitializing;
		bool m_IsVerticalBandwidth = true;
		decimal m_RotationBandwidth = (decimal)SortParams.DEFAULT_ROTATION_BANDWIDTH_DEG;
		decimal m_ExtrusionBandwidth = (decimal)SortParams.DEFAULT_EXTRUSION_BANDWIDTH_MM;
		List<string> m_OperationDraftIDs = new List<string>();
		List<string> m_OperationSelectedIDs = new List<string>();
		string m_FlagID;


	}
	public enum SortMethod
	{
		ShortestPath,
		CylinderVertical,
		CylinderHorizontal
	}

	public enum CylinderAxisType
	{
		X,
		Y,
		Z
	}

	public class SortParams
	{
		public SortMethod Method;
		public CylinderAxisType CylinderAxis = CylinderAxisType.Z;
		public bool IsExtrusionDescending;
		public bool IsRotationDescending;

		// group bandwidth settings
		public double ExtrusionBandwidth_mm = DEFAULT_EXTRUSION_BANDWIDTH_MM;
		public double RotationBandwidth_deg = DEFAULT_ROTATION_BANDWIDTH_DEG;

		public const double DEFAULT_EXTRUSION_BANDWIDTH_MM = 5.0;
		public const double DEFAULT_ROTATION_BANDWIDTH_DEG = 3.0;
	}

	internal sealed class PathOrderRow
	{
		public string PathID { get; set; }
		public int NewOrder { get; set; }
		public int TechLayer { get; set; }
		public bool ProcessPath { get; set; }
	}
}
