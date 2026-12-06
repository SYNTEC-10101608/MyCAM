using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using MyCAM.Data;
using MyCAM.Editor;

namespace EditorActionCheck
{
	// TEST-2: how actions end and are interrupted. Pressing the running action's entry again keeps it; another entry
	// or a one shot entry (reverse, remove path, Delete key, tech layer, process or not) ends it first; End runs
	// once; an entry pressed while an action ends leaves one action. The Delete key case also covers TEST-7: the key
	// works while an action that uses the shared selection runs.
	internal static class ActionFlowCases
	{
		public static void Add( CaseList caseList, TestSession session )
		{
			foreach( ActionEntry entry in ActionEntry.CreateCAMEntries() ) {
				caseList.Add( "entry, same entry again and another entry: " + entry.Name,
					() => CheckEntryFlow( session, entry ) );
			}
			caseList.Add( "a one shot entry ends the running action first: reverse", () => CheckReverse( session ) );
			caseList.Add( "a one shot entry ends the running action first: remove path",
				() => CheckRemove( session, driver => driver.CAMEditor.RemovePath() ) );
			caseList.Add( "a one shot entry ends the running action first: Delete key",
				() => CheckRemove( session, driver => driver.PressCanvasKey( Keys.Delete ) ) );
			caseList.Add( "a one shot entry ends the running action first: tech layer",
				() => CheckTechLayer( session ) );
			caseList.Add( "a one shot entry ends the running action first: process or not",
				() => CheckProcessPath( session ) );
			caseList.Add( "End twice ends the action once", () => CheckEndTwice( session ) );
			caseList.Add( "an entry pressed while the action ends leaves one action",
				() => CheckEntryWhileEnding( session ) );
			caseList.Add( "a failing clean-up still closes the dialog and ends the action",
				() => CheckFailingEnd( session, new EmptyDialog(), FailingEndAction.FAILURE_TEXT ) );
			caseList.Add( "a failing clean-up and a failing close still end the action",
				() => CheckFailingEnd( session, new FailingCloseDialog(), FailingCloseDialog.FAILURE_TEXT ) );
		}

		private static void CheckEntryFlow( TestSession session, ActionEntry entry )
		{
			MainWindowDriver driver = session.Driver;
			driver.ResetCAM();
			List<string> selectedBeforeList = SelectFor( session, entry );
			entry.Invoke( session );
			IEditorAction action = driver.CurrentCAMAction;
			CaseList.Check( action != null && action.ActionType == entry.ActionType,
				"the entry started " + Describe( action ) );
			EndCounter endCounter = CountEnds( action );
			List<Form> dialogList = driver.GetOwnedDialogs();

			// the same entry keeps the running action and its dialog
			entry.Invoke( session );
			CaseList.Check( driver.CurrentCAMAction == action, "pressing the entry again replaced the action" );
			CaseList.Check( dialogList.All( dialog => dialog.Visible && dialog.IsDisposed == false ),
				"pressing the entry again closed the dialog" );

			// another entry ends the running action before its own starts
			ActionEntry otherEntry = GetOtherEntry( entry );
			otherEntry.Invoke( session );
			CaseList.Check( endCounter.Count == 1,
				"the interrupted action did not end once but " + endCounter.Count + " times" );
			IEditorAction otherAction = driver.CurrentCAMAction;
			CaseList.Check( otherAction != null && otherAction.ActionType == otherEntry.ActionType,
				"the other entry started " + Describe( driver.CurrentCAMAction ) );
			CaseList.Check( dialogList.All( dialog => dialog.IsDisposed || dialog.Visible == false ),
				"the interrupted action left its dialog open" );

			// ending leaves the editor idle with the selection it had
			driver.CAMEditor.EndCurrentAction();
			MainWindowDriver.Wait( 100 );
			CaseList.Check( driver.CurrentCAMAction == null, "the editor is not idle after ending" );
			bool isSelectionKept =
				new HashSet<string>( selectedBeforeList ).SetEquals( driver.GetSelectedPathIDList() );
			CaseList.Check( isSelectionKept, "the selection changed across the action" );
		}

		private static void CheckReverse( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			string szPathID = session.RequirePathSet().ClosedIDList[ 0 ];
			DataGettingHelper.GetCraftDataByID( szPathID, out CraftData craftData );
			bool isReversed = craftData.IsPathReverse;
			try {
				CheckOneShot( driver, szPathID, () => driver.CAMEditor.SetReverse(),
					() => craftData.IsPathReverse != isReversed );
			}
			finally {
				RunOnPath( driver, szPathID, () =>
				{
					if( craftData.IsPathReverse != isReversed ) {
						driver.CAMEditor.SetReverse();
					}
				} );
			}
		}

		// a disposable path is removed, so the shared test paths stay
		private static void CheckRemove( TestSession session, Action<MainWindowDriver> remove )
		{
			MainWindowDriver driver = session.Driver;
			session.RequirePathSet();
			driver.ResetCAM();
			string szPathID = TestPathFactory.AddDisposablePath( driver.DataManager );
			MainWindowDriver.Wait( 100 );
			try {
				CheckOneShot( driver, szPathID, () => remove( driver ),
					() => driver.DataManager.PathIDList.Contains( szPathID ) == false );
				CaseList.Check( driver.GetSelectedPathIDList().Count == 0, "the removed path is still selected" );
			}
			finally {
				driver.ResetCAM();
				if( driver.DataManager.PathIDList.Contains( szPathID ) ) {
					driver.DataManager.RemovePath( szPathID );
					MainWindowDriver.Wait( 100 );
				}
			}
		}

		private static void CheckTechLayer( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			string szPathID = session.RequirePathSet().ClosedIDList[ 0 ];
			DataGettingHelper.GetCraftDataByID( szPathID, out CraftData craftData );
			int nLayer = craftData.TechLayer;
			int nOtherLayer = nLayer == 1 ? 2 : 1;
			try {
				CheckOneShot( driver, szPathID, () => driver.CAMEditor.SetPathLayer( nOtherLayer ),
					() => craftData.TechLayer == nOtherLayer );
			}
			finally {
				RunOnPath( driver, szPathID, () => driver.CAMEditor.SetPathLayer( nLayer ) );
			}
		}

		private static void CheckProcessPath( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			string szPathID = session.RequirePathSet().ClosedIDList[ 0 ];
			DataGettingHelper.GetCraftDataByID( szPathID, out CraftData craftData );
			bool isProcessed = craftData.ProcessPath;
			try {
				CheckOneShot( driver, szPathID, () => driver.CAMEditor.SetProcessPath( isProcessed == false ),
					() => craftData.ProcessPath != isProcessed );
			}
			finally {
				RunOnPath( driver, szPathID, () => driver.CAMEditor.SetProcessPath( isProcessed ) );
			}
		}

		// the lead action runs on the path when the one shot is pressed; the one shot ends it once and then runs
		private static void CheckOneShot( MainWindowDriver driver, string szPathID, Action runOneShot,
			Func<bool> hasRun )
		{
			driver.ResetCAM();
			driver.SelectPaths( szPathID );
			driver.CAMEditor.SetLeadLine();
			IEditorAction action = driver.CurrentCAMAction;
			CaseList.Check( action != null, "the lead action did not start" );
			EndCounter endCounter = CountEnds( action );
			runOneShot();
			MainWindowDriver.Wait( 100 );
			CaseList.Check( endCounter.Count == 1 && driver.CurrentCAMAction == null,
				"the one shot left the action running or ended it " + endCounter.Count + " times" );
			CaseList.Check( hasRun(), "the one shot did not run" );
		}

		// undo a test change through its entry, with only the path selected
		private static void RunOnPath( MainWindowDriver driver, string szPathID, Action undo )
		{
			driver.ResetCAM();
			driver.SelectPaths( szPathID );
			undo();
			MainWindowDriver.Wait( 100 );
			driver.ResetCAM();
		}

		private static void CheckEndTwice( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			driver.ResetCAM();
			driver.SelectPaths( session.RequirePathSet().ClosedIDList[ 0 ] );
			driver.CAMEditor.SetLeadLine();
			IEditorAction action = driver.CurrentCAMAction;
			CaseList.Check( action != null, "the lead action did not start" );
			EndCounter endCounter = CountEnds( action );
			action.End();
			action.End();
			MainWindowDriver.Wait( 100 );
			CaseList.Check( endCounter.Count == 1, "End ran " + endCounter.Count + " times" );
			CaseList.Check( driver.CurrentCAMAction == null, "the editor is not idle" );
		}

		private static void CheckEntryWhileEnding( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			driver.ResetCAM();
			driver.SelectPaths( session.RequirePathSet().ClosedIDList[ 0 ] );
			driver.CAMEditor.SetLeadLine();
			IEditorAction action = driver.CurrentCAMAction;
			CaseList.Check( action != null, "the lead action did not start" );
			action.EndAction += ended => driver.CAMEditor.SetOverCut();
			driver.CAMEditor.EndCurrentAction();
			MainWindowDriver.Wait( 100 );
			IEditorAction current = driver.CurrentCAMAction;
			CaseList.Check( current != null && current.ActionType == EditActionType.OverCut,
				"the entry pressed while ending started " + Describe( current ) );
			CaseList.Check( driver.GetOwnedDialogs().Count <= 1, "more than one dialog is open" );
			driver.ResetCAM();
		}

		// a clean-up that throws still closes the dialog, a close that throws too still tells the editor, and an
		// exception reaches the caller; the next entry then starts as usual
		// when several steps fail, the caller gets the last step's exception
		private static void CheckFailingEnd( TestSession session, ActionDialogBase dialog, string szExpectedText )
		{
			MainWindowDriver driver = session.Driver;
			driver.ResetCAM();
			EditorContext context = Reflect.GetField<EditorContext>( driver.CAMEditor, "m_Context" );
			FailingEndAction action = new FailingEndAction( context, dialog );
			try {
				Reflect.Invoke( driver.CAMEditor, "StartEditAction", (IEditorAction)action );
				CaseList.Check( driver.CurrentCAMAction == action, "the test action did not start" );
				EndCounter endCounter = CountEnds( action );
				string szThrownText = null;
				try {
					driver.CAMEditor.EndCurrentAction();
				}
				catch( InvalidOperationException ex ) {
					szThrownText = ex.Message;
				}
				MainWindowDriver.Wait( 100 );
				CaseList.Check( szThrownText == szExpectedText, "the caller got \"" + szThrownText
					+ "\" instead of \"" + szExpectedText + "\"" );
				CaseList.Check( action.ShownDialog.IsDisposed, "the dialog stayed open" );
				CaseList.Check( endCounter.Count == 1, "the end was told " + endCounter.Count + " times" );
				CaseList.Check( driver.CurrentCAMAction == null, "the editor still runs " + Describe( action ) );

				driver.SelectPaths( session.RequirePathSet().ClosedIDList[ 0 ] );
				driver.CAMEditor.SetLeadLine();
				IEditorAction next = driver.CurrentCAMAction;
				CaseList.Check( next != null && next.ActionType == EditActionType.SetLead,
					"the next entry started " + Describe( next ) );
			}
			finally {
				// without the protection the failed action stays; release it for the next cases
				if( action.ShownDialog != null && action.ShownDialog.IsDisposed == false ) {
					CloseLeftDialog( action.ShownDialog );
				}
				if( driver.CurrentCAMAction == action ) {
					Reflect.Invoke( driver.CAMEditor, "OnEditActionEnd", (IEditorAction)action );
				}
				driver.ResetCAM();
			}
		}

		// a dialog failing on purpose is still disposed when its close throws; the throw must not hide why the case
		// failed
		private static void CloseLeftDialog( ActionDialogBase dialog )
		{
			try {
				dialog.CloseByAction();
			}
			catch( InvalidOperationException ex ) when( ex.Message == FailingCloseDialog.FAILURE_TEXT ) {
				return;
			}
		}

		private static List<string> SelectFor( TestSession session, ActionEntry entry )
		{
			entry.SelectOnly( session );
			return session.Driver.GetSelectedPathIDList();
		}

		// an entry that needs no selection and differs from the given one
		private static ActionEntry GetOtherEntry( ActionEntry entry )
		{
			EditActionType otherType = entry.ActionType == EditActionType.SetEntryAndExitParam
				? EditActionType.Measure : EditActionType.SetEntryAndExitParam;
			return ActionEntry.CreateCAMEntries().First( candidate => candidate.ActionType == otherType );
		}

		private static EndCounter CountEnds( IEditorAction action )
		{
			EndCounter counter = new EndCounter();
			action.EndAction += ended => counter.Count++;
			return counter;
		}

		// an action with a dialog whose clean-up fails
		private sealed class FailingEndAction : EditActionBase
		{
			public FailingEndAction( EditorContext context, ActionDialogBase dialog )
				: base( context )
			{
				ShownDialog = dialog;
			}

			public override EditActionType ActionType => EditActionType.Measure;

			public ActionDialogBase ShownDialog
			{
				get;
			}

			public override void Start()
			{
				base.Start();
				OpenDialog( ShownDialog );
				( ShownDialog as FailingCloseDialog )?.DropWindow();
			}

			protected override void OnEnd()
			{
				throw new InvalidOperationException( FAILURE_TEXT );
			}

			public const string FAILURE_TEXT = "the clean-up failed on purpose";
		}

		private sealed class EmptyDialog : ActionDialogBase
		{
		}

		// a dialog whose closing fails. It is never shown and drops its window once opened, so closing disposes it
		// directly and the failure reaches the action; with a window the failure would end in the window procedure's
		// error dialog
		private sealed class FailingCloseDialog : ActionDialogBase
		{
			public void DropWindow()
			{
				if( IsHandleCreated ) {
					DestroyHandle();
				}
			}

			protected override void SetVisibleCore( bool value )
			{
			}

			protected override void Dispose( bool disposing )
			{
				base.Dispose( disposing );
				if( disposing == false || m_isFailed ) {
					return;
				}
				m_isFailed = true;
				GC.SuppressFinalize( this );
				throw new InvalidOperationException( FAILURE_TEXT );
			}

			public const string FAILURE_TEXT = "closing the dialog failed on purpose";

			private bool m_isFailed;
		}

		private sealed class EndCounter
		{
			public int Count
			{
				get;
				set;
			}
		}

		private static string Describe( IEditorAction action )
		{
			return action == null ? "no action" : action.GetType().Name;
		}
	}
}
