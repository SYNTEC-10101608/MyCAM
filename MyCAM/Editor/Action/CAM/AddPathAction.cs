using System.Collections.Generic;
using System.Windows.Forms;
using MyCAM.App;
using MyCAM.Data;
using MyCAM.Editor.Dialog;
using MyCAM.Helper;
using OCC.gp;
using OCC.TopoDS;
using OCCTool;
using OCCViewer;

namespace MyCAM.Editor
{
	/// <summary>
	/// Adds paths found on the workpiece, automatically or from picked faces and wires; the paths are added only when
	/// the flow completes, which ends the action.
	/// </summary>
	internal class AddPathAction : FeaturePickActionBase
	{
		public AddPathAction( EditorContext context )
			: base( context )
		{
			m_TreeView = context.TreeView;
			m_LanguageManager = new LanguageManager.LanguageManager( "AddPathAction" );
		}

		public override EditActionType ActionType
		{
			get
			{
				return EditActionType.AddPath;
			}
		}

		public override void Start()
		{
			base.Start();

			m_AddPathDlg = new AddPathDlg();
			m_AddPathDlg.AutoFindPathRequested += OnAutoFindPathRequested;
			m_AddPathDlg.SelectFaceStarted += OnStartSelectFace;
			m_AddPathDlg.SelectFaceFrozen += OnFreezeSelectFace;
			m_AddPathDlg.AutoFromFaceRequested += OnAutoFromFaceRequested;
			m_AddPathDlg.WireSelectRequested += OnWireSelectRequested;
			m_AddPathDlg.WireConfirmRequested += OnWireConfirmRequested;
			m_AddPathDlg.D1ThresholdChanged += OnD1ThresholdChanged;
			OpenDialog( m_AddPathDlg );
		}

		protected override void OnEnd()
		{
			// ended halfway, the picked faces and wires are dropped without adding paths
			EndManualSubAction();
			m_AddPathDlg.AutoFindPathRequested -= OnAutoFindPathRequested;
			m_AddPathDlg.SelectFaceStarted -= OnStartSelectFace;
			m_AddPathDlg.SelectFaceFrozen -= OnFreezeSelectFace;
			m_AddPathDlg.AutoFromFaceRequested -= OnAutoFromFaceRequested;
			m_AddPathDlg.WireSelectRequested -= OnWireSelectRequested;
			m_AddPathDlg.WireConfirmRequested -= OnWireConfirmRequested;
			m_AddPathDlg.D1ThresholdChanged -= OnD1ThresholdChanged;
			base.OnEnd();
		}

		// Hat/Tube confirmed: run the corresponding auto path generation.
		void OnAutoFindPathRequested( EAddPathMode mode )
		{
			switch( mode ) {
				case EAddPathMode.Hat:
					AutoFindHatPath();
					break;
				case EAddPathMode.Tube:
					AutoFindTubePath();
					break;
				default:
					return;
			}
			End();
		}

		void OnStartSelectFace()
		{
			EndManualSubAction();
			m_SelectFaceAction = new SelectFaceComponent( m_DataManager, m_Viewer, m_TreeView, m_ViewManager,
				m_AddPathDlg.CurrentD1ThresholdDegrees );
			m_SelectFaceAction.SelectionChanged += OnFaceSelectionChanged;
			m_SelectFaceAction.Start();
		}

		void OnFaceSelectionChanged()
		{
			m_AddPathDlg.SetFaceSelected( m_SelectFaceAction?.HasSelection == true );
		}

		void OnD1ThresholdChanged( double d1ThresholdDegrees )
		{
			m_SelectFaceAction?.SetD1ThresholdDegrees( d1ThresholdDegrees );
		}

		void OnFreezeSelectFace()
		{
			if( m_SelectFaceAction != null ) {
				m_SelectedFaceGroupList = m_SelectFaceAction.GetResult();
				m_SelectFaceAction.Freeze();
			}
		}

		void OnAutoFromFaceRequested()
		{
			if( m_SelectFaceAction == null || m_SelectedFaceGroupList == null || m_SelectedFaceGroupList.Count == 0 ) {
				m_AddPathDlg.ShowError( m_LanguageManager.TryGetString( "PleaseSelectFace", PLEASE_SELECT_FACE ) );
				return;
			}

			FindWireOnOuterShellHelper.WireFindingResult result =
				FindWireOnOuterShellHelper.ExtractFreeBoundariesFromFaceGroups( m_SelectedFaceGroupList );
			if( !result.IsSuccess ) {
				m_AddPathDlg.ShowError( FindWireOnOuterShellHelper.GetWireFindingErrorMessage( result.Error ) );
				return;
			}

			m_SelectFaceAction.End();
			m_SelectFaceAction = null;
			m_SelectedFaceGroupList = null;
			AddPathToDataManager( result.Wires, result.EdgeFaceMap );
			End();
		}

		void OnWireSelectRequested()
		{
			if( m_SelectedFaceGroupList == null || m_SelectedFaceGroupList.Count == 0 ) {
				m_AddPathDlg.ShowError( m_LanguageManager.TryGetString( "PleaseSelectFace", PLEASE_SELECT_FACE ) );
				return;
			}

			if( m_SelectFaceAction != null ) {
				m_SelectFaceAction.End();
				m_SelectFaceAction = null;
			}

			m_SelectWireAction = new SelectWireComponent( m_DataManager, m_Viewer, m_TreeView, m_ViewManager,
				m_SelectedFaceGroupList );
			m_SelectWireAction.SelectionChanged += OnWireSelectionChanged;
			m_SelectWireAction.Start();
			m_AddPathDlg.ShowSelectWireStep();
		}

		void OnWireSelectionChanged()
		{
			m_AddPathDlg.SetWireSelected( m_SelectWireAction?.HasSelection == true );
		}

		void OnWireConfirmRequested()
		{
			if( m_SelectWireAction == null ) {
				m_AddPathDlg.ShowError( m_LanguageManager.TryGetString( "PleaseSelectFace", PLEASE_SELECT_FACE ) );
				return;
			}
			string errorMessage = m_SelectWireAction.SelectDone(
				m_AddPathDlg.AdvancedParams.MaxChordError, m_AddPathDlg.AdvancedParams.MaxLineLength,
				m_AddPathDlg.AdvancedParams.DiscreteMethod );
			if( string.IsNullOrEmpty( errorMessage ) == false ) {
				m_AddPathDlg.ShowError( errorMessage );
				return;
			}
			m_SelectWireAction = null;
			m_SelectedFaceGroupList = null;
			End();
		}

		void EndManualSubAction()
		{
			if( m_SelectFaceAction != null ) {
				m_SelectFaceAction.End();
				m_SelectFaceAction = null;
			}
			if( m_SelectWireAction != null ) {
				m_SelectWireAction.End();
				m_SelectWireAction = null;
			}
			m_SelectedFaceGroupList = null;
		}

		// the geometry align axis the workpiece is placed along, follows the machine tube direction
		EAlignAxis GetTargetAlignAxis()
		{
			if( DataGettingHelper.GetMachineData( out FiveAxisMachineData machineData ) ) {
				return RotaryAxisHelper.ConvertToAlignAxis( machineData.TubeDir );
			}
			return EAlignAxis.Z;
		}

		// Auto find top face along the target axis, then process D1 continuous faces and free boundaries
		void AutoFindHatPath()
		{
			BoundingBox bbox = GetVisibleWorkpieceBBox();
			if( bbox == null ) {
				return;
			}

			gp_Pnt bboxCenter = new gp_Pnt( bbox.XCenter, bbox.YCenter, bbox.ZCenter );
			List<gp_Ax1> alienatedStrategies = GeometryTool.BuildRayAxesFromBBox( ShapeTool.GetAxisDir( GetTargetAlignAxis() ), bbox );
			AutoFindOutermostFaceAndAddPath( alienatedStrategies, bboxCenter );
		}

		// Auto find outermost face along the radial axes of the target axis, then process D1 continuous faces and free boundaries
		void AutoFindTubePath()
		{
			BoundingBox bbox = GetVisibleWorkpieceBBox();
			if( bbox == null ) {
				return;
			}

			bool isGetSuccess = FindWireOnOuterShellHelper.TubeStrategies( bbox, GetTargetAlignAxis(), out gp_Pnt bboxCenter, out List<gp_Ax1> stretchedStrategies );
			if( isGetSuccess == false ) {
				return;
			}
			AutoFindOutermostFaceAndAddPath( stretchedStrategies, bboxCenter );
		}

		// Shared: auto find outermost face by ray strategies, then find D1 faces and add free boundary paths
		void AutoFindOutermostFaceAndAddPath( List<gp_Ax1> strategies, gp_Pnt referenceCenter )
		{
			List<TopoDS_Shape> partShapes = GetVisiblePartShapes();
			if( partShapes.Count == 0 ) {
				return;
			}

			// D1Threshold in the UI is entered in degrees; GeometryTool.IsD1Cont expects radians.
			double d1ToleranceRad = m_AddPathDlg.CurrentD1ThresholdDegrees * System.Math.PI / 180.0;
			FindWireOnOuterShellHelper.WireFindingResult result =
				FindWireOnOuterShellHelper.FindWiresOnOuterShell( partShapes, strategies, referenceCenter, d1ToleranceRad );

			if( !result.IsSuccess ) {
				string errorMessage = FindWireOnOuterShellHelper.GetWireFindingErrorMessage( result.Error );
				MyApp.Logger.ShowOnLogPanel( errorMessage, MyApp.NoticeType.Hint );
				return;
			}

			AddPathToDataManager( result.Wires, result.EdgeFaceMap );
		}

		// Shared helper to commit wires to DataManager using current advanced params
		void AddPathToDataManager( List<TopoDS_Wire> wires, OCC.TopTools.TopTools_IndexedDataMapOfShapeListOfShape edgeFaceMap )
		{
			m_DataManager.AddPath( wires, edgeFaceMap,
				m_AddPathDlg.AdvancedParams.MaxChordError, m_AddPathDlg.AdvancedParams.MaxLineLength,
				m_AddPathDlg.AdvancedParams.DiscreteMethod );
		}

		// get visible part shapes for path generation
		List<TopoDS_Shape> GetVisiblePartShapes()
		{
			List<TopoDS_Shape> shapeList = new List<TopoDS_Shape>();
			foreach( string partID in m_DataManager.PartIDList ) {
				if( !m_ViewManager.ViewObjectMap.ContainsKey( partID ) ) {
					continue;
				}
				if( m_ViewManager.ViewObjectMap[ partID ].Visible == false ) {
					continue;
				}
				if( DataGettingHelper.GetShapeObject( partID, out IShapeObject shapeObject ) == false ) {
					continue;
				}
				shapeList.Add( shapeObject.Shape );
			}
			return shapeList;
		}

		BoundingBox GetVisibleWorkpieceBBox()
		{
			List<TopoDS_Shape> shapeList = GetVisiblePartShapes();
			if( shapeList.Count == 0 ) {
				return null;
			}
			TopoDS_Shape compound = ShapeTool.MakeCompound( shapeList );
			return new BoundingBox( compound );
		}

		readonly TreeView m_TreeView;
		readonly LanguageManager.LanguageManager m_LanguageManager;

		AddPathDlg m_AddPathDlg;
		SelectFaceComponent m_SelectFaceAction;
		SelectWireComponent m_SelectWireAction;
		List<TopoDS_Shape> m_SelectedFaceGroupList;

		const string PLEASE_SELECT_FACE = "[操作提醒]請先選擇面";
	}
}
