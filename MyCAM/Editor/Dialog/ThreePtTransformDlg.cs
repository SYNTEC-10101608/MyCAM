using System;
using MyCAM.App;
using OCC.gp;

namespace MyCAM.Editor
{
	internal struct TransParam
	{
		public gp_Pnt MachineP1
		{
			get; set;
		}

		public gp_Pnt MachineP2
		{
			get; set;
		}

		public gp_Pnt MachineP3
		{
			get; set;
		}

		public TransParam( gp_Pnt machineP1, gp_Pnt machineP2, gp_Pnt machineP3 )
		{
			MachineP1 = machineP1;
			MachineP2 = machineP2;
			MachineP3 = machineP3;
		}
	}

	internal partial class ThreePtTransformDlg : ActionDialogBase
	{
		/// <summary>
		/// The user entered valid machine points and finished; the action transforms the data and ends.
		/// </summary>
		public event Action<TransParam> CompleteRequested;

		public ThreePtTransformDlg( TransParam transParam )
		{
			InitializeComponent();
			ApplyLanguage();
			m_LanguageManager = new LanguageManager.LanguageManager( "ThreePtTransformDlg" );

			// init cad textbox
			m_lblCADX1Value.Text = transParam.MachineP1.X().ToString( "F3" );
			m_lblCADY1Value.Text = transParam.MachineP1.Y().ToString( "F3" );
			m_lblCADZ1Value.Text = transParam.MachineP1.Z().ToString( "F3" );

			m_lblCADX2Value.Text = transParam.MachineP2.X().ToString( "F3" );
			m_lblCADY2Value.Text = transParam.MachineP2.Y().ToString( "F3" );
			m_lblCADZ2Value.Text = transParam.MachineP2.Z().ToString( "F3" );

			m_lblCADX3Value.Text = transParam.MachineP3.X().ToString( "F3" );
			m_lblCADY3Value.Text = transParam.MachineP3.Y().ToString( "F3" );
			m_lblCADZ3Value.Text = transParam.MachineP3.Z().ToString( "F3" );

		}

		void m_btnComplete_Click( object sender, EventArgs e )
		{
			// get machine point coordinates
			if( !double.TryParse( m_numMachineX1.Text, out double x1 ) ||
				!double.TryParse( m_numMachineY1.Text, out double y1 ) ||
				!double.TryParse( m_numMachineZ1.Text, out double z1 ) ||
				!double.TryParse( m_numMachineX2.Text, out double x2 ) ||
				!double.TryParse( m_numMachineY2.Text, out double y2 ) ||
				!double.TryParse( m_numMachineZ2.Text, out double z2 ) ||
				!double.TryParse( m_numMachineX3.Text, out double x3 ) ||
				!double.TryParse( m_numMachineY3.Text, out double y3 ) ||
				!double.TryParse( m_numMachineZ3.Text, out double z3 ) ) {
				MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "InvalidMachineCoord", INVALID_MACHINE_COORD ), MyApp.NoticeType.Warning );
				return;
			}

			// construct machine points
			m_MachineP1 = new gp_Pnt( x1, y1, z1 );
			m_MachineP2 = new gp_Pnt( x2, y2, z2 );
			m_MachineP3 = new gp_Pnt( x3, y3, z3 );

			// check if machine points are coincident
			if( m_MachineP1.IsEqual( m_MachineP2, 1e-3 ) ||
				m_MachineP1.IsEqual( m_MachineP3, 1e-3 ) ||
				m_MachineP2.IsEqual( m_MachineP3, 1e-3 ) ) {
				MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "MachinePointsCoincident", MACHINE_POINTS_COINCIDENT ), MyApp.NoticeType.Warning );
				return;
			}

			// check if machine points are collinear
			gp_Vec v12 = new gp_Vec( m_MachineP1, m_MachineP2 );
			gp_Vec v13 = new gp_Vec( m_MachineP1, m_MachineP3 );
			if( v12.IsParallel( v13, 1e-3 ) ) {
				MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "MachinePointsCollinear", MACHINE_POINTS_COLLINEAR ), MyApp.NoticeType.Warning );
				return;
			}
			TransParam transParam = new TransParam( m_MachineP1, m_MachineP2, m_MachineP3 );
			RaiseToAction( () => CompleteRequested?.Invoke( transParam ) );
		}

		gp_Pnt m_MachineP1;
		gp_Pnt m_MachineP2;
		gp_Pnt m_MachineP3;

		const string INVALID_MACHINE_COORD = "機械點座標無效";
		const string MACHINE_POINTS_COINCIDENT = "機械點不能重合";
		const string MACHINE_POINTS_COLLINEAR = "機械點不能共線";
		readonly LanguageManager.LanguageManager m_LanguageManager;
	}
}
