using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using MyCAM.Data;
using MyCAM.Editor;
using OCC.gp;

namespace EditorActionCheck
{
	// TEST-7: the editor owns the shared selection. While idle the tree is enabled, the selection runs and its keys
	// work; an action keeps or stops it by UsesPathSelection, and ending restores the tree, the selection and the
	// selected paths.
	internal static class SelectionStateCases
	{
		public static void Add( CaseList caseList, TestSession session )
		{
			caseList.Add( "idle: tree enabled and the shared selection runs", () => CheckIdle( session ) );
			caseList.Add( "idle: Ctrl+A and Ctrl+R on the canvas", () => CheckIdleKeys( session ) );
			caseList.Add( "idle: Delete removes the selected path", () => CheckIdleDelete( session ) );
			caseList.Add( "after each action the tree and the shared selection are back",
				() => CheckAfterActions( session ) );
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

		private static void CheckAfterActions( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> problemList = new List<string>();
			foreach( ActionEntry entry in ActionEntry.CreateCAMEntries() ) {
				driver.ResetCAM();
				entry.SelectOnly( session );
				HashSet<string> selectedSet = new HashSet<string>( driver.GetSelectedPathIDList() );
				entry.Invoke( session );
				EditActionBase action = driver.CurrentCAMAction as EditActionBase;
				driver.CAMEditor.EndCurrentAction();
				MainWindowDriver.Wait( 100 );
				if( driver.TreeView.Enabled == false || GetSharedSelection( driver ).IsRunning == false ) {
					problemList.Add( entry.Name + ": tree or selection not restored" );
				}
				// AUTO-24118: actions not yet migrated may still change the selection themselves
				bool isLegacy = action != null && action.IsLegacy;
				if( selectedSet.SetEquals( driver.GetSelectedPathIDList() ) == false && isLegacy == false ) {
					problemList.Add( entry.Name + ": selection changed" );
				}
			}
			driver.ResetCAM();
			CaseList.Check( problemList.Count == 0, string.Join( "; ", problemList ) );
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
