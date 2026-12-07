using System;

namespace MyCAM.Editor.Dialog
{
	internal partial class PathEditDlg : ActionDialogBase
	{
		public PathEditDlg()
		{
			InitializeComponent();
			ApplyLanguage();
			m_LanguageManager = new LanguageManager.LanguageManager( "PathEditDlg" );
			InitRefCoordTypeItems();
			Initialization();
		}

		/// <summary>
		/// The user changed the offsets or the reference coordinate; the offsets are increments.
		/// </summary>
		public event Action<PathEditData> ParamChanged;

		/// <summary>
		/// The user asked to drop the offsets the targets have, starting the increments from zero.
		/// </summary>
		public event Action<PathEditData> ResetRequested;

		/// <summary>
		/// The reference coordinate the offsets are given in.
		/// </summary>
		public RefCoordinateType RefCoordinateType => m_RefCoordinateType;

		/// <summary>
		/// Start the increments from zero without raising <see cref="ParamChanged"/>.
		/// </summary>
		public void ClearOffsets()
		{
			using( BeginFill() ) {
				ClearValues();
			}
		}

		// the items are localized at runtime
		void InitRefCoordTypeItems()
		{
			m_cmbRefCoordType.Items.Clear();
			m_cmbRefCoordType.Items.Add( m_LanguageManager.TryGetString( "RefCoordType_Local", REF_COORD_TYPE_LOCAL ) );
			m_cmbRefCoordType.Items.Add( m_LanguageManager.TryGetString( "RefCoordType_World", REF_COORD_TYPE_WORLD ) );
			if( m_cmbRefCoordType.SelectedIndex < 0 ) {
				m_cmbRefCoordType.SelectedIndex = 0;
			}
		}

		void Initialization()
		{
			// initialize numeric up down controls
			m_numX.Maximum = decimal.MaxValue;
			m_numX.Minimum = decimal.MinValue;
			m_numX.DecimalPlaces = 3;
			m_numX.Increment = 0.25m;
			m_numY.Maximum = decimal.MaxValue;
			m_numY.Minimum = decimal.MinValue;
			m_numY.DecimalPlaces = 3;
			m_numY.Increment = 0.25m;
			m_numZ.Maximum = decimal.MaxValue;
			m_numZ.Minimum = decimal.MinValue;
			m_numZ.DecimalPlaces = 3;
			m_numZ.Increment = 0.25m;
		}

		public void SetTotaloffset( double? x, double? y, double? z )
		{
			m_lblTotalDX.Text = x.HasValue ? x.Value.ToString( "F3" ) : m_LanguageManager.TryGetString( "IsMixData", IS_MIX_DATA );
			m_lblTotalDY.Text = y.HasValue ? y.Value.ToString( "F3" ) : m_LanguageManager.TryGetString( "IsMixData", IS_MIX_DATA );
			m_lblTotalDZ.Text = z.HasValue ? z.Value.ToString( "F3" ) : m_LanguageManager.TryGetString( "IsMixData", IS_MIX_DATA );
		}

		void m_cmbRefCoordType_SelectedIndexChanged( object sender, EventArgs e )
		{
			switch( m_cmbRefCoordType.SelectedIndex ) {
				case 0:
					m_RefCoordinateType = RefCoordinateType.Local;
					break;
				case 1:
					m_RefCoordinateType = RefCoordinateType.World;
					break;
			}
			GetValuesOfControls();
			RaiseParamChanged();
		}

		void m_numX_DebouncedValueChanged( object sender, EventArgs e )
		{
			if( m_XOffset == (double)m_numX.Value ) {
				return;
			}
			GetValuesOfControls();
			RaiseParamChanged();
		}

		void m_numY_DebouncedValueChanged( object sender, EventArgs e )
		{
			if( m_YOffset == (double)m_numY.Value ) {
				return;
			}
			GetValuesOfControls();
			RaiseParamChanged();
		}

		void m_numZ_DebouncedValueChanged( object sender, EventArgs e )
		{
			if( m_ZOffset == (double)m_numZ.Value ) {
				return;
			}
			GetValuesOfControls();
			RaiseParamChanged();
		}

		void m_btnClear_Click( object sender, EventArgs e )
		{
			ClearValues();
			RaiseParamChanged();
		}

		void m_btnReset_Click( object sender, EventArgs e )
		{
			ClearValues();
			RaiseToAction( () => ResetRequested?.Invoke( GetParam() ) );
		}

		void m_btnComplete_Click( object sender, EventArgs e )
		{
			RequestClose();
		}

		void RaiseParamChanged()
		{
			RaiseToAction( () => ParamChanged?.Invoke( GetParam() ) );
		}

		PathEditData GetParam()
		{
			return new PathEditData( m_RefCoordinateType, m_XOffset, m_YOffset, m_ZOffset );
		}

		void GetValuesOfControls()
		{
			m_XOffset = (double)m_numX.Value;
			m_YOffset = (double)m_numY.Value;
			m_ZOffset = (double)m_numZ.Value;
		}

		void ClearValues()
		{
			m_XOffset = 0;
			m_YOffset = 0;
			m_ZOffset = 0;
			m_numX.SilentSetValue = 0;
			m_numY.SilentSetValue = 0;
			m_numZ.SilentSetValue = 0;
		}

		RefCoordinateType m_RefCoordinateType;
		double m_XOffset = 0;
		double m_YOffset = 0;
		double m_ZOffset = 0;
		readonly LanguageManager.LanguageManager m_LanguageManager;

		const string REF_COORD_TYPE_LOCAL = "區域座標系";
		const string REF_COORD_TYPE_WORLD = "世界座標系";
		const string IS_MIX_DATA = "偏移不一致";
	}
}
