using System;
using System.Windows.Forms;
using CommonUI.Controls;
using CommonUI.Layout;
using MyCAM.App;
using OCCTool;

namespace MyCAM.Editor.Dialog
{
	internal partial class AddPathDlg : ActionDialogBase
	{
		public AddPathDlg()
		{
			InitializeComponent();
			ApplyLanguage();
			m_LanguageManager = new LanguageManager.LanguageManager( "AddPathDlg" );
			InitializeComboBox();

			// track last-known-good values so an invalid edit can be reverted immediately (on leaving
			// the field) instead of only being caught when the user presses Confirm.
			m_lastValidD1Threshold = AdvancedParams.D1Threshold;
			m_lastValidMaxChordError = AdvancedParams.MaxChordError;
			m_lastValidMaxLineLength = AdvancedParams.MaxLineLength;

			m_numD1Threshold.TextChanged += m_numD1Threshold_TextChanged;
			m_numD1Threshold.Validating += m_numD1Threshold_Validating;
			m_numD1Threshold.KeyDown += m_txbAdvanced_KeyDown;
			m_numMaxChordError.Validating += m_numMaxChordError_Validating;
			m_numMaxChordError.KeyDown += m_txbAdvanced_KeyDown;
			m_numMaxLineLength.Validating += m_numMaxLineLength_Validating;
			m_numMaxLineLength.KeyDown += m_txbAdvanced_KeyDown;

			m_lblStepDescription.Visible = false;
			m_lblStepHints.Visible = false;

			GoToStep( EDialogStep.ChooseMode );
		}

		/// <summary>
		/// The user asked to find the paths automatically by the mode.
		/// </summary>
		public event Action<EAddPathMode> AutoFindPathRequested;

		/// <summary>
		/// The user went on to pick faces.
		/// </summary>
		public event Action SelectFaceStarted;

		/// <summary>
		/// The user finished picking faces and goes on to choose how the paths are taken from them.
		/// </summary>
		public event Action SelectFaceFrozen;

		/// <summary>
		/// The user asked for the free boundaries of the picked faces as paths.
		/// </summary>
		public event Action AutoFromFaceRequested;

		/// <summary>
		/// The user went on to pick wires of the picked faces; the action shows the step when it can start.
		/// </summary>
		public event Action WireSelectRequested;

		/// <summary>
		/// The user asked for the picked wires as paths.
		/// </summary>
		public event Action WireConfirmRequested;

		/// <summary>
		/// The user changed the angle under which neighboring faces count as continuous.
		/// </summary>
		public event Action<double> D1ThresholdChanged;

		public AddPathAdvancedParams AdvancedParams { get; private set; } = new AddPathAdvancedParams();

		public double CurrentD1ThresholdDegrees => m_lastValidD1Threshold;

		// Called by AddPathAction when face selection changes.
		public void SetFaceSelected( bool hasSelection )
		{
			if( m_currentStep != EDialogStep.SelectFace ) {
				return;
			}
			m_hasFaceSelection = hasSelection;
			UpdateButtons();
		}

		// Called by AddPathAction when wire selection changes.
		public void SetWireSelected( bool hasSelection )
		{
			if( m_currentStep != EDialogStep.SelectWire ) {
				return;
			}
			m_hasWireSelection = hasSelection;
			UpdateButtons();
		}

		/// <summary>
		/// Show the wire picking step once the action started it.
		/// </summary>
		public void ShowSelectWireStep()
		{
			GoToStep( EDialogStep.SelectWire );
		}

		/// <summary>
		/// Show why the last request failed; the dialog stays on its step.
		/// </summary>
		public void ShowError( string message )
		{
			m_lblError.Text = message;
			m_lblError.Visible = true;
			MyApp.Logger.ShowOnLogPanel( message, MyApp.NoticeType.Hint );
		}

		void GoToStep( EDialogStep step )
		{
			m_currentStep = step;
			ClearError();

			m_pnlStep1.Visible = false;
			m_pnlStep3.Visible = false;

			switch( step ) {
				case EDialogStep.ChooseMode:
					m_pnlStep1.Visible = true;
					break;
				case EDialogStep.SelectFace:
					m_hasFaceSelection = false;
					m_lblStepDescription.Text = m_LanguageManager.TryGetString( "Desc_Step2_Title", DESC_STEP2_TITLE );
					m_lblStepHints.Text = m_LanguageManager.TryGetString( "Desc_Step2_Hints", DESC_STEP2_HINTS );
					break;
				case EDialogStep.ChooseWireMode:
					m_pnlStep3.Visible = true;
					m_rdoAutoFromFace.Checked = true;
					break;
				case EDialogStep.SelectWire:
					m_hasWireSelection = false;
					m_lblStepDescription.Text = m_LanguageManager.TryGetString( "Desc_Step4_Title", DESC_STEP4_TITLE );
					m_lblStepHints.Text = m_LanguageManager.TryGetString( "Desc_Step4_Hints", DESC_STEP4_HINTS );
					break;
				default:
					break;
			}

			UpdateButtons();
			UpdateLayout();
		}

		void UpdateButtons()
		{
			switch( m_currentStep ) {
				case EDialogStep.ChooseMode:
					m_btnConfirm.Enabled = !m_rdoManual.Checked;
					m_btnNext.Enabled = m_rdoManual.Checked;
					m_btnNext.Visible = true;
					m_btnConfirm.Visible = true;
					break;
				case EDialogStep.SelectFace:
					m_btnConfirm.Visible = false;
					m_btnNext.Enabled = m_hasFaceSelection;
					m_btnNext.Visible = true;
					break;
				case EDialogStep.ChooseWireMode:
					m_btnConfirm.Enabled = m_rdoAutoFromFace.Checked;
					m_btnNext.Enabled = m_rdoManualWire.Checked;
					m_btnNext.Visible = true;
					m_btnConfirm.Visible = true;
					break;
				case EDialogStep.SelectWire:
					m_btnConfirm.Enabled = m_hasWireSelection;
					m_btnNext.Visible = false;
					m_btnConfirm.Visible = true;
					break;
				default:
					break;
			}
		}

		void UpdateLayout()
		{
			this.SuspendLayout();

			bool isStepWithLabels = ( m_currentStep == EDialogStep.SelectFace || m_currentStep == EDialogStep.SelectWire );
			m_lblStepDescription.Visible = isStepWithLabels;
			m_lblStepHints.Visible = isStepWithLabels;
			m_pnlStepHint.Visible = isStepWithLabels;

			m_pnlAdvanced.Visible = m_chkShowAdvanced.Checked;

			// stack the section of the current step, the options and the advanced parameters
			Control stepSection = GetStepSection( isStepWithLabels );
			int nContentBottom = m_chkShowAdvanced.Checked
				? SectionStack.Arrange( stepSection, m_pnlOptions, m_pnlAdvanced )
				: SectionStack.Arrange( stepSection, m_pnlOptions );
			SectionStack.PlaceButtonBar( this, nContentBottom, m_btnNext, m_btnConfirm );

			this.ResumeLayout( true );
		}

		Control GetStepSection( bool isStepWithLabels )
		{
			// face and wire selection steps only show their description
			if( isStepWithLabels ) {
				return m_pnlStepHint;
			}
			return m_currentStep == EDialogStep.ChooseWireMode ? (Control)m_pnlStep3 : m_pnlStep1;
		}

		void OnStep1RadioChanged( object sender, EventArgs e )
		{
			UpdateButtons();
		}

		void OnStep3RadioChanged( object sender, EventArgs e )
		{
			UpdateButtons();
		}

		void m_chkShowAdvanced_CheckedChanged( object sender, EventArgs e )
		{
			UpdateLayout();
		}

		void m_btnNext_Click( object sender, EventArgs e )
		{
			ClearError();
			if( m_chkShowAdvanced.Checked ) {
				ReadAdvancedParams();
			}

			switch( m_currentStep ) {
				case EDialogStep.ChooseMode:
					GoToStep( EDialogStep.SelectFace );
					RaiseToAction( () => SelectFaceStarted?.Invoke() );
					break;
				case EDialogStep.SelectFace:
					RaiseToAction( () => SelectFaceFrozen?.Invoke() );
					GoToStep( EDialogStep.ChooseWireMode );
					break;
				case EDialogStep.ChooseWireMode:
					RaiseToAction( () => WireSelectRequested?.Invoke() );
					break;
			}
		}

		void m_btnConfirm_Click( object sender, EventArgs e )
		{
			ClearError();
			if( m_chkShowAdvanced.Checked ) {
				ReadAdvancedParams();
			}

			switch( m_currentStep ) {
				case EDialogStep.ChooseMode: {
						EAddPathMode autoMode = m_rdoAutoHat.Checked ? EAddPathMode.Hat : EAddPathMode.Tube;
						RaiseToAction( () => AutoFindPathRequested?.Invoke( autoMode ) );
						break;
					}
				case EDialogStep.ChooseWireMode:
					RaiseToAction( () => AutoFromFaceRequested?.Invoke() );
					break;
				case EDialogStep.SelectWire:
					RaiseToAction( () => WireConfirmRequested?.Invoke() );
					break;
			}
		}

		void m_txbAdvanced_KeyDown( object sender, KeyEventArgs e )
		{
			if( e.KeyCode != Keys.Enter ) {
				return;
			}
			e.SuppressKeyPress = true;
			var dummy = new System.ComponentModel.CancelEventArgs();
			if( sender == m_numD1Threshold ) {
				m_numD1Threshold_Validating( sender, dummy );
			}
			else if( sender == m_numMaxChordError ) {
				m_numMaxChordError_Validating( sender, dummy );
			}
			else if( sender == m_numMaxLineLength ) {
				m_numMaxLineLength_Validating( sender, dummy );
			}
		}

		void m_numD1Threshold_TextChanged( object sender, EventArgs e )
		{
			if( TryGetValidD1Threshold( out double d1Threshold ) ) {
				RaiseToAction( () => D1ThresholdChanged?.Invoke( d1Threshold ) );
			}
		}

		void m_numD1Threshold_Validating( object sender, System.ComponentModel.CancelEventArgs e )
		{
			ValidatePositiveInput( m_numD1Threshold, ref m_lastValidD1Threshold, IsD1ThresholdInRange );
		}

		void m_numMaxChordError_Validating( object sender, System.ComponentModel.CancelEventArgs e )
		{
			ValidatePositiveInput( m_numMaxChordError, ref m_lastValidMaxChordError );
		}

		void m_numMaxLineLength_Validating( object sender, System.ComponentModel.CancelEventArgs e )
		{
			ValidatePositiveInput( m_numMaxLineLength, ref m_lastValidMaxLineLength );
		}

		void ValidatePositiveInput( DebouncedNumericUpDown numeric, ref double lastValid,
			Func<double, bool> rangeCheck = null )
		{
			if( numeric.TryGetInputValue( out decimal value ) && value > 0
				&& ( rangeCheck == null || rangeCheck( ( double )value ) ) ) {
				lastValid = ( double )value;
				ClearError();
				return;
			}
			numeric.Text = lastValid.ToString();
		}

		static bool IsD1ThresholdInRange( double value )
		{
			return value >= D1_THRESHOLD_MIN && value <= D1_THRESHOLD_MAX;
		}

		bool TryGetValidD1Threshold( out double value )
		{
			bool isValid = m_numD1Threshold.TryGetInputValue( out decimal parsed );
			value = ( double )parsed;
			return isValid && IsD1ThresholdInRange( value );
		}

		void ReadAdvancedParams()
		{
			AdvancedParams.D1Threshold = m_lastValidD1Threshold;
			AdvancedParams.DiscreteMethod = m_cmbDiscreteMode.SelectedIndex == DISCRETE_MODE_QUASI_INDEX
				? EDiscretizeMethod.QuasiUniformDeflection : EDiscretizeMethod.UniformDeflection;
			AdvancedParams.MaxChordError = m_lastValidMaxChordError;
			AdvancedParams.MaxLineLength = m_lastValidMaxLineLength;
		}

		void ClearError()
		{
			if( !m_lblError.Visible ) {
				return;
			}
			m_lblError.Text = string.Empty;
			m_lblError.Visible = false;
		}

		void InitializeComboBox()
		{
			m_cmbDiscreteMode.Items.Clear();
			m_cmbDiscreteMode.Items.Add( m_LanguageManager.TryGetString( "DiscreteMode_QuasiUniformDeflection", DISCRETE_MODE_QUASI ) );
			m_cmbDiscreteMode.Items.Add( m_LanguageManager.TryGetString( "DiscreteMode_UniformDeflection", DISCRETE_MODE_CHORD ) );
			m_cmbDiscreteMode.SelectedIndex = 0;
		}

		double m_lastValidD1Threshold;
		double m_lastValidMaxChordError;
		double m_lastValidMaxLineLength;

		EDialogStep m_currentStep = EDialogStep.ChooseMode;
		bool m_hasFaceSelection = false;
		bool m_hasWireSelection = false;


		// ComboBox index for QuasiUniformDeflection, must match the order items are added in InitializeComboBox
		const int DISCRETE_MODE_QUASI_INDEX = 0;

		const double D1_THRESHOLD_MIN = 0.001;
		const double D1_THRESHOLD_MAX = 90.0;

		const string DESC_STEP2_TITLE = "選擇欲生成路徑的面";
		const string DESC_STEP2_HINTS = "滑鼠雙擊：連續面\r\nCtrl：多選";
		const string DESC_STEP4_TITLE = "選擇欲生成的路徑";
		const string DESC_STEP4_HINTS = "滑鼠雙擊：連續路徑\r\nCtrl：多選";

		const string DISCRETE_MODE_QUASI = "普通離散";
		const string DISCRETE_MODE_CHORD = "精確離散";

		readonly LanguageManager.LanguageManager m_LanguageManager;
	}

	internal enum EDialogStep
	{
		ChooseMode,
		SelectFace,
		ChooseWireMode,
		SelectWire,
	}

	internal enum EAddPathMode
	{
		Hat,
		Tube,
		ManualSelectFace,
		ManualSelectWire
	}

	internal class AddPathAdvancedParams
	{
		public double D1Threshold { get; set; } = 5.0;
		public EDiscretizeMethod DiscreteMethod { get; set; } = EDiscretizeMethod.QuasiUniformDeflection;
		public double MaxChordError { get; set; } = 0.01;
		public double MaxLineLength { get; set; } = 1.0;
	}
}
