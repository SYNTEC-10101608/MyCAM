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
			m_isInitializing = true;
			m_tbxBandWidth.Minimum = 0.001m;
			m_rbtnManual.Checked = true;
			m_rbtnVertical.Checked = true;
			m_rbtnZCoord.Checked = true;
			m_rbtnUpORClockWise.Checked = true;
			m_tbxBandWidth.Value = m_RotationBandwidth;
			m_isInitializing = false;
			ApplyResourcesToUI();
			UpdateCylinderLabels();
			UpdateCylinderPreview();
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
		public Action<int> TechLayerChangeRequested;
		public Action<bool> ProcessPathChangeRequested;

		void OnSelectedRowsChanged( List<int> rowIndexList )
		{
			SelectedPathIDsChanged?.Invoke( rowIndexList.Select( GetPathID ).ToList() );
		}

		void OnMoveRequested( List<int> rowIndexList, int nTargetIndex, bool isAfter )
		{
			List<string> pathIDList = rowIndexList.Select( GetPathID ).ToList();
			string szTargetID = GetPathID( nTargetIndex );
			MoveRequested?.Invoke( pathIDList, szTargetID, isAfter );
		}

		string GetPathID( int nRowIndex )
		{
			return (string)m_dgvPaths.Rows[ nRowIndex ].Tag;
		}

		public void SetOperationState( IReadOnlyList<string> draftIDList, IReadOnlyList<string> selectedIDList,
			string szFlagID, string szFlagName )
		{
			m_OperationDraftIDList = draftIDList.ToList();
			m_OperationSelectedIDList = selectedIDList.ToList();
			bool isFlagChanged = m_szFlagID != szFlagID;
			m_szFlagID = szFlagID;
			m_lblFlagPath.Text = szFlagName == null
				? m_LanguageManager.TryGetString( "Flag_NotSet", FLAG_NOT_SET )
				: string.Format( m_LanguageManager.TryGetString( "Flag_Current", FLAG_CURRENT ), szFlagName );
			UpdateOperationButtons();
			if( isFlagChanged ) {
				m_dgvPaths.InvalidateColumn( m_colNewOrder.Index );
			}
		}

		private void m_dgvPaths_CellFormatting( object sender, DataGridViewCellFormattingEventArgs e )
		{
			if( e.RowIndex >= 0 && e.ColumnIndex == m_colProcessPath.Index ) {
				bool isProcessing = m_dgvPaths.Rows[ e.RowIndex ].Cells[ e.ColumnIndex ].Tag is bool isProcessPath && isProcessPath;
				e.CellStyle.ForeColor = isProcessing ? PROCESS_ENABLED_COLOR : PROCESS_DISABLED_COLOR;
				e.CellStyle.SelectionForeColor = isProcessing ? PROCESS_ENABLED_SELECTION_COLOR : PROCESS_DISABLED_SELECTION_COLOR;
			}
			if( e.RowIndex >= 0 && e.ColumnIndex == m_colNewOrder.Index && m_rbtnManual.Checked
				&& m_szFlagID != null && (string)m_dgvPaths.Rows[ e.RowIndex ].Tag == m_szFlagID ) {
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
			bool isSelected = ( e.State & DataGridViewElementStates.Selected ) != 0;
			Color textColor = isSelected ? e.CellStyle.SelectionForeColor : e.CellStyle.ForeColor;
			int nSize = Math.Max( 1, (int)( LAYER_SWATCH_SIZE * e.Graphics.DpiX / DEFAULT_DPI ) );
			int nPadding = Math.Max( 1, (int)( LAYER_SWATCH_PADDING * e.Graphics.DpiX / DEFAULT_DPI ) );
			Rectangle swatch = new Rectangle( e.CellBounds.Left + nPadding,
				e.CellBounds.Top + ( e.CellBounds.Height - nSize ) / 2, nSize, nSize );
			Rectangle textBounds = new Rectangle( swatch.Right + nPadding, e.CellBounds.Top,
				Math.Max( 0, e.CellBounds.Right - swatch.Right - nPadding ), e.CellBounds.Height );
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
			int nIndex = m_OperationSelectedIDList.Count == 1
				? m_OperationDraftIDList.IndexOf( m_OperationSelectedIDList[ 0 ] ) : -1;
			m_btnMoveToTop.Enabled = nIndex > 0;
			m_btnMoveUp.Enabled = nIndex > 0;
			m_btnMoveDown.Enabled = nIndex >= 0 && nIndex < m_OperationDraftIDList.Count - 1;
			m_btnSetFlag.Enabled = nIndex >= 0;
			m_btnMoveAfterFlag.Enabled = nIndex >= 0 && m_szFlagID != null
				&& m_OperationSelectedIDList[ 0 ] != m_szFlagID;
			int nCount = m_OperationSelectedIDList.Count;
			m_btnSort.Enabled = !m_rbtnManual.Checked && nCount >= 2;
		}

		void UpdateSortMode()
		{
			if( m_isInitializing ) {
				return;
			}
			m_pnlManual.Visible = m_rbtnManual.Checked;
			m_pnlCylinderSort.Visible = m_rbtnCylinderSort.Checked;
			m_btnSort.Visible = !m_rbtnManual.Checked;
			UpdateOperationButtons();
			m_dgvPaths.InvalidateColumn( m_colNewOrder.Index );
			ManualModeChanged?.Invoke( m_rbtnManual.Checked );
		}

		public void SetRows( IReadOnlyList<PathOrderRow> rowList )
		{
			int nFirstVisibleRowIndex = m_dgvPaths.FirstDisplayedScrollingRowIndex;
			int nAnchorIndex = m_dgvPaths.AnchorRowIndex;

			// Keep the selection anchor by path ID
			string szAnchorID = nAnchorIndex >= 0 && nAnchorIndex < m_dgvPaths.Rows.Count
				? GetPathID( nAnchorIndex ) : null;
			m_dgvPaths.BeginRowsUpdate();

			// Rebuild rows without sending selection events
			try {
				m_dgvPaths.Rows.Clear();
				foreach( PathOrderRow row in rowList ) {
					int nIndex = m_dgvPaths.Rows.Add();
					DataGridViewRow gridRow = m_dgvPaths.Rows[ nIndex ];
					gridRow.Tag = row.PathID;
					gridRow.Cells[ m_colNewOrder.Index ].Value = row.NewOrder;
					gridRow.Cells[ m_colTechLayer.Index ].Value = row.TechLayer;
					int nTechLayerColorIndex = row.TechLayer;
					if( nTechLayerColorIndex < 0 || nTechLayerColorIndex >= TECH_LAYER_BUTTON_COLOR_LIST.Count ) {
						nTechLayerColorIndex = DEFAULT_TECH_LAYER_COLOR_INDEX;
					}
					gridRow.Cells[ m_colTechLayer.Index ].Tag = TECH_LAYER_BUTTON_COLOR_LIST[ nTechLayerColorIndex ];
					gridRow.Cells[ m_colProcessPath.Index ].Value = row.ProcessPath ? PROCESS_ENABLED_SYMBOL : PROCESS_DISABLED_SYMBOL;
					gridRow.Cells[ m_colProcessPath.Index ].Tag = row.ProcessPath;
					if( szAnchorID != null && row.PathID == szAnchorID ) {
						m_dgvPaths.AnchorRowIndex = nIndex;
					}
				}
				m_dgvPaths.ClearSelection();
				if( nFirstVisibleRowIndex >= 0 && nFirstVisibleRowIndex < m_dgvPaths.Rows.Count ) {
					m_dgvPaths.FirstDisplayedScrollingRowIndex = nFirstVisibleRowIndex;
				}
			}
			finally {
				// End row update even if rebuilding fails
				m_dgvPaths.EndRowsUpdate();
			}
		}

		public void SetSelectedPathIDs( IReadOnlyList<string> pathIDList )
		{
			HashSet<string> selectedIDSet = new HashSet<string>( pathIDList );
			List<int> rowIndexList = m_dgvPaths.Rows.Cast<DataGridViewRow>()
				.Where( row => selectedIDSet.Contains( (string)row.Tag ) )
				.Select( row => row.Index ).ToList();
			m_dgvPaths.SetSelectedRowIndices( rowIndexList );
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
			SortParams parameters = new SortParams
			{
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

		private void m_rbtnUpORClockWise_CheckedChanged( object sender, EventArgs e )
		{
			UpdateCylinderPreview();
		}

		void UpdateBandwidth( bool isVertical )
		{
			if( m_isInitializing ) {
				return;
			}
			// Keep separate bandwidth values for each direction
			if( m_isVerticalBandwidth ) {
				m_RotationBandwidth = m_tbxBandWidth.Value;
			}
			else {
				m_ExtrusionBandwidth = m_tbxBandWidth.Value;
			}
			m_isVerticalBandwidth = isVertical;
			m_tbxBandWidth.Value = isVertical ? m_RotationBandwidth : m_ExtrusionBandwidth;
			UpdateCylinderLabels();
			UpdateCylinderPreview();
		}

		void UpdateCylinderLabels()
		{
			bool isVertical = m_rbtnVertical.Checked;
			m_lblBandWidth.Text = isVertical
				? m_LanguageManager.TryGetString( "Bandwidth_Rotation", BANDWIDTH_ROTATION )
				: m_LanguageManager.TryGetString( "Bandwidth_Extrusion", BANDWIDTH_EXTRUSION );
			m_pnlOrder.Text = isVertical
				? m_LanguageManager.TryGetString( "Order_Rotation", ORDER_ROTATION )
				: m_LanguageManager.TryGetString( "Order_Extrusion", ORDER_EXTRUSION );
			m_rbtnUpORClockWise.Text = isVertical
				? m_LanguageManager.TryGetString( "RotationDir_Clockwise", ROTATION_CLOCKWISE )
				: m_LanguageManager.TryGetString( "ExtrusionDir_FromTop", EXTRUSION_FROM_TOP );
			m_rbtnDownOrUnderClockWise.Text = isVertical
				? m_LanguageManager.TryGetString( "RotationDir_Counterclockwise", ROTATION_COUNTERCLOCKWISE )
				: m_LanguageManager.TryGetString( "ExtrusionDir_FromBottom", EXTRUSION_FROM_BOTTOM );
		}

		void UpdateCylinderPreview()
		{
			if( m_rbtnVertical.Checked ) {
				m_picCylinderPreview.Image = m_rbtnUpORClockWise.Checked
					? Properties.Resources.Sort_RotationFirst_FromTop_Clockwise
					: Properties.Resources.Sort_RotationFirst_FromTop_Counterclockwise;
			}
			else {
				m_picCylinderPreview.Image = m_rbtnUpORClockWise.Checked
					? Properties.Resources.Sort_ExtrusionFirst_FromTop_Counterclockwise
					: Properties.Resources.Sort_ExtrusionFirst_FromBottom_Counterclockwise;
			}
		}

		#region Toolstrip Layer Button

		private void m_tsbLayer1_Click( object sender, EventArgs e )
		{
			TechLayerChangeRequested?.Invoke( 1 );
		}

		private void m_tsbLayer2_Click( object sender, EventArgs e )
		{
			TechLayerChangeRequested?.Invoke( 2 );
		}

		private void m_tsbLayer3_Click( object sender, EventArgs e )
		{
			TechLayerChangeRequested?.Invoke( 3 );
		}

		private void m_tsbLayer4_Click( object sender, EventArgs e )
		{
			TechLayerChangeRequested?.Invoke( 4 );
		}

		private void m_tsbLayer5_Click( object sender, EventArgs e )
		{
			TechLayerChangeRequested?.Invoke( 5 );
		}

		private void m_tsbLayer6_Click( object sender, EventArgs e )
		{
			TechLayerChangeRequested?.Invoke( 6 );
		}

		private void m_tsbLayer7_Click( object sender, EventArgs e )
		{
			TechLayerChangeRequested?.Invoke( 7 );
		}

		private void m_tsbLayer8_Click( object sender, EventArgs e )
		{
			TechLayerChangeRequested?.Invoke( 8 );
		}

		private void m_tsbLayer9_Click( object sender, EventArgs e )
		{
			TechLayerChangeRequested?.Invoke( 9 );
		}

		private void m_tsbLayer10_Click( object sender, EventArgs e )
		{
			TechLayerChangeRequested?.Invoke( 10 );
		}

		private void m_tsbLayerNone_Click( object sender, EventArgs e )
		{
			ProcessPathChangeRequested?.Invoke( false );
		}

		private void m_tsbNeedProcess_Click( object sender, EventArgs e )
		{
			ProcessPathChangeRequested?.Invoke( true );
		}

		#endregion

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
		bool m_isInitializing;
		bool m_isVerticalBandwidth = true;
		decimal m_RotationBandwidth = (decimal)SortParams.DEFAULT_ROTATION_BANDWIDTH_DEG;
		decimal m_ExtrusionBandwidth = (decimal)SortParams.DEFAULT_EXTRUSION_BANDWIDTH_MM;
		List<string> m_OperationDraftIDList = new List<string>();
		List<string> m_OperationSelectedIDList = new List<string>();
		string m_szFlagID;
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
