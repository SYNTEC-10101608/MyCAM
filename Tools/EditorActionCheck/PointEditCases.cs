using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using CommonUI.Controls;
using MyCAM.Data;
using MyCAM.Editor;
using OCC.BRepBuilderAPI;
using OCC.TopoDS;

namespace EditorActionCheck
{
	// Actions editing the points of one selected path.
	// TEST-6: the points follow the single target, the edited path cannot be picked but stays selected, and the
	// old point selection is ended when the target changes or is cleared.
	// TEST-8: filling the dialog raises nothing to the action; a user change raises once.
	// TEST-3: a point edit is written at once and kept when the action ends.
	internal static class PointEditCases
	{
		public static void Add( CaseList caseList, TestSession session )
		{
			foreach( PointEntry pointEntry in CreatePointEntries() ) {
				caseList.Add( "point edit: the points follow the single target: " + pointEntry.Entry.Name,
					() => CheckPointsFollowTarget( session, pointEntry ) );
				caseList.Add( "point edit dialog fill raises nothing, a user change once: " + pointEntry.Entry.Name,
					() => CheckFill( session, pointEntry ) );
			}
			caseList.Add( "micro joint: a pick is written at once and shown without an event",
				() => CheckMicroJoint( session ) );
			caseList.Add( "micro joint: the length shown on one path adds the next micro joint on another",
				() => CheckMicroJointLengthAcrossPaths( session ) );
			caseList.Add( "point edit: a canvas click on a path point, the part or a blank spot keeps the selection",
				() => CheckCanvasPointClick( session ) );
			caseList.Add( "start point: one path switches between picking and automatic, two cannot pick",
				() => CheckModeSwitch( session, EditActionType.StartPoint, "m_rdoManualSelect", "m_rdoAutoSelect" ) );
			caseList.Add( "G code: one path switches between control points and whole paths, two cannot",
				() => CheckModeSwitch( session, EditActionType.ExtendedGCode, "m_rdoControlPoint",
					"m_rdoTraverseStart" ) );
			caseList.Add( "start point: the automatic choice works on each path as on it alone",
				() => CheckAutoStartPoint( session ) );
			caseList.Add( "G code: a G code on whole paths is written to each path",
				() => CheckGCodeOnPaths( session ) );
			caseList.Add( "edge posture: the posture data of a path without control points comes back",
				() => CheckEdgePostureKeepsPosture( session ) );
		}

		// TEST-6: one target switches to the multi mode and back; two targets cannot switch to the single mode, the
		// option is disabled and the selection stays
		private static void CheckModeSwitch( TestSession session, EditActionType actionType, string szSingleName,
			string szMultiName )
		{
			MainWindowDriver driver = session.Driver;
			string[] pathIDArray = CreatePaths( driver );
			try {
				driver.SelectPaths( pathIDArray[ 0 ] );
				ActionEntry.CreateCAMEntries().First( entry => entry.ActionType == actionType ).Invoke( session );
				IEditorAction action = driver.CurrentCAMAction;
				GetRadio( action, szSingleName ).Checked = true;
				MainWindowDriver.Wait( 100 );
				CaseList.Check( IsSingleSelect( action ) && GetPointSelection( action ) != null,
					"one path did not switch to the single mode" );

				GetRadio( action, szMultiName ).Checked = true;
				MainWindowDriver.Wait( 100 );
				CaseList.Check( IsSingleSelect( action ) == false && GetPointSelection( action ) == null,
					"one path did not switch to the multi mode" );
				CaseList.Check( GetUnpickableIDSet( driver ).Count == 0, "a path stays unpickable in the multi mode" );

				// two paths: the single mode is refused
				driver.SelectPaths( pathIDArray );
				RadioButton singleRadio = GetRadio( action, szSingleName );
				CaseList.Check( singleRadio.Enabled == false, "the single mode can be chosen with two paths" );
				Reflect.Invoke( action, "TrySwitchToSingle" );
				MainWindowDriver.Wait( 100 );
				CaseList.Check( IsSingleSelect( action ) == false, "two paths switched to the single mode" );
				CaseList.Check( driver.GetSelectedPathIDList().Count == 2,
					"refusing the single mode changed the selection" );

				// back to one path: the single mode is offered again
				driver.SelectPaths( pathIDArray[ 1 ] );
				CaseList.Check( GetRadio( action, szSingleName ).Enabled,
					"the single mode stays disabled with one path" );
				GetRadio( action, szSingleName ).Checked = true;
				MainWindowDriver.Wait( 100 );
				CaseList.Check( Reflect.Invoke<string>( action, "get_EditingPathID" ) == pathIDArray[ 1 ],
					"the single mode does not edit the selected path" );
			}
			finally {
				RemovePaths( driver, pathIDArray );
			}
		}

		// TEST-4 (operation): applied to two paths, each gets what applying to it alone gives
		private static void CheckAutoStartPoint( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			string[] pathIDArray = CreatePaths( driver );
			try {
				int[] aloneArray = pathIDArray.Select( szPathID => ApplyAutoStartPoint( session, szPathID ) ).ToArray();
				foreach( string szPathID in pathIDArray ) {
					GetCraftData( szPathID ).SetStartPntIndex( 0 );
				}
				ApplyAutoStartPoint( session, pathIDArray );
				for( int i = 0; i < pathIDArray.Length; i++ ) {
					CaseList.Check( GetCraftData( pathIDArray[ i ] ).StartPointIndex == aloneArray[ i ],
						pathIDArray[ i ] + " got another start point than alone" );
				}
				CaseList.Check( aloneArray.Any( nIndex => nIndex != 0 ), "the automatic choice changed nothing" );
			}
			finally {
				RemovePaths( driver, pathIDArray );
			}
		}

		private static int ApplyAutoStartPoint( TestSession session, params string[] pathIDArray )
		{
			MainWindowDriver driver = session.Driver;
			driver.ResetCAM();
			driver.SelectPaths( pathIDArray );
			ActionEntry.CreateCAMEntries().First( entry => entry.ActionType == EditActionType.StartPoint )
				.Invoke( session );
			IEditorAction action = driver.CurrentCAMAction;
			GetRadio( action, "m_rdoAutoSelect" ).Checked = true;
			MainWindowDriver.Wait( 100 );

			// the corner with the largest X and Y is the start
			Reflect.Invoke( action, "OnAddOrRemoveStrategy", MyCAM.Helper.StartPointSelectStrategy.XPositive, true );
			Reflect.Invoke( action, "OnAddOrRemoveStrategy", MyCAM.Helper.StartPointSelectStrategy.YPositive, true );
			ClickButton( GetDialog( action ), "m_btnApply" );
			MainWindowDriver.Wait( 100 );
			driver.ResetCAM();
			return GetCraftData( pathIDArray[ 0 ] ).StartPointIndex;
		}

		// TEST-4 (operation): a G code added and typed on two paths is written to each
		private static void CheckGCodeOnPaths( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			string[] pathIDArray = CreatePaths( driver );
			try {
				driver.SelectPaths( pathIDArray );
				ActionEntry.CreateCAMEntries().First( entry => entry.ActionType == EditActionType.ExtendedGCode )
					.Invoke( session );
				IEditorAction action = driver.CurrentCAMAction;
				ActionDialogBase dialog = GetDialog( action );
				ClickButton( dialog, "m_btnAdd" );
				Reflect.GetField<TextBox>( dialog, "m_txtGCode" ).Text = "M101";
				Reflect.Invoke( dialog, "m_txtGCode_Leave", null, EventArgs.Empty );
				Tuple<ExtendedGCodeType, int?> key = Tuple.Create( ExtendedGCodeType.TraverseHead, (int?)null );
				foreach( string szPathID in pathIDArray ) {
					CaseList.Check( GetCraftData( szPathID ).ExtendedGCodeMap.TryGetValue( key, out string szContent )
						&& szContent == "M101", szPathID + " did not take the G code" );
				}
			}
			finally {
				RemovePaths( driver, pathIDArray );
			}
		}

		// TEST-3: the posture data a path had stays when the edge posture leaves it without control points
		private static void CheckEdgePostureKeepsPosture( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			string[] pathIDArray = CreatePaths( driver );
			try {
				GetCraftData( pathIDArray[ 0 ] ).SetSpecialToolVecData( new SpecialToolVecData( 10 ) );
				driver.SelectPaths( pathIDArray[ 0 ] );
				ActionEntry.CreateCAMEntries().First( entry => entry.ActionType == EditActionType.ToolVec )
					.Invoke( session );
				driver.SelectPaths( pathIDArray[ 1 ] );
				CaseList.Check( GetCraftData( pathIDArray[ 0 ] ).SpecialToolVecData?.MasterAngle_deg == 10,
					"changing the path lost the posture data" );
				driver.SelectPaths( pathIDArray[ 0 ] );
				driver.CAMEditor.EndCurrentAction();
				MainWindowDriver.Wait( 100 );
				CaseList.Check( GetCraftData( pathIDArray[ 0 ] ).SpecialToolVecData?.MasterAngle_deg == 10,
					"ending lost the posture data" );
			}
			finally {
				RemovePaths( driver, pathIDArray );
			}
		}

		private static bool IsSingleSelect( IEditorAction action )
		{
			return Reflect.Invoke<bool>( action, "get_IsSingleSelect" );
		}

		// TEST-6
		private static void CheckPointsFollowTarget( TestSession session, PointEntry pointEntry )
		{
			MainWindowDriver driver = session.Driver;
			string[] pathIDArray = CreatePaths( driver );
			try {
				driver.SelectPaths( pathIDArray[ 0 ] );
				pointEntry.Start( session );
				IEditorAction action = driver.CurrentCAMAction;
				CaseList.Check( action != null && action.ActionType == pointEntry.Entry.ActionType,
					"the entry did not start its action" );
				SelectionComponentBase firstPoints = CheckEditing( driver, action, pathIDArray[ 0 ], "entering" );

				// another path: the old points end, the new path is edited
				driver.SelectPaths( pathIDArray[ 1 ] );
				CaseList.Check( firstPoints.IsRunning == false, "the points of the old path still run" );
				SelectionComponentBase secondPoints = CheckEditing( driver, action, pathIDArray[ 1 ], "another path" );
				CaseList.Check( IsUnpickable( driver, pathIDArray[ 0 ] ) == false, "the old path stays unpickable" );

				// nothing selected: no points, editing disabled, the action stays
				driver.SelectPaths();
				CaseList.Check( driver.CurrentCAMAction == action, "an empty selection ended the action" );
				CaseList.Check( secondPoints.IsRunning == false, "the points stay without a target" );
				CaseList.Check( GetPointSelection( action ) == null, "a point selection exists without a target" );
				CaseList.Check( GetUnpickableIDSet( driver ).Count == 0, "a path stays unpickable without a target" );
				Control completeButton = Reflect.GetField<Control>( GetDialog( action ), "m_btnComplete" );
				CaseList.Check( completeButton.Enabled, "Done is disabled without a selection" );
				CaseList.Check( GetDialogControls( GetDialog( action ) ).Any( control => control != completeButton
					&& control.Enabled ) == false, "editing is enabled without a selection" );

				// selecting again resumes
				driver.SelectPaths( pathIDArray[ 0 ] );
				SelectionComponentBase lastPoints = CheckEditing( driver, action, pathIDArray[ 0 ], "selecting again" );

				// the end releases the points and the constraint
				driver.CAMEditor.EndCurrentAction();
				MainWindowDriver.Wait( 100 );
				CaseList.Check( lastPoints.IsRunning == false, "the points run after the end" );
				CaseList.Check( GetConstraint( driver ) == null, "the selection constraint stayed after the end" );
			}
			finally {
				RemovePaths( driver, pathIDArray );
			}
		}

		// the action edits the points of the path, which stays selected but cannot be picked on the canvas
		private static SelectionComponentBase CheckEditing( MainWindowDriver driver, IEditorAction action,
			string szPathID, string szStep )
		{
			CaseList.Check( Reflect.Invoke<string>( action, "get_EditingPathID" ) == szPathID,
				szStep + ": the path is not edited" );
			SelectionComponentBase points = GetPointSelection( action );
			CaseList.Check( points != null && points.IsRunning, szStep + ": the points cannot be picked" );
			CaseList.Check( IsUnpickable( driver, szPathID ), szStep + ": the edited path can be picked" );
			CaseList.Check( GetUnpickableIDSet( driver ).Count == 1, szStep + ": other paths cannot be picked" );
			CaseList.Check( driver.GetSelectedPathIDList().SequenceEqual( new[] { szPathID } ),
				szStep + ": the edited path is not selected" );
			CaseList.Check( driver.TreeView.SelectedNodes.Cast<TreeNode>().Any( node => (string)node.Tag == szPathID ),
				szStep + ": the edited path is not selected on the tree" );
			return points;
		}

		// TEST-8 and TEST-2 (resources)
		private static void CheckFill( TestSession session, PointEntry pointEntry )
		{
			MainWindowDriver driver = session.Driver;
			string[] pathIDArray = CreatePaths( driver );
			try {
				driver.SelectPaths( pathIDArray[ 0 ] );
				pointEntry.Start( session );
				IEditorAction action = driver.CurrentCAMAction;
				ActionDialogBase dialog = GetDialog( action );
				DialogEventCounter counter = DialogEventCounter.Listen( dialog );
				string szSnapshot = Snapshot( pathIDArray );

				// the fills of a selection change, then longer than the numeric inputs' debounce
				driver.SelectPaths( pathIDArray[ 1 ] );
				driver.SelectPaths();
				driver.SelectPaths( pathIDArray[ 0 ] );
				MainWindowDriver.Wait( DEBOUNCE_WAIT_MS );
				CaseList.Check( counter.Count == 0, "filling raised " + counter.Count + " events" );
				CaseList.Check( Snapshot( pathIDArray ) == szSnapshot, "filling changed data" );

				// a user change raises once
				pointEntry.UserChange( driver, action, dialog );
				MainWindowDriver.Wait( DEBOUNCE_WAIT_MS );
				CaseList.Check( counter.Count == 1, "a user change raised " + counter.Count + " events" );

				// the ended action is released from its dialog and the shared selection
				driver.CAMEditor.EndCurrentAction();
				MainWindowDriver.Wait( 100 );
				CaseList.Check( dialog.IsDisposed, "the dialog was not disposed" );
				CaseList.Check( DialogEventCounter.HasActionSubscriber( dialog ) == false,
					"the dialog still has subscribers" );
				SelectPathComponent selection =
					Reflect.GetField<SelectPathComponent>( driver.CAMEditor, "m_SelectionComponent" );
				bool isListening = selection.SelectionChange.GetInvocationList().Any( item => item.Target == action );
				CaseList.Check( isListening == false, "the ended action still follows the selection" );
				CaseList.Check( selection.isSingleSelectMode == false, "the selection mode was not restored" );
			}
			finally {
				RemovePaths( driver, pathIDArray );
			}
		}

		// TEST-3, TEST-8 (canvas result): a new point adds a micro joint at once; picking it again shows its length
		// without an event; the length change is written and kept after Done
		private static void CheckMicroJoint( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			string[] pathIDArray = CreatePaths( driver );
			try {
				driver.SelectPaths( pathIDArray[ 0 ] );
				ActionEntry.CreateCAMEntries().First( entry => entry.ActionType == EditActionType.MicroJoint )
					.Invoke( session );
				IEditorAction action = driver.CurrentCAMAction;
				ActionDialogBase dialog = GetDialog( action );
				CraftData craftData = GetCraftData( pathIDArray[ 0 ] );
				PickPoint( driver, action, pathIDArray[ 0 ], 1 );
				CaseList.Check( craftData.MicroJointStartIdxMap.ContainsKey( 1 ), "the pick was not written at once" );

				// the length the pick shows is a fill
				craftData.AddMicroJointStartIdx( 1, 3.5 );
				DialogEventCounter counter = DialogEventCounter.Listen( dialog );
				PickPoint( driver, action, pathIDArray[ 0 ], 1 );
				MainWindowDriver.Wait( DEBOUNCE_WAIT_MS );
				CaseList.Check( counter.Count == 0, "showing the picked length raised " + counter.Count + " events" );
				CaseList.Check( Reflect.GetField<NumericUpDown>( dialog, "m_numMicroJointLength" ).Value == 3.5m,
					"the picked length is not shown" );

				SetUserValue( dialog, "m_numMicroJointLength", 4 );
				CaseList.Check( craftData.MicroJointStartIdxMap[ 1 ] == 4, "the length change was not written" );
				Reflect.GetField<ThemedButton>( dialog, "m_btnComplete" ).PerformClick();
				MainWindowDriver.Wait( 200 );
				CaseList.Check( driver.CurrentCAMAction == null, "Done did not end the action" );
				CaseList.Check( craftData.MicroJointStartIdxMap.TryGetValue( 1, out double dLength ) && dLength == 4,
					"the micro joint was not kept" );
			}
			finally {
				RemovePaths( driver, pathIDArray );
			}
		}

		// TEST-6 (DEC-57): the length is a parameter for adding micro joints, not data of the target, so clearing the
		// selection and taking another path keep it
		private static void CheckMicroJointLengthAcrossPaths( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			string[] pathIDArray = CreatePaths( driver );
			try {
				driver.SelectPaths( pathIDArray[ 0 ] );
				ActionEntry.CreateCAMEntries().First( entry => entry.ActionType == EditActionType.MicroJoint )
					.Invoke( session );
				IEditorAction action = driver.CurrentCAMAction;
				ActionDialogBase dialog = GetDialog( action );

				// a micro joint of the first path, its length differing from the dialog's default
				GetCraftData( pathIDArray[ 0 ] ).AddMicroJointStartIdx( 1, MICRO_JOINT_LENGTH );
				PickPoint( driver, action, pathIDArray[ 0 ], 1 );
				decimal shownLength = Reflect.GetField<NumericUpDown>( dialog, "m_numMicroJointLength" ).Value;
				CaseList.Check( shownLength == (decimal)MICRO_JOINT_LENGTH, "the picked length is not shown" );

				driver.SelectPaths();
				driver.SelectPaths( pathIDArray[ 1 ] );
				CraftData otherCraftData = GetCraftData( pathIDArray[ 1 ] );
				CaseList.Check( otherCraftData.MicroJointStartIdxMap.ContainsKey( 1 ) == false,
					"the other path already has a micro joint" );
				PickPoint( driver, action, pathIDArray[ 1 ], 1 );
				bool isAdded = otherCraftData.MicroJointStartIdxMap.TryGetValue( 1, out double dLength );
				CaseList.Check( isAdded && dLength == MICRO_JOINT_LENGTH,
					"the other path's new micro joint is " + ( isAdded ? dLength.ToString() : "missing" ) + ", not "
					+ MICRO_JOINT_LENGTH );
			}
			finally {
				RemovePaths( driver, pathIDArray );
			}
		}

		// TEST-6: a real click goes to both the shared selection and the point selection; the shared one must not
		// take a path point for a blank click, and a click missing the points keeps the edit (DEC-58)
		private static void CheckCanvasPointClick( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			string[] pathIDArray = CreatePaths( driver );
			try {
				driver.Viewer.ZoomAllView();
				MainWindowDriver.Wait( 100 );
				driver.SelectPaths( pathIDArray[ 0 ] );
				ActionEntry.CreateCAMEntries().First( entry => entry.ActionType == EditActionType.MicroJoint )
					.Invoke( session );
				IEditorAction action = driver.CurrentCAMAction;
				ContourGeomData geomData = (ContourGeomData)( (ContourPathObject)driver.DataManager
					.ObjectMap[ pathIDArray[ 0 ] ] ).GeomData;
				OCC.gp.gp_Pnt point = geomData.CADPointList[ 1 ].Point;
				OCC.gp.gp_Pnt opposite = geomData.CADPointList[ 3 ].Point;

				// the square fills most of the canvas, so its middle lies beyond the pick tolerance of its corners
				System.Drawing.Point cornerPixel = driver.ToCanvas( point.X(), point.Y(), point.Z() );
				System.Drawing.Point oppositePixel = driver.ToCanvas( opposite.X(), opposite.Y(), opposite.Z() );
				int nWidth = Math.Abs( cornerPixel.X - oppositePixel.X );
				int nHeight = Math.Abs( cornerPixel.Y - oppositePixel.Y );
				int nMargin = Math.Max( nWidth, nHeight ) / 2;
				int nLeft = Math.Min( cornerPixel.X, oppositePixel.X );
				int nTop = Math.Min( cornerPixel.Y, oppositePixel.Y );
				driver.Viewer.WindowFitAll( nLeft - nMargin, nTop - nMargin, nLeft + nWidth + nMargin,
					nTop + nHeight + nMargin );
				MainWindowDriver.Wait( 100 );
				driver.ClickCanvas( driver.ToCanvas( point.X(), point.Y(), point.Z() ) );
				CaseList.Check( driver.GetSelectedPathIDList().SequenceEqual( new[] { pathIDArray[ 0 ] } ),
					"a click on a path point changed the selection to ["
					+ string.Join( ", ", driver.GetSelectedPathIDList() ) + "]" );
				CaseList.Check( Reflect.Invoke<string>( action, "get_EditingPathID" ) == pathIDArray[ 0 ],
					"a click on a path point ended the point edit" );
				CaseList.Check( GetCraftData( pathIDArray[ 0 ] ).MicroJointStartIdxMap.ContainsKey( 1 ),
					"the clicked point was not picked" );

				// the middle of the square lies over the part and hits no path or point: a missed point keeps the edit
				driver.ClickCanvas( driver.ToCanvas( ( point.X() + opposite.X() ) / 2, ( point.Y() + opposite.Y() ) / 2,
					point.Z() ) );
				CheckPointEditKept( driver, action, pathIDArray[ 0 ], "a click on the part" );

				// beyond the part and both paths, then on an edge of the other path, which takes the selection
				double dSize = Math.Abs( point.X() - opposite.X() );
				FitCanvas( driver, opposite.X() - dSize, point.Y() - dSize, opposite.X() + 4 * dSize,
					point.Y() + BLANK_OFFSET + dSize );
				driver.ClickCanvas( driver.ToCanvas( opposite.X() + dSize / 2, point.Y() + BLANK_OFFSET, point.Z() ) );
				CheckPointEditKept( driver, action, pathIDArray[ 0 ], "a blank click" );
				ContourGeomData otherGeomData = (ContourGeomData)( (ContourPathObject)driver.DataManager
					.ObjectMap[ pathIDArray[ 1 ] ] ).GeomData;
				OCC.gp.gp_Pnt otherStart = otherGeomData.CADPointList[ 0 ].Point;
				OCC.gp.gp_Pnt otherNext = otherGeomData.CADPointList[ 1 ].Point;
				driver.ClickCanvas( driver.ToCanvas( ( otherStart.X() + otherNext.X() ) / 2,
					( otherStart.Y() + otherNext.Y() ) / 2, otherStart.Z() ) );
				CaseList.Check( driver.GetSelectedPathIDList().SequenceEqual( new[] { pathIDArray[ 1 ] } ),
					"a click on another path did not select it, the selection is ["
					+ string.Join( ", ", driver.GetSelectedPathIDList() ) + "]" );
				CaseList.Check( Reflect.Invoke<string>( action, "get_EditingPathID" ) == pathIDArray[ 1 ],
					"a click on another path did not edit its points" );

				// the tree still clears the selection
				driver.SelectPaths();
				CaseList.Check( driver.GetSelectedPathIDList().Count == 0, "clearing the tree kept the selection" );
				CaseList.Check( GetPointSelection( action ) == null, "clearing the tree kept the points" );
			}
			finally {
				RemovePaths( driver, pathIDArray );
			}
		}

		private static void CheckPointEditKept( MainWindowDriver driver, IEditorAction action, string szPathID,
			string szClick )
		{
			CaseList.Check( driver.GetSelectedPathIDList().SequenceEqual( new[] { szPathID } ),
				szClick + " changed the selection to [" + string.Join( ", ", driver.GetSelectedPathIDList() ) + "]" );
			CaseList.Check( Reflect.Invoke<string>( action, "get_EditingPathID" ) == szPathID
				&& GetPointSelection( action ) != null, szClick + " put the points away" );
			CaseList.Check( driver.CurrentCAMAction == action, szClick + " ended the action" );
		}

		// show the model rectangle on the XY plane over the whole canvas
		private static void FitCanvas( MainWindowDriver driver, double dMinX, double dMinY, double dMaxX, double dMaxY )
		{
			System.Drawing.Point minPixel = driver.ToCanvas( dMinX, dMinY, 0 );
			System.Drawing.Point maxPixel = driver.ToCanvas( dMaxX, dMaxY, 0 );
			driver.Viewer.WindowFitAll( Math.Min( minPixel.X, maxPixel.X ), Math.Min( minPixel.Y, maxPixel.Y ),
				Math.Max( minPixel.X, maxPixel.X ), Math.Max( minPixel.Y, maxPixel.Y ) );
			MainWindowDriver.Wait( 100 );
		}

		// the point selection reporting a pick, as a click on the vertex does
		private static void PickPoint( MainWindowDriver driver, IEditorAction action, string szPathID, int nIndex )
		{
			ContourGeomData geomData = (ContourGeomData)( (ContourPathObject)driver.DataManager.ObjectMap[ szPathID ] )
				.GeomData;
			TopoDS_Shape vertex = new BRepBuilderAPI_MakeVertex( geomData.CADPointList[ nIndex ].Point ).Vertex();
			IndexSelectComponentBase points = (IndexSelectComponentBase)GetPointSelection( action );
			points.IndexChanged( nIndex, vertex );
			MainWindowDriver.Wait( 100 );
		}

		private static SelectionComponentBase GetPointSelection( IEditorAction action )
		{
			return Reflect.Invoke<SelectionComponentBase>( action, "get_PointSelection" );
		}

		private static object GetConstraint( MainWindowDriver driver )
		{
			SelectPathComponent selection =
				Reflect.GetField<SelectPathComponent>( driver.CAMEditor, "m_SelectionComponent" );
			return Reflect.GetField<SelectionConstraint>( selection, "m_Constraint" );
		}

		private static IReadOnlyCollection<string> GetUnpickableIDSet( MainWindowDriver driver )
		{
			SelectionConstraint constraint = (SelectionConstraint)GetConstraint( driver );
			return constraint == null ? new string[ 0 ] : constraint.UnpickableIDSet;
		}

		private static bool IsUnpickable( MainWindowDriver driver, string szPathID )
		{
			return GetUnpickableIDSet( driver ).Contains( szPathID );
		}

		private static ActionDialogBase GetDialog( IEditorAction action )
		{
			ActionDialogBase dialog = Reflect.GetField<ActionDialogBase>( action, "m_Dlg" );
			CaseList.Check( dialog != null && dialog.Visible, "the action shows no dialog" );
			return dialog;
		}

		private static IEnumerable<Control> GetDialogControls( Control parent )
		{
			foreach( Control child in parent.Controls ) {
				yield return child;
				foreach( Control grandChild in GetDialogControls( child ) ) {
					yield return grandChild;
				}
			}
		}

		// the user typing a value: the input raises its change after the debounce
		private static void SetUserValue( ActionDialogBase dialog, string szName, double dValue )
		{
			Reflect.GetField<NumericUpDown>( dialog, szName ).Value = (decimal)dValue;
			MainWindowDriver.Wait( DEBOUNCE_WAIT_MS );
		}

		// the user clicking a button, also one disabled for the current target
		private static void ClickButton( ActionDialogBase dialog, string szName )
		{
			Reflect.Invoke( dialog, szName + "_Click", null, EventArgs.Empty );
		}

		private static CraftData GetCraftData( string szPathID )
		{
			CaseList.Check( DataGettingHelper.GetCraftDataByID( szPathID, out CraftData craftData ),
				szPathID + " has no craft data" );
			return craftData;
		}

		// two closed paths the case may change freely
		private static string[] CreatePaths( MainWindowDriver driver )
		{
			driver.ResetCAM();
			string[] pathIDArray = {
				TestPathFactory.AddDisposablePath( driver.DataManager ),
				TestPathFactory.AddDisposablePath( driver.DataManager, 1 )
			};
			MainWindowDriver.Wait( 100 );
			return pathIDArray;
		}

		private static void RemovePaths( MainWindowDriver driver, string[] pathIDArray )
		{
			driver.ResetCAM();
			driver.SelectPaths( pathIDArray.Where( driver.DataManager.PathIDList.Contains ).ToArray() );
			driver.CAMEditor.RemovePath();
			driver.ResetCAM();
		}

		// the data the point edit actions write, to tell whether any of it changed
		private static string Snapshot( IEnumerable<string> pathIDList )
		{
			List<string> partList = new List<string>();
			foreach( string szPathID in pathIDList ) {
				CraftData craftData = GetCraftData( szPathID );
				partList.Add( string.Join( ",", szPathID,
					string.Join( " ", craftData.MicroJointStartIdxMap.Select( pair => pair.Key + ":" + pair.Value ) ),
					craftData.RCornerMap.Count, craftData.ContourEditMap.Count, craftData.ToolVecModifyMap.Count,
					craftData.StartPointIndex, craftData.ExtendedGCodeMap.Count,
					craftData.SpecialToolVecData?.MasterAngle_deg ) );
			}
			return string.Join( ";", partList );
		}

		private static List<PointEntry> CreatePointEntries()
		{
			Dictionary<EditActionType, ActionEntry> entryMap =
				ActionEntry.CreateCAMEntries().ToDictionary( entry => entry.ActionType );
			return new List<PointEntry>
			{
				new PointEntry( entryMap[ EditActionType.MicroJoint ], null,
					( driver, action, dialog ) => SetUserValue( dialog, "m_numMicroJointLength", 3 ) ),
				new PointEntry( entryMap[ EditActionType.RCorner ], null,
					( driver, action, dialog ) => ClickButton( dialog, "m_btnDelete" ) ),
				new PointEntry( entryMap[ EditActionType.ContourEdit ], null,
					( driver, action, dialog ) => ClickButton( dialog, "m_btnAdd" ) ),
				new PointEntry( entryMap[ EditActionType.SplitPath ], null,
					( driver, action, dialog ) => ClickButton( dialog, "m_btnSplit" ) ),
				new PointEntry( entryMap[ EditActionType.ToolVec ], null,
					( driver, action, dialog ) => ClickButton( dialog, "m_btnAdd" ) ),

				// one selected path enters the start point by picking
				new PointEntry( entryMap[ EditActionType.StartPoint ], null,
					( driver, action, dialog ) => ClickButton( dialog, "m_btnApply" ) ),

				// a control point is edited once picked; the pick shows its G code as a fill
				new PointEntry( entryMap[ EditActionType.ExtendedGCode ],
					action => GetRadio( action, "m_rdoControlPoint" ).Checked = true,
					( driver, action, dialog ) =>
					{
						PickPoint( driver, action, Reflect.Invoke<string>( action, "get_EditingPathID" ), 1 );
						ClickButton( dialog, "m_btnAdd" );
					} )
			};
		}

		private static RadioButton GetRadio( IEditorAction action, string szName )
		{
			return Reflect.GetField<RadioButton>( GetDialog( action ), szName );
		}

		// longer than the debounce of the numeric inputs
		private const int DEBOUNCE_WAIT_MS = 400;

		// differs from the micro joint dialog's default length
		private const double MICRO_JOINT_LENGTH = 3.5;

		// beyond the side of the part, which reaches 30 past the test paths
		private const double BLANK_OFFSET = 50;

		// a point edit entry, how to reach its point mode and one user change in its dialog
		private sealed class PointEntry
		{
			public PointEntry( ActionEntry entry, Action<IEditorAction> enterPointMode,
				Action<MainWindowDriver, IEditorAction, ActionDialogBase> userChange )
			{
				Entry = entry;
				m_EnterPointMode = enterPointMode;
				UserChange = userChange;
			}

			public ActionEntry Entry
			{
				get;
			}

			public Action<MainWindowDriver, IEditorAction, ActionDialogBase> UserChange
			{
				get;
			}

			/// <summary>
			/// Press the entry and switch the action to its point mode.
			/// </summary>
			public void Start( TestSession session )
			{
				Entry.Invoke( session );
				IEditorAction action = session.Driver.CurrentCAMAction;
				if( m_EnterPointMode != null && action != null ) {
					m_EnterPointMode( action );
					MainWindowDriver.Wait( 100 );
				}
			}

			private readonly Action<IEditorAction> m_EnterPointMode;
		}
	}
}
