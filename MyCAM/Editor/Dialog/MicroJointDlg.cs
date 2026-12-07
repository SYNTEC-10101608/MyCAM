using System;

namespace MyCAM.Editor
{
	internal partial class MicroJointDlg : ActionDialogBase
	{
		public MicroJointDlg()
		{
			InitializeComponent();
			ApplyLanguage();
			m_numMicroJointLength.SilentSetValue = (decimal)DEFAULT_LENGTH;
		}

		/// <summary>
		/// The user cleared all micro joints of the path.
		/// </summary>
		public event Action ClearAllRequested;

		/// <summary>
		/// The user deleted the picked micro joint.
		/// </summary>
		public event Action DeleteRequested;

		/// <summary>
		/// The user changed the length of the picked micro joint.
		/// </summary>
		public event Action<double> LengthChanged;

		/// <summary>
		/// Show the length of the picked micro joint without raising <see cref="LengthChanged"/>.
		/// </summary>
		public void SetMicroJointLength( double dLength )
		{
			using( BeginFill() ) {
				m_numMicroJointLength.SilentSetValue = (decimal)dLength;
			}
		}

		/// <summary>
		/// The length a new micro joint takes.
		/// </summary>
		public double GetMicroJointLength()
		{
			double dLength = (double)m_numMicroJointLength.Value;
			return dLength > 0 ? dLength : DEFAULT_LENGTH;
		}

		public void SetDeleteEnabled( bool isEnabled )
		{
			m_btnDelete.Enabled = isEnabled;
		}

		public void SetClearAllEnabled( bool isEnabled )
		{
			m_btnClearAll.Enabled = isEnabled;
		}

		void m_numMicroJointLength_DebouncedValueChanged( object sender, EventArgs e )
		{
			RaiseToAction( () => LengthChanged?.Invoke( GetMicroJointLength() ) );
		}

		void m_btnComplete_Click( object sender, EventArgs e )
		{
			RequestClose();
		}

		void m_btnClearAll_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => ClearAllRequested?.Invoke() );
		}

		void m_btnDelete_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => DeleteRequested?.Invoke() );
		}

		const double DEFAULT_LENGTH = 2.0;
	}
}
