using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using CommonUI.Controls;
using MyCAM.Data;
using MyCAM.Editor;
using MyCAM.Editor.Dialog;
using OCC.AIS;
using OCC.gp;
using OCC.TopoDS;
using OCCTool;

namespace EditorActionCheck
{
	// Actions that pick features on the part or drive a manipulator.
	// TEST-7: they stop the shared selection and disable the tree while they run; ending restores both with the
	// selection kept.
	// TEST-2: without a dialog Esc on the canvas ends them; with a dialog Esc does not, closing or Done does; the same
	// entry keeps them, another entry ends them once; an ended action no longer gets canvas input.
	// TEST-3: an action with an explicit end writes only when its flow completes and then ends; ended halfway it
	// writes nothing and its preview is gone.
	// TEST-8: filling the dialog raises nothing to the action; a user change raises once.
	internal static class FeaturePickCases
	{
		public static void Add( CaseList caseList, TestSession session )
		{
			foreach( PickEntry entry in CreatePickEntries() ) {
				caseList.Add( "feature pick: the canvas is taken and given back: " + entry.Name,
					() => CheckCanvasTaken( session, entry ) );
				caseList.Add( "feature pick: how it ends: " + entry.Name, () => CheckEnding( session, entry ) );
			}
			caseList.Add( "edge mid point: a pick on an edge adds the point and ends",
				() => CheckEdgeMidPoint( session ) );
			caseList.Add( "two vertex mid point: ended after one pick adds nothing",
				() => CheckTwoVertexMidPointHalfway( session ) );
			caseList.Add( "wire discrete vertex: ended after an edge pick adds nothing and clears the preview",
				() => CheckWireDiscreteVertexHalfway( session ) );
			caseList.Add( "measure: filling the method raises nothing, a user change once",
				() => CheckMeasureFill( session ) );
			caseList.Add( "three point transform: ended halfway writes nothing and clears the labels",
				() => CheckThreePointHalfway( session ) );
			caseList.Add( "three point transform: Done with the machine points writes and ends",
				() => CheckThreePointComplete( session ) );
			caseList.Add( "axis transform: the move is written however the action ends",
				() => CheckAxisTransformWritten( session ) );
			caseList.Add( "axis transform: a move reset or undone writes nothing",
				() => CheckAxisTransformIdentity( session ) );
			caseList.Add( "axis transform: filling raises nothing, a user change once",
				() => CheckAxisTransformFill( session ) );
			caseList.Add( "workpiece alignment: apply writes and the action keeps running",
				() => CheckAlignmentApply( session ) );
		}

		// TEST-7
		private static void CheckCanvasTaken( TestSession session, PickEntry entry )
		{
			MainWindowDriver driver = session.Driver;
			EditorBase editor = entry.Enter( session );
			try {
				SelectObjectComponent selection = GetSharedSelection( editor );
				List<string> selectedBeforeList = selection.GetSelectedIDs();
				CaseList.Check( selectedBeforeList.Count == 1, "nothing was selected before the entry" );
				entry.Invoke( editor );
				IEditorAction action = editor.CurrentAction;
				CaseList.Check( action != null && action.ActionType == entry.ActionType,
					"the entry started " + Describe( action ) );
				CaseList.Check( action.UsesPathSelection == false, "the action uses the shared selection" );
				CaseList.Check( driver.TreeView.Enabled == false, "the tree is enabled while the action runs" );
				CaseList.Check( selection.IsRunning == false, "the shared selection runs while the action runs" );

				editor.EndCurrentAction();
				MainWindowDriver.Wait( 100 );
				CaseList.Check( editor.CurrentAction == null, "the editor is not idle after ending" );
				CaseList.Check( driver.TreeView.Enabled, "the tree was not enabled again" );
				CaseList.Check( selection.IsRunning, "the shared selection was not started again" );
				CaseList.Check( new HashSet<string>( selectedBeforeList ).SetEquals( selection.GetSelectedIDs() ),
					"the selection changed across the action" );
			}
			finally {
				entry.Leave( session );
			}
		}

		// TEST-2
		private static void CheckEnding( TestSession session, PickEntry entry )
		{
			MainWindowDriver driver = session.Driver;
			EditorBase editor = entry.Enter( session );
			try {
				entry.Invoke( editor );
				IEditorAction action = editor.CurrentAction;
				CaseList.Check( action != null && action.ActionType == entry.ActionType,
					"the entry started " + Describe( action ) );
				ActionDialogBase dialog = GetDialog( action );
				CaseList.Check( ( dialog != null ) == entry.HasDialog,
					entry.HasDialog ? "the action has no dialog" : "the action has a dialog" );

				// the same entry keeps the action and its dialog
				entry.Invoke( editor );
				CaseList.Check( editor.CurrentAction == action, "pressing the entry again replaced the action" );
				CaseList.Check( dialog == null || ( dialog.Visible && dialog.IsDisposed == false ),
					"pressing the entry again closed the dialog" );

				// Esc on the canvas ends an action without a dialog only
				driver.PressCanvasKey( Keys.Escape );
				if( entry.HasDialog == false ) {
					CaseList.Check( editor.CurrentAction == null, "Esc did not end the action" );
					CheckReleased( action );
					return;
				}
				CaseList.Check( editor.CurrentAction == action, "Esc ended an action with a dialog" );

				// Done ends it
				Reflect.GetField<ThemedButton>( dialog, "m_btnComplete" ).PerformClick();
				MainWindowDriver.Wait( 100 );
				CaseList.Check( editor.CurrentAction == null, "Done did not end the action" );
				CaseList.Check( dialog.IsDisposed, "Done left the dialog open" );
				CheckReleased( action );

				// closing the dialog ends it
				entry.Invoke( editor );
				action = editor.CurrentAction;
				dialog = GetDialog( action );
				dialog.Close();
				MainWindowDriver.Wait( 100 );
				CaseList.Check( editor.CurrentAction == null, "closing the dialog did not end the action" );
				CaseList.Check( dialog.IsDisposed, "closing left the dialog undisposed" );
			}
			finally {
				entry.Leave( session );
			}
		}

		// TEST-3: the flow completes with one pick
		private static void CheckEdgeMidPoint( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			PickEntry entry = CreatePickEntries().First( item => item.ActionType == EditActionType.AddPoint_EdgeMidPoint );
			EditorBase editor = entry.Enter( session );
			try {
				int nPartCount = driver.DataManager.PartIDList.Count;
				entry.Invoke( editor );
				ClickModelPoint( driver, EDGE_MID_POINT );
				CaseList.Check( driver.DataManager.PartIDList.Count == nPartCount + 1, "the point was not added" );
				CaseList.Check( editor.CurrentAction == null, "the completed action did not end" );
			}
			finally {
				driver.DataManager.RemovePartsByRole( PartRole.Reference );
				entry.Leave( session );
			}
		}

		// TEST-3: ended halfway, nothing is written
		private static void CheckTwoVertexMidPointHalfway( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			PickEntry entry =
				CreatePickEntries().First( item => item.ActionType == EditActionType.AddPoint_TwoVertexMidPoint );
			EditorBase editor = entry.Enter( session );
			try {
				int nPartCount = driver.DataManager.PartIDList.Count;
				entry.Invoke( editor );
				ClickModelPoint( driver, CORNER_POINT );
				CaseList.Check( editor.CurrentAction != null, "one pick ended the action" );
				driver.PressCanvasKey( Keys.Escape );
				CaseList.Check( editor.CurrentAction == null, "Esc did not end the action" );
				CaseList.Check( driver.DataManager.PartIDList.Count == nPartCount, "the halfway action added data" );
			}
			finally {
				driver.DataManager.RemovePartsByRole( PartRole.Reference );
				entry.Leave( session );
			}
		}

		// TEST-3: ended halfway, nothing is written and the preview is gone
		private static void CheckWireDiscreteVertexHalfway( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			PickEntry entry =
				CreatePickEntries().First( item => item.ActionType == EditActionType.WireDiscreteVertex );
			EditorBase editor = entry.Enter( session );
			try {
				int nPartCount = driver.DataManager.PartIDList.Count;
				entry.Invoke( editor );
				IEditorAction action = editor.CurrentAction;
				ClickModelPoint( driver, EDGE_MID_POINT );
				CaseList.Check( Reflect.GetField<object>( action, "m_DiscretePointAIS" ) != null,
					"the edge pick showed no points" );
				driver.PressCanvasKey( Keys.Escape );
				CaseList.Check( editor.CurrentAction == null, "Esc did not end the action" );
				CaseList.Check( driver.DataManager.PartIDList.Count == nPartCount, "the halfway action added data" );
				CaseList.Check( Reflect.GetField<object>( action, "m_DiscretePointAIS" ) == null,
					"the preview stayed after the end" );
			}
			finally {
				driver.DataManager.RemovePartsByRole( PartRole.Reference );
				entry.Leave( session );
			}
		}

		// TEST-8
		private static void CheckMeasureFill( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			driver.ResetCAM();
			driver.CAMEditor.StartMeasure();
			MainWindowDriver.Wait( 100 );
			IEditorAction action = driver.CurrentCAMAction;
			CaseList.Check( action is MeasureAction, "the measure action did not start" );
			MeasureDlg dialog = (MeasureDlg)GetDialog( action );
			DialogEventCounter counter = DialogEventCounter.Listen( dialog );

			dialog.SetMethod( EMeasureType.LineLength );
			MainWindowDriver.Wait( 100 );
			CaseList.Check( counter.Count == 0, "filling raised " + counter.Count + " events" );

			// a user change raises once and switches the measure
			Reflect.GetField<ComboBox>( dialog, "m_cmbMethod" ).SelectedIndex = (int)EMeasureType.CircleArcRadius;
			MainWindowDriver.Wait( 100 );
			CaseList.Check( counter.Count == 1, "a user change raised " + counter.Count + " events" );
			CaseList.Check( Reflect.GetField<EMeasureType>( action, "m_CurrentMode" ) == EMeasureType.CircleArcRadius,
				"the action did not switch the measure" );

			driver.CAMEditor.EndCurrentAction();
			MainWindowDriver.Wait( 100 );
			CaseList.Check( DialogEventCounter.HasActionSubscriber( dialog ) == false,
				"the dialog still has subscribers" );
		}

		// TEST-3: ended halfway, nothing is written and the labels are gone
		private static void CheckThreePointHalfway( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			PickEntry entry = GetEntry( EditActionType.ThreePtTransform );
			EditorBase editor = entry.Enter( session );
			try {
				PartObject part = GetPart( session );
				TopoDS_Shape shapeBefore = part.Shape;
				entry.Invoke( editor );
				IEditorAction action = editor.CurrentAction;
				ClickModelPoint( driver, CORNER_POINT );
				AIS_TextLabel label = Reflect.GetField<AIS_TextLabel>( action, "m_LabelO" );
				CaseList.Check( driver.Viewer.GetAISContext().IsDisplayed( label ), "the first pick showed no label" );
				driver.PressCanvasKey( Keys.Escape );
				CaseList.Check( editor.CurrentAction == null, "Esc did not end the action" );
				CaseList.Check( ReferenceEquals( part.Shape, shapeBefore ), "the halfway action moved the part" );
				CaseList.Check( driver.Viewer.GetAISContext().IsDisplayed( label ) == false,
					"the label stayed after the end" );
			}
			finally {
				entry.Leave( session );
			}
		}

		// TEST-3: the flow completes with Done; the machine points equal the picked ones, so nothing moves
		private static void CheckThreePointComplete( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			PickEntry entry = GetEntry( EditActionType.ThreePtTransform );
			EditorBase editor = entry.Enter( session );
			try {
				PartObject part = GetPart( session );
				TopoDS_Shape shapeBefore = part.Shape;
				entry.Invoke( editor );
				IEditorAction action = editor.CurrentAction;
				gp_Pnt[] pointArray = { CORNER_POINT, FAR_CORNER_POINT, SIDE_CORNER_POINT };
				foreach( gp_Pnt point in pointArray ) {
					ClickModelPoint( driver, point );
				}
				ActionDialogBase dialog = GetDialog( action );
				CaseList.Check( dialog != null, "three picks showed no dialog" );

				// a pick while the machine points are entered is ignored
				ClickModelPoint( driver, CORNER_POINT );
				CaseList.Check( GetDialog( action ) == dialog, "a pick replaced the dialog" );
				CaseList.Check( ReferenceEquals( part.Shape, shapeBefore ), "the part moved before Done" );

				for( int i = 0; i < pointArray.Length; i++ ) {
					string szSuffix = ( i + 1 ).ToString();
					Reflect.GetField<NumericUpDown>( dialog, "m_numMachineX" + szSuffix ).Value =
						(decimal)pointArray[ i ].X();
					Reflect.GetField<NumericUpDown>( dialog, "m_numMachineY" + szSuffix ).Value =
						(decimal)pointArray[ i ].Y();
					Reflect.GetField<NumericUpDown>( dialog, "m_numMachineZ" + szSuffix ).Value =
						(decimal)pointArray[ i ].Z();
				}
				Reflect.GetField<ThemedButton>( dialog, "m_btnComplete" ).PerformClick();
				MainWindowDriver.Wait( 100 );
				CaseList.Check( ReferenceEquals( part.Shape, shapeBefore ) == false, "Done did not write the data" );
				CaseList.Check( editor.CurrentAction == null, "Done did not end the action" );
				CaseList.Check( dialog.IsDisposed, "Done left the dialog open" );
			}
			finally {
				entry.Leave( session );
			}
		}

		// TEST-3: the previewed move is written by closing and by another entry
		private static void CheckAxisTransformWritten( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			PickEntry entry = GetEntry( EditActionType.AxisTransform );
			EditorBase editor = entry.Enter( session );
			try {
				PartObject part = GetPart( session );
				double dXmin = new BoundingBox( part.Shape ).Xmin;

				// a move previews only until the action ends
				entry.Invoke( editor );
				ActionDialogBase dialog = GetDialog( editor.CurrentAction );
				Reflect.GetField<NumericUpDown>( dialog, "m_numX" ).Value = (decimal)MOVE_DISTANCE;
				MainWindowDriver.Wait( 100 );
				CaseList.Check( new BoundingBox( part.Shape ).Xmin == dXmin, "the move was written while previewed" );
				dialog.Close();
				MainWindowDriver.Wait( 100 );
				CaseList.Check( editor.CurrentAction == null, "closing did not end the action" );
				CaseList.Check( IsNear( new BoundingBox( part.Shape ).Xmin, dXmin + MOVE_DISTANCE ),
					"closing did not write the move" );

				// another entry ends it with the move written, which also puts the part back
				entry.Invoke( editor );
				dialog = GetDialog( editor.CurrentAction );
				Reflect.GetField<NumericUpDown>( dialog, "m_numX" ).Value = -(decimal)MOVE_DISTANCE;
				MainWindowDriver.Wait( 100 );
				GetEntry( EditActionType.AddLine ).Invoke( editor );
				CaseList.Check( editor.CurrentAction is AddLineAction, "the other entry did not start" );
				CaseList.Check( IsNear( new BoundingBox( part.Shape ).Xmin, dXmin ),
					"another entry did not write the move" );
			}
			finally {
				entry.Leave( session );
			}
		}

		// TEST-3: nothing is written when the accumulated move is the identity
		private static void CheckAxisTransformIdentity( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			PickEntry entry = GetEntry( EditActionType.AxisTransform );
			EditorBase editor = entry.Enter( session );
			try {
				PartObject part = GetPart( session );
				TopoDS_Shape shapeBefore = part.Shape;

				// moved and rotated, then reset
				entry.Invoke( editor );
				ActionDialogBase dialog = GetDialog( editor.CurrentAction );
				Reflect.GetField<NumericUpDown>( dialog, "m_numX" ).Value = (decimal)MOVE_DISTANCE;
				Reflect.GetField<NumericUpDown>( dialog, "m_numRz" ).Value = 30;
				Reflect.GetField<ThemedButton>( dialog, "m_btnReset" ).PerformClick();
				CaseList.Check( Reflect.GetField<NumericUpDown>( dialog, "m_numX" ).Value == 0,
					"reset did not clear the dialog" );
				editor.EndCurrentAction();
				MainWindowDriver.Wait( 100 );
				CaseList.Check( ReferenceEquals( part.Shape, shapeBefore ), "a reset move was written" );

				// moved and moved back
				entry.Invoke( editor );
				dialog = GetDialog( editor.CurrentAction );
				NumericUpDown moveX = Reflect.GetField<NumericUpDown>( dialog, "m_numX" );
				moveX.Value = (decimal)MOVE_DISTANCE;
				moveX.Value = 0;
				editor.EndCurrentAction();
				MainWindowDriver.Wait( 100 );
				CaseList.Check( ReferenceEquals( part.Shape, shapeBefore ), "a move undone was written" );
			}
			finally {
				entry.Leave( session );
			}
		}

		// TEST-8: the manipulator results and reset fill the dialog without events
		private static void CheckAxisTransformFill( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			PickEntry entry = GetEntry( EditActionType.AxisTransform );
			EditorBase editor = entry.Enter( session );
			try {
				PartObject part = GetPart( session );
				TopoDS_Shape shapeBefore = part.Shape;
				entry.Invoke( editor );
				AxisTransformDlg dialog = (AxisTransformDlg)GetDialog( editor.CurrentAction );
				DialogEventCounter counter = DialogEventCounter.Listen( dialog );
				dialog.UpdateDisplacementFromManipulator( MOVE_DISTANCE, 0, 0 );
				dialog.UpdateRotationFromManipulator( 0, 0, 30 );
				dialog.ResetAllValues();
				MainWindowDriver.Wait( DEBOUNCE_WAIT_MS );
				CaseList.Check( counter.Count == 0, "filling raised " + counter.Count + " events" );

				// a user change raises once; undone so nothing is written
				NumericUpDown moveY = Reflect.GetField<NumericUpDown>( dialog, "m_numY" );
				moveY.Value = 1;
				MainWindowDriver.Wait( DEBOUNCE_WAIT_MS );
				CaseList.Check( counter.Count == 1, "a user change raised " + counter.Count + " events" );
				moveY.Value = 0;
				editor.EndCurrentAction();
				MainWindowDriver.Wait( 100 );
				CaseList.Check( DialogEventCounter.HasActionSubscriber( dialog ) == false,
					"the dialog still has subscribers" );
				CaseList.Check( ReferenceEquals( part.Shape, shapeBefore ), "the undone move was written" );
			}
			finally {
				entry.Leave( session );
			}
		}

		// TEST-3: apply moves the data at once and the action keeps running
		private static void CheckAlignmentApply( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			PickEntry entry = GetEntry( EditActionType.ManualTransform );
			EditorBase editor = entry.Enter( session );
			PartObject part = GetPart( session );
			BoundingBox boxBefore = new BoundingBox( part.Shape );
			try {
				entry.Invoke( editor );
				IEditorAction action = editor.CurrentAction;
				ActionDialogBase dialog = GetDialog( action );

				// point alignment moves the picked corner to the origin
				ClickModelPoint( driver, CORNER_POINT );
				ThemedButton applyButton = Reflect.GetField<ThemedButton>( dialog, "m_btnApply" );
				CaseList.Check( applyButton.Enabled, "picking the corner did not enable apply" );
				applyButton.PerformClick();
				MainWindowDriver.Wait( 100 );
				BoundingBox boxAfter = new BoundingBox( part.Shape );
				CaseList.Check( IsNear( boxAfter.Xmin, 0 ) && IsNear( boxAfter.Ymin, 0 ),
					"apply did not move the corner to the origin" );
				CaseList.Check( editor.CurrentAction == action && dialog.IsDisposed == false,
					"apply ended the action" );
			}
			finally {
				entry.Leave( session );

				// put the part and the paths back where the other cases expect them
				BoundingBox boxNow = new BoundingBox( part.Shape );
				gp_Trsf back = new gp_Trsf();
				back.SetTranslation( new gp_Vec( boxBefore.Xmin - boxNow.Xmin, boxBefore.Ymin - boxNow.Ymin,
					boxBefore.Zmin - boxNow.Zmin ) );
				new TransformHelper( driver.Viewer, driver.DataManager, driver.ViewManager, back ).TransformData();
			}
		}

		private static PickEntry GetEntry( EditActionType actionType )
		{
			return CreatePickEntries().First( item => item.ActionType == actionType );
		}

		private static PartObject GetPart( TestSession session )
		{
			DataGettingHelper.GetShapeObject( session.RequirePathSet().PartID, out IShapeObject shapeObject );
			CaseList.Check( shapeObject is PartObject, "the test part is missing" );
			return (PartObject)shapeObject;
		}

		private static bool IsNear( double dValue, double dExpected )
		{
			return Math.Abs( dValue - dExpected ) < 1e-6;
		}

		// the ended action no longer gets canvas input
		private static void CheckReleased( IEditorAction action )
		{
			ViewerInputHook hook = Reflect.GetField<ViewerInputHook>( action, "m_InputHook" );
			CaseList.Check( hook.IsAttached == false, "the ended action still gets canvas input" );
		}

		// show the whole part and click a model point on it
		private static void ClickModelPoint( MainWindowDriver driver, gp_Pnt point )
		{
			driver.Viewer.ZoomAllView();
			MainWindowDriver.Wait( 100 );
			driver.ClickCanvas( driver.ToCanvas( point.X(), point.Y(), point.Z() ) );
		}

		private static ActionDialogBase GetDialog( IEditorAction action )
		{
			return Reflect.GetField<ActionDialogBase>( action, "m_Dialog" );
		}

		private static SelectObjectComponent GetSharedSelection( EditorBase editor )
		{
			return Reflect.GetField<SelectObjectComponent>( editor, "m_SelectionComponent" );
		}

		private static string Describe( IEditorAction action )
		{
			return action == null ? "no action" : action.GetType().Name;
		}

		private static List<PickEntry> CreatePickEntries()
		{
			return new List<PickEntry>
			{
				PickEntry.CAD( "circle arc center", EditActionType.AddPoint_CircArcCenter, false,
					editor => editor.AddPoint( AddPointType.CircArcCenter ) ),
				PickEntry.CAD( "edge mid point", EditActionType.AddPoint_EdgeMidPoint, false,
					editor => editor.AddPoint( AddPointType.EdgeMidPoint ) ),
				PickEntry.CAD( "two vertex mid point", EditActionType.AddPoint_TwoVertexMidPoint, false,
					editor => editor.AddPoint( AddPointType.TwoVertexMidPoint ) ),
				PickEntry.CAD( "line between two points", EditActionType.AddLine, false,
					editor => editor.AddLine( AddLineType.TwoVertexConnectLine ) ),
				PickEntry.CAD( "wire discrete vertex", EditActionType.WireDiscreteVertex, false,
					editor => editor.StartWireDiscreteVertex() ),
				PickEntry.CAD( "three point transform", EditActionType.ThreePtTransform, false,
					editor => editor.ThreePointTransform() ),
				PickEntry.CAD( "axis transform", EditActionType.AxisTransform, true,
					editor => editor.StartAxisTransform() ),
				PickEntry.CAD( "workpiece alignment", EditActionType.ManualTransform, true,
					editor => editor.StartManualTransform() ),
				PickEntry.CAD( "measure on the CAD page", EditActionType.Measure, true,
					editor => editor.StartMeasure() ),
				PickEntry.CAM( "measure on the CAM page", EditActionType.Measure, true,
					editor => editor.StartMeasure() )
			};
		}

		// the top front edge of the test part and one of its corners
		private static readonly gp_Pnt EDGE_MID_POINT = new gp_Pnt( 280, -20, -5 );
		private static readonly gp_Pnt CORNER_POINT = new gp_Pnt( -20, -20, -5 );
		private static readonly gp_Pnt FAR_CORNER_POINT = new gp_Pnt( 580, -20, -5 );
		private static readonly gp_Pnt SIDE_CORNER_POINT = new gp_Pnt( -20, 30, -5 );

		private const double MOVE_DISTANCE = 10;

		// longer than the numeric inputs' debounce
		private const int DEBOUNCE_WAIT_MS = 400;

		// An entry of a feature pick action on the CAD or the CAM page.
		private sealed class PickEntry
		{
			private PickEntry( string szName, EditActionType actionType, bool hasDialog, bool isCAD,
				Action<EditorBase> invoke )
			{
				Name = szName;
				ActionType = actionType;
				HasDialog = hasDialog;
				m_IsCAD = isCAD;
				m_Invoke = invoke;
			}

			public static PickEntry CAD( string szName, EditActionType actionType, bool hasDialog,
				Action<CADEditor> invoke )
			{
				return new PickEntry( szName, actionType, hasDialog, true, editor => invoke( (CADEditor)editor ) );
			}

			public static PickEntry CAM( string szName, EditActionType actionType, bool hasDialog,
				Action<CAMEditor> invoke )
			{
				return new PickEntry( szName, actionType, hasDialog, false, editor => invoke( (CAMEditor)editor ) );
			}

			public string Name
			{
				get;
			}

			public EditActionType ActionType
			{
				get;
			}

			public bool HasDialog
			{
				get;
			}

			/// <summary>
			/// Show the page of the entry with one object selected; returns the page's editor.
			/// </summary>
			public EditorBase Enter( TestSession session )
			{
				MainWindowDriver driver = session.Driver;
				TestPathFactory.TestPathSet pathSet = session.RequirePathSet();
				driver.ResetCAM();
				if( m_IsCAD == false ) {
					driver.SelectPaths( pathSet.ClosedIDList[ 0 ] );
					return driver.CAMEditor;
				}
				driver.Click( "m_tsmiCAD" );
				driver.TreeView.SelectNode( driver.GetTreeNode( pathSet.PartID ) );
				MainWindowDriver.Wait( 100 );
				return driver.CADEditor;
			}

			public void Invoke( EditorBase editor )
			{
				m_Invoke( editor );
				MainWindowDriver.Wait( 100 );
			}

			/// <summary>
			/// End the action and go back to the CAM page.
			/// </summary>
			public void Leave( TestSession session )
			{
				MainWindowDriver driver = session.Driver;
				if( m_IsCAD ) {
					driver.CADEditor.EndCurrentAction();
					driver.TreeView.ClearSelection();
					driver.Click( "m_tsmiCAM" );
				}
				driver.ResetCAM();
			}

			private readonly bool m_IsCAD;
			private readonly Action<EditorBase> m_Invoke;
		}
	}
}
