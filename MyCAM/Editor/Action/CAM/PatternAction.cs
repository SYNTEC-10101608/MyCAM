using System.Collections.Generic;
using System.Linq;
using MyCAM.Data;
using MyCAM.Editor.Dialog;
using MyCAM.Helper;
using MyCAM.PathCache;
using OCC.AIS;
using OCC.gp;
using OCCViewer;

namespace MyCAM.Editor
{
	internal class PatternAction : PathTargetActionBase
	{
		public PatternAction( EditorContext context )
			: base( context )
		{
			m_Viewer = context.Viewer;
		}

		public override EditActionType ActionType
		{
			get
			{
				return EditActionType.SetPattern;
			}
		}

		protected override void OnStart()
		{
			m_Dlg = new PatternSettingDlg();
			m_Dlg.ParamChanged += OnParamChanged;
			m_Dlg.AutoRecognizeRequested += OnAutoRecognize;
			OpenDialog( m_Dlg );
		}

		protected override void OnTargetsChanged( IReadOnlyList<string> targetIDList )
		{
			RemoveTrihedron();
			m_Viewer.UpdateView();
			m_Dlg.SetParam( GetRepresentativePattern( targetIDList ) );
		}

		protected override void OnTargetsCleared()
		{
			RemoveTrihedron();
			m_Viewer.UpdateView();
		}

		protected override void OnEnd()
		{
			if( m_Dlg != null ) {
				m_Dlg.ParamChanged -= OnParamChanged;
				m_Dlg.AutoRecognizeRequested -= OnAutoRecognize;
			}
			RemoveTrihedron();
			m_Viewer.UpdateView();
			base.OnEnd();
		}

		// the whole pattern shown overwrites every target
		void OnParamChanged( IStdPatternGeomData standardPatternGeomData )
		{
			PatternCreate( standardPatternGeomData );
			RaisePathDataChanged( TargetIDList );
		}

		// the targets agreeing on a pattern type show it field by field; otherwise they show a contour
		static IStdPatternGeomData GetRepresentativePattern( IReadOnlyList<string> targetIDList )
		{
			List<IGeomData> geomDataList = new List<IGeomData>();
			foreach( string szPathID in targetIDList ) {
				if( DataGettingHelper.GetGeomDataByID( szPathID, out IGeomData geomData ) ) {
					geomDataList.Add( geomData );
				}
			}
			PathType pathType = GetRepresentative( geomDataList.Select( geomData => geomData.PathType ),
				PathType.Contour );
			List<IStdPatternGeomData> patternList = geomDataList.OfType<IStdPatternGeomData>().ToList();
			if( pathType == PathType.Contour || patternList.Count != geomDataList.Count ) {
				return null;
			}
			gp_Ax1 refCenterDir = patternList[ 0 ].RefCenterDir;
			double dRotatedAngle_deg =
				GetRepresentative( patternList.Select( pattern => pattern.RotatedAngle_deg ), 0.0 );
			bool isReversed = GetRepresentative( patternList.Select( pattern => pattern.IsCoordinateReversed ), false );
			switch( pathType ) {
				case PathType.Circle:
					return GetRepresentativeCircle( patternList.Cast<CircleGeomData>().ToList(), refCenterDir,
						dRotatedAngle_deg, isReversed );
				case PathType.Rectangle:
					return GetRepresentativeRectangle( patternList.Cast<RectangleGeomData>().ToList(), refCenterDir,
						dRotatedAngle_deg, isReversed );
				case PathType.Runway:
					return GetRepresentativeRunway( patternList.Cast<RunwayGeomData>().ToList(), refCenterDir,
						dRotatedAngle_deg, isReversed );
				case PathType.Triangle:
				case PathType.Square:
				case PathType.Pentagon:
				case PathType.Hexagon:
					return GetRepresentativePolygon( patternList.Cast<PolygonGeomData>().ToList(), refCenterDir,
						dRotatedAngle_deg, isReversed );
				default:
					return null;
			}
		}

		static CircleGeomData GetRepresentativeCircle( List<CircleGeomData> circleList, gp_Ax1 refCenterDir,
			double dRotatedAngle_deg, bool isReversed )
		{
			CircleGeomData defaultData = new CircleGeomData();
			return new CircleGeomData( refCenterDir,
				GetRepresentative( circleList.Select( circle => circle.Diameter ), defaultData.Diameter ),
				dRotatedAngle_deg, isReversed );
		}

		static RectangleGeomData GetRepresentativeRectangle( List<RectangleGeomData> rectangleList,
			gp_Ax1 refCenterDir, double dRotatedAngle_deg, bool isReversed )
		{
			RectangleGeomData defaultData = new RectangleGeomData();
			return new RectangleGeomData( refCenterDir,
				GetRepresentative( rectangleList.Select( rectangle => rectangle.Width ), defaultData.Width ),
				GetRepresentative( rectangleList.Select( rectangle => rectangle.Length ), defaultData.Length ),
				GetRepresentative( rectangleList.Select( rectangle => rectangle.CornerRadius ),
					defaultData.CornerRadius ),
				dRotatedAngle_deg, isReversed );
		}

		static RunwayGeomData GetRepresentativeRunway( List<RunwayGeomData> runwayList, gp_Ax1 refCenterDir,
			double dRotatedAngle_deg, bool isReversed )
		{
			RunwayGeomData defaultData = new RunwayGeomData();
			return new RunwayGeomData( refCenterDir,
				GetRepresentative( runwayList.Select( runway => runway.Length ), defaultData.Length ),
				GetRepresentative( runwayList.Select( runway => runway.Width ), defaultData.Width ),
				dRotatedAngle_deg, isReversed );
		}

		static PolygonGeomData GetRepresentativePolygon( List<PolygonGeomData> polygonList, gp_Ax1 refCenterDir,
			double dRotatedAngle_deg, bool isReversed )
		{
			PolygonGeomData defaultData = new PolygonGeomData( polygonList[ 0 ].Sides );
			return new PolygonGeomData( refCenterDir, polygonList[ 0 ].Sides,
				GetRepresentative( polygonList.Select( polygon => polygon.SideLength ), defaultData.SideLength ),
				GetRepresentative( polygonList.Select( polygon => polygon.CornerRadius ), defaultData.CornerRadius ),
				dRotatedAngle_deg, isReversed );
		}

		void PatternCreate( IStdPatternGeomData standardPatternGeomData )
		{
			RemoveTrihedron();
			foreach( var szID in TargetIDList ) {
				ProcessSinglePath( szID, standardPatternGeomData );
			}
			m_Viewer.UpdateView();
		}

		void ProcessSinglePath( string szID, IStdPatternGeomData standardPatternGeomData )
		{
			// GeomData needs to be copied because it will be used in different paths.
			IStdPatternGeomData stdPatternGeomDataClone = ( standardPatternGeomData != null ) ? (IStdPatternGeomData)standardPatternGeomData.Clone() : null;

			// get path object
			if( !DataGettingHelper.GetPathObject( szID, out IPathObject pathObject ) ) {
				return;
			}

			// get contour path object
			if( !GetContourPathObject( pathObject, out ContourPathObject contourPathObject ) ) {
				return;
			}

			if( !DataGettingHelper.GetGeomDataByID( szID, out IGeomData oldGeomData ) ) {
				return;
			}

			UpdateGeomDataForPath( szID, oldGeomData, contourPathObject, stdPatternGeomDataClone );
		}

		void UpdateGeomDataForPath( string szID, IGeomData oldGeomData, ContourPathObject contourPathObject, IStdPatternGeomData standardPatternGeomData )
		{
			// should convert to contour
			if( oldGeomData.PathType != PathType.Contour && standardPatternGeomData == null ) {
				m_DataManager.ObjectMap[ szID ] = contourPathObject;
			}

			// should check if update geom data
			else if( standardPatternGeomData != null && oldGeomData.PathType == standardPatternGeomData.PathType ) {
				ShowStdPatternTrihedron( szID, standardPatternGeomData, false );
				UpdateGeomData( oldGeomData, standardPatternGeomData );
			}
			else {
				if( standardPatternGeomData != null ) {
					if( contourPathObject?.GeomData != null ) {
						standardPatternGeomData.RefCenterDir = contourPathObject.GeomData.RefCenterDir;
					}
					ShowStdPatternTrihedron( szID, standardPatternGeomData, true );
				}

				// create new path object
				if( m_DataManager.ObjectMap.TryGetValue( szID, out IObject currentObject ) ) {
					PathObject newPathObject = CreatePathObject( szID, standardPatternGeomData, contourPathObject,
						currentObject as PathObject );
					if( newPathObject != null ) {
						m_DataManager.ObjectMap[ szID ] = newPathObject;
					}
				}
			}
		}

		void UpdateGeomData( IGeomData oldGeomData, IStdPatternGeomData standardPatternGeomData )
		{
			switch( oldGeomData.PathType ) {
				case PathType.Circle:
					UpdateCircleGeomData( oldGeomData as CircleGeomData, standardPatternGeomData as CircleGeomData );
					break;
				case PathType.Rectangle:
					UpdateRectangleGeomData( oldGeomData as RectangleGeomData, standardPatternGeomData as RectangleGeomData );
					break;
				case PathType.Runway:
					UpdateRunwayGeomData( oldGeomData as RunwayGeomData, standardPatternGeomData as RunwayGeomData );
					break;
				case PathType.Triangle:
				case PathType.Square:
				case PathType.Pentagon:
				case PathType.Hexagon:
					UpdatePolygonGeomData( oldGeomData as PolygonGeomData, standardPatternGeomData as PolygonGeomData );
					break;
			}
		}
		void ShowStdPatternTrihedron( string szID, IStdPatternGeomData standardPatternGeomData, bool isTypeChanged )
		{
			if( standardPatternGeomData == null ) {
				return;
			}

			gp_Ax1 refCenterDir = new gp_Ax1();
			if( isTypeChanged ) {
				refCenterDir = standardPatternGeomData.RefCenterDir;
			}
			else {
				if( DataGettingHelper.GetPathCacheByID( szID, out IPathCache pathCache ) ) {
					refCenterDir = pathCache.ComputeRefCenterDir;
				}
			}
			gp_Ax3 refCoord = StdPatternHelper.GetPatternRefCoord( refCenterDir, standardPatternGeomData.IsCoordinateReversed, standardPatternGeomData.RotatedAngle_deg );
			AIS_Trihedron trihedron = DrawHelper.GetTrihedronAIS( refCoord.Ax2() );
			if( trihedron == null ) {
				return;
			}

			m_Viewer.GetAISContext().Display( trihedron, false );
			m_Viewer.GetAISContext().Deactivate( trihedron );
			m_TrihedronList.Add( trihedron );
		}

		void RemoveTrihedron()
		{
			foreach( var trihedron in m_TrihedronList ) {
				if( trihedron != null ) {
					m_Viewer.GetAISContext().Remove( trihedron, false );
				}
			}
			m_TrihedronList.Clear();
		}

		bool GetContourPathObject( IPathObject pathObject, out ContourPathObject contourPathObj )
		{
			contourPathObj = null;
			if( pathObject == null ) {
				return false;
			}

			// use unified ContourPathObject property from StandardPatternBasedPathObject
			if( pathObject is StdPatternObjectBase standardPatternPathObject ) {
				contourPathObj = standardPatternPathObject.ContourPathObject;
				return true;
			}
			else if( pathObject is ContourPathObject contourPathObject ) {
				contourPathObj = contourPathObject;
				return true;
			}
			return false;
		}

		void UpdateCircleGeomData( CircleGeomData oldGeomData, CircleGeomData newGeomData )
		{
			if( oldGeomData == null || newGeomData == null ) {
				return;
			}
			if( oldGeomData.Diameter != newGeomData.Diameter ) {
				oldGeomData.Diameter = newGeomData.Diameter;
			}
			if( oldGeomData.IsCoordinateReversed != newGeomData.IsCoordinateReversed ) {
				oldGeomData.IsCoordinateReversed = newGeomData.IsCoordinateReversed;
			}
			if( oldGeomData.RotatedAngle_deg != newGeomData.RotatedAngle_deg ) {
				oldGeomData.RotatedAngle_deg = newGeomData.RotatedAngle_deg;
			}
		}

		void UpdateRectangleGeomData( RectangleGeomData oldGeomData, RectangleGeomData newGeomData )
		{
			if( oldGeomData == null || newGeomData == null ) {
				return;
			}
			if( oldGeomData.Width != newGeomData.Width ) {
				oldGeomData.Width = newGeomData.Width;
			}
			if( oldGeomData.Length != newGeomData.Length ) {
				oldGeomData.Length = newGeomData.Length;
			}
			if( oldGeomData.CornerRadius != newGeomData.CornerRadius ) {
				oldGeomData.CornerRadius = newGeomData.CornerRadius;
			}
			if( oldGeomData.IsCoordinateReversed != newGeomData.IsCoordinateReversed ) {
				oldGeomData.IsCoordinateReversed = newGeomData.IsCoordinateReversed;
			}
			if( oldGeomData.RotatedAngle_deg != newGeomData.RotatedAngle_deg ) {
				oldGeomData.RotatedAngle_deg = newGeomData.RotatedAngle_deg;
			}
		}

		void UpdatePolygonGeomData( PolygonGeomData oldGeomData, PolygonGeomData newGeomData )
		{
			if( oldGeomData == null || newGeomData == null ) {
				return;
			}
			if( oldGeomData.SideLength != newGeomData.SideLength ) {
				oldGeomData.SideLength = newGeomData.SideLength;
			}
			if( oldGeomData.CornerRadius != newGeomData.CornerRadius ) {
				oldGeomData.CornerRadius = newGeomData.CornerRadius;
			}
			if( oldGeomData.IsCoordinateReversed != newGeomData.IsCoordinateReversed ) {
				oldGeomData.IsCoordinateReversed = newGeomData.IsCoordinateReversed;
			}
			if( oldGeomData.RotatedAngle_deg != newGeomData.RotatedAngle_deg ) {
				oldGeomData.RotatedAngle_deg = newGeomData.RotatedAngle_deg;
			}
		}

		void UpdateRunwayGeomData( RunwayGeomData oldGeomData, RunwayGeomData newGeomData )
		{
			if( oldGeomData == null || newGeomData == null ) {
				return;
			}
			if( oldGeomData.Width != newGeomData.Width ) {
				oldGeomData.Width = newGeomData.Width;
			}
			if( oldGeomData.Length != newGeomData.Length ) {
				oldGeomData.Length = newGeomData.Length;
			}
			if( oldGeomData.IsCoordinateReversed != newGeomData.IsCoordinateReversed ) {
				oldGeomData.IsCoordinateReversed = newGeomData.IsCoordinateReversed;
			}
			if( oldGeomData.RotatedAngle_deg != newGeomData.RotatedAngle_deg ) {
				oldGeomData.RotatedAngle_deg = newGeomData.RotatedAngle_deg;
			}
		}

		PathObject CreatePathObject( string szID, IStdPatternGeomData standardPatternGeomData, ContourPathObject contourPathObject, PathObject originalPathObject )
		{
			if( contourPathObject == null ) {
				return null;
			}

			CraftData craftData = new CraftData();
			PathType pathType = ( standardPatternGeomData == null ) ? PathType.Contour : standardPatternGeomData.PathType;
			switch( pathType ) {
				case PathType.Circle:
					return new CirclePathObject( szID, standardPatternGeomData as CircleGeomData, craftData, contourPathObject );
				case PathType.Rectangle:
					return new RectanglePathObject( szID, standardPatternGeomData as RectangleGeomData, craftData, contourPathObject );
				case PathType.Runway:
					return new RunwayPathObject( szID, standardPatternGeomData as RunwayGeomData, craftData, contourPathObject );
				case PathType.Triangle:
				case PathType.Square:
				case PathType.Pentagon:
				case PathType.Hexagon:
					return new PolygonPathObject( szID, standardPatternGeomData as PolygonGeomData, craftData, contourPathObject );
				case PathType.Contour:
				default:
					return contourPathObject;
			}
		}


		// each target is recognized on its own; the action keeps running for further edits
		void OnAutoRecognize()
		{
			if( !TryBuildRecognizedGeomDataMap(
				out Dictionary<string, IStdPatternGeomData> geomDataMap ) ) {
				return;
			}
			RemoveTrihedron();
			foreach( var item in geomDataMap ) {
				ProcessSinglePath( item.Key, item.Value );
			}
			m_Viewer.UpdateView();
			RaisePathDataChanged( geomDataMap.Keys.ToList() );

			// the recognized patterns are shown as the targets' values
			m_Dlg.SetParam( GetRepresentativePattern( TargetIDList ) );
		}

		bool TryBuildRecognizedGeomDataMap( out Dictionary<string, IStdPatternGeomData> geomDataMap )
		{
			geomDataMap = new Dictionary<string, IStdPatternGeomData>();

			foreach( string pathID in TargetIDList ) {
				if( !DataGettingHelper.GetPathObject( pathID, out IPathObject pathObject ) ||
					!GetContourPathObject( pathObject, out ContourPathObject contourPathObject ) ||
					contourPathObject?.GeomData == null ||
					contourPathObject.ContourCache == null ) {
					continue;
				}

				ContourCache contourCache = contourPathObject.ContourCache;

				if( !PatternRecognizeHelper.TryAnalyzeShape( contourCache.MainPathPointList, contourCache.RefCoord,
					out PatternRecognizeHelper.ShapeRecognitionResult result ) ||
					result == null ) {
					continue;
				}

				if( !TryCreateStdPatternGeomData( result, contourPathObject.GeomData.RefCenterDir, out IStdPatternGeomData geomData ) ) {
					continue;
				}

				geomDataMap.Add( pathID, geomData );
			}

			return geomDataMap.Count > 0;
		}

		bool TryCreateStdPatternGeomData( PatternRecognizeHelper.ShapeRecognitionResult result, gp_Ax1 refCenterDir, out IStdPatternGeomData geomData )
		{
			geomData = null;
			const bool isCoordinateReversed = false;

			switch( result.PathType ) {
				case PathType.Circle:
					if( result.Radius <= 0 ) {
						return false;
					}
					geomData = new CircleGeomData( refCenterDir, result.Radius * 2.0, result.RotatedAngle_deg, isCoordinateReversed );
					return true;

				case PathType.Rectangle:
					if( result.Width <= 0 || result.Length <= 0 || result.CornerRadius < 0 ) {
						return false;
					}
					geomData = new RectangleGeomData( refCenterDir, result.Width, result.Length,
						result.CornerRadius, result.RotatedAngle_deg, isCoordinateReversed );
					return true;

				case PathType.Runway:
					if( result.Width <= 0 || result.Length < result.Width ) {
						return false;
					}
					geomData = new RunwayGeomData( refCenterDir, result.Length, result.Width,
						result.RotatedAngle_deg, isCoordinateReversed );
					return true;

				case PathType.Triangle:
				case PathType.Square:
				case PathType.Pentagon:
				case PathType.Hexagon:
					if( result.Sides < 3 || result.Sides > 6 ||
						result.SideLength <= 0 || result.CornerRadius < 0 ) {
						return false;
					}

					geomData = new PolygonGeomData( refCenterDir, result.Sides, result.SideLength,
						result.CornerRadius, result.RotatedAngle_deg, isCoordinateReversed );
					return true;

				default:
					return false;
			}
		}

		readonly Viewer m_Viewer;
		readonly List<AIS_Trihedron> m_TrihedronList = new List<AIS_Trihedron>();
		PatternSettingDlg m_Dlg;
	}
}
