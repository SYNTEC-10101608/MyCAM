using System;
using System.Collections.Generic;
using MyCAM.Data;
using OCC.BRepPrimAPI;
using OCC.gp;

namespace EditorActionCheck
{
	// Builds the shared test data without a part: two paths of each kind the entry and selection rules tell apart.
	// Paths lie side by side on the XY plane, PATH_SPACING apart, so each can be picked on the canvas.
	internal static class TestPathFactory
	{
		/// <summary>
		/// IDs of the created paths by kind, all in the main window's path list.
		/// </summary>
		public sealed class TestPathSet
		{
			public List<string> ClosedIDList { get; } = new List<string>();

			public List<string> OpenIDList { get; } = new List<string>();

			public List<string> PatternIDList { get; } = new List<string>();

			public List<string> FlyCutIDList { get; } = new List<string>();

			public List<string> HolePostureIDList { get; } = new List<string>();

			/// <summary>
			/// The workpiece under the paths, for the CAD entries and adding paths.
			/// </summary>
			public string PartID { get; set; }

			/// <summary>
			/// A model point on each path, for picking it on the canvas.
			/// </summary>
			public Dictionary<string, gp_Pnt> PickPointMap { get; } = new Dictionary<string, gp_Pnt>();
		}

		/// <summary>
		/// Add the test paths to the data manager before the CAM page runs; enter the CAM page afterwards to show
		/// them.
		/// </summary>
		public static TestPathSet Create( DataManager dataManager )
		{
			TestPathSet pathSet = new TestPathSet();

			// adding a part replaces the whole data, so it comes first
			dataManager.AddPart( new BRepPrimAPI_MakeBox( new gp_Pnt( -PATH_SPACING, -PATH_SPACING, -SIZE ),
				PART_LENGTH, PART_WIDTH, SIZE / 2 ).Shape() );
			pathSet.PartID = dataManager.PartIDList[ 0 ];
			int nSlot = 0;
			for( int i = 0; i < COUNT_PER_KIND; i++ ) {
				pathSet.ClosedIDList.Add( AddSquare( dataManager, pathSet, nSlot++ ) );
				pathSet.OpenIDList.Add( AddOpenPolyline( dataManager, pathSet, nSlot++ ) );
				pathSet.PatternIDList.Add( AddCirclePattern( dataManager, pathSet, nSlot++ ) );
				pathSet.FlyCutIDList.Add( AddFlyCutGroup( dataManager, pathSet, ref nSlot ) );
				pathSet.HolePostureIDList.Add( AddHolePosture( dataManager, pathSet, nSlot++ ) );
			}
			return pathSet;
		}

		/// <summary>
		/// Add a closed path while the CAM page runs, for cases that remove it again.
		/// </summary>
		/// <param name="dataManager">The data to add to.</param>
		/// <param name="nOffset">Slot after the regular test paths, so several such paths lie side by side.</param>
		public static string AddDisposablePath( DataManager dataManager, int nOffset = 0 )
		{
			double dX = ( DISPOSABLE_SLOT + nOffset ) * PATH_SPACING;
			gp_Pnt[] cornerArray = {
				new gp_Pnt( dX, 0, 0 ),
				new gp_Pnt( dX + SIZE, 0, 0 ),
				new gp_Pnt( dX + SIZE, SIZE, 0 ),
				new gp_Pnt( dX, SIZE, 0 )
			};
			return AddContour( dataManager, cornerArray, true );
		}

		private static string AddSquare( DataManager dataManager, TestPathSet pathSet, int nSlot )
		{
			double dX = nSlot * PATH_SPACING;
			gp_Pnt[] cornerArray = {
				new gp_Pnt( dX, 0, 0 ),
				new gp_Pnt( dX + SIZE, 0, 0 ),
				new gp_Pnt( dX + SIZE, SIZE, 0 ),
				new gp_Pnt( dX, SIZE, 0 )
			};
			string szID = AddContour( dataManager, cornerArray, true );
			pathSet.PickPointMap.Add( szID, cornerArray[ 0 ] );
			return szID;
		}

		private static string AddOpenPolyline( DataManager dataManager, TestPathSet pathSet, int nSlot )
		{
			double dX = nSlot * PATH_SPACING;
			gp_Pnt[] pointArray = {
				new gp_Pnt( dX, 0, 0 ),
				new gp_Pnt( dX + SIZE, 0, 0 ),
				new gp_Pnt( dX + SIZE, SIZE, 0 )
			};
			string szID = AddContour( dataManager, pointArray, false );
			pathSet.PickPointMap.Add( szID, pointArray[ 0 ] );
			return szID;
		}

		// a standard pattern replaces the contour it was recognized from, keeping the ID, as PatternAction does
		private static string AddCirclePattern( DataManager dataManager, TestPathSet pathSet, int nSlot )
		{
			double dRadius = SIZE / 2;
			gp_Pnt center = new gp_Pnt( nSlot * PATH_SPACING + dRadius, dRadius, 0 );
			gp_Pnt[] pointArray = new gp_Pnt[ CIRCLE_POINT_COUNT ];
			for( int i = 0; i < CIRCLE_POINT_COUNT; i++ ) {
				double dAngle = i * 2 * Math.PI / CIRCLE_POINT_COUNT;
				pointArray[ i ] = new gp_Pnt(
					center.X() + dRadius * Math.Cos( dAngle ), center.Y() + dRadius * Math.Sin( dAngle ), 0 );
			}
			string szID = AddContour( dataManager, pointArray, true );
			Dictionary<string, IObject> objectMap = dataManager.ObjectMap;
			ContourPathObject contour = (ContourPathObject)objectMap[ szID ];
			CircleGeomData circle = new CircleGeomData( new gp_Ax1( center, new gp_Dir( 0, 0, 1 ) ), SIZE, 0, false );
			objectMap[ szID ] = new CirclePathObject( szID, circle, contour.CraftData, contour );
			pathSet.PickPointMap.Add( szID, pointArray[ 0 ] );
			return szID;
		}

		private static string AddFlyCutGroup( DataManager dataManager, TestPathSet pathSet, ref int nSlot )
		{
			List<string> memberIDList = new List<string>();
			for( int i = 0; i < FLY_CUT_MEMBER_COUNT; i++ ) {
				memberIDList.Add( AddSquare( dataManager, pathSet, nSlot++ ) );
			}
			FlyCutGroupPathObject group = dataManager.AddFlyCutGroup( memberIDList );
			CaseList.Check( group != null, "fly cut group was not created" );

			// the group is picked through its first member
			pathSet.PickPointMap.Add( group.UID, pathSet.PickPointMap[ memberIDList[ 0 ] ] );
			return group.UID;
		}

		// a hole posture is a special tool vector other than interpolation, as LockABAction sets it
		private static string AddHolePosture( DataManager dataManager, TestPathSet pathSet, int nSlot )
		{
			string szID = AddSquare( dataManager, pathSet, nSlot );
			Dictionary<string, IObject> objectMap = dataManager.ObjectMap;
			CraftData craftData = ( (ContourPathObject)objectMap[ szID ] ).CraftData;
			craftData.SetSpecialToolVecData( new SpecialToolVecData( 0, 0, EMachiningDir.None, true, true ) );
			return szID;
		}

		private static string AddContour( DataManager dataManager, gp_Pnt[] pointArray, bool isClosed )
		{
			List<CADPoint> pointList = new List<CADPoint>();
			for( int i = 0; i < pointArray.Length; i++ ) {
				gp_Pnt next = pointArray[ ( i + 1 ) % pointArray.Length ];

				// the last point of an open path keeps the previous segment's direction
				if( isClosed == false && i == pointArray.Length - 1 ) {
					next = new gp_Pnt( 2 * pointArray[ i ].X() - pointArray[ i - 1 ].X(),
						2 * pointArray[ i ].Y() - pointArray[ i - 1 ].Y(), 0 );
				}
				gp_Dir tangent = new gp_Dir( next.X() - pointArray[ i ].X(), next.Y() - pointArray[ i ].Y(), 0 );
				pointList.Add( new CADPoint( pointArray[ i ], new gp_Dir( 0, 0, 1 ), new gp_Dir( 1, 0, 0 ), tangent ) );
			}
			ContourGeomData geomData = new ContourGeomData( pointList, new Dictionary<CADPoint, CADPoint>(), isClosed );
			string szID = dataManager.AddPath( geomData );
			CaseList.Check( szID != null, "path was not added" );
			return szID;
		}

		private const int COUNT_PER_KIND = 2;
		private const int FLY_CUT_MEMBER_COUNT = 2;
		private const int CIRCLE_POINT_COUNT = 16;
		private const double SIZE = 10;
		private const double PATH_SPACING = 20;
		private const double PART_LENGTH = 600;
		private const double PART_WIDTH = 50;

		// beyond the regular test paths, still on the part
		private const int DISPOSABLE_SLOT = 25;
	}
}
