using System;
using System.Collections.Generic;
using System.Windows.Forms;
using MyCAM.Data;

namespace MyCAM.Editor
{
	internal partial class ToolVectorDlg : ActionDialogBase
	{
		// events raised to the action; the user editing the point
		public event Action SetKeep;
		public event Action SetZdir;
		public event Action SetRevert;
		public event Action Clear;
		public event Action<double, double> MSAngleChanged;
		public event Action<double, double> ABAngleChanged;
		public event Action<EToolVecInterpolateType> TypeChanged;
		public event Action AddEditIndex;
		public event Action RemoveEditIndex;

		// events raised to the action; the user moving to another point
		public event Action SwitchStartEnd;
		public event Action<bool> MoveIndex;
		public event Action<bool> MoveCtrlPnt;
		public event Action<bool> ToStartOrEnd;
		public event Action<bool> FlipRotaryAxis;

		public ToolVectorDlg( EToolVecInterpolateType type, ref ToolVecParam param, bool isPathReverse, RotaryAxisConfig config )
		{
			// struct would not be null
			InitializeComponent();
			ApplyLanguage();
			SetLegendColors();
			m_IsPathRevese = isPathReverse;
			ResetToolVecParam( param );

			// update rotary axis name
			m_RotaryAxisConfig = config;
			m_lblMaster.Text = m_RotaryAxisConfig.MasterName;
			m_lblSlave.Text = m_RotaryAxisConfig.SlaveName;
			m_btnRotaryPos.Text = m_RotaryAxisConfig.RotaryAxisName + " +";
			m_btnRotaryNeg.Text = m_RotaryAxisConfig.RotaryAxisName + " -";

			// build available interpolate types by machine variant
			BuildAvailableInterpolateTypes();

			// single rotary axis machine has fewer degrees of freedom, adjust UI
			if( m_RotaryAxisConfig.IsSingleAxis ) {
				ApplySingleAxisUI();
			}

			// update interpolation type combo box with actual axis names
			UpdateInterpolateTypeNames();
			ResetType();
		}

		// the legend shows the same data colors as the 3D segments
		void SetLegendColors()
		{
			m_swtNormal.SwatchColor = ToolVecInterpolateColor.GetSwatchColor( EToolVecInterpolateType.Normal );
			m_swtRotary.SwatchColor =
				ToolVecInterpolateColor.GetSwatchColor( EToolVecInterpolateType.VectorInterpolation );
			m_swtBevel.SwatchColor =
				ToolVecInterpolateColor.GetSwatchColor( EToolVecInterpolateType.TiltAngleInterpolation );
			m_swtMaster.SwatchColor =
				ToolVecInterpolateColor.GetSwatchColor( EToolVecInterpolateType.MasterInterpolationSlaveNormal );
			m_swtSlave.SwatchColor =
				ToolVecInterpolateColor.GetSwatchColor( EToolVecInterpolateType.MasterNormalSlaveInterpolation );
		}

		public void ResetPathReverse( bool isReverse )
		{
			m_IsPathRevese = isReverse;
		}

		public void ResetType()
		{
			using( BeginFill() ) {
				m_cmbInterpolateType.SelectedIndex = m_AvailableTypes.IndexOf( EToolVecInterpolateType.Normal );
			}
		}

		/// <summary>
		/// Show the angles of the point without raising events; null when no point is edited.
		/// </summary>
		public void ResetToolVecParam( ToolVecParam toolVecParam )
		{
			using( BeginFill() ) {
				m_ToolVecParam = toolVecParam;

				// no selected index param, disable edit UI
				// the start / end switch row sits in the point moving section but belongs to the index edit UI
				if( m_ToolVecParam == null ) {
					m_pnlIndexParam.Enabled = false;
					m_pnlStartEndSwitch.Enabled = false;
					return;
				}

				// update index edit UI
				m_pnlIndexParam.Enabled = true;
				m_pnlStartEndSwitch.Enabled = true;
				m_numAngleA.SilentSetValue = (decimal)( m_IsPathRevese ? -m_ToolVecParam.AngleA_deg
					: m_ToolVecParam.AngleA_deg );
				m_numAngleB.SilentSetValue = (decimal)( m_IsPathRevese ? -m_ToolVecParam.AngleB_deg
					: m_ToolVecParam.AngleB_deg );
				m_numMaster.SilentSetValue = (decimal)m_ToolVecParam.Master_deg;
				m_numSlave.SilentSetValue = (decimal)m_ToolVecParam.Slave_deg;
			}
		}

		public void EnableStartEndSwitch( bool enable, bool start )
		{
			m_btnSwitchStartEnd.Visible = enable;
			m_lblStartOrEnd.Visible = enable;

			m_lblStartOrEnd.Text = start ? m_LanguageManager.TryGetString( "m_lblStartOrEnd_Start", START_OR_END_START ) : m_LanguageManager.TryGetString( "m_lblStartOrEnd_End", START_OR_END_END );
		}

		/// <summary>
		/// Show which edits the point allows and its interpolation type without raising events.
		/// </summary>
		public void UIControlProtection( bool isControlPnt, bool isStartEndPnt = false,
			EToolVecInterpolateType interpolateType = EToolVecInterpolateType.Normal )
		{
			using( BeginFill() ) {
				// is control pnt
				if( isControlPnt ) {
					m_btnAdd.Enabled = false;
					m_btnRemove.Enabled = true;
					m_cmbInterpolateType.SelectedIndex = -1;
					m_cmbInterpolateType.Enabled = false;
				}
				else {
					m_btnAdd.Enabled = true;
					m_btnRemove.Enabled = false;
					if( isStartEndPnt ) {
						m_cmbInterpolateType.SelectedIndex = -1;
						m_cmbInterpolateType.Enabled = false;
					}
					else {
						m_cmbInterpolateType.Enabled = true;

						// type not in available list ( e.g. legacy data on single axis machine ) results in -1
						m_cmbInterpolateType.SelectedIndex = m_AvailableTypes.IndexOf( interpolateType );
					}
				}
			}
		}

		#region UI Setting

		void BuildAvailableInterpolateTypes()
		{
			if( m_RotaryAxisConfig != null && m_RotaryAxisConfig.IsSingleAxis ) {

				// single axis machine has no master/slave pairing issue and can not cut bevel
				m_AvailableTypes = new List<EToolVecInterpolateType>()
				{
					EToolVecInterpolateType.Normal,
					EToolVecInterpolateType.VectorInterpolation,
				};
			}
			else {
				m_AvailableTypes = new List<EToolVecInterpolateType>()
				{
					EToolVecInterpolateType.Normal,
					EToolVecInterpolateType.VectorInterpolation,
					EToolVecInterpolateType.TiltAngleInterpolation,
					EToolVecInterpolateType.MasterNormalSlaveInterpolation,
					EToolVecInterpolateType.MasterInterpolationSlaveNormal,
				};
			}
		}

		void ApplySingleAxisUI()
		{
			// hide the locked axis, it does not physically exist
			if( m_RotaryAxisConfig.Variant == MixTypeVariant.MasterOnly ) {
				m_lblSlave.Enabled = false;
				m_numSlave.Enabled = false;
			}
			else if( m_RotaryAxisConfig.Variant == MixTypeVariant.SlaveOnly ) {
				m_lblMaster.Enabled = false;
				m_numMaster.Enabled = false;
			}

			// A/B tilt angles need two degrees of freedom, disable them
			m_lblADeg.Enabled = false;
			m_lblBDeg.Enabled = false;
			m_numAngleA.Enabled = false;
			m_numAngleB.Enabled = false;

			// single axis machine has only one IK solution, no flip
			m_btnRotaryPos.Enabled = false;
			m_btnRotaryNeg.Enabled = false;

			// hide legend of unavailable interpolate types
			m_swtBevel.Enabled = false;
			m_lblLegendBevel.Enabled = false;
			m_swtSlave.Enabled = false;
			m_lblLegendSlave.Enabled = false;
			m_swtMaster.Enabled = false;
			m_lblLegendMaster.Enabled = false;
		}

		#endregion

		// UI event - interpolate type changed
		void m_cmbInterpolateType_SelectedIndexChanged( object sender, EventArgs e )
		{
			if( m_cmbInterpolateType.SelectedIndex < 0
				|| m_cmbInterpolateType.SelectedIndex >= m_AvailableTypes.Count ) {
				return;
			}
			EToolVecInterpolateType selectedType = m_AvailableTypes[ m_cmbInterpolateType.SelectedIndex ];
			RaiseToAction( () => TypeChanged?.Invoke( selectedType ) );
		}

		// UI event - Index param value changed (debounced)
		void m_numAngleA_DebouncedValueChanged( object sender, EventArgs e )
		{
			HandleABAngleChanged();
		}

		void m_numAngleB_DebouncedValueChanged( object sender, EventArgs e )
		{
			HandleABAngleChanged();
		}

		void m_numMaster_DebouncedValueChanged( object sender, EventArgs e )
		{
			HandleMSAngleChanged();
		}

		void m_numSlave_DebouncedValueChanged( object sender, EventArgs e )
		{
			HandleMSAngleChanged();
		}

		void HandleABAngleChanged()
		{
				// Get AB angles from dialog
			if( m_ToolVecParam == null || !GetABAngleFromDialog( out double angleA_deg, out double angleB_deg ) ) {
				return;
			}
			if( Math.Abs( angleA_deg - m_ToolVecParam.AngleA_deg ) <= DOUBLE_COMPARISON_EPSILON
				&& Math.Abs( angleB_deg - m_ToolVecParam.AngleB_deg ) <= DOUBLE_COMPARISON_EPSILON ) {
				return;
			}
			RaiseToAction( () => ABAngleChanged?.Invoke( angleA_deg, angleB_deg ) );
		}

		void HandleMSAngleChanged()
		{
			// Get MS angles from dialog
			if( m_ToolVecParam == null || !GetMSAngleFromDialog( out double master_deg, out double slave_deg ) ) {
				return;
			}
			if( Math.Abs( master_deg - m_ToolVecParam.Master_deg ) <= DOUBLE_COMPARISON_EPSILON
				&& Math.Abs( slave_deg - m_ToolVecParam.Slave_deg ) <= DOUBLE_COMPARISON_EPSILON ) {
				return;
			}
			RaiseToAction( () => MSAngleChanged?.Invoke( master_deg, slave_deg ) );
		}

		bool GetABAngleFromDialog( out double angleA_deg, out double angleB_deg )
		{
			angleA_deg = (double)m_numAngleA.Value;
			angleB_deg = (double)m_numAngleB.Value;

			// Convert to actual angles (considering path reverse)
			angleA_deg = m_IsPathRevese ? -angleA_deg : angleA_deg;
			angleB_deg = m_IsPathRevese ? -angleB_deg : angleB_deg;
			return true;
		}

		bool GetMSAngleFromDialog( out double master_deg, out double slave_deg )
		{
			master_deg = (double)m_numMaster.Value;
			slave_deg = (double)m_numSlave.Value;
			return true;
		}

		// UI event - Index Param button
		void m_btnKeep_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => SetKeep?.Invoke() );
		}

		void m_btnZDir_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => SetZdir?.Invoke() );
		}

		void m_btnRevert_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => SetRevert?.Invoke() );
		}

		void m_btnAdd_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => AddEditIndex?.Invoke() );
		}

		void m_btnRemove_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => RemoveEditIndex?.Invoke() );
		}

		void m_btnSwitchStartEnd_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => SwitchStartEnd?.Invoke() );
		}

		void m_btnRotaryPos_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => FlipRotaryAxis?.Invoke( true ) );
		}

		void m_btnRotaryNeg_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => FlipRotaryAxis?.Invoke( false ) );
		}

		void m_btnComplete_Click( object sender, EventArgs e )
		{
			RequestClose();
		}

		// index moving
		void m_btnToStart_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => ToStartOrEnd?.Invoke( true ) );
		}

		void m_btnToEnd_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => ToStartOrEnd?.Invoke( false ) );
		}

		bool m_IsPathRevese = false;
		ToolVecParam m_ToolVecParam;

		RotaryAxisConfig m_RotaryAxisConfig;

		// combo box item index maps to this list, content depends on machine variant
		List<EToolVecInterpolateType> m_AvailableTypes = new List<EToolVecInterpolateType>()
		{
			EToolVecInterpolateType.Normal,
			EToolVecInterpolateType.VectorInterpolation,
			EToolVecInterpolateType.TiltAngleInterpolation,
			EToolVecInterpolateType.MasterNormalSlaveInterpolation,
			EToolVecInterpolateType.MasterInterpolationSlaveNormal,
		};

		Timer m_Timer;
		const int TIMER_INTERVAL = 10;

		void m_btnNext_MouseDown( object sender, MouseEventArgs e )
		{
			// initialize timer
			if( m_Timer == null ) {
				m_Timer = new Timer();
			}
			m_Timer.Tick += MoveToNextTick;
			m_Timer.Interval = TIMER_INTERVAL;
			m_Timer.Start();
		}

		void m_btnNext_MouseUp( object sender, MouseEventArgs e )
		{
			m_Timer?.Stop();
			m_Timer.Tick -= MoveToNextTick;
		}

		void m_btnPrev_MouseDown( object sender, MouseEventArgs e )
		{
			// initialize timer
			if( m_Timer == null ) {
				m_Timer = new Timer();
			}
			m_Timer.Tick += MoveToLastTick;
			m_Timer.Interval = TIMER_INTERVAL;
			m_Timer.Start();
		}

		void m_btnPrev_MouseUp( object sender, MouseEventArgs e )
		{
			m_Timer?.Stop();
			m_Timer.Tick -= MoveToLastTick;
		}

		void m_btnPreCtrlPnt_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => MoveCtrlPnt?.Invoke( false ) );
		}

		void m_btnNextCtrlPnt_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => MoveCtrlPnt?.Invoke( true ) );
		}

		void MoveToNextTick( object sender, EventArgs e )
		{
			RaiseToAction( () => MoveIndex?.Invoke( true ) );
		}

		void MoveToLastTick( object sender, EventArgs e )
		{
			RaiseToAction( () => MoveIndex?.Invoke( false ) );
		}

		void m_btnClear_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => Clear?.Invoke() );
		}

		void UpdateInterpolateTypeNames()
		{
			if( m_RotaryAxisConfig == null ) {
				return;
			}
			string masterName = m_RotaryAxisConfig.MasterName;
			string slaveName = m_RotaryAxisConfig.SlaveName;
			string szAxisSmooth = m_LanguageManager.TryGetString( "ToolVectorDlg_AxisSmooth", AXIS_SMOOTH );

			// rebuild items by available types, item index maps to m_AvailableTypes
			m_cmbInterpolateType.Items.Clear();
			foreach( EToolVecInterpolateType type in m_AvailableTypes ) {
				m_cmbInterpolateType.Items.Add( GetInterpolateTypeName( type, masterName, slaveName, szAxisSmooth ) );
			}

			// update color legend labels
			m_lblLegendSlave.Text = slaveName + szAxisSmooth;
			m_lblLegendMaster.Text = masterName + szAxisSmooth;
		}

		string GetInterpolateTypeName( EToolVecInterpolateType type, string masterName, string slaveName, string szAxisSmooth )
		{
			switch( type ) {
				case EToolVecInterpolateType.VectorInterpolation:
					return m_LanguageManager.TryGetString( "InterpolateType_Rotary", INTERPOLATE_TYPE_ROTARY );
				case EToolVecInterpolateType.TiltAngleInterpolation:
					return m_LanguageManager.TryGetString( "InterpolateType_Bevel", INTERPOLATE_TYPE_BEVEL );
				case EToolVecInterpolateType.MasterNormalSlaveInterpolation:
					return slaveName + szAxisSmooth;
				case EToolVecInterpolateType.MasterInterpolationSlaveNormal:
					return masterName + szAxisSmooth;
				case EToolVecInterpolateType.Normal:
				default:
					return m_LanguageManager.TryGetString( "InterpolateType_Normal", INTERPOLATE_TYPE_NORMAL );
			}
		}

		const double DOUBLE_COMPARISON_EPSILON = 1e-6;
		const string INTERPOLATE_TYPE_NORMAL = "維持默認";
		const string INTERPOLATE_TYPE_ROTARY = "旋轉軸平滑";
		const string INTERPOLATE_TYPE_BEVEL = "傾角切坡口";
		const string START_OR_END_START = "當前位置：起點";
		const string START_OR_END_END = "當前位置：終點";
		const string AXIS_SMOOTH = "軸平滑";
		readonly LanguageManager.LanguageManager m_LanguageManager = new LanguageManager.LanguageManager( "ToolVectorDlg" );
	}

	internal class ToolVecParam
	{
		public bool IsModified
		{
			get; set;
		}

		public double AngleA_deg
		{
			get; set;
		}

		public double AngleB_deg
		{
			get; set;
		}

		public double Master_deg
		{
			get; set;
		}

		public double Slave_deg
		{
			get; set;
		}

		public EToolVecInterpolateType InterpolateType
		{
			get; set;
		}

		public ToolVecParam( double angleA_deg = 0.0, double angleB_deg = 0.0, double master_deg = 0.0, double slave_deg = 0.0, bool isModified = false, EToolVecInterpolateType interpolateType = EToolVecInterpolateType.Normal )
		{
			AngleA_deg = angleA_deg;
			AngleB_deg = angleB_deg;
			Master_deg = master_deg;
			Slave_deg = slave_deg;
			IsModified = isModified;
			InterpolateType = interpolateType;
		}
	}
}
