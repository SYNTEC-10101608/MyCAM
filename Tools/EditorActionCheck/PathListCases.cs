using System;
using System.Collections.Generic;
using System.Linq;
using MyCAM.Data;
using MyCAM.Editor;
using MyCAM.PathCache;
using OCC.BRepBuilderAPI;
using OCC.gp;

namespace EditorActionCheck
{
	// TEST-6, path list part: DataManager reports each operation once with its net change, and the CAM editor follows
	// it: the tree and the canvas match the data, removed paths leave the selection, replaced ones pass it on, and IK
	// is optimized once when paths come or go, not on a reorder or a reset.
	internal static class PathListCases
	{
		public static void Add( CaseList caseList, TestSession session )
		{
			caseList.Add( "path list change: ranges merge into one net change", CheckMergeRules );
			caseList.Add( "path list change: removing paths", () => CheckRemove( session ) );
			caseList.Add( "path list change: adding and moving keep the selection", () => CheckAddAndMove( session ) );
			caseList.Add( "path list change: fly cut build, rollback and release", () => CheckFlyCut( session ) );
			caseList.Add( "path list change: release in single select keeps the first member",
				() => CheckReleaseSingle( session ) );
			caseList.Add( "path list change: split passes the selection to the start segment",
				() => CheckSplit( session ) );
			caseList.Add( "path list change: changes on the CAD page are caught up", () => CheckCADPage( session ) );
			caseList.Add( "path list change: IK optimized once on add, remove and replace, not on reorder or reset",
				() => CheckIKOptimization( session ) );
		}

		// the merge rules on a data manager no editor listens to
		private static void CheckMergeRules()
		{
			DataManager dataManager = new DataManager();
			List<PathListChange> changeList = new List<PathListChange>();
			dataManager.PathListChanged += change => changeList.Add( change );

			// nested ranges report once
			string szFirstID;
			string szSecondID;
			using( dataManager.BeginPathListChange() ) {
				szFirstID = TestPathFactory.AddDisposablePath( dataManager );
				using( dataManager.BeginPathListChange() ) {
					szSecondID = TestPathFactory.AddDisposablePath( dataManager, 1 );
				}
				CaseList.Check( changeList.Count == 0, "an inner range reported before the outer one ended" );
			}
			CheckSingle( changeList, "nested adds" );
			CaseList.Check( changeList[ 0 ].Added.SequenceEqual( new[] { szFirstID, szSecondID } ),
				"nested adds are not reported as added in list order" );

			// an add removed again in the same range cancels out
			changeList.Clear();
			using( dataManager.BeginPathListChange() ) {
				string szTempID = TestPathFactory.AddDisposablePath( dataManager, 2 );
				dataManager.RemovePath( szTempID );
			}
			CaseList.Check( changeList.Count == 0, "an add removed again was reported" );

			// replacements chain: A -> B, B -> C is A -> C
			changeList.Clear();
			string szSegmentID;
			using( dataManager.BeginPathListChange() ) {
				List<string> middleIDList = dataManager.ReplacePath( szFirstID, CopyGeometry( dataManager ), 0 );
				szSegmentID = dataManager.ReplacePath( middleIDList[ 0 ], CopyGeometry( dataManager ), 0 )[ 0 ];
			}
			CheckSingle( changeList, "chained replacement" );
			CaseList.Check( changeList[ 0 ].Replacement.Count == 1
				&& changeList[ 0 ].Replacement[ szFirstID ].SequenceEqual( new[] { szSegmentID } ),
				"chained replacement is not reported as A -> C" );
			CaseList.Check( changeList[ 0 ].Added.Count == 0 && changeList[ 0 ].Removed.Count == 0,
				"chained replacement also reports adds or removes" );

			// a group built and released again cancels out: A -> G, G -> A
			changeList.Clear();
			List<string> orderList = dataManager.PathIDList.ToList();
			using( dataManager.BeginPathListChange() ) {
				List<string> rollbackMemberIDList = new List<string> { szSegmentID, szSecondID };
				FlyCutGroupPathObject group = dataManager.AddFlyCutGroup( rollbackMemberIDList );
				dataManager.RemovePath( group.UID );
				dataManager.SetSortedPathIDList( orderList );
			}
			CaseList.Check( changeList.Count == 0, "a group built and released again was reported" );

			// rebuilding a group: old group -> members -> new group is old group -> new group
			List<string> memberIDList = new List<string> { szSegmentID, szSecondID };
			FlyCutGroupPathObject oldGroup = dataManager.AddFlyCutGroup( memberIDList );
			changeList.Clear();
			FlyCutGroupPathObject newGroup;
			using( dataManager.BeginPathListChange() ) {
				dataManager.RemovePath( oldGroup.UID );
				newGroup = dataManager.AddFlyCutGroup( memberIDList );
			}
			CheckSingle( changeList, "rebuild group" );
			CaseList.Check( changeList[ 0 ].Replacement.Count == 1
				&& changeList[ 0 ].Replacement[ oldGroup.UID ].SequenceEqual( new[] { newGroup.UID } ),
				"rebuilding is not reported as the old group replaced by the new one" );
			dataManager.RemovePath( newGroup.UID );

			// a range ended by an exception still reports what happened
			changeList.Clear();
			string szThrownID = null;
			try {
				using( dataManager.BeginPathListChange() ) {
					szThrownID = TestPathFactory.AddDisposablePath( dataManager, 3 );
					throw new InvalidOperationException( "test" );
				}
			}
			catch( InvalidOperationException ) {
			}
			CheckSingle( changeList, "range ended by an exception" );
			CaseList.Check( changeList[ 0 ].Added.SequenceEqual( new[] { szThrownID } ),
				"the add before the exception is not reported" );

			// a move is a reorder only; the same order again is no change
			changeList.Clear();
			dataManager.MovePath( szThrownID, 0 );
			CheckSingle( changeList, "move" );
			CaseList.Check( changeList[ 0 ].IsReordered && changeList[ 0 ].HasMembershipChange == false,
				"a move is not a reorder only" );
			changeList.Clear();
			dataManager.SetSortedPathIDList( dataManager.PathIDList.ToList() );
			CaseList.Check( changeList.Count == 0, "the same order was reported" );

			// a plain remove, then a new part replaces the whole list
			changeList.Clear();
			dataManager.RemovePath( szThrownID );
			CheckSingle( changeList, "remove" );
			CaseList.Check( changeList[ 0 ].Removed.SequenceEqual( new[] { szThrownID } ), "remove is not reported" );
			changeList.Clear();
			dataManager.AddPart( new OCC.BRepPrimAPI.BRepPrimAPI_MakeBox( 1, 1, 1 ).Shape() );
			CheckSingle( changeList, "new part" );
			CaseList.Check( changeList[ 0 ].IsReset, "a new part is not reported as a reset" );
		}

		private static void CheckRemove( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			driver.ResetCAM();
			string szKeptID = session.RequirePathSet().ClosedIDList[ 0 ];
			List<string> removeIDList = new List<string>
			{
				TestPathFactory.AddDisposablePath( driver.DataManager ),
				TestPathFactory.AddDisposablePath( driver.DataManager, 1 )
			};
			MainWindowDriver.Wait( 100 );

			// one and then two selected paths, the second time with a kept path selected too
			List<PathListChange> changeList = Listen( driver );
			driver.SelectPaths( removeIDList[ 0 ] );
			driver.CAMEditor.RemovePath();
			CheckSingle( changeList, "remove one" );
			CaseList.Check( changeList[ 0 ].Removed.SequenceEqual( new[] { removeIDList[ 0 ] } ),
				"remove one is not reported as removed" );

			string szThirdID = TestPathFactory.AddDisposablePath( driver.DataManager, 2 );
			MainWindowDriver.Wait( 100 );
			changeList.Clear();
			driver.SelectPaths( removeIDList[ 1 ], szThirdID );
			driver.CAMEditor.RemovePath();
			CheckSingle( changeList, "remove two" );
			bool isRemovedReported = new HashSet<string>( changeList[ 0 ].Removed )
				.SetEquals( new[] { removeIDList[ 1 ], szThirdID } );
			CaseList.Check( isRemovedReported, "remove two is not reported as removed" );
			CaseList.Check( driver.GetSelectedPathIDList().Count == 0, "removed paths are still selected" );
			CheckViewMatchesData( driver );
			StopListening( driver, changeList );
			CaseList.Check( driver.DataManager.PathIDList.Contains( szKeptID ), "a path not selected was removed" );
		}

		private static void CheckAddAndMove( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			driver.ResetCAM();
			string szSelectedID = session.RequirePathSet().ClosedIDList[ 1 ];
			driver.SelectPaths( szSelectedID );
			List<PathListChange> changeList = Listen( driver );

			// adding does not select the new path
			string szNewID = TestPathFactory.AddDisposablePath( driver.DataManager );
			MainWindowDriver.Wait( 100 );
			CheckSingle( changeList, "add" );
			CaseList.Check( changeList[ 0 ].Added.SequenceEqual( new[] { szNewID } ), "add is not reported as added" );
			CheckSelection( driver, new[] { szSelectedID }, "add" );
			CheckViewMatchesData( driver );

			// moving keeps the selection and renumbers the tree
			changeList.Clear();
			driver.DataManager.MovePath( szSelectedID, 0 );
			MainWindowDriver.Wait( 100 );
			CheckSingle( changeList, "move" );
			CaseList.Check( changeList[ 0 ].IsReordered && changeList[ 0 ].HasMembershipChange == false,
				"move is not a reorder only" );
			CheckSelection( driver, new[] { szSelectedID }, "move" );
			CheckViewMatchesData( driver );
			StopListening( driver, changeList );

			// clean up: the new path goes, the moved one stays first, which later cases do not depend on
			driver.SelectPaths( szNewID );
			driver.CAMEditor.RemovePath();
			driver.ResetCAM();
		}

		private static void CheckFlyCut( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			driver.ResetCAM();
			string szFirstID = TestPathFactory.AddDisposablePath( driver.DataManager );
			string szSecondID = TestPathFactory.AddDisposablePath( driver.DataManager, 1 );
			MainWindowDriver.Wait( 100 );
			List<PathListChange> changeList = Listen( driver );

			// building replaces the members by the group, which takes over the selection
			driver.SelectPaths( szFirstID, szSecondID );
			driver.CAMEditor.SetFlyCut();
			MainWindowDriver.Wait( 100 );
			Reflect.Invoke( driver.CurrentCAMAction, "OnAddFlyCut" );
			MainWindowDriver.Wait( 100 );
			CheckSingle( changeList, "build fly cut" );
			PathListChange buildChange = changeList[ 0 ];
			CaseList.Check( buildChange.Replacement.Count == 2 && buildChange.Added.Count == 0,
				"build fly cut is not reported as members replaced by the group" );
			string szGroupID = buildChange.Replacement[ szFirstID ].Single();
			CaseList.Check( buildChange.Replacement[ szSecondID ].SequenceEqual( new[] { szGroupID } ),
				"the members are not replaced by the same group" );
			CheckSelection( driver, new[] { szGroupID }, "build fly cut" );
			CheckViewMatchesData( driver );

			// releasing replaces the group by its members, all selected for a multi select function
			changeList.Clear();
			Reflect.Invoke( driver.CurrentCAMAction, "OnRemoveFlyCut" );
			MainWindowDriver.Wait( 100 );
			CheckSingle( changeList, "release fly cut" );
			CaseList.Check( new HashSet<string>( changeList[ 0 ].Replacement[ szGroupID ] )
				.SetEquals( new[] { szFirstID, szSecondID } ),
				"release is not reported as the group replaced by members" );
			CheckSelection( driver, new[] { szFirstID, szSecondID }, "release fly cut" );
			CheckViewMatchesData( driver );

			// a build that fails is rolled back as FlyCutAction does, and reports nothing
			driver.CAMEditor.EndCurrentAction();
			changeList.Clear();
			List<string> orderList = driver.DataManager.PathIDList.ToList();
			using( driver.DataManager.BeginPathListChange() ) {
				List<string> memberIDList = new List<string> { szFirstID, szSecondID };
				FlyCutGroupPathObject group = driver.DataManager.AddFlyCutGroup( memberIDList );
				driver.DataManager.RemovePath( group.UID );
				driver.DataManager.SetSortedPathIDList( orderList );
			}
			MainWindowDriver.Wait( 100 );
			CaseList.Check( changeList.Count == 0, "a rolled back build was reported" );
			CheckSelection( driver, new[] { szFirstID, szSecondID }, "rolled back build" );
			StopListening( driver, changeList );

			driver.SelectPaths( szFirstID, szSecondID );
			driver.CAMEditor.RemovePath();
			driver.ResetCAM();
		}

		// no single select function takes a group yet, so the shared selection is put in single select directly
		private static void CheckReleaseSingle( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			driver.ResetCAM();
			string szFirstID = TestPathFactory.AddDisposablePath( driver.DataManager );
			string szSecondID = TestPathFactory.AddDisposablePath( driver.DataManager, 1 );
			FlyCutGroupPathObject group =
				driver.DataManager.AddFlyCutGroup( new List<string> { szFirstID, szSecondID } );
			MainWindowDriver.Wait( 100 );
			driver.SelectPaths( group.UID );
			SelectPathComponent selection = GetSharedSelection( driver );
			IDisposable constraint = selection.ApplyConstraint( new SelectionConstraint( pathID => true, true ) );
			try {
				driver.DataManager.RemovePath( group.UID );
				MainWindowDriver.Wait( 100 );
				string szFirstMemberID = group.PathIDList[ 0 ];
				CheckSelection( driver, new[] { szFirstMemberID }, "release in single select" );
			}
			finally {
				constraint.Dispose();
			}
			driver.SelectPaths( szFirstID, szSecondID );
			driver.CAMEditor.RemovePath();
			driver.ResetCAM();
		}

		private static void CheckSplit( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			driver.ResetCAM();
			string szPathID = TestPathFactory.AddDisposablePath( driver.DataManager );
			MainWindowDriver.Wait( 100 );
			ContourPathObject path = (ContourPathObject)driver.DataManager.ObjectMap[ szPathID ];
			CAMPoint startPoint = path.ContourCache.MainPathPointList.First();
			int nPointCount = path.GeomData.CADPointList.Count;
			int nStartIndex = startPoint.InitPathIndex;
			List<string> orderList = driver.DataManager.PathIDList.ToList();
			List<PathListChange> changeList = Listen( driver );

			// split at the two points beside the start, so the start lies inside one segment
			driver.SelectPaths( szPathID );
			driver.CAMEditor.StartSplitPath();
			MainWindowDriver.Wait( 100 );
			EditActionBase action = (EditActionBase)driver.CurrentCAMAction;
			foreach( int nIndex in new[] { ( nStartIndex + 1 ) % nPointCount, ( nStartIndex + 3 ) % nPointCount } ) {
				gp_Pnt point = path.GeomData.CADPointList[ nIndex ].Point;
				Reflect.Invoke( action, "OnPointSelected", nIndex, new BRepBuilderAPI_MakeVertex( point ).Vertex() );
			}
			Reflect.Invoke( action, "OnSplitRequested" );
			MainWindowDriver.Wait( 100 );

			CheckSingle( changeList, "split" );
			PathListChange change = changeList[ 0 ];
			CaseList.Check( change.Replacement.Count == 1 && change.Replacement.ContainsKey( szPathID )
				&& change.Added.Count == 0 && change.Removed.Count == 0, "split is not reported as a replacement" );
			IReadOnlyList<string> successorIDList = change.Replacement[ szPathID ];
			ContourPathObject firstSegment = (ContourPathObject)driver.DataManager.ObjectMap[ successorIDList[ 0 ] ];
			bool isStartInFirst = firstSegment.GeomData.CADPointList.Any( point =>
				point.Point.IsEqual( startPoint.Point, POINT_TOLERANCE ) );
			CaseList.Check( isStartInFirst, "the first successor does not hold the start point" );

			// the segments sit where the path was, in split order
			int nPathIndex = orderList.IndexOf( szPathID );
			List<string> segmentOrderList = driver.DataManager.PathIDList.Skip( nPathIndex )
				.Take( successorIDList.Count ).ToList();
			CaseList.Check( new HashSet<string>( segmentOrderList ).SetEquals( successorIDList ),
				"the segments are not where the path was" );
			CheckViewMatchesData( driver );

			CheckSelection( driver, new[] { successorIDList[ 0 ] }, "split" );
			CaseList.Check( Reflect.Invoke<string>( action, "get_EditingPathID" ) == successorIDList[ 0 ],
				"split does not go on with the start segment" );
			CaseList.Check( Reflect.Invoke<object>( action, "get_PointSelection" ) != null,
				"the points of the start segment cannot be picked to split again" );
			StopListening( driver, changeList );

			driver.CAMEditor.EndCurrentAction();
			driver.SelectPaths( successorIDList.ToArray() );
			driver.CAMEditor.RemovePath();
			driver.ResetCAM();
		}

		// the CAM editor does not listen on the CAD page; entering CAM syncs everything and drops what is gone
		private static void CheckCADPage( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			driver.ResetCAM();
			string szRemovedID = TestPathFactory.AddDisposablePath( driver.DataManager );
			MainWindowDriver.Wait( 100 );
			driver.SelectPaths( szRemovedID );
			driver.Click( "m_tsmiCAD" );
			driver.DataManager.RemovePath( szRemovedID );
			string szAddedID = TestPathFactory.AddDisposablePath( driver.DataManager, 1 );
			driver.Click( "m_tsmiCAM" );
			CaseList.Check( driver.GetSelectedPathIDList().Contains( szRemovedID ) == false,
				"a path removed on the CAD page is still selected" );
			CaseList.Check( driver.ViewManager.TreeNodeMap.ContainsKey( szAddedID ),
				"a path added on the CAD page has no tree node" );
			CheckViewMatchesData( driver );
			driver.SelectPaths( szAddedID );
			driver.CAMEditor.RemovePath();
			driver.ResetCAM();
		}

		// the IK optimization tells every path its craft data changed, once per run; a shared path counts the runs
		private static void CheckIKOptimization( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			DataManager dataManager = driver.DataManager;
			driver.ResetCAM();
			DataGettingHelper.GetCraftDataByID( session.RequirePathSet().ClosedIDList[ 0 ], out CraftData craftData );
			int nRunCount = 0;
			Action countRun = () => nRunCount++;
			craftData.CAMFactorChanged += countRun;
			List<string> leftIDList = new List<string>();
			try {
				void CheckRuns( string szOperation, int nExpected, Action operation )
				{
					nRunCount = 0;
					operation();
					MainWindowDriver.Wait( 100 );
					CaseList.Check( nRunCount == nExpected, string.Format( "{0} optimized IK {1} times instead of {2}",
						szOperation, nRunCount, nExpected ) );
				}

				string szPathID = null;
				CheckRuns( "add", 1, () => szPathID = TestPathFactory.AddDisposablePath( dataManager ) );
				leftIDList.Add( szPathID );
				int nIndex = dataManager.PathIDList.ToList().IndexOf( szPathID );
				CheckRuns( "move", 0, () => dataManager.MovePath( szPathID, 0 ) );
				CheckRuns( "move back", 0, () => dataManager.MovePath( szPathID, nIndex ) );
				List<string> sortedIDList = new[] { szPathID }
					.Concat( dataManager.PathIDList.Where( pathID => pathID != szPathID ) ).ToList();
				CheckRuns( "sort", 0, () => dataManager.SetSortedPathIDList( sortedIDList ) );
				List<string> segmentIDList = null;
				CheckRuns( "replace", 1,
					() => segmentIDList = dataManager.ReplacePath( szPathID, CopyGeometry( dataManager ), 0 ) );
				leftIDList = segmentIDList;
				CheckRuns( "remove", 1, () => dataManager.RemovePath( segmentIDList[ 0 ] ) );
				leftIDList = new List<string>();

				// a reset would drop the shared test paths, so the editor gets the reset change directly
				CheckRuns( "reset", 0, () => Reflect.Invoke( driver.CAMEditor, "OnPathListChanged",
					new PathListChange( new List<string>(), new List<string>(),
						new Dictionary<string, IReadOnlyList<string>>(), false, true ) ) );
			}
			finally {
				craftData.CAMFactorChanged -= countRun;
				foreach( string szLeftID in leftIDList ) {
					dataManager.RemovePath( szLeftID );
				}
				driver.ResetCAM();
			}
		}

		private static List<PathListChange> Listen( MainWindowDriver driver )
		{
			List<PathListChange> changeList = new List<PathListChange>();
			Action<PathListChange> listener = change => changeList.Add( change );
			driver.DataManager.PathListChanged += listener;
			m_ListenerMap[ changeList ] = listener;
			return changeList;
		}

		private static void StopListening( MainWindowDriver driver, List<PathListChange> changeList )
		{
			driver.DataManager.PathListChanged -= m_ListenerMap[ changeList ];
			m_ListenerMap.Remove( changeList );
		}

		private static void CheckSingle( List<PathListChange> changeList, string szOperation )
		{
			CaseList.Check( changeList.Count == 1,
				string.Format( "{0} reported {1} changes instead of one", szOperation, changeList.Count ) );
		}

		private static void CheckSelection( MainWindowDriver driver, string[] expectedIDArray, string szOperation )
		{
			List<string> selectedIDList = driver.GetSelectedPathIDList();
			CaseList.Check( new HashSet<string>( selectedIDList ).SetEquals( expectedIDArray ),
				string.Format( "after {0} the selection is {1} instead of {2}", szOperation,
					string.Join( ",", selectedIDList ), string.Join( ",", expectedIDArray ) ) );

			// the tree shows the same selection
			List<string> treeIDList = driver.TreeView.SelectedNodes.Select( node => node.Tag as string ).ToList();
			CaseList.Check( new HashSet<string>( treeIDList ).SetEquals( expectedIDArray ),
				string.Format( "after {0} the tree selects {1}", szOperation, string.Join( ",", treeIDList ) ) );
		}

		// every path in the list has a tree node in list order and a shape; nothing else is left
		private static void CheckViewMatchesData( MainWindowDriver driver )
		{
			List<string> pathIDList = driver.DataManager.PathIDList.ToList();
			List<string> nodeIDList = driver.ViewManager.PathNode.Nodes.Cast<System.Windows.Forms.TreeNode>()
				.Select( node => node.Tag as string ).ToList();
			CaseList.Check( nodeIDList.SequenceEqual( pathIDList ), "the tree does not match the path list" );
			List<string> missingShapeIDList = pathIDList
				.Where( pathID => driver.ViewManager.ViewObjectMap.ContainsKey( pathID ) == false ).ToList();
			CaseList.Check( missingShapeIDList.Count == 0,
				"paths without a shape: " + string.Join( ",", missingShapeIDList ) );
			List<string> leftShapeIDList = driver.ViewManager.ViewObjectMap.Keys
				.Where( szID => szID.StartsWith( PATH_PREFIX ) && pathIDList.Contains( szID ) == false ).ToList();
			CaseList.Check( leftShapeIDList.Count == 0,
				"shapes of removed paths: " + string.Join( ",", leftShapeIDList ) );
		}

		private static SelectPathComponent GetSharedSelection( MainWindowDriver driver )
		{
			return Reflect.GetField<SelectPathComponent>( driver.CAMEditor, "m_SelectionComponent" );
		}

		// the geometry of any contour path, for replacing a path in the merge cases
		private static List<ContourGeomData> CopyGeometry( DataManager dataManager )
		{
			ContourPathObject source = null;
			foreach( IObject obj in dataManager.ObjectMap.Values ) {
				if( obj is ContourPathObject contour ) {
					source = contour;
					break;
				}
			}
			CaseList.Check( source != null, "no contour geometry to copy" );
			return new List<ContourGeomData> { source.GeomData };
		}

		private static readonly Dictionary<List<PathListChange>, Action<PathListChange>> m_ListenerMap =
			new Dictionary<List<PathListChange>, Action<PathListChange>>();

		private const double POINT_TOLERANCE = 1e-6;
		private const string PATH_PREFIX = "Path_";
	}
}
