using System;
using CommonUI.Theme;

namespace MyCAM.Editor
{
	internal partial class ManualTransformDlg : ActionDialogBase
	{
		public ManualTransformDlg()
		{
			InitializeComponent();
			ApplyLanguage();
			InitMethodComboBox();
		}

		/// <summary>
		/// The user chose another alignment method; the reference becomes the first axis or plane of it.
		/// </summary>
		public event Action<ETrsfConstraintType> ConstraintMethodChanged;

		/// <summary>
		/// The user chose another reference axis or plane by its index in the list.
		/// </summary>
		public event Action<int> G54AxisPlaneSelectionChanged;

		/// <summary>
		/// The user asked to align the picked workpiece feature by the method.
		/// </summary>
		public event Action<ETrsfConstraintType> ApplyRequested;

		/// <summary>
		/// Show the method and its first reference without raising events.
		/// </summary>
		public void SetMethod( ETrsfConstraintType type )
		{
			using( BeginFill() ) {
				m_cmbMethod.SelectedIndex = (int)type;
			}
		}

		public void UpdateSelectionStatusAndEnableApply( bool isWorkpieceSelected )
		{
			if( m_cmbMethod.SelectedIndex < 0 ) {
				return;
			}

			// update apply button status
			m_btnApply.Enabled = isWorkpieceSelected;

			// update workpiece hint text
			if( isWorkpieceSelected ) {
				m_lblMoveStatus.Text = m_LanguageManager.TryGetString( "m_lblMoveStatus_Selected", m_lblMoveStatus.Text );
				m_lblMoveStatus.Role = TextRole.Success;
			}
			else {
				m_lblMoveStatus.Text = m_LanguageManager.TryGetString( "m_lblMoveStatus_NotSelected", m_lblMoveStatus.Text );
				m_lblMoveStatus.Role = TextRole.Secondary;
			}
		}

		/// <summary>
		/// Show the reference picked on the canvas without raising <see cref="G54AxisPlaneSelectionChanged"/>.
		/// </summary>
		public void SetG54ComboBoxIndex( int index )
		{
			using( BeginFill() ) {
				if( index >= 0 && index < m_cmbAxisPlane.Items.Count ) {
					m_cmbAxisPlane.SelectedIndex = index;
				}
			}
		}

		public void ShowConstraintError( string message )
		{
			m_lblError.Text = m_LanguageManager.TryGetString( message, ALIGNMENT_INVALID );
			m_lblError.Visible = true;
		}

		public void ClearConstraintError()
		{
			m_lblError.Text = string.Empty;
			m_lblError.Visible = false;
		}

		void InitMethodComboBox()
		{
			m_cmbMethod.Items.Add( m_LanguageManager.TryGetString( "Method_Point", METHOD_POINT ) );
			m_cmbMethod.Items.Add( m_LanguageManager.TryGetString( "Method_Axial", METHOD_AXIAL ) );
			m_cmbMethod.Items.Add( m_LanguageManager.TryGetString( "Method_AxialParallel", METHOD_AXIAL_PARALLEL ) );
			m_cmbMethod.Items.Add( m_LanguageManager.TryGetString( "Method_Plane", METHOD_PLANE ) );
			m_cmbMethod.Items.Add( m_LanguageManager.TryGetString( "Method_PlaneParallel", METHOD_PLANE_PARALLEL ) );
		}

		void RefreshAxisPlaneComboBox( ETrsfConstraintType type )
		{
			m_cmbAxisPlane.Items.Clear();

			switch( type ) {
				case ETrsfConstraintType.Point:
					m_cmbAxisPlane.Items.Add( m_LanguageManager.TryGetString( "AxisPlane_Origin", AXIS_PLANE_ORIGIN ) );
					m_lblAxisPlane.Text = m_LanguageManager.TryGetString( "m_lblAxisPlane_Point", m_lblAxisPlane.Text );
					break;
				case ETrsfConstraintType.Axial:
				case ETrsfConstraintType.AxialParallel:
					m_cmbAxisPlane.Items.Add( m_LanguageManager.TryGetString( "AxisPlane_XAxis", AXIS_PLANE_X_AXIS ) );
					m_cmbAxisPlane.Items.Add( m_LanguageManager.TryGetString( "AxisPlane_YAxis", AXIS_PLANE_Y_AXIS ) );
					m_cmbAxisPlane.Items.Add( m_LanguageManager.TryGetString( "AxisPlane_ZAxis", AXIS_PLANE_Z_AXIS ) );
					m_lblAxisPlane.Text = m_LanguageManager.TryGetString( "m_lblAxisPlane_Axis", m_lblAxisPlane.Text );
					break;
				case ETrsfConstraintType.Plane:
				case ETrsfConstraintType.PlaneParallel:
					m_cmbAxisPlane.Items.Add( m_LanguageManager.TryGetString( "AxisPlane_XYPlane", AXIS_PLANE_XY_PLANE ) );
					m_cmbAxisPlane.Items.Add( m_LanguageManager.TryGetString( "AxisPlane_YZPlane", AXIS_PLANE_YZ_PLANE ) );
					m_cmbAxisPlane.Items.Add( m_LanguageManager.TryGetString( "AxisPlane_XZPlane", AXIS_PLANE_XZ_PLANE ) );
					m_lblAxisPlane.Text = m_LanguageManager.TryGetString( "m_lblAxisPlane_Plane", m_lblAxisPlane.Text );
					break;
				default:
					m_lblAxisPlane.Visible = false;
					m_cmbAxisPlane.Visible = false;
					return;
			}

			m_lblAxisPlane.Visible = true;
			m_cmbAxisPlane.Visible = true;

			// the first reference comes with the method, the method change tells the action
			using( BeginFill() ) {
				m_cmbAxisPlane.SelectedIndex = DEFAULT_AXIS_PLANE_INDEX;
			}
		}

		void m_cmbMethod_SelectedIndexChanged( object sender, EventArgs e )
		{
			if( m_cmbMethod.SelectedIndex < 0 ) {
				return;
			}
			ETrsfConstraintType type = (ETrsfConstraintType)m_cmbMethod.SelectedIndex;
			m_lblGuide.Text = GetGuideText( type );
			m_btnApply.Enabled = false;
			ClearConstraintError();
			RefreshAxisPlaneComboBox( type );

			// notify action to switch constraint mode
			RaiseToAction( () => ConstraintMethodChanged?.Invoke( type ) );
		}

		void m_cmbAxisPlane_SelectedIndexChanged( object sender, EventArgs e )
		{
			if( m_cmbAxisPlane.SelectedIndex < 0 || m_cmbMethod.SelectedIndex < 0 ) {
				return;
			}
			int nIndex = m_cmbAxisPlane.SelectedIndex;
			RaiseToAction( () => G54AxisPlaneSelectionChanged?.Invoke( nIndex ) );
		}

		void m_btnApply_Click( object sender, EventArgs e )
		{
			if( m_cmbMethod.SelectedIndex < 0 ) {
				return;
			}
			ETrsfConstraintType type = (ETrsfConstraintType)m_cmbMethod.SelectedIndex;
			RaiseToAction( () => ApplyRequested?.Invoke( type ) );
		}

		void m_btnComplete_Click( object sender, EventArgs e )
		{
			RequestClose();
		}

		string GetGuideText( ETrsfConstraintType type )
		{
			switch( type ) {
				case ETrsfConstraintType.Point:
					return m_LanguageManager.TryGetString( "Guide_Point", GUIDE_POINT );
				case ETrsfConstraintType.Axial:
					return m_LanguageManager.TryGetString( "Guide_Axial", GUIDE_AXIAL );
				case ETrsfConstraintType.AxialParallel:
					return m_LanguageManager.TryGetString( "Guide_AxialParallel", GUIDE_AXIAL_PARALLEL );
				case ETrsfConstraintType.Plane:
					return m_LanguageManager.TryGetString( "Guide_Plane", GUIDE_PLANE );
				case ETrsfConstraintType.PlaneParallel:
					return m_LanguageManager.TryGetString( "Guide_PlaneParallel", GUIDE_PLANE_PARALLEL );
				default:
					return m_LanguageManager.TryGetString( "m_lblGuide_Default", GUIDE_DEFAULT );
			}
		}

		const int DEFAULT_AXIS_PLANE_INDEX = 0;
		const string GUIDE_POINT = "請先從觸控選一個工件面點，作為參考點位置";
		const string GUIDE_AXIAL = "請先從觸控選一條工件邊，作為參考方向軸";
		const string GUIDE_AXIAL_PARALLEL = "請先從觸控選一條工件邊，作為參考方向軸（平行）";
		const string GUIDE_PLANE = "請先從觸控選一個工件面，作為參考面";
		const string GUIDE_PLANE_PARALLEL = "請先從觸控選一個工件面，作為參考面（平行）";
		const string GUIDE_DEFAULT = "請選擇輸入方式";
		const string METHOD_POINT = "點對齊";
		const string METHOD_AXIAL = "軸向對齊";
		const string METHOD_AXIAL_PARALLEL = "軸向平行";
		const string METHOD_PLANE = "平面對齊";
		const string METHOD_PLANE_PARALLEL = "平面平行";
		const string AXIS_PLANE_ORIGIN = "原點";
		const string AXIS_PLANE_X_AXIS = "X 軸";
		const string AXIS_PLANE_Y_AXIS = "Y 軸";
		const string AXIS_PLANE_Z_AXIS = "Z 軸";
		const string AXIS_PLANE_XY_PLANE = "XY 平面";
		const string AXIS_PLANE_YZ_PLANE = "YZ 平面";
		const string AXIS_PLANE_XZ_PLANE = "XZ 平面";
		const string ALIGNMENT_INVALID = "對齊無效，選取的物件並非平面、直線、或正圓弧，請重新選擇";

		readonly LanguageManager.LanguageManager m_LanguageManager = new LanguageManager.LanguageManager( "ManualTransformDlg" );
	}
}
