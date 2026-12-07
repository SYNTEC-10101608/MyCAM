using System.Collections.Generic;
using System.Linq;
using MyCAM.App;
using MyCAM.Data;
using MyCAM.Editor.Renderer;
using MyCAM.Helper;
using MyCAM.PathCache;
using OCCViewer;

namespace MyCAM.Editor
{
	internal class TraverseAction : PathTargetActionBase
	{
		public TraverseAction( EditorContext context )
			: base( context )
		{
			m_Viewer = context.Viewer;
			m_CalculationInfo = TraverseHelper.BuildTraverseCalculationInfo( m_DataManager );
		}


		void InitializeSafeRadial( TraverseData traverseData )
		{
			bool initializeCylinder = traverseData.SafeCylinderRadius <= GEOMETRY_TOLERANCE;
			bool initializeSphere = traverseData.SafeSphereRadius <= GEOMETRY_TOLERANCE;
			if( !initializeCylinder && !initializeSphere ) {
				return;
			}

			List<IShapeObject> workpieceShapes = new List<IShapeObject>();
			foreach( string partID in m_DataManager.PartIDList ) {
				if( !DataGettingHelper.GetShapeObject( partID, out IShapeObject shapeObject ) ||
					( shapeObject as PartObject )?.Role != PartRole.Workpiece ) {
					continue;
				}
				workpieceShapes.Add( shapeObject );
			}

			if( workpieceShapes.Count == 0 ) {
				return;
			}

			if( initializeCylinder ) {
				traverseData.SafeCylinderRadius = TraverseHelper.GetBoundingMaxValue( workpieceShapes, m_CalculationInfo.SafeBoundaryAxes, false );
			}
			if( initializeSphere ) {
				traverseData.SafeSphereRadius = TraverseHelper.GetBoundingMaxValue( workpieceShapes, m_CalculationInfo.SafeBoundaryAxes, true );
			}
		}


		public override EditActionType ActionType
		{
			get
			{
				return EditActionType.SetTraverse;
			}
		}

		protected override void OnStart()
		{
			m_Dlg = new TraverseDlg();
			m_Dlg.ParamChanged += OnParamChanged;
			OpenDialog( m_Dlg );
		}

		protected override void OnTargetsChanged( IReadOnlyList<string> targetIDList )
		{
			TraverseData shownData = GetRepresentativeTraverse( targetIDList.Select( GetTraverseData ).ToList() );
			m_Dlg.SetParam( shownData );
			ShowSafeBoundary( shownData );
		}

		// the dialog shows the values of no target, without a safe boundary to preview
		protected override void OnTargetsCleared()
		{
			m_Dlg.SetParam( GetRepresentativeTraverse( new List<TraverseData>() ) );
			RemoveSafeBoundaryVisualization();
			m_Viewer.UpdateView();
		}

		protected override void OnEnd()
		{
			if( m_Dlg != null ) {
				m_Dlg.ParamChanged -= OnParamChanged;
			}
			RemoveSafeBoundaryVisualization();
			m_Viewer.UpdateView();
			base.OnEnd();
		}

		// the whole parameter set shown overwrites every target
		void OnParamChanged( TraverseData data )
		{
			foreach( string szPathID in TargetIDList ) {
				if( DataGettingHelper.GetCraftDataByID( szPathID, out CraftData craftData ) ) {
					craftData.TraverseData = data.Clone();
				}
			}
			ShowSafeBoundary( data );
			RaisePathDataChanged( TargetIDList );
		}

		void ShowSafeBoundary( TraverseData data )
		{
			RemoveSafeBoundaryVisualization();
			if( data.TraverseMode != TraverseData.TraverseType.FrogLeap ) {
				DrawSafeBoundaryVisualization( data );
			}
			m_Viewer.UpdateView();
		}

		// a path without traverse shows the defaults, with the safe radii taken from the workpiece
		TraverseData GetTraverseData( string szPathID )
		{
			TraverseData data = null;
			if( DataGettingHelper.GetCraftDataByID( szPathID, out CraftData craftData ) ) {
				data = craftData.TraverseData?.Clone();
			}
			if( data == null ) {
				data = new TraverseData();
			}
			InitializeSafeRadial( data );
			return data;
		}

		// each field shows the value the targets agree on, otherwise its default
		TraverseData GetRepresentativeTraverse( List<TraverseData> dataList )
		{
			TraverseData defaultData = new TraverseData();
			InitializeSafeRadial( defaultData );
			return new TraverseData(
				GetRepresentative( dataList.Select( data => data.LiftUpDistance ), defaultData.LiftUpDistance ),
				GetRepresentative( dataList.Select( data => data.CutDownDistance ), defaultData.CutDownDistance ),
				GetRepresentative( dataList.Select( data => data.FollowSafeDistance ), defaultData.FollowSafeDistance ),
				GetRepresentative( dataList.Select( data => data.TraverseMode ), defaultData.TraverseMode ),
				GetRepresentative( dataList.Select( data => data.FrogLeapDistance ), defaultData.FrogLeapDistance ),
				GetRepresentative( dataList.Select( data => data.SafePlaneDistance ), defaultData.SafePlaneDistance ),
				GetRepresentative( dataList.Select( data => data.SafeCylinderRadius ), defaultData.SafeCylinderRadius ),
				GetRepresentative( dataList.Select( data => data.SafeSphereRadius ), defaultData.SafeSphereRadius ) );
		}

		void RemoveSafeBoundaryVisualization()
		{
			m_ShapeRenderer?.Remove();
			m_ShapeRenderer = null;
		}

		void DrawSafeBoundaryVisualization( TraverseData data )
		{
			if( !CollectTraverseResults( data, m_CalculationInfo, out List<TraversePathResult> results ) ) {
				MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "CannotBuildTraverse", CANNOT_BUILD_TRAVERSE ), MyApp.NoticeType.Warning );
				return;
			}

			if( results == null || results.Count == 0 ) {
				return;
			}

			switch( data.TraverseMode ) {
				case TraverseData.TraverseType.SafePlane:
					if( !TraverseHelper.TryGetPlanePreviewBounds( results, out double minX, out double maxX, out double minY, out double maxY ) ) {
						MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "CannotBuildTraverse", CANNOT_BUILD_TRAVERSE ), MyApp.NoticeType.Warning );
					}
					PlaneShape3DRenderer plane = new PlaneShape3DRenderer( m_Viewer, m_DataManager );

					if( !plane.SetGeometry( data.SafePlaneDistance, minX, maxX, minY, maxY ) ) {
						MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "CannotBuildTraverse", CANNOT_BUILD_TRAVERSE ), MyApp.NoticeType.Warning );
					}
					m_ShapeRenderer = plane;

					break;

				case TraverseData.TraverseType.SafeCylinder:
				case TraverseData.TraverseType.SafeSphere:
					bool isSphere = data.TraverseMode == TraverseData.TraverseType.SafeSphere;
					double radius = isSphere ? data.SafeSphereRadius : data.SafeCylinderRadius;

					if( !TraverseHelper.TryGetRadialPreviewBounds( results, m_CalculationInfo.SafeBoundaryAxes, radius, isSphere,
						out double minU, out double maxU, out double minV, out double maxV ) ) {
						MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "CannotBuildTraverse", CANNOT_BUILD_TRAVERSE ), MyApp.NoticeType.Warning );
					}
					RadialShape3DRenderer radial = new RadialShape3DRenderer( m_Viewer, m_DataManager, isSphere );

					if( !radial.SetGeometry( m_CalculationInfo.SafeBoundaryAxes, radius, minU, maxU, minV, maxV ) ) {
						MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "CannotBuildTraverse", CANNOT_BUILD_TRAVERSE ), MyApp.NoticeType.Warning );
					}
					m_ShapeRenderer = radial;

					break;
			}
			m_ShapeRenderer.Show();
		}

		bool CollectTraverseResults( TraverseData data, TraverseCalculationInfo calculationData, out List<TraversePathResult> traverseResults )
		{
			traverseResults = new List<TraversePathResult>();

			List<string> processIDs = m_DataManager.GetProcessPathIDList( m_DataManager.PathIDList );
			HashSet<string> targetIDs = new HashSet<string>( TargetIDList );

			for( int i = 1; i < processIDs.Count; ++i ) {
				string currentPathID = processIDs[ i ];
				if( !targetIDs.Contains( currentPathID ) ) {
					continue;
				}

				string previousPathID = processIDs[ i - 1 ];
				if( !TraverseHelper.TryCalculateTraversePoints( CacheHelper.GetProcessEndPoint( previousPathID ),
					CacheHelper.GetProcessStartPoint( currentPathID ), data, calculationData, out TraversePathResult result ) ) {
					return false;
				}

				traverseResults.Add( result );
			}

			return true;
		}

		const double GEOMETRY_TOLERANCE = 1e-6;

		readonly Viewer m_Viewer;
		readonly TraverseCalculationInfo m_CalculationInfo;
		Shape3DRendererBase m_ShapeRenderer;
		TraverseDlg m_Dlg;

		readonly LanguageManager.LanguageManager m_LanguageManager = new LanguageManager.LanguageManager( "TraverseAction" );
		const string CANNOT_BUILD_TRAVERSE = "無法產生空移";
	}
}
