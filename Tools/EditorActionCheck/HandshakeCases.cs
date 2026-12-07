using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using MyCAM.App;
using MyCAM.Editor;
using MyCAM.Editor.Dialog;

namespace EditorActionCheck
{
	// TEST-10: the editor and the main window only exchange state events. Each start and end is reported once and
	// lights the entry; no action locks the function bar or the mode menu; three point calibration leaves the tool
	// bar alone; converting NC ends the running action first and holds the main window under a loading bar. Reading
	// and saving a project file report their start, end and completion once each.
	internal static class HandshakeCases
	{
		public static void Add( CaseList caseList, TestSession session )
		{
			caseList.Add( "each action reports start and end once and lights its entry", () => CheckStatus( session ) );
			caseList.Add( "three point calibration leaves the tool bar alone", () => CheckCalibration( session ) );
			caseList.Add( "converting NC ends the running action first", () => CheckConvertNC( session ) );
			caseList.Add( "converting NC holds the main window under a loading bar",
				() => CheckConvertNCLoading( session ) );
			caseList.Add( "saving a project file reports start, end and completion once each",
				() => CheckSaveProject( session ) );
			caseList.Add( "reading a project file reports start, end and completion once each",
				() => CheckReadProject( session ) );
			caseList.Add( "a cancelled save keeps running without completion until another function",
				() => CheckSaveCancelled( session ) );
		}

		private static void CheckConvertNCLoading( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			driver.ResetCAM();

			// no controller: the export ends after generating the file
			MyApp.CNCIP = string.Empty;
			string szFilePath = Path.Combine( Path.GetTempPath(), "EditorActionCheck_" + Guid.NewGuid() + ".nc" );
			ToolStripItem convertButton = Reflect.GetField<ToolStripItem>( driver.MainForm, "m_tsbConvertNC" );
			int nLogCount = driver.LogCount;
			object languageManager = Reflect.GetField<object>( driver.CAMEditor, "m_LanguageManager" );
			string szExpectedLog =
				Reflect.Invoke<string>( languageManager, "GetString", "NCExportSuccessNoController" );
			CaseList.Check( string.IsNullOrEmpty( szExpectedLog ) == false, "the language file has no result message" );

			// the main window is disabled while the loading bar shows; pressing the entry then must start nothing
			int nFileDialogCount = 0;
			bool isHeldByLoading = false;
			bool isEntryUsable = false;
			EventHandler enabledHandler = ( sender, e ) =>
			{
				if( driver.MainForm.Enabled || IsLoadingBarOpen() == false ) {
					return;
				}
				isHeldByLoading = true;
				isEntryUsable |= convertButton.Enabled;
				convertButton.PerformClick();
			};

			// the result is logged once the loading bar is gone and the main window is back
			Panel logPanel = Reflect.GetField<Panel>( driver.MainForm, "m_pnlLog" );
			bool isRestoredAtResult = true;
			ControlEventHandler logHandler = ( sender, e ) =>
			{
				isRestoredAtResult &= driver.MainForm.Enabled && IsLoadingBarOpen() == false;
			};

			// the save dialog gets the file name, the result's message box is counted and closed, any other dialog
			// fails the case; a dialog still closing after its answer is not counted again. The deadline starts before
			// the save dialog, which blocks the call: past it any dialog is cancelled, so a file name that did not take
			// cannot hang the run
			DateTime deadline = DateTime.Now.AddMilliseconds( EXPORT_TIMEOUT_MS );
			bool isTimedOut = false;
			int nResultBoxCount = 0;
			int nOtherDialogCount = 0;
			IntPtr hAnswered = IntPtr.Zero;
			Timer timer = new Timer { Interval = 100 };
			timer.Tick += ( sender, e ) =>
			{
				IntPtr hDialog = ModalDialog.Find();
				if( hDialog == IntPtr.Zero ) {
					return;
				}
				if( DateTime.Now >= deadline ) {
					isTimedOut = true;
					ModalDialog.Close( hDialog );
					return;
				}
				if( hDialog == hAnswered ) {
					return;
				}
				hAnswered = hDialog;
				if( ModalDialog.IsFileDialog( hDialog ) ) {
					nFileDialogCount++;
					ModalDialog.ConfirmFileName( hDialog, szFilePath );
				}
				else if( ModalDialog.IsMessageBox( hDialog, LOG_MESSAGE_BOX_TITLE, szExpectedLog ) ) {
					nResultBoxCount++;
					ModalDialog.Close( hDialog );
				}
				else {
					nOtherDialogCount++;
					ModalDialog.Close( hDialog );
				}
			};
			driver.MainForm.EnabledChanged += enabledHandler;
			logPanel.ControlAdded += logHandler;
			timer.Start();
			try {
				Task task = driver.CAMEditor.ConvertNCAsync();
				while( task.IsCompleted == false && DateTime.Now < deadline ) {
					MainWindowDriver.Wait( 50 );
				}
				CaseList.Check( isTimedOut == false, "a dialog was still open at the deadline and was cancelled" );
				CaseList.Check( task.IsCompleted, "converting NC did not finish in " + EXPORT_TIMEOUT_MS + " ms" );

				// a failed export fails the case with its exception
				task.GetAwaiter().GetResult();
				MainWindowDriver.Wait( 300 );
				FileInfo ncFile = new FileInfo( szFilePath );
				CaseList.Check( ncFile.Exists && ncFile.Length > 0, "no NC file was written" );
			}
			finally {
				timer.Dispose();
				driver.MainForm.EnabledChanged -= enabledHandler;
				logPanel.ControlAdded -= logHandler;
				File.Delete( szFilePath );
			}
			CaseList.Check( nFileDialogCount == 1, "the save dialog showed " + nFileDialogCount + " times" );
			CaseList.Check( nResultBoxCount == 1, "the result's message box showed " + nResultBoxCount + " times" );
			CaseList.Check( nOtherDialogCount == 0, "converting NC showed " + nOtherDialogCount + " other dialogs" );
			CaseList.Check( isHeldByLoading, "the main window was not disabled under a loading bar" );
			CaseList.Check( isEntryUsable == false, "the convert NC entry was usable during the export" );
			CaseList.Check( driver.MainForm.Enabled && IsLoadingBarOpen() == false,
				"the loading bar did not close or the main window stayed disabled" );
			List<string> newLogList = driver.GetLogTexts().Skip( nLogCount ).ToList();
			CaseList.Check( newLogList.Count == 1, "the export result was logged " + newLogList.Count + " times" );
			CaseList.Check( newLogList[ 0 ].EndsWith( " - " + szExpectedLog ),
				"the result is not the export without a controller: " + newLogList[ 0 ] );
			CaseList.Check( isRestoredAtResult, "the result showed before the loading bar closed" );
			driver.ResetCAM();
		}

		// the save dialog gets a new project file; the file is written and the action ends by itself
		private static void CheckSaveProject( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			session.RequirePathSet();
			string szFilePath = Path.Combine( Path.GetTempPath(), "EditorActionCheck_" + Guid.NewGuid() + ".sfa" );
			string szTitleFileName = Reflect.GetField<string>( driver.MainForm, "m_currentImportedFileName" );
			FileActionLog log = new FileActionLog( driver );
			bool isBodyPassed = false;
			string szDeleteError = null;
			driver.Click( "m_tsmiCAD" );
			try {
				RunFileEntry( driver, "m_tsbSaveProjectFile",
					hDialog => ModalDialog.ConfirmFileName( hDialog, szFilePath ) );
				FileInfo projectFile = new FileInfo( szFilePath );
				CaseList.Check( projectFile.Exists && projectFile.Length > 0, "no project file was written" );
				log.CheckOnce( EditActionType.SaveProjectFile );
				CaseList.Check( driver.CADEditor.CurrentAction == null, "the save did not end" );
				isBodyPassed = true;
			}
			finally {
				log.Dispose();

				// the later cases share the main window, so it is restored whether the file goes or not
				try {
					RestoreAfterSave( driver, szTitleFileName );
				}
				finally {
					szDeleteError = TryDeleteFile( szFilePath );

					// when the case already failed, its own failure is reported, so the delete's one is only printed
					if( szDeleteError != null && isBodyPassed == false ) {
						Console.WriteLine( "      " + szDeleteError );
					}
				}
			}
			CaseList.Check( szDeleteError == null, szDeleteError );
		}

		// the saved file named the main window; give it back its name, and go back to CAM even when that fails
		private static void RestoreAfterSave( MainWindowDriver driver, string szTitleFileName )
		{
			try {
				driver.CADEditor.EndCurrentAction();
				Reflect.SetField( driver.MainForm, "m_currentImportedFileName", szTitleFileName );
				Reflect.Invoke( driver.MainForm, "UpdateFormTitle" );
			}
			finally {
				driver.Click( "m_tsmiCAM" );
			}
		}

		// returns why the file could not be deleted, or null when it is gone
		private static string TryDeleteFile( string szFilePath )
		{
			try {
				File.Delete( szFilePath );
				return null;
			}
			catch( Exception ex ) when( ex is IOException || ex is UnauthorizedAccessException ) {
				return "the temporary file " + szFilePath + " could not be deleted: " + ex.Message;
			}
		}

		// the open dialog is cancelled, so the test data stays; the action ends by itself
		private static void CheckReadProject( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			session.RequirePathSet();
			FileActionLog log = new FileActionLog( driver );
			driver.Click( "m_tsmiCAD" );
			try {
				RunFileEntry( driver, "m_tsbReadProjectFile", ModalDialog.Close );
				log.CheckOnce( EditActionType.ImportProjectFile );
				CaseList.Check( driver.CADEditor.CurrentAction == null, "the read did not end" );
			}
			finally {
				log.Dispose();
				driver.CADEditor.EndCurrentAction();
				driver.Click( "m_tsmiCAM" );
			}
		}

		// cancelling the save dialog keeps the save running without completion (DEC-53); the next function ends it
		private static void CheckSaveCancelled( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			session.RequirePathSet();
			FileActionLog log = new FileActionLog( driver );
			driver.Click( "m_tsmiCAD" );
			try {
				RunFileEntry( driver, "m_tsbSaveProjectFile", ModalDialog.Close );
				IEditorAction saveAction = driver.CADEditor.CurrentAction;
				CaseList.Check( saveAction != null && saveAction.ActionType == EditActionType.SaveProjectFile,
					"the cancelled save did not keep running" );
				CaseList.Check( log.Count( EditActionType.SaveProjectFile, FileActionLog.START ) == 1
					&& log.Count( EditActionType.SaveProjectFile, FileActionLog.END ) == 0
					&& log.Count( EditActionType.SaveProjectFile, FileActionLog.COMPLETED ) == 0,
					"the cancelled save reported " + log );

				// the read interrupts the save: the save ends and completes once before the read starts
				RunFileEntry( driver, "m_tsbReadProjectFile", ModalDialog.Close );
				int nReadStartIndex = log.IndexOf( EditActionType.ImportProjectFile, FileActionLog.START );
				CaseList.Check( nReadStartIndex >= 0, "the read did not start: " + log );
				bool isSaveEndedOnce =
					log.Count( EditActionType.SaveProjectFile, FileActionLog.END, nReadStartIndex ) == 1
					&& log.Count( EditActionType.SaveProjectFile, FileActionLog.COMPLETED, nReadStartIndex ) == 1;
				CaseList.Check( isSaveEndedOnce, "the save did not end and complete once before the read: " + log );
				log.CheckOnce( EditActionType.ImportProjectFile );
				CaseList.Check( driver.CADEditor.CurrentAction == null, "the read did not end" );

				// the ended save reports nothing again
				saveAction.End();
				CaseList.Check( log.Count( EditActionType.SaveProjectFile, FileActionLog.END ) == 1
					&& log.Count( EditActionType.SaveProjectFile, FileActionLog.COMPLETED ) == 1,
					"the save reported again after it ended: " + log );
			}
			finally {
				log.Dispose();
				driver.CADEditor.EndCurrentAction();
				driver.Click( "m_tsmiCAM" );
			}
		}

		// press a file entry and answer its file dialog; any other dialog is closed and fails the case, and past the
		// deadline every dialog is cancelled so the run cannot hang
		private static void RunFileEntry( MainWindowDriver driver, string szButtonName,
			Action<IntPtr> answerFileDialog )
		{
			DateTime deadline = DateTime.Now.AddMilliseconds( FILE_TIMEOUT_MS );
			int nFileDialogCount = 0;
			int nOtherDialogCount = 0;
			bool isTimedOut = false;
			IntPtr hAnswered = IntPtr.Zero;
			using( Timer timer = new Timer { Interval = 100 } ) {
				timer.Tick += ( sender, e ) =>
				{
					IntPtr hDialog = ModalDialog.Find();
					if( hDialog == IntPtr.Zero ) {
						return;
					}
					if( DateTime.Now >= deadline ) {
						isTimedOut = true;
						ModalDialog.Close( hDialog );
						return;
					}
					if( hDialog == hAnswered ) {
						return;
					}
					hAnswered = hDialog;
					if( ModalDialog.IsFileDialog( hDialog ) && nFileDialogCount == 0 ) {
						nFileDialogCount++;
						answerFileDialog( hDialog );
						return;
					}
					nOtherDialogCount++;
					ModalDialog.Close( hDialog );
				};
				timer.Start();
				driver.Click( szButtonName );
				MainWindowDriver.Wait( 300 );
			}
			CaseList.Check( isTimedOut == false, "a dialog was still open at the deadline and was cancelled" );
			CaseList.Check( nFileDialogCount == 1, szButtonName + " showed no file dialog" );
			CaseList.Check( nOtherDialogCount == 0, szButtonName + " showed " + nOtherDialogCount + " other dialogs" );
		}

		// the start, end and completion of the file actions, in order; the completion is listened to from the start,
		// so one raised before the file dialog shows is logged too
		private sealed class FileActionLog : IDisposable
		{
			public FileActionLog( MainWindowDriver driver )
			{
				m_Editor = driver.CADEditor;
				m_Editor.ActionStatusChanged += OnStatusChanged;
			}

			public int Count( EditActionType actionType, string szEvent )
			{
				return Count( actionType, szEvent, m_EventList.Count );
			}

			// counts only the events logged before the given index
			public int Count( EditActionType actionType, string szEvent, int nEndIndex )
			{
				return m_EventList.Take( nEndIndex ).Count( szLogged => szLogged == szEvent + " " + actionType );
			}

			// the index of the first such event; -1 when none is logged
			public int IndexOf( EditActionType actionType, string szEvent )
			{
				return m_EventList.IndexOf( szEvent + " " + actionType );
			}

			public void CheckOnce( EditActionType actionType )
			{
				bool isOnce = Count( actionType, START ) == 1 && Count( actionType, END ) == 1
					&& Count( actionType, COMPLETED ) == 1;
				CaseList.Check( isOnce, actionType + " did not report start, end and completion once each: " + this );
			}

			public void Dispose()
			{
				m_Editor.ActionStatusChanged -= OnStatusChanged;
			}

			public override string ToString()
			{
				return string.Join( ", ", m_EventList );
			}

			// the editor makes the action current before starting it
			private void OnStatusChanged( EditActionType actionType, EActionStatus status )
			{
				Add( actionType, status == EActionStatus.Start ? START : END );
				if( status != EActionStatus.Start ) {
					return;
				}
				IEditorAction action = m_Editor.CurrentAction;
				if( action is SaveProjectFileAction saveAction ) {
					saveAction.ActionCompleted += () => Add( action.ActionType, COMPLETED );
				}
				else if( action is ReadProjectFileAction readAction ) {
					readAction.ActionCompleted += () => Add( action.ActionType, COMPLETED );
				}
			}

			private void Add( EditActionType actionType, string szEvent )
			{
				m_EventList.Add( szEvent + " " + actionType );
			}

			public const string START = "start";
			public const string END = "end";
			public const string COMPLETED = "completed";

			private readonly CADEditor m_Editor;
			private readonly List<string> m_EventList = new List<string>();
		}

		private static bool IsLoadingBarOpen()
		{
			foreach( Form form in Application.OpenForms ) {
				if( form is LoadingBarDlg && form.Visible ) {
					return true;
				}
			}
			return false;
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
			driver.CAMEditor.StartThreePointCalibration();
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
				IntPtr hDialog = ModalDialog.Find();
				if( hDialog == IntPtr.Zero ) {
					return;
				}
				timer.Stop();
				isDialogSeen = true;
				isIdleAtDialog = driver.CurrentCAMAction == null;
				ModalDialog.Close( hDialog );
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

		private const int EXPORT_TIMEOUT_MS = 30000;
		private const int FILE_TIMEOUT_MS = 30000;

		// the title of the message boxes the log panel shows with a message
		private const string LOG_MESSAGE_BOX_TITLE = "Message";

		private static readonly string[] TOOL_BAR_NAME_ARRAY =
		{
			"m_msMode", "m_tsCADFunction", "m_tsCAMFunction", "m_tsMachiningFunction", "m_tsSimuFunc",
			"m_tsFileFunction", "m_tsLayer"
		};
	}
}
