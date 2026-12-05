using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Windows.Forms;
using CommonUI.Controls;
using MyCAM.Data;
using MyCAM.Editor;
using MyCAM.Editor.Dialog;
using OCC.gp;

namespace EditorActionCheck
{
	// Actions whose targets are the selected paths.
	// TEST-3: a change is written at once and every way of ending keeps it.
	// TEST-4: the four ways several targets are written.
	// TEST-6: the targets follow the selection; an empty selection keeps the action with editing disabled.
	// TEST-8: filling the dialog raises nothing to the action; a user change raises once.
	// TEST-2 (resources): an ended action is released from its dialog and the shared selection.
	internal static class PathTargetCases
	{
		public static void Add( CaseList caseList, TestSession session )
		{
			caseList.Add( "path target: a change is kept by every way of ending", () => CheckChangeKept( session ) );
			caseList.Add( "path target: several targets, whole set overwrite", () => CheckWholeSet( session ) );
			caseList.Add( "path target: several targets, increments", () => CheckIncrements( session ) );
			caseList.Add( "path target: several targets, field by field", () => CheckFieldByField( session ) );
			caseList.Add( "path target: targets follow the selection, empty disables editing",
				() => CheckFollowSelection( session ) );
			foreach( ActionEntry entry in GetPathTargetEntries() ) {
				caseList.Add( "path target dialog fill raises nothing, a user change once: " + entry.Name,
					() => CheckFill( session, entry ) );
			}
			caseList.Add( "path target dialog fill scopes nest", () => CheckNestedFill( session ) );
			caseList.Add( "size compensation refuses a batch any path cannot take",
				() => CheckCompensationBatch( session ) );
		}

		// TEST-3: lead, over cut and traverse are edited, then ended by Done, the title bar and another entry
		private static void CheckChangeKept( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			string szPathID = session.RequirePathSet().ClosedIDList[ 0 ];
			List<string> problemList = new List<string>();
			string[] endingArray = { "done", "title bar", "another entry" };
			foreach( string szEnding in endingArray ) {
				double dValue = 1.5 + Array.IndexOf( endingArray, szEnding );
				CheckKept( session, szPathID, EditActionType.SetLead, "m_numLeadInStraightLength", dValue, szEnding,
					craftData => craftData.LeadData.LeadIn.StraightLength, problemList );
				CheckKept( session, szPathID, EditActionType.OverCut, "m_numOverCutLength", dValue, szEnding,
					craftData => craftData.OverCutLength, problemList );
				CheckKept( session, szPathID, EditActionType.SetTraverse, "m_numLiftUpDistance", dValue, szEnding,
					craftData => craftData.TraverseData.LiftUpDistance, problemList );
			}

			// undo the test changes
			GetCraftData( szPathID ).LeadData = new LeadData();
			GetCraftData( szPathID ).OverCutLength = 0;
			GetCraftData( szPathID ).TraverseData = new TraverseData();
			driver.ResetCAM();
			CaseList.Check( problemList.Count == 0, string.Join( "; ", problemList ) );
		}

		private static void CheckKept( TestSession session, string szPathID, EditActionType actionType,
			string szControlName, double dValue, string szEnding, Func<CraftData, double> read,
			List<string> problemList )
		{
			MainWindowDriver driver = session.Driver;
			driver.ResetCAM();
			driver.SelectPaths( szPathID );
			ActionEntry entry = GetEntry( actionType );
			entry.Invoke( session );
			ActionDialogBase dialog = GetDialog( driver );
			SetUserValue( dialog, szControlName, dValue );
			string szName = entry.Name + " ended by " + szEnding;
			if( read( GetCraftData( szPathID ) ) != dValue ) {
				problemList.Add( szName + ": the change was not written at once" );
			}
			if( szEnding == "done" ) {
				Reflect.GetField<ThemedButton>( dialog, "m_btnComplete" ).PerformClick();
			}
			else if( szEnding == "title bar" ) {
				dialog.Close();
			}
			else {
				GetEntry( EditActionType.SetEntryAndExitParam ).Invoke( session );
			}
			MainWindowDriver.Wait( 200 );
			if( driver.CurrentCAMAction != null && driver.CurrentCAMAction.ActionType == actionType ) {
				problemList.Add( szName + ": the action did not end" );
			}
			if( read( GetCraftData( szPathID ) ) != dValue ) {
				problemList.Add( szName + ": the change was not kept" );
			}
		}

		// TEST-4: the dialog shows the agreed values and defaults; the first change writes the whole set to all
		private static void CheckWholeSet( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			string[] pathIDArray = CreatePaths( driver );
			try {
				GetCraftData( pathIDArray[ 0 ] ).LeadData = new LeadData( 1, 0, 90, 0, 4, 90 );
				GetCraftData( pathIDArray[ 1 ] ).LeadData = new LeadData( 2, 0, 90, 0, 4, 90 );
				driver.SelectPaths( pathIDArray );
				GetEntry( EditActionType.SetLead ).Invoke( session );
				ActionDialogBase dialog = GetDialog( driver );
				CaseList.Check( GetValue( dialog, "m_numLeadInStraightLength" ) == 0,
					"differing values do not show the default" );
				CaseList.Check( GetValue( dialog, "m_numLeadOutArcLength" ) == 4,
					"agreed values are not shown" );

				// another selection shows its values and writes nothing
				driver.SelectPaths( pathIDArray[ 1 ] );
				CaseList.Check( GetValue( dialog, "m_numLeadInStraightLength" ) == 2,
					"the new selection's values are not shown" );
				driver.SelectPaths( pathIDArray );
				CaseList.Check( GetCraftData( pathIDArray[ 0 ] ).LeadData.LeadIn.StraightLength == 1
					&& GetCraftData( pathIDArray[ 1 ] ).LeadData.LeadIn.StraightLength == 2,
					"showing representative values changed the data" );

				// the first change writes every value shown
				SetUserValue( dialog, "m_numLeadInAngle", 45 );
				foreach( string szPathID in pathIDArray ) {
					LeadData leadData = GetCraftData( szPathID ).LeadData;
					CaseList.Check( leadData.LeadIn.Angle_deg == 45 && leadData.LeadIn.StraightLength == 0
						&& leadData.LeadOut.ArcLength == 4, szPathID + " did not take the whole set shown" );
				}
			}
			finally {
				RemovePaths( driver, pathIDArray );
			}
		}

		// TEST-4: each path takes its base plus the increment; changes do not accumulate; zeroing drops the base;
		// a new selection takes its current values as the base
		private static void CheckIncrements( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			string[] pathIDArray = CreatePaths( driver );
			try {
				CraftData firstCraft = GetCraftData( pathIDArray[ 0 ] );
				CraftData secondCraft = GetCraftData( pathIDArray[ 1 ] );
				firstCraft.CompensatedDistance = 1;
				secondCraft.CompensatedDistance = 2;
				driver.SelectPaths( pathIDArray );
				GetEntry( EditActionType.PathCompensation ).Invoke( session );
				ActionDialogBase dialog = GetDialog( driver );
				CaseList.Check( GetValue( dialog, "m_numCompensate" ) == 0, "the increment does not start from 0" );

				SetUserValue( dialog, "m_numCompensate", 0.5 );
				CheckDistances( firstCraft, secondCraft, 1.5, 2.5, "first increment" );
				SetUserValue( dialog, "m_numCompensate", 0.75 );
				CheckDistances( firstCraft, secondCraft, 1.75, 2.75, "second increment" );
				Reflect.GetField<ThemedButton>( dialog, "m_btnReset" ).PerformClick();
				MainWindowDriver.Wait( 100 );
				CheckDistances( firstCraft, secondCraft, 0, 0, "zeroing" );
				SetUserValue( dialog, "m_numCompensate", 0.25 );
				CheckDistances( firstCraft, secondCraft, 0.25, 0.25, "increment after zeroing" );

				// the new selection starts over from what it has
				driver.SelectPaths( pathIDArray[ 0 ] );
				CaseList.Check( GetValue( dialog, "m_numCompensate" ) == 0, "a new selection does not start from 0" );
				SetUserValue( dialog, "m_numCompensate", 0.5 );
				CheckDistances( firstCraft, secondCraft, 0.75, 0.25, "increment on a new selection" );
			}
			finally {
				RemovePaths( driver, pathIDArray );
			}
		}

		private static void CheckDistances( CraftData firstCraft, CraftData secondCraft, double dFirst, double dSecond,
			string szStep )
		{
			CaseList.Check( firstCraft.CompensatedDistance == dFirst && secondCraft.CompensatedDistance == dSecond,
				szStep + ": " + firstCraft.CompensatedDistance + ", " + secondCraft.CompensatedDistance );
		}

		// TEST-4: a changed field is written to every target, the other fields stay as each target has them
		private static void CheckFieldByField( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			string[] pathIDArray = CreatePaths( driver );
			try {
				GetCraftData( pathIDArray[ 0 ] ).SetSpecialToolVecData(
					new SpecialToolVecData( 10, 20, EMachiningDir.None, true, true ) );
				GetCraftData( pathIDArray[ 1 ] ).SetSpecialToolVecData(
					new SpecialToolVecData( 30, 40, EMachiningDir.None, true, true ) );
				driver.SelectPaths( pathIDArray );
				GetEntry( EditActionType.SpecialToolVecEdit ).Invoke( session );

				// the dialog's master angle event
				Reflect.Invoke( driver.CurrentCAMAction, "OnMasterChange", 50.0 );
				SpecialToolVecData firstData = GetCraftData( pathIDArray[ 0 ] ).SpecialToolVecData;
				SpecialToolVecData secondData = GetCraftData( pathIDArray[ 1 ] ).SpecialToolVecData;
				CaseList.Check( firstData.MasterAngle_deg == 50 && secondData.MasterAngle_deg == 50,
					"the changed field was not written to every target" );
				CaseList.Check( firstData.SlaveAngle_deg == 20 && secondData.SlaveAngle_deg == 40,
					"the other fields did not stay" );
			}
			finally {
				RemovePaths( driver, pathIDArray );
			}
		}

		// TEST-6, TEST-5 (selection limit): the targets follow the selection, an unsupported path cannot be selected
		// while the action runs, and an empty selection disables editing until paths are selected again
		private static void CheckFollowSelection( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			TestPathFactory.TestPathSet pathSet = session.RequirePathSet();
			driver.ResetCAM();
			driver.SelectPaths( pathSet.ClosedIDList[ 0 ] );
			GetEntry( EditActionType.SetLead ).Invoke( session );
			IEditorAction action = driver.CurrentCAMAction;
			ActionDialogBase dialog = GetDialog( driver );
			string szSnapshot = Snapshot( pathSet.ClosedIDList );

			driver.SelectPaths( pathSet.ClosedIDList[ 1 ] );
			CaseList.Check( GetTargets( action ).SequenceEqual( new[] { pathSet.ClosedIDList[ 1 ] } ),
				"the targets did not follow the selection" );

			// an open path is not supported by the lead
			driver.SelectPaths( pathSet.OpenIDList[ 0 ] );
			CaseList.Check( driver.GetSelectedPathIDList().Contains( pathSet.OpenIDList[ 0 ] ) == false,
				"an unsupported path was selected while the action runs" );

			driver.SelectPaths( pathSet.ClosedIDList[ 0 ] );

			// nothing selected: the action stays with editing disabled and a hint
			int nLogCount = driver.LogCount;
			driver.SelectPaths();
			CaseList.Check( driver.CurrentCAMAction == action, "an empty selection ended the action" );
			CaseList.Check( GetTargets( action ).Count == 0, "the action kept targets" );
			CaseList.Check( GetControl( dialog, "m_numLeadInStraightLength" ).Enabled == false,
				"editing is enabled without a selection" );
			CaseList.Check( GetControl( dialog, "m_btnComplete" ).Enabled, "Done is disabled without a selection" );
			CaseList.Check( driver.LogCount > nLogCount, "no hint to select a path" );

			// selecting again resumes editing
			driver.SelectPaths( pathSet.ClosedIDList[ 0 ] );
			CaseList.Check( GetControl( dialog, "m_numLeadInStraightLength" ).Enabled,
				"editing stays disabled after selecting again" );
			CaseList.Check( Snapshot( pathSet.ClosedIDList ) == szSnapshot, "changing the selection changed data" );

			// after the end the limit is gone
			driver.CAMEditor.EndCurrentAction();
			MainWindowDriver.Wait( 100 );
			driver.SelectPaths( pathSet.OpenIDList[ 0 ] );
			CaseList.Check( driver.GetSelectedPathIDList().Contains( pathSet.OpenIDList[ 0 ] ),
				"the selection limit stayed after the end" );
			driver.ResetCAM();
		}

		// TEST-8 and TEST-2 (resources)
		private static void CheckFill( TestSession session, ActionEntry entry )
		{
			MainWindowDriver driver = session.Driver;
			string[] pathIDArray = CreatePaths( driver );
			try {
				driver.SelectPaths( pathIDArray );
				entry.Invoke( session );
				IEditorAction action = driver.CurrentCAMAction;
				CaseList.Check( action != null && action.ActionType == entry.ActionType,
					"the entry did not start its action" );
				ActionDialogBase dialog = GetDialog( driver );
				EventCounter counter = CountEvents( dialog );
				string szSnapshot = Snapshot( pathIDArray );

				// the three fills of a selection change, then longer than the numeric inputs' debounce
				driver.SelectPaths( pathIDArray[ 0 ] );
				driver.SelectPaths();
				driver.SelectPaths( pathIDArray );
				MainWindowDriver.Wait( DEBOUNCE_WAIT_MS );
				CaseList.Check( counter.Count == 0, "filling raised " + counter.Count + " events" );
				CaseList.Check( Snapshot( pathIDArray ) == szSnapshot, "filling changed data" );

				// a user change raises once
				USER_CHANGE_MAP[ entry.ActionType ]( dialog );
				MainWindowDriver.Wait( DEBOUNCE_WAIT_MS );
				CaseList.Check( counter.Count == 1, "a user change raised " + counter.Count + " events" );

				// the ended action is released from its dialog and the shared selection
				driver.CAMEditor.EndCurrentAction();
				MainWindowDriver.Wait( 100 );
				CaseList.Check( dialog.IsDisposed, "the dialog was not disposed" );
				CaseList.Check( HasEventSubscriber( dialog ) == false, "the dialog still has subscribers" );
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

		// TEST-8: nested fills end with the outermost one
		private static void CheckNestedFill( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			string[] pathIDArray = CreatePaths( driver );
			try {
				driver.SelectPaths( pathIDArray[ 0 ] );
				GetEntry( EditActionType.SetLead ).Invoke( session );
				ActionDialogBase dialog = GetDialog( driver );
				EventCounter counter = CountEvents( dialog );
				CheckBox flip = Reflect.GetField<CheckBox>( dialog, "m_chkFlip" );
				IDisposable outerScope = dialog.BeginFill();
				IDisposable innerScope = dialog.BeginFill();
				innerScope.Dispose();
				flip.Checked = !flip.Checked;
				CaseList.Check( counter.Count == 0, "the inner scope ended the fill" );
				outerScope.Dispose();
				flip.Checked = !flip.Checked;
				CaseList.Check( counter.Count == 1, "the fill did not end with the outer scope" );
			}
			finally {
				RemovePaths( driver, pathIDArray );
			}
		}

		// TEST-11: missing geometry, a collapsing size and an unsupported pattern refuse the whole batch with a log;
		// the data and caches stay and the dialog goes back to the accepted increment; an open contour is accepted
		private static void CheckCompensationBatch( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			driver.ResetCAM();
			string[] pathIDArray = {
				TestPathFactory.AddDisposablePath( driver.DataManager ),
				AddRadialPath( driver.DataManager )
			};
			MainWindowDriver.Wait( 100 );
			try {
				driver.SelectPaths( pathIDArray );
				GetEntry( EditActionType.PathCompensation ).Invoke( session );
				ActionDialogBase dialog = GetDialog( driver );
				SetUserValue( dialog, "m_numCompensate", 0.5 );
				CaseList.Check( GetCraftData( pathIDArray[ 0 ] ).CompensatedDistance == 0.5
					&& GetCraftData( pathIDArray[ 1 ] ).CompensatedDistance == 0.5, "a valid batch was refused" );

				// the radial contour is 5 in radius, so moving its normals 6 inward collapses it
				CheckRefused( driver, dialog, pathIDArray, "m_numNormalCompensate", -6, null, "collapse" );

				// a path whose geometry is gone
				Dictionary<string, IObject> objectMap = driver.DataManager.ObjectMap;
				IObject removedObject = objectMap[ pathIDArray[ 1 ] ];
				objectMap.Remove( pathIDArray[ 1 ] );
				try {
					CheckRefused( driver, dialog, new[] { pathIDArray[ 0 ] }, "m_numCompensate", 1, pathIDArray[ 1 ],
						"missing geometry" );
					CaseList.Check( ( (PathObject)removedObject ).CraftData.CompensatedDistance == 0.5,
						"missing geometry: the data of the path changed" );
				}
				finally {
					objectMap[ pathIDArray[ 1 ] ] = removedObject;
				}
			}
			finally {
				RemovePaths( driver, pathIDArray );
			}
			CheckUnsupportedPattern( session );
			CheckOpenAccepted( session );
		}

		// a circle whose first normals point outward, so moving them inward beyond the radius collapses it
		private static string AddRadialPath( DataManager dataManager )
		{
			List<CADPoint> pointList = new List<CADPoint>();
			for( int i = 0; i < RADIAL_POINT_COUNT; i++ ) {
				double dAngle = i * 2 * Math.PI / RADIAL_POINT_COUNT;
				double dX = Math.Cos( dAngle );
				double dY = Math.Sin( dAngle );
				gp_Pnt point = new gp_Pnt( RADIAL_CENTER_X + RADIAL_RADIUS * dX, RADIAL_RADIUS * ( 1 + dY ), 0 );
				pointList.Add( new CADPoint( point, new gp_Dir( dX, dY, 0 ), new gp_Dir( 0, 0, 1 ),
					new gp_Dir( -dY, dX, 0 ) ) );
			}
			string szID = dataManager.AddPath(
				new ContourGeomData( pointList, new Dictionary<CADPoint, CADPoint>(), true ) );
			CaseList.Check( szID != null, "the radial path was not added" );
			return szID;
		}

		private static void CheckRefused( MainWindowDriver driver, ActionDialogBase dialog, string[] checkedIDArray,
			string szControlName, double dIncrement, string szLoggedID, string szCase )
		{
			string szSnapshot = Snapshot( checkedIDArray );
			string szCache = CacheSnapshot( checkedIDArray );
			decimal acceptedValue = GetValue( dialog, szControlName );
			int nLogCount = driver.LogCount;
			SetUserValue( dialog, szControlName, dIncrement );
			List<string> newLogList = driver.GetLogTexts().Skip( nLogCount ).ToList();
			CaseList.Check( newLogList.Count == 1, szCase + ": " + newLogList.Count + " logs" );
			CaseList.Check( szLoggedID == null || newLogList[ 0 ].Contains( szLoggedID ),
				szCase + ": the log does not name the path" );
			CaseList.Check( Snapshot( checkedIDArray ) == szSnapshot, szCase + ": the data changed" );
			CaseList.Check( CacheSnapshot( checkedIDArray ) == szCache, szCase + ": the cache changed" );
			CaseList.Check( GetValue( dialog, szControlName ) == acceptedValue,
				szCase + ": the dialog did not go back to the accepted increment" );
		}

		// the production factory cannot create an unsupported standard pattern, so one is injected
		private static void CheckUnsupportedPattern( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			TestPathFactory.TestPathSet pathSet = session.RequirePathSet();
			string szPatternID = pathSet.PatternIDList[ 0 ];
			string[] pathIDArray = { pathSet.ClosedIDList[ 0 ], szPatternID };
			driver.ResetCAM();
			driver.SelectPaths( pathIDArray );
			GetEntry( EditActionType.PathCompensation ).Invoke( session );
			ActionDialogBase dialog = GetDialog( driver );
			FieldInfo geomField = typeof( StdPatternObjectBase ).GetField( "m_GeomData",
				BindingFlags.Instance | BindingFlags.NonPublic );
			object pattern = driver.DataManager.ObjectMap[ szPatternID ];
			object geomData = geomField.GetValue( pattern );
			geomField.SetValue( pattern, new UnsupportedPatternGeomData() );
			try {
				CheckRefused( driver, dialog, pathIDArray, "m_numCompensate", 0.5, szPatternID, "unsupported pattern" );
			}
			finally {
				geomField.SetValue( pattern, geomData );
				driver.ResetCAM();
			}
		}

		// an open contour is compensated as a closed one is, judged by the offset result
		private static void CheckOpenAccepted( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			TestPathFactory.TestPathSet pathSet = session.RequirePathSet();
			string[] pathIDArray = { pathSet.ClosedIDList[ 0 ], pathSet.OpenIDList[ 0 ] };
			driver.ResetCAM();
			driver.SelectPaths( pathIDArray );
			GetEntry( EditActionType.PathCompensation ).Invoke( session );
			try {
				SetUserValue( GetDialog( driver ), "m_numCompensate", 0.5 );
				CaseList.Check( pathIDArray.All( szPathID => GetCraftData( szPathID ).CompensatedDistance == 0.5 ),
					"an open contour was refused" );
			}
			finally {
				foreach( string szPathID in pathIDArray ) {
					GetCraftData( szPathID ).CompensatedDistance = 0;
				}
				driver.ResetCAM();
			}
		}

		private static IEnumerable<ActionEntry> GetPathTargetEntries()
		{
			return ActionEntry.CreateCAMEntries().Where( entry => USER_CHANGE_MAP.ContainsKey( entry.ActionType ) );
		}

		private static ActionEntry GetEntry( EditActionType actionType )
		{
			return ActionEntry.CreateCAMEntries().First( entry => entry.ActionType == actionType );
		}

		private static ActionDialogBase GetDialog( MainWindowDriver driver )
		{
			ActionDialogBase dialog = Reflect.GetField<ActionDialogBase>( driver.CurrentCAMAction, "m_Dlg" );
			CaseList.Check( dialog != null && dialog.Visible, "the action shows no dialog" );
			return dialog;
		}

		private static IReadOnlyList<string> GetTargets( IEditorAction action )
		{
			return Reflect.Invoke<IReadOnlyList<string>>( action, "get_TargetIDList" );
		}

		private static Control GetControl( ActionDialogBase dialog, string szName )
		{
			return Reflect.GetField<Control>( dialog, szName );
		}

		private static decimal GetValue( ActionDialogBase dialog, string szName )
		{
			return Reflect.GetField<NumericUpDown>( dialog, szName ).Value;
		}

		// the user typing a value: the input raises its change after the debounce
		private static void SetUserValue( ActionDialogBase dialog, string szName, double dValue )
		{
			Reflect.GetField<NumericUpDown>( dialog, szName ).Value = (decimal)dValue;
			MainWindowDriver.Wait( DEBOUNCE_WAIT_MS );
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

		// the data the path target actions write, to tell whether any of it changed
		private static string Snapshot( IEnumerable<string> pathIDList )
		{
			List<string> partList = new List<string>();
			foreach( string szPathID in pathIDList ) {
				DataGettingHelper.GetPathType( szPathID, out PathType pathType );
				CraftData craftData = GetCraftData( szPathID );
				LeadData leadData = craftData.LeadData ?? new LeadData();
				TraverseData traverseData = craftData.TraverseData ?? new TraverseData();
				SpecialToolVecData specialData = craftData.SpecialToolVecData;
				partList.Add( string.Join( ",", szPathID, pathType, leadData.LeadIn.StraightLength,
					leadData.LeadIn.Angle_deg, leadData.LeadOut.ArcLength, leadData.IsChangeLeadDirection,
					craftData.OverCutLength, traverseData.TraverseMode, traverseData.LiftUpDistance,
					craftData.CompensatedDistance, craftData.NormalCompensatedDistance,
					craftData.CumulativeTrsfMatrix.TranslationPart().X(), craftData.IsPathReverse,
					specialData?.Mode, specialData?.MasterAngle_deg, specialData?.MachiningDir ) );
			}
			return string.Join( ";", partList );
		}

		private static string CacheSnapshot( IEnumerable<string> pathIDList )
		{
			List<string> partList = new List<string>();
			foreach( string szPathID in pathIDList ) {
				if( DataGettingHelper.GetContourCacheByID( szPathID, out MyCAM.PathCache.ContourCache cache ) ) {
					partList.Add( string.Join( ",", cache.TrsfCADPointList.Select( point => point.Point.X() + " "
						+ point.Point.Y() ) ) );
				}
			}
			return string.Join( ";", partList );
		}

		// counts every event the dialog raises to its action; closing is not one of them
		private static EventCounter CountEvents( ActionDialogBase dialog )
		{
			EventCounter counter = new EventCounter();
			MethodInfo increment = typeof( EventCounter ).GetMethod( nameof( EventCounter.Increment ) );
			foreach( EventInfo eventInfo in GetActionEvents( dialog ) ) {
				ParameterExpression[] parameterArray = eventInfo.EventHandlerType.GetMethod( "Invoke" )
					.GetParameters().Select( parameter => Expression.Parameter( parameter.ParameterType ) ).ToArray();
				Delegate handler = Expression.Lambda( eventInfo.EventHandlerType,
					Expression.Call( Expression.Constant( counter ), increment ), parameterArray ).Compile();
				eventInfo.AddEventHandler( dialog, handler );
			}
			return counter;
		}

		// field-like events keep their handlers in a field of the same name
		private static bool HasEventSubscriber( ActionDialogBase dialog )
		{
			foreach( EventInfo eventInfo in GetActionEvents( dialog ) ) {
				FieldInfo field = dialog.GetType().GetField( eventInfo.Name, PRIVATE_INSTANCE );
				Delegate handlerList = field?.GetValue( dialog ) as Delegate;
				bool isActionListening = handlerList != null
					&& handlerList.GetInvocationList().Any( item => item.Target is IEditorAction );
				if( isActionListening ) {
					return true;
				}
			}
			return false;
		}

		private static IEnumerable<EventInfo> GetActionEvents( ActionDialogBase dialog )
		{
			return dialog.GetType().GetEvents( BindingFlags.Instance | BindingFlags.Public
				| BindingFlags.DeclaredOnly );
		}

		private sealed class EventCounter
		{
			public int Count
			{
				get;
				private set;
			}

			public void Increment()
			{
				Count++;
			}
		}

		private sealed class UnsupportedPatternGeomData : StdPatternGeomDataBase
		{
			public override PathType PathType => PathType.Circle;

			public override IGeomData Clone()
			{
				return new UnsupportedPatternGeomData();
			}
		}

		private const BindingFlags PRIVATE_INSTANCE = BindingFlags.Instance | BindingFlags.NonPublic;

		// the radial path lies beyond the other test paths, still on the part
		private const double RADIAL_CENTER_X = 545;
		private const double RADIAL_RADIUS = 5;
		private const int RADIAL_POINT_COUNT = 16;

		// longer than the debounce of the numeric inputs
		private const int DEBOUNCE_WAIT_MS = 400;

		// one user change in each dialog
		private static readonly Dictionary<EditActionType, Action<ActionDialogBase>> USER_CHANGE_MAP =
			new Dictionary<EditActionType, Action<ActionDialogBase>>
		{
			{ EditActionType.SetLead, dialog => SetUserValue( dialog, "m_numLeadInStraightLength", 2 ) },
			{ EditActionType.OverCut, dialog => SetUserValue( dialog, "m_numOverCutLength", 2 ) },
			{ EditActionType.SetTraverse, dialog => SetUserValue( dialog, "m_numLiftUpDistance", 2 ) },
			{ EditActionType.PathCompensation, dialog => SetUserValue( dialog, "m_numCompensate", 0.5 ) },
			{ EditActionType.PathEdit, dialog => SetUserValue( dialog, "m_numX", 2 ) },
			{ EditActionType.SetPattern,
				dialog => Reflect.GetField<ComboBox>( dialog, "m_cmbPathType" ).SelectedIndex = 1 },
			{ EditActionType.FlyCut, dialog => SetUserValue( dialog, "m_numGroupWidth", 2 ) },
			{ EditActionType.SpecialToolVecEdit,
				dialog => Reflect.GetField<ComboBox>( dialog, "m_cmbMachiningDir" ).SelectedIndex = 1 }
		};
	}
}
