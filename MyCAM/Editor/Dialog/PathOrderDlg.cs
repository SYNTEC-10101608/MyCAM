using System;
using System.Drawing;
using System.Windows.Forms;

namespace MyCAM.Editor.Dialog
{
	/// <summary>
	/// Manual and automatic path order side by side; every operation reorders at once and the dialog stays open.
	/// </summary>
	internal partial class PathOrderDlg : ActionDialogBase
	{
		/// <summary>
		/// "Move up" was clicked: move the path selected at that moment up one place. The move and insert events
		/// carry no path, and none is raised while the dialog is being filled.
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
		/// Enter was pressed in the dialog outside the drop-down lists and numeric inputs, which keep their own Enter:
		/// insert the selected path after the flag path.
		/// </summary>
		public event Action InsertRequested;

		/// <summary>
		/// "Apply" was clicked: sort all paths by these settings, read from the dialog at the click.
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
			UpdateSortMethodState();
			KeyPreview = true;
			KeyDown += OnDialogKeyDown;
		}

		/// <summary>
		/// Enable the manual buttons, which need exactly one selected path.
		/// </summary>
		public void SetManualEnabled( bool isEnabled )
		{
			m_btnMoveUp.Enabled = m_btnMoveDown.Enabled = m_btnMoveToTop.Enabled = isEnabled;
		}

		/// <summary>
		/// Enable "Apply", which needs at least two paths.
		/// </summary>
		public void SetApplyEnabled( bool isEnabled )
		{
			m_btnApply.Enabled = isEnabled;
		}

		// texts shared by several controls and combo box items, localized at runtime
		void InitLocalizedTexts()
		{
			m_lblExtrusionBandwidth.Text =
				m_LanguageManager.TryGetString( "m_lblBandwidth", m_lblExtrusionBandwidth.Text );
			m_lblRotationBandwidth.Text =
				m_LanguageManager.TryGetString( "m_lblBandwidth", m_lblRotationBandwidth.Text );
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

			// the shortest path starts at the flag path; the cylinder sorts need an axis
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

		void m_btnApply_Click( object sender, EventArgs e )
		{
			SortParams sortParams = GetSortParams();
			RaiseToAction( () => ApplyRequested?.Invoke( sortParams ) );
		}

		void m_btnComplete_Click( object sender, EventArgs e )
		{
			RequestClose();
		}

		// Enter inserts the selected path, except in the inputs, where it belongs to the input
		void OnDialogKeyDown( object sender, KeyEventArgs e )
		{
			bool isInInput = ActiveControl is ComboBox || ActiveControl is NumericUpDown;
			if( e.KeyCode != Keys.Enter || isInInput ) {
				return;
			}
			e.Handled = true;
			e.SuppressKeyPress = true;
			RaiseToAction( () => InsertRequested?.Invoke() );
		}

		Image m_imgExtrusionFirst_FromTop_Counterclockwise;
		Image m_imgExtrusionFirst_FromBottom_Counterclockwise;
		Image m_imgRotationFirst_FromTop_Clockwise;
		Image m_imgRotationFirst_FromTop_Counterclockwise;
		readonly LanguageManager.LanguageManager m_LanguageManager =
			new LanguageManager.LanguageManager( "PathOrderDlg" );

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
