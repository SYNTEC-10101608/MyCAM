using System;
using System.Windows.Forms;

namespace MyCAM.Editor
{
	internal partial class ContourEditDlg : ActionDialogBase
	{
		public ContourEditDlg()
		{
			InitializeComponent();
			ApplyLanguage();

			m_rdoWorldCoord.Tag = RefCoordinateType.World;
			m_rdoLocalCoord.Tag = RefCoordinateType.Local;
		}

		/// <summary>
		/// The user made the picked point a control point.
		/// </summary>
		public event Action AddEditIndex;

		/// <summary>
		/// The user removed the control point.
		/// </summary>
		public event Action RemoveEditIndex;

		/// <summary>
		/// The user kept the displacement as the new base of the control point.
		/// </summary>
		public event Action SaveEditIndex;

		/// <summary>
		/// The user changed the displacement or its coordinate.
		/// </summary>
		public event Action<double, double, double, RefCoordinateType> DisplacementChanged;

		/// <summary>
		/// The user reset the control point to where it was before the contour edit.
		/// </summary>
		public event Action ResetDisplacement;

		/// <summary>
		/// The user moved to the start (true) or end (false) point.
		/// </summary>
		public event Action<bool> ToStartOrEnd;

		#region Update UI

		/// <summary>
		/// Show the picked point without raising events; null when no point is picked.
		/// </summary>
		public void ResetParam( ContourEditParam param )
		{
			using( BeginFill() ) {
				m_Param = param;
				m_numDX.SilentSetValue = 0;
				m_numDY.SilentSetValue = 0;
				m_numDZ.SilentSetValue = 0;

				// should not happen, but just in case
				if( m_Param == null ) {
					m_pnlIndexParam.Enabled = false;
					return;
				}
				m_pnlIndexParam.Enabled = true;
				m_rdoWorldCoord.Checked = ( m_Param.RefCoordinateType == RefCoordinateType.World );
				m_rdoLocalCoord.Checked = ( m_Param.RefCoordinateType == RefCoordinateType.Local );
				SetInputEnabled( m_Param.IsModified );
				m_rdoToStart.Checked = m_Param.IsPathStartPoint == true;
				m_rdoToEnd.Checked = m_Param.IsPathStartPoint == false;
				UpdateTotalDisplacement();
			}
		}

		public void UpdateTotalDisplacement()
		{
			m_lblTotalDX.Text = ( m_Param?.TotalDX ?? 0 ).ToString( "F3" );
			m_lblTotalDY.Text = ( m_Param?.TotalDY ?? 0 ).ToString( "F3" );
			m_lblTotalDZ.Text = ( m_Param?.TotalDZ ?? 0 ).ToString( "F3" );
		}

		void SetInputEnabled( bool enabled )
		{
			m_numDX.Enabled = enabled;
			m_numDY.Enabled = enabled;
			m_numDZ.Enabled = enabled;

			m_btnReset.Enabled = enabled;
			m_btnClear.Enabled = enabled;

			m_btnSave.Enabled = enabled;
			m_btnAdd.Enabled = !enabled;
			m_btnRemove.Enabled = enabled;
		}

		#endregion

		#region UI Events

		void m_numDX_DebouncedValueChanged( object sender, EventArgs e )
		{
			HandleDisplacementChanged();
		}

		void m_numDY_DebouncedValueChanged( object sender, EventArgs e )
		{
			HandleDisplacementChanged();
		}

		void m_numDZ_DebouncedValueChanged( object sender, EventArgs e )
		{
			HandleDisplacementChanged();
		}

		void HandleDisplacementChanged()
		{
			if( m_Param == null || !m_Param.IsModified ) {
				return;
			}
			RaiseToAction( () => DisplacementChanged?.Invoke( (double)m_numDX.Value, (double)m_numDY.Value,
				(double)m_numDZ.Value, m_Param.RefCoordinateType ) );
		}

		void RefCoord_CheckedChanged( object sender, EventArgs e )
		{
			if( m_Param == null || !( sender is RadioButton rbtn ) || !rbtn.Checked ) {
				return;
			}
			RaiseToAction( () => DisplacementChanged?.Invoke( (double)m_numDX.Value, (double)m_numDY.Value,
				(double)m_numDZ.Value, (RefCoordinateType)rbtn.Tag ) );
		}

		void ToStartOrEnd_CheckedChanged( object sender, EventArgs e )
		{
			if( m_Param == null || !( sender is RadioButton rbtn ) || !rbtn.Checked ) {
				return;
			}
			RaiseToAction( () => ToStartOrEnd?.Invoke( rbtn == m_rdoToStart ) );
		}

		// the action shows the reset point again, which zeroes the inputs
		void m_btnReset_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => ResetDisplacement?.Invoke() );
		}

		// the inputs are zeroed silently, so only this one change reaches the action
		void m_btnClear_Click( object sender, EventArgs e )
		{
			if( m_Param == null || IsFilling ) {
				return;
			}
			m_numDX.SilentSetValue = 0;
			m_numDY.SilentSetValue = 0;
			m_numDZ.SilentSetValue = 0;
			DisplacementChanged?.Invoke( 0, 0, 0, m_Param.RefCoordinateType );
		}

		void m_btnSave_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => SaveEditIndex?.Invoke() );
		}

		void m_btnAdd_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => AddEditIndex?.Invoke() );
		}

		void m_btnRemove_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => RemoveEditIndex?.Invoke() );
		}

		void m_btnComplete_Click( object sender, EventArgs e )
		{
			RequestClose();
		}

		#endregion

		ContourEditParam m_Param = null;
	}

	internal class ContourEditParam
	{
		public RefCoordinateType RefCoordinateType
		{
			get; set;
		}

		// true = this index already has a control point in ContourEditMap
		public bool IsModified
		{
			get; set;
		}

		// true = start point, false = end point, null = others
		public bool? IsPathStartPoint
		{
			get; set;
		}

		public double TotalDX
		{
			get; set;
		}

		public double TotalDY
		{
			get; set;
		}

		public double TotalDZ
		{
			get; set;
		}

		public ContourEditParam( RefCoordinateType refCoordinateType, bool isModified, bool? isPathStartPoint,
			double totalDX, double totalDY, double totalDZ )
		{
			RefCoordinateType = refCoordinateType;
			IsModified = isModified;
			IsPathStartPoint = isPathStartPoint;
			TotalDX = totalDX;
			TotalDY = totalDY;
			TotalDZ = totalDZ;
		}
	}
}
