using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using MyCAM.Editor;

namespace EditorActionCheck
{
	// TEST-10: the editor and the main window only exchange state events. Each start and end is reported once and
	// lights the entry; no action locks the function bar or the mode menu; three point calibration leaves the tool
	// bar alone; converting NC ends the running action first.
	internal static class HandshakeCases
	{
		public static void Add( CaseList caseList, TestSession session )
		{
			caseList.Add( "each action reports start and end once and lights its entry", () => CheckStatus( session ) );
			caseList.Add( "three point calibration leaves the tool bar alone", () => CheckCalibration( session ) );
			caseList.Add( "converting NC ends the running action first", () => CheckConvertNC( session ) );
		}

		private static void CheckStatus( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> problemList = new List<string>();
			List<KeyValuePair<EditActionType, EActionStatus>> eventList = new List<KeyValuePair<EditActionType,
				EActionStatus>>();
			Action<EditActionType, EActionStatus> handler =
				( actionType, status ) => eventList.Add( new KeyValuePair<EditActionType, EActionStatus>( actionType,
					status ) );
			driver.CAMEditor.ActionStatusChanged += handler;
			try {
				foreach( ActionEntry entry in ActionEntry.CreateCAMEntries() ) {
					driver.ResetCAM();
					entry.SelectOnly( session );
					eventList.Clear();
					entry.Invoke( session );
					ToolStripItem button = GetEntryButton( driver, entry.ActionType );
					if( eventList.Count != 1 || eventList[ 0 ].Key != entry.ActionType
						|| eventList[ 0 ].Value != EActionStatus.Start ) {
						problemList.Add( entry.Name + ": start reported " + eventList.Count + " times" );
					}
					if( button != null && button.BackColor != OnColor( driver ) ) {
						problemList.Add( entry.Name + ": entry not lit" );
					}
					if( IsBarUsable( driver ) == false ) {
						problemList.Add( entry.Name + ": function bar or mode menu locked" );
					}
					eventList.Clear();
					driver.CAMEditor.EndCurrentAction();
					MainWindowDriver.Wait( 100 );
					if( eventList.Count != 1 || eventList[ 0 ].Value != EActionStatus.End ) {
						problemList.Add( entry.Name + ": end reported " + eventList.Count + " times" );
					}
					if( button != null && button.BackColor == OnColor( driver ) ) {
						problemList.Add( entry.Name + ": entry still lit" );
					}
				}
			}
			finally {
				driver.CAMEditor.ActionStatusChanged -= handler;
				driver.ResetCAM();
			}
			CaseList.Check( problemList.Count == 0, string.Join( "; ", problemList ) );
		}

		private static void CheckCalibration( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			driver.ResetCAM();
			List<bool> beforeList = GetToolBarStates( driver );
			driver.CAMEditor.StartThreePointCalibration( driver.MainForm );
			MainWindowDriver.Wait( 200 );
			try {
				IEditorAction action = driver.CurrentCAMAction;
				CaseList.Check( action != null && action.ActionType == EditActionType.ThreePointCalibration,
					"three point calibration did not start" );
				CaseList.Check( beforeList.SequenceEqualTo( GetToolBarStates( driver ) ),
					"three point calibration changed the tool bar" );
			}
			finally {
				driver.ResetCAM();
			}
		}

		private static void CheckConvertNC( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			driver.ResetCAM();
			driver.SelectPaths( session.RequirePathSet().ClosedIDList[ 0 ] );
			driver.CAMEditor.SetLeadLine();
			CaseList.Check( driver.CurrentCAMAction != null, "the lead action did not start" );

			// the save dialog is modal; read the editor when it shows, then cancel it
			bool isIdleAtDialog = false;
			bool isDialogSeen = false;
			Timer timer = new Timer { Interval = 100 };
			timer.Tick += ( sender, e ) =>
			{
				IntPtr hDialog = FindThreadDialog();
				if( hDialog == IntPtr.Zero ) {
					return;
				}
				timer.Stop();
				isDialogSeen = true;
				isIdleAtDialog = driver.CurrentCAMAction == null;
				PostMessage( hDialog, WM_CLOSE, IntPtr.Zero, IntPtr.Zero );
			};
			timer.Start();
			Task task = driver.CAMEditor.ConvertNCAsync();
			while( task.IsCompleted == false ) {
				MainWindowDriver.Wait( 50 );
			}
			timer.Dispose();
			CaseList.Check( isDialogSeen, "converting NC showed no save dialog" );
			CaseList.Check( isIdleAtDialog, "the action was still running when converting NC" );
			driver.ResetCAM();
		}

		private static bool IsBarUsable( MainWindowDriver driver )
		{
			return Reflect.GetField<ToolStrip>( driver.MainForm, "m_tsCAMFunction" ).Enabled
				&& Reflect.GetField<MenuStrip>( driver.MainForm, "m_msMode" ).Enabled;
		}

		private static List<bool> GetToolBarStates( MainWindowDriver driver )
		{
			List<bool> stateList = new List<bool>();
			foreach( string szName in TOOL_BAR_NAME_ARRAY ) {
				stateList.Add( Reflect.GetField<Control>( driver.MainForm, szName ).Enabled );
			}
			return stateList;
		}

		private static ToolStripItem GetEntryButton( MainWindowDriver driver, EditActionType actionType )
		{
			Dictionary<EditActionType, ToolStripItem[]> buttonMap =
				Reflect.GetField<Dictionary<EditActionType, ToolStripItem[]>>( driver.MainForm, "m_CAMEntryButtonMap" );
			return buttonMap.TryGetValue( actionType, out ToolStripItem[] buttonArray ) ? buttonArray[ 0 ] : null;
		}

		private static Color OnColor( MainWindowDriver driver )
		{
			return Reflect.GetField<Color>( driver.MainForm, "ON_ButtonColor" );
		}

		private static bool SequenceEqualTo( this List<bool> list, List<bool> otherList )
		{
			if( list.Count != otherList.Count ) {
				return false;
			}
			for( int i = 0; i < list.Count; i++ ) {
				if( list[ i ] != otherList[ i ] ) {
					return false;
				}
			}
			return true;
		}

		// a common dialog (class #32770) owned by this thread
		private static IntPtr FindThreadDialog()
		{
			IntPtr hFound = IntPtr.Zero;
			EnumThreadWindows( GetCurrentThreadId(), ( hWnd, lParam ) =>
			{
				StringBuilder className = new StringBuilder( 64 );
				GetClassName( hWnd, className, className.Capacity );
				if( className.ToString() == DIALOG_CLASS_NAME && IsWindowVisible( hWnd ) ) {
					hFound = hWnd;
					return false;
				}
				return true;
			}, IntPtr.Zero );
			return hFound;
		}

		private const string DIALOG_CLASS_NAME = "#32770";
		private const uint WM_CLOSE = 0x0010;

		private static readonly string[] TOOL_BAR_NAME_ARRAY =
		{
			"m_msMode", "m_tsCADFunction", "m_tsCAMFunction", "m_tsMachiningFunction", "m_tsSimuFunc",
			"m_tsFileFunction", "m_tsLayer"
		};

		private delegate bool EnumThreadWindowsProc( IntPtr hWnd, IntPtr lParam );

		[DllImport( "user32.dll" )]
		private static extern bool EnumThreadWindows( uint dwThreadId, EnumThreadWindowsProc lpfn, IntPtr lParam );

		[DllImport( "user32.dll", CharSet = CharSet.Unicode )]
		private static extern int GetClassName( IntPtr hWnd, StringBuilder lpClassName, int nMaxCount );

		[DllImport( "user32.dll" )]
		private static extern bool IsWindowVisible( IntPtr hWnd );

		[DllImport( "user32.dll" )]
		private static extern bool PostMessage( IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam );

		[DllImport( "kernel32.dll" )]
		private static extern uint GetCurrentThreadId();
	}
}
