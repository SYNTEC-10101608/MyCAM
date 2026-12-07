using System;
using System.Windows.Forms;
using MyCAM.Data;

namespace MyCAM.Editor
{
	internal partial class TraverseDlg : ActionDialogBase
	{
		public TraverseDlg()
		{
			InitializeComponent();
			ApplyLanguage();
			m_rdoFrogLeap.Tag = TraverseData.TraverseType.FrogLeap;
			m_rdoSafePlane.Tag = TraverseData.TraverseType.SafePlane;
			m_rdoSafeCylinder.Tag = TraverseData.TraverseType.SafeCylinder;
			m_rdoSafeSphere.Tag = TraverseData.TraverseType.SafeSphere;
			SetNumericUpDownRange();
			m_numCutDownDistance.ValueChanged += m_numCutDownDistance_ValueChanged;

			// only the panel of the selected mode is shown, also before the action fills the targets' values
			SetParam( new TraverseData() );
		}

		/// <summary>
		/// The user changed a parameter; carries the whole parameter set shown.
		/// </summary>
		public event Action<TraverseData> ParamChanged;

		/// <summary>
		/// Show the traverse of the targets without raising <see cref="ParamChanged"/>.
		/// </summary>
		public void SetParam( TraverseData data )
		{
			using( BeginFill() ) {
				// the cut down distance limits the follow safe distance, so it goes first
				m_numCutDownDistance.SilentSetValue = (decimal)data.CutDownDistance;
				m_numFollowSafeDistance.SilentSetValue =
					Math.Min( (decimal)data.FollowSafeDistance, m_numFollowSafeDistance.Maximum );
				m_numLiftUpDistance.SilentSetValue = (decimal)data.LiftUpDistance;

				m_rdoFrogLeap.Checked = (TraverseData.TraverseType)m_rdoFrogLeap.Tag == data.TraverseMode;
				m_rdoSafePlane.Checked = (TraverseData.TraverseType)m_rdoSafePlane.Tag == data.TraverseMode;
				m_rdoSafeCylinder.Checked = (TraverseData.TraverseType)m_rdoSafeCylinder.Tag == data.TraverseMode;
				m_rdoSafeSphere.Checked = (TraverseData.TraverseType)m_rdoSafeSphere.Tag == data.TraverseMode;

				m_numFrogLeapDistance.SilentSetValue = (decimal)data.FrogLeapDistance;
				m_numSafePlaneDistance.SilentSetValue = (decimal)data.SafePlaneDistance;
				m_numSafeCylinderRadius.SilentSetValue = (decimal)data.SafeCylinderRadius;
				m_numSafeSphereRadius.SilentSetValue = (decimal)data.SafeSphereRadius;
			}
		}

		void SetNumericUpDownRange()
		{
			m_numCutDownDistance.Maximum = decimal.MaxValue;
			m_numCutDownDistance.Minimum = 0;
			m_numFollowSafeDistance.Maximum = decimal.MaxValue;
			m_numFollowSafeDistance.Minimum = 0;
			m_numLiftUpDistance.Maximum = decimal.MaxValue;
			m_numLiftUpDistance.Minimum = 0;
			m_numFrogLeapDistance.Maximum = decimal.MaxValue;
			m_numFrogLeapDistance.Minimum = 0;
			m_numSafePlaneDistance.Maximum = decimal.MaxValue;
			m_numSafePlaneDistance.Minimum = decimal.MinValue;
			m_numSafeCylinderRadius.Maximum = decimal.MaxValue;
			m_numSafeCylinderRadius.Minimum = 0;
			m_numSafeSphereRadius.Maximum = decimal.MaxValue;
			m_numSafeSphereRadius.Minimum = 0;
		}

		void TraverseMode_CheckChanged( object sender, EventArgs e )
		{
			RadioButton rbtn = sender as RadioButton;
			if( rbtn == null || rbtn.Checked == false ) {
				return;
			}

			// the panel of the mode is shown also when the mode is filled from data
			m_pnlFrogLeap.Visible = m_rdoFrogLeap.Checked;
			m_pnlSafePlane.Visible = m_rdoSafePlane.Checked;
			m_pnlSafeCylinder.Visible = m_rdoSafeCylinder.Checked;
			m_pnlSafeSphere.Visible = m_rdoSafeSphere.Checked;
			RaiseParamChanged();
		}

		void UpdateFollowSafeDistanceRange()
		{
			decimal maximum = m_numCutDownDistance.Value;
			m_numFollowSafeDistance.SilentSetValue = Math.Min( m_numFollowSafeDistance.Value, maximum );
			m_numFollowSafeDistance.Maximum = maximum;
		}

		void m_numCutDownDistance_ValueChanged( object sender, EventArgs e )
		{
			UpdateFollowSafeDistanceRange();
		}

		void m_numCutDownDistance_DebouncedValueChanged( object sender, EventArgs e )
		{
			RaiseParamChanged();
		}

		void m_numFollowSafeDistance_DebouncedValueChanged( object sender, EventArgs e )
		{
			RaiseParamChanged();
		}

		void m_numLiftUpDistance_DebouncedValueChanged( object sender, EventArgs e )
		{
			RaiseParamChanged();
		}

		void m_numFrogLeapDistance_DebouncedValueChanged( object sender, EventArgs e )
		{
			RaiseParamChanged();
		}

		void m_numSafePlaneDistance_DebouncedValueChanged( object sender, EventArgs e )
		{
			RaiseParamChanged();
		}

		void m_numSafeCylinderRadius_DebouncedValueChanged( object sender, EventArgs e )
		{
			RaiseParamChanged();
		}

		void m_numSafeSphereRadius_DebouncedValueChanged( object sender, EventArgs e )
		{
			RaiseParamChanged();
		}

		void m_btnComplete_Click( object sender, EventArgs e )
		{
			RequestClose();
		}

		void RaiseParamChanged()
		{
			RaiseToAction( () => ParamChanged?.Invoke( GetParam() ) );
		}

		TraverseData GetParam()
		{
			UpdateFollowSafeDistanceRange();
			return new TraverseData( (double)m_numLiftUpDistance.Value, (double)m_numCutDownDistance.Value,
				(double)m_numFollowSafeDistance.Value, GetTraverseMode(), (double)m_numFrogLeapDistance.Value,
				(double)m_numSafePlaneDistance.Value, (double)m_numSafeCylinderRadius.Value,
				(double)m_numSafeSphereRadius.Value );
		}

		TraverseData.TraverseType GetTraverseMode()
		{
			if( m_rdoSafePlane.Checked ) {
				return TraverseData.TraverseType.SafePlane;
			}
			else if( m_rdoSafeCylinder.Checked ) {
				return TraverseData.TraverseType.SafeCylinder;
			}
			else if( m_rdoSafeSphere.Checked ) {
				return TraverseData.TraverseType.SafeSphere;
			}
			else {
				return TraverseData.TraverseType.FrogLeap;
			}
		}
	}
}
