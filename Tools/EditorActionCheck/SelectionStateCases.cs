using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using MyCAM.Data;
using MyCAM.Editor;
using OCC.gp;

namespace EditorActionCheck
{
	// TEST-7: the editor owns the shared selection. While idle the tree is enabled, the selection runs and its keys
	// work; an action keeps or stops it by UsesPathSelection, its keys work while an action using it runs, and ending
	// restores the tree, the selection and the selected paths, still shown on the tree and the canvas. Delete in an
	// action is a one shot, in ActionFlowCases.
	internal static class SelectionStateCases
	{
		public static void Add( CaseList caseList, TestSession session )
		{
			caseList.Add( "idle: tree enabled and the shared selection runs", () => CheckIdle( session ) );
			caseList.Add( "idle: Ctrl+A and Ctrl+R on the canvas", () => CheckIdleKeys( session ) );
			caseList.Add( "idle: Delete removes the selected path", () => CheckIdleDelete( session ) );

			// a path target action that takes several paths, and an action with no target
			EditActionType[] actionTypeArray = { EditActionType.SetLead, EditActionType.SetEntryAndExitParam };
			foreach( ActionEntry entry in ActionEntry.CreateCAMEntries()
				.Where( candidate => actionTypeArray.Contains( candidate.ActionType ) ) ) {
				caseList.Add( "an action using the shared selection: Ctrl+A and Ctrl+R on the canvas: " + entry.Name,
					() => CheckKeysInAction( session, entry ) );
			}
			caseList.Add( "after each action the tree and the shared selection are back",
				() => CheckAfterActions( session ) );
			caseList.Add( "after each action and each one shot redrawing all paths the selection is shown",
				() => CheckSelectionShown( session ) );
		}

		private static void CheckIdle( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			driver.ResetCAM();
			CheckSelectionRunning( driver );
			string szID = session.RequirePathSet().ClosedIDList[ 1 ];
			gp_Pnt pickPoint = session.PathSet.PickPointMap[ szID ];
			driver.Viewer.ZoomAllView();
			driver.ClickCanvas( driver.ToCanvas( pickPoint.X(), pickPoint.Y(), pickPoint.Z() ) );
			CaseList.Check( driver.GetSelectedPathIDList().SequenceEqual( new[] { szID } ),
				"a click on the canvas did not select the path" );
			driver.ResetCAM();
		}

		private static void CheckIdleKeys( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			driver.ResetCAM();
			int nPathCount = driver.DataManager.PathIDList.Count;
			driver.PressCanvasKey( Keys.Control | Keys.A );
			CaseList.Check( driver.GetSelectedPathIDList().Count == nPathCount, "Ctrl+A did not select every path" );
			driver.PressCanvasKey( Keys.Control | Keys.R );
			CaseList.Check( driver.GetSelectedPathIDList().Count == 0, "Ctrl+R did not reverse the selection" );
			driver.ResetCAM();
		}

		private static void CheckIdleDelete( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			driver.ResetCAM();
			string szID = TestPathFactory.AddDisposablePath( driver.DataManager );
			MainWindowDriver.Wait( 100 );
			driver.SelectPaths( szID );
			driver.PressCanvasKey( Keys.Delete );
			CaseList.Check( driver.DataManager.PathIDList.Contains( szID ) == false, "Delete did not remove the path" );
			CaseList.Check( driver.GetSelectedPathIDList().Count == 0, "the removed path is still selected" );
		}

		// the keys reach the shared selection while the action runs, and the action goes on
		private static void CheckKeysInAction( TestSession session, ActionEntry entry )
		{
			MainWindowDriver driver = session.Driver;
			driver.ResetCAM();
			entry.SelectOnly( session );
			entry.Invoke( session );
			IEditorAction action = driver.CurrentCAMAction;
			CaseList.Check( action != null && action.UsesPathSelection, "the entry did not start an action using it" );
			try {
				driver.PressCanvasKey( Keys.Control | Keys.A );
				List<string> selectedIDList = driver.GetSelectedPathIDList();
				List<string> missingIDList = session.PathSet.ClosedIDList.Except( selectedIDList ).ToList();
				CaseList.Check( missingIDList.Count == 0,
					"Ctrl+A did not select the closed paths " + string.Join( ",", missingIDList ) );
				driver.PressCanvasKey( Keys.Control | Keys.R );
				CaseList.Check( driver.GetSelectedPathIDList().Count == 0, "Ctrl+R did not reverse the selection" );
				CaseList.Check( driver.CurrentCAMAction == action, "the keys ended the action" );
			}
			finally {
				driver.ResetCAM();
			}
		}

		private static void CheckAfterActions( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> problemList = new List<string>();
			foreach( ActionEntry entry in ActionEntry.CreateCAMEntries() ) {
				driver.ResetCAM();
				entry.SelectOnly( session );
				HashSet<string> selectedSet = new HashSet<string>( driver.GetSelectedPathIDList() );
				entry.Invoke( session );
				driver.CAMEditor.EndCurrentAction();
				MainWindowDriver.Wait( 100 );
				if( driver.TreeView.Enabled == false || GetSharedSelection( driver ).IsRunning == false ) {
					problemList.Add( entry.Name + ": tree or selection not restored" );
				}
				if( selectedSet.SetEquals( driver.GetSelectedPathIDList() ) == false ) {
					problemList.Add( entry.Name + ": selection changed" );
				}
			}
			driver.ResetCAM();
			CaseList.Check( problemList.Count == 0, string.Join( "; ", problemList ) );
		}

		// the selection stays on the tree and the canvas when an action ends with an axis optimizing redraw, or hid
		// and showed its path again (edge posture), and after a one shot redrawing all paths (DEC-59)
		private static void CheckSelectionShown( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> problemList = new List<string>();
			foreach( ActionEntry entry in ActionEntry.CreateCAMEntries() ) {
				driver.ResetCAM();
				entry.SelectOnly( session );
				entry.Invoke( session );
				driver.CAMEditor.EndCurrentAction();
				MainWindowDriver.Wait( 100 );
				AddShownProblem( driver, entry.Name, problemList );
			}

			// the process entries come back to processing, as the test path was
			string szID = session.RequirePathSet().ClosedIDList[ 0 ];
			Dictionary<string, System.Action<CAMEditor>> oneShotMap = new Dictionary<string, System.Action<CAMEditor>>
			{
				{ "optimize axes", editor => editor.AutoOptimizeIKContinuity() },
				{ "no process", editor => editor.SetProcessPath( false ) },
				{ "process", editor => editor.SetProcessPath( true ) }
			};
			foreach( KeyValuePair<string, System.Action<CAMEditor>> oneShot in oneShotMap ) {
				driver.ResetCAM();
				driver.SelectPaths( szID );
				oneShot.Value( driver.CAMEditor );
				MainWindowDriver.Wait( 100 );
				AddShownProblem( driver, oneShot.Key, problemList );
			}
			driver.ResetCAM();
			CaseList.Check( problemList.Count == 0, string.Join( "; ", problemList ) );
		}

		private static void AddShownProblem( MainWindowDriver driver, string szName, List<string> problemList )
		{
			HashSet<string> selectedIDSet = new HashSet<string>( driver.GetSelectedPathIDList() );
			// a rebuilt tree leaves the old nodes in the selected list, though they are no longer shown
			HashSet<string> treeIDSet = new HashSet<string>( driver.TreeView.SelectedNodes
				.Where( node => node.TreeView == driver.TreeView ).Select( node => node.Tag as string ) );
			if( treeIDSet.SetEquals( selectedIDSet ) == false ) {
				problemList.Add( szName + ": the tree shows [" + string.Join( ",", treeIDSet ) + "] for ["
					+ string.Join( ",", selectedIDSet ) + "]" );
			}
			List<string> unshownIDList = selectedIDSet.Where( szID => driver.Viewer.GetAISContext()
				.IsSelected( driver.ViewManager.ViewObjectMap[ szID ].AISHandle ) == false ).ToList();
			if( unshownIDList.Count > 0 ) {
				problemList.Add( szName + ": the canvas does not show [" + string.Join( ",", unshownIDList ) + "]" );
			}
		}

		private static void CheckSelectionRunning( MainWindowDriver driver )
		{
			CaseList.Check( driver.TreeView.Enabled, "the tree is disabled" );
			CaseList.Check( GetSharedSelection( driver ).IsRunning, "the shared selection is stopped" );
		}

		private static SelectObjectComponent GetSharedSelection( MainWindowDriver driver )
		{
			return Reflect.GetField<SelectObjectComponent>( driver.CAMEditor, "m_SelectionComponent" );
		}
	}
}
