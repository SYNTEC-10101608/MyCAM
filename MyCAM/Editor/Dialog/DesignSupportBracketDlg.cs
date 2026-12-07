using System;
using System.Collections.Generic;
using System.Windows.Forms;
using CommonUI.Controls;
using CommonUI.Layout;
using MyCAM.App;
using MyCAM.Data;

namespace MyCAM.Editor.Dialog
{
	internal partial class DesignSupportBracketDlg : ActionDialogBase
	{
		internal const int MaxPositionsPerAxis = 30;

		/// <summary>
		/// The user finished picking faces and goes on to the parameters.
		/// </summary>
		public event Action NextStep;

		/// <summary>
		/// The user went back to picking faces.
		/// </summary>
		public event Action BackStep;

		/// <summary>
		/// The user asked to generate the bracket with the parameters.
		/// </summary>
		public event Action<SupportBracketData> Generate;

		/// <summary>
		/// The user changed a parameter shown in the preview.
		/// </summary>
		public event Action<SupportBracketData> ParameterChanged;

		/// <summary>
		/// The user asked to save the generated bracket as DXF files in the folder.
		/// </summary>
		public event Action<string> SaveDxf;

		/// <summary>
		/// The user finished without saving DXF files.
		/// </summary>
		public event Action SkipSave;

		/// <summary>
		/// The user asked for the default positions; the action fills them.
		/// </summary>
		public event Action ResetPositions;

		public DesignSupportBracketDlg()
		{
			InitializeComponent();
			ApplyLanguage();
			m_LanguageManager = new LanguageManager.LanguageManager( "DesignSupportBracketDlg" );
			LoadImages();
			RegisterDebouncedHandlers();
		}

		internal string XExtensionName => m_lblXExtension.Text;

		internal string YExtensionName => m_lblYExtension.Text;

		internal string BaseThicknessName => m_lblBaseThickness.Text;

		internal string EngagementDepthName => m_lblEngagementDepth.Text;

		internal string XPinCountName => m_lblXPinCount.Text;

		internal string YPinCountName => m_lblYPinCount.Text;

		internal string WallThicknessName => m_lblWallThickness.Text;

		internal string RibHeightName => m_lblRibHeight.Text;

		internal string ZExtensionName => m_lblZExtension.Text;

		internal string PinLengthName => m_lblPinLength.Text;

		internal string FilletRadiusName => m_lblFilletRadius.Text;

		void LoadImages()
		{
			m_picCrossGap.Image = Properties.Resources.Support_CrossGap;
			m_picPinDimension.Image = Properties.Resources.Support_PinDimension;
		}

		/// <summary>
		/// Show the positions without raising <see cref="ParameterChanged"/>.
		/// </summary>
		internal void ResetPositionListsFromBBox( double[] xDefaults, double[] yDefaults )
		{
			using( BeginFill() ) {
				ReplacePositionRows( xDefaults, yDefaults );
			}
		}

		void ReplacePositionRows( double[] xDefaults, double[] yDefaults )
		{
			// Remove existing rows
			foreach( var row in m_XRows ) {
				row.DeleteRequested -= OnPositionRowDeleteRequested;
				row.ValueCommitted -= OnPositionRowValueCommitted;
				row.ValueRejected -= OnPositionRowValueRejected;
				row.Dispose();
			}

			foreach( var row in m_YRows ) {
				row.DeleteRequested -= OnPositionRowDeleteRequested;
				row.ValueCommitted -= OnPositionRowValueCommitted;
				row.ValueRejected -= OnPositionRowValueRejected;
				row.Dispose();
			}

			m_XRows.Clear();
			m_YRows.Clear();
			m_pnlXPositions.Controls.Clear();
			m_pnlYPositions.Controls.Clear();
			InitializePositionListsCore( xDefaults, yDefaults );
		}

		void InitializePositionListsCore( double[] xDefaults, double[] yDefaults )
		{
			foreach( double v in xDefaults ) {
				AddPositionRow( ref m_XRows, m_pnlXPositions, v, X_POSITION_COLOR );
			}

			foreach( double v in yDefaults ) {
				AddPositionRow( ref m_YRows, m_pnlYPositions, v, Y_POSITION_COLOR );
			}

			RefreshRowIndicesAndLayout( m_XRows, m_pnlXPositions );
			RefreshRowIndicesAndLayout( m_YRows, m_pnlYPositions );
			UpdateAddButtonsEnabled();
		}

		internal void ShowSelectFacePanel()
		{
			ShowPanel( m_pnlSelectFacePage );
		}

		internal void ShowInputParametersPanel()
		{
			ShowPanel( m_pnlInputParametersPage );
		}

		internal void ShowSaveDxfPanel( string defaultOutputDir )
		{
			m_txtSavePath.Text = defaultOutputDir;
			ShowPanel( m_pnlSaveDxfPage );
		}

		void ShowPanel( Panel activePanel )
		{
			SectionStack.ShowPage( this, activePanel, m_pnlSelectFacePage, m_pnlInputParametersPage, m_pnlSaveDxfPage );
		}

		/// <summary>
		/// The parameters as shown.
		/// </summary>
		internal SupportBracketData GetParams()
		{
			return CollectParams();
		}

		internal void SetFaceSelected( bool hasSelection )
		{
			m_btnNext.Enabled = hasSelection;
		}

		SupportBracketData CollectParams()
		{
			return new SupportBracketData
			{
				XExtension = (double)m_numXExtension.Value,
				YExtension = (double)m_numYExtension.Value,
				BaseThick = (double)m_numBaseThickness.Value,
				XPositions = CollectPositions( m_XRows ),
				YPositions = CollectPositions( m_YRows ),
				CrossGap = (double)m_numEngagementDepth.Value,
				XPinCount = (int)m_numXPinCount.Value,
				YPinCount = (int)m_numYPinCount.Value,
				WallThick = (double)m_numWallThickness.Value,
				RibHeight = (double)m_numRibHeight.Value,
				ZExtension = (double)m_numZExtension.Value,
				PinLength = (double)m_numPinLength.Value,
				FilletRadius = (double)m_numFilletRadius.Value,
			};
		}

		static double[] CollectPositions( List<RemovableValueRow> rows )
		{
			var list = new List<double>( rows.Count );
			foreach( var row in rows ) {
				list.Add( row.LastValidValue );
			}
			return list.ToArray();
		}

		void RaiseParameterChanged()
		{
			RaiseToAction( () => ParameterChanged?.Invoke( CollectParams() ) );
		}

		void m_btnNext_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => NextStep?.Invoke() );
		}

		void m_btnBack_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => BackStep?.Invoke() );
		}

		void m_btnGenerate_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => Generate?.Invoke( CollectParams() ) );
		}

		void m_btnSaveDxf_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => SaveDxf?.Invoke( m_txtSavePath.Text ) );
		}

		void m_btnSkipSave_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => SkipSave?.Invoke() );
		}

		void m_btnResetPositions_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => ResetPositions?.Invoke() );
		}

		/// <summary>
		/// Show the parameters of the last design without raising <see cref="ParameterChanged"/>.
		/// </summary>
		internal void ApplyParams( SupportBracketData parameters )
		{
			if( parameters == null ) {
				return;
			}
			using( BeginFill() ) {
				m_numXExtension.SilentSetValue = (decimal)parameters.XExtension;
				m_numYExtension.SilentSetValue = (decimal)parameters.YExtension;
				m_numBaseThickness.SilentSetValue = (decimal)parameters.BaseThick;
				m_numEngagementDepth.SilentSetValue = (decimal)parameters.CrossGap;
				m_numXPinCount.SilentSetValue = (decimal)parameters.XPinCount;
				m_numYPinCount.SilentSetValue = (decimal)parameters.YPinCount;
				m_numWallThickness.SilentSetValue = (decimal)parameters.WallThick;
				m_numRibHeight.SilentSetValue = (decimal)parameters.RibHeight;
				m_numZExtension.SilentSetValue = (decimal)parameters.ZExtension;
				m_numPinLength.SilentSetValue = (decimal)parameters.PinLength;
				m_numFilletRadius.SilentSetValue = (decimal)parameters.FilletRadius;

				ReplacePositionRows( parameters.XPositions, parameters.YPositions );
			}
		}

		void m_btnAddXPosition_Click( object sender, EventArgs e )
		{
			AddPositionRowAndUpdate( ref m_XRows, m_pnlXPositions, 0.0 );
		}

		void m_btnAddYPosition_Click( object sender, EventArgs e )
		{
			AddPositionRowAndUpdate( ref m_YRows, m_pnlYPositions, 0.0 );
		}

		void AddPositionRowAndUpdate( ref List<RemovableValueRow> targetRows, Panel targetPanel, double defaultValue )
		{
			if( targetRows.Count >= MaxPositionsPerAxis ) {
				return;
			}
			System.Drawing.Color color = ( targetRows == m_XRows ) ? X_POSITION_COLOR : Y_POSITION_COLOR;
			var row = AddPositionRow( ref targetRows, targetPanel, defaultValue, color );
			RefreshRowIndicesAndLayout( targetRows, targetPanel );
			UpdateAddButtonsEnabled();
			targetPanel.ScrollControlIntoView( row );
			row.ValueControl.Focus();
			row.ValueControl.Select( 0, row.ValueControl.Text.Length );
			RaiseParameterChanged();
		}

		RemovableValueRow AddPositionRow(
			ref List<RemovableValueRow> targetRows,
			Panel targetPanel,
			double defaultValue,
			System.Drawing.Color? labelColor = null )
		{
			string deleteText = m_LanguageManager.TryGetString( "m_btnDeletePosition", DefaultDeletePosition );
			var row = new RemovableValueRow( defaultValue, POSITION_MINIMUM, POSITION_MAXIMUM, POSITION_DECIMAL_PLACES,
				POSITION_UNIT, deleteText, labelColor );
			row.DeleteRequested += OnPositionRowDeleteRequested;
			row.ValueCommitted += OnPositionRowValueCommitted;
			row.ValueRejected += OnPositionRowValueRejected;
			targetRows.Add( row );
			targetPanel.Controls.Add( row );
			return row;
		}

		void OnPositionRowDeleteRequested( RemovableValueRow row )
		{
			var targetRows = m_XRows.Contains( row ) ? m_XRows : m_YRows;
			var targetPanel = ( targetRows == m_XRows ) ? m_pnlXPositions : m_pnlYPositions;

			if( targetRows.Count <= 1 ) {
				return;
			}

			targetRows.Remove( row );
			targetPanel.Controls.Remove( row );
			row.Dispose();

			RefreshRowIndicesAndLayout( targetRows, targetPanel );
			UpdateAddButtonsEnabled();
			RaiseParameterChanged();
		}

		void OnPositionRowValueCommitted( RemovableValueRow row )
		{
			RaiseParameterChanged();
		}

		void OnPositionRowValueRejected( object sender, ValueRejectedEventArgs e )
		{
			OnValueRejected( sender, e );
		}

		void RefreshRowIndicesAndLayout( List<RemovableValueRow> targetRows, Panel targetPanel )
		{
			targetPanel.SuspendLayout();

			// Reset scroll position to top-left before re-layout, so that the user sees the first row after adding/removing rows.
			targetPanel.AutoScrollPosition = new System.Drawing.Point( 0, 0 );
			RemovableValueRow.Arrange( targetRows );
			targetPanel.ResumeLayout();
		}

		void UpdateAddButtonsEnabled()
		{
			m_btnAddXPosition.Enabled = m_XRows.Count < MaxPositionsPerAxis;
			m_btnAddYPosition.Enabled = m_YRows.Count < MaxPositionsPerAxis;
		}

		void RegisterDebouncedHandlers()
		{
			// Preview params (affects live preview)
			foreach( DebouncedNumericUpDown nud in new[] {
					m_numXExtension, m_numYExtension,
					m_numRibHeight, m_numZExtension } ) {
				nud.DebouncedValueChanged += OnPreviewParamChanged;
			}
			foreach( DebouncedNumericUpDown nud in new[] {
					m_numXExtension, m_numYExtension,
					m_numZExtension, m_numRibHeight,
					m_numEngagementDepth, m_numBaseThickness,
					m_numWallThickness, m_numPinLength,
					m_numFilletRadius,
					m_numXPinCount, m_numYPinCount } ) {
				// the designer values are not user changes, so their pending notifications are dropped
				nud.SilentSetValue = nud.Value;
				nud.RestrictInvalidCharacters = true;
				nud.ValueRejected += OnValueRejected;
			}
		}

		void OnPreviewParamChanged( object sender, EventArgs e )
		{
			RaiseParameterChanged();
		}

		void OnValueRejected( object sender, ValueRejectedEventArgs e )
		{
			string template = e.IsBelowMinimum
				? m_LanguageManager.TryGetString( "Warn_BelowMinimum", WARN_BELOW_MINIMUM )
				: m_LanguageManager.TryGetString( "Warn_AboveMaximum", WARN_ABOVE_MAXIMUM );
			string message = string.Format( template, e.InputValue, e.Limit );
			MyApp.Logger.ShowOnLogPanel( message, MyApp.NoticeType.Warning );
		}

		void m_btnBrowseSavePath_Click( object sender, EventArgs e )
		{
			using( var dlg = new FolderBrowserDialog() ) {
				dlg.Description = m_LanguageManager.TryGetString( "m_dlgBrowseSavePath_Description", DefaultBrowseSavePathDescription );
				dlg.SelectedPath = m_txtSavePath.Text;
				dlg.ShowNewFolderButton = true;
				if( dlg.ShowDialog( this ) == DialogResult.OK ) {
					m_txtSavePath.Text = dlg.SelectedPath;
				}
			}
		}

		readonly LanguageManager.LanguageManager m_LanguageManager;
		List<RemovableValueRow> m_XRows = new List<RemovableValueRow>();
		List<RemovableValueRow> m_YRows = new List<RemovableValueRow>();

		const string POSITION_UNIT = "mm";
		const decimal POSITION_MINIMUM = -99999;
		const decimal POSITION_MAXIMUM = 99999;
		const int POSITION_DECIMAL_PLACES = 1;

		// data colors that tell the X / Y position lists apart
		static readonly System.Drawing.Color X_POSITION_COLOR = System.Drawing.Color.DarkGreen;
		static readonly System.Drawing.Color Y_POSITION_COLOR = System.Drawing.Color.RoyalBlue;
		const string DefaultDeletePosition = "刪除";
		const string DefaultBrowseSavePathDescription = "選擇儲存資料夾";
		const string WARN_BELOW_MINIMUM = "輸入值 {0} 小於最小值 {1}";
		const string WARN_ABOVE_MAXIMUM = "輸入值 {0} 大於最大值 {1}";
	}
}
