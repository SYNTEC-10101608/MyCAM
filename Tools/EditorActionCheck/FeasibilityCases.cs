using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using MyCAM.Data;
using OCC.gp;

namespace EditorActionCheck
{
	// Whether the tool can drive the editor at all: test paths without a part, selection through the tree and the
	// canvas, and reading the action and dialog an entry starts. The behavior cases build on these.
	internal static class FeasibilityCases
	{
		public static void Add( CaseList caseList, MainWindowDriver driver )
		{
			TestPathFactory.TestPathSet pathSet = null;
			caseList.Add( "test paths without a part", () =>
			{
				pathSet = TestPathFactory.Create( driver.DataManager );
				CheckTestPaths( driver, pathSet );
			} );
			caseList.Add( "select paths through the tree", () => CheckTreeSelection( driver, pathSet ) );
			caseList.Add( "select paths on the canvas", () => CheckCanvasSelection( driver, pathSet ) );
			caseList.Add( "lead entry starts its action and dialog", () => CheckLeadEntry( driver, pathSet ) );
		}

		private static void CheckTestPaths( MainWindowDriver driver, TestPathFactory.TestPathSet pathSet )
		{
			driver.Click( "m_tsmiCAM" );
			CaseList.Check( Reflect.GetProperty( driver.CurrentEditor, "Type" ).ToString() == "CAM",
				"the CAM page did not open" );

			CheckKind( driver, pathSet.ClosedIDList, PathType.Contour, true, false );
			CheckKind( driver, pathSet.OpenIDList, PathType.Contour, false, false );
			CheckKind( driver, pathSet.PatternIDList, PathType.Circle, true, false );

			// a group has no geometry of its own, its members are closed contours
			CheckKind( driver, pathSet.FlyCutIDList, PathType.FlyCutGroup, null, false );
			CheckKind( driver, pathSet.HolePostureIDList, PathType.Contour, true, true );
		}

		private static void CheckKind( MainWindowDriver driver, List<string> idList, PathType expectedType,
			bool? isClosed, bool hasHolePosture )
		{
			IReadOnlyList<string> pathIDList = (IReadOnlyList<string>)Reflect.GetProperty(
				driver.DataManager, "PathIDList" );
			IDictionary viewObjectMap = (IDictionary)Reflect.GetProperty( driver.ViewManager, "ViewObjectMap" );
			foreach( string szID in idList ) {
				CaseList.Check( pathIDList.Contains( szID ), szID + " is not in the path list" );
				CaseList.Check( DataGettingHelper.GetPathType( szID, out PathType pathType ) && pathType == expectedType,
					szID + " is not a " + expectedType );
				if( isClosed.HasValue ) {
					CaseList.Check( DataGettingHelper.GetGeomDataByID( szID, out IGeomData geomData )
						&& geomData.IsClosed == isClosed.Value, szID + " closed state is not " + isClosed );
				}
				CaseList.Check( DataGettingHelper.GetCraftDataByID( szID, out CraftData craftData ),
					szID + " has no craft data" );
				bool hasPosture = craftData.SpecialToolVecData != null
					&& craftData.SpecialToolVecData.Mode != ToolVecMode.Interpolate;
				CaseList.Check( hasPosture == hasHolePosture, szID + " hole posture is not " + hasHolePosture );
				driver.GetTreeNode( szID );
				CaseList.Check( viewObjectMap.Contains( szID ), szID + " is not shown on the canvas" );
			}
		}

		private static void CheckTreeSelection( MainWindowDriver driver, TestPathFactory.TestPathSet pathSet )
		{
			string szFirstID = pathSet.ClosedIDList[ 0 ];
			string szSecondID = pathSet.OpenIDList[ 0 ];
			driver.TreeView.ClearSelection();
			driver.TreeView.SelectNode( driver.GetTreeNode( szFirstID ) );
			driver.TreeView.SelectNode( driver.GetTreeNode( szSecondID ) );
			MainWindowDriver.Wait( 100 );
			CheckSelection( driver, new[] { szFirstID, szSecondID } );

			driver.TreeView.ClearSelection();
			MainWindowDriver.Wait( 100 );
			CheckSelection( driver, new string[ 0 ] );
		}

		private static void CheckCanvasSelection( MainWindowDriver driver, TestPathFactory.TestPathSet pathSet )
		{
			driver.Viewer.ZoomAllView();
			MainWindowDriver.Wait( 100 );

			// a click picks the path under the mouse
			string szID = pathSet.ClosedIDList[ 1 ];
			gp_Pnt pickPoint = pathSet.PickPointMap[ szID ];
			driver.ClickCanvas( driver.ToCanvas( pickPoint.X(), pickPoint.Y(), pickPoint.Z() ) );
			CheckSelection( driver, new[] { szID } );

			// a rectangle over the whole canvas picks every path
			driver.DragOnCanvas( new Point( 1, 1 ), new Point( driver.Viewer.Width - 2, driver.Viewer.Height - 2 ) );
			IReadOnlyList<string> pathIDList = (IReadOnlyList<string>)Reflect.GetProperty(
				driver.DataManager, "PathIDList" );
			CheckSelection( driver, pathIDList.ToArray() );

			driver.TreeView.ClearSelection();
			MainWindowDriver.Wait( 100 );
		}

		// the editor, the tree and the canvas agree on the selection
		private static void CheckSelection( MainWindowDriver driver, string[] expectedIDArray )
		{
			HashSet<string> expectedSet = new HashSet<string>( expectedIDArray );
			List<string> selectedIDList = driver.GetSelectedPathIDList();
			CaseList.Check( expectedSet.SetEquals( selectedIDList ),
				"editor selection is [" + string.Join( ", ", selectedIDList ) + "], expected ["
				+ string.Join( ", ", expectedIDArray ) + "]" );
			HashSet<string> treeIDSet = new HashSet<string>(
				driver.TreeView.SelectedNodes.Select( node => node.Tag as string ) );
			CaseList.Check( expectedSet.SetEquals( treeIDSet ),
				"tree selection is [" + string.Join( ", ", treeIDSet ) + "]" );
			int nCanvasCount = driver.Viewer.GetAISContext().NbSelected();
			CaseList.Check( nCanvasCount == expectedSet.Count, "canvas selects " + nCanvasCount + " objects" );
		}

		private static void CheckLeadEntry( MainWindowDriver driver, TestPathFactory.TestPathSet pathSet )
		{
			driver.TreeView.ClearSelection();
			driver.TreeView.SelectNode( driver.GetTreeNode( pathSet.ClosedIDList[ 0 ] ) );
			MainWindowDriver.Wait( 100 );
			driver.Click( "m_tsbSetLead" );

			object action = driver.CurrentCAMAction;
			CaseList.Check( Reflect.GetProperty( action, "ActionType" ).ToString() == "SetLead",
				"current action is " + action.GetType().Name );
			Form dialog = Reflect.GetField( action, "m_LeadDialog" ) as Form;
			CaseList.Check( dialog != null && dialog.Visible, "the lead dialog is not shown" );
			CaseList.Check( dialog.Owner == driver.MainForm, "the lead dialog is not owned by the main window" );

			// the entry buttons are locked while the dialog is open, so the action is ended through the editor
			Reflect.Invoke( driver.CAMEditor, "EndAction", true );
			MainWindowDriver.Wait( 100 );
			CaseList.Check( Reflect.GetProperty( driver.CurrentCAMAction, "ActionType" ).ToString() == "SelectObject",
				"the lead action did not end" );
			CaseList.Check( dialog.IsDisposed || dialog.Visible == false, "the lead dialog is still shown" );
		}
	}
}
