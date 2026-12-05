using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Xml;
using System.Xml.Serialization;
using MyCAM.App;
using MyCAM.Data;
using MyCAM.Editor;
using MyCAM.FileManager;
using MyCAM.Editor.Dialog;
using MyCAM.Helper;
using MyCAM.LogManager;
using MyCAM.PathCache;
using MyCAM.Post;
using OCC.gp;
using OCC.BRepPrimAPI;

namespace ContourCompensationCheck
{
	internal static class Program
	{
		[STAThread]
		private static int Main()
		{
			try {
				TestNormalCompensationData();
				TestCompensationSerialization();
				TestLegacySizeDuplicate();
				TestLegacyFullyCollapsedSizeContour();
				TestFailedSizeCompensationFallsBack();
				TestFailedSizeCompensationPreservesCorners();
				TestNormalCompensationCorners();
				TestClockwiseNormalCorner();
				TestNormalCornerThreshold();
				TestSkewNormalCorner();
				TestSizeCompensationCorners();
				TestCombinedVariableNormals();
				TestCombinedRetainsJoinedCornerSides();
				TestCombinedRetainsJoinedCornerSidesAfterDedup();
				TestSizeCompensationFiltersNormalOnlyCorner();
				TestCollapsedNormalContour();
				TestInvalidOffsetInputs();
				TestOpenContourLines();
				TestOpenContourCorner();
				TestOpenContourArc();
				TestStandardPatterns();
				TestContourCacheCompensation();
				TestCompensationActionRejectsInvalidBatch();
				TestProjectSerialization();
				TestNCOutput();
				Console.WriteLine( "Contour compensation checks passed." );
				return 0;
			}
			catch( Exception exception ) {
				for( Exception error = exception; error != null; error = error.InnerException ) {
					Console.Error.WriteLine( error.GetType().FullName + ": " + error.Message );
					Console.Error.WriteLine( error.StackTrace );
				}
				return 1;
			}
		}

		// the data helpers read the paths of the registered data manager
		private static DataManager CreateDataManager()
		{
			DataManager manager = new DataManager();
			DataGettingHelper.Initialize( manager );
			return manager;
		}

		private static void TestNormalCompensationData()
		{
			CraftData craftData = new CraftData();
			int nChanges = 0;
			craftData.CADFactorChanged += () => nChanges++;

			if( craftData.NormalCompensatedDistance != 0 ) {
				throw new InvalidOperationException( "New craft data must have zero normal compensation." );
			}

			craftData.NormalCompensatedDistance = 2.5;
			craftData.NormalCompensatedDistance = 2.5;
			CraftData copy = craftData.Clone();
			if( nChanges != 1 || copy.NormalCompensatedDistance != 2.5 ) {
				throw new InvalidOperationException( "Normal compensation was not notified or cloned correctly." );
			}
		}

		private static void TestCompensationSerialization()
		{
			CraftData source = new CraftData();
			source.CompensatedDistance = 1.25;
			source.NormalCompensatedDistance = -2.5;
			CraftDataDTO dto = new CraftDataDTO( source );
			XmlSerializer serializer = new XmlSerializer( typeof( CraftDataDTO ) );
			string szXml;
			using( StringWriter writer = new StringWriter() ) {
				serializer.Serialize( writer, dto );
				szXml = writer.ToString();
			}
			CraftData restored = DeserializeCraftData( serializer, szXml );
			if( restored.CompensatedDistance != 1.25 || restored.NormalCompensatedDistance != -2.5 ) {
				throw new InvalidOperationException( "Compensation did not survive serialization." );
			}

			XmlDocument oldXml = new XmlDocument();
			oldXml.LoadXml( szXml );
			XmlNode normalNode = oldXml.DocumentElement.SelectSingleNode( "NormalCompensatedDistance" );
			if( normalNode == null ) {
				throw new InvalidOperationException( "Normal compensation was not serialized." );
			}
			oldXml.DocumentElement.RemoveChild( normalNode );
			restored = DeserializeCraftData( serializer, oldXml.OuterXml );
			if( restored.CompensatedDistance != 1.25 || restored.NormalCompensatedDistance != 0 ) {
				throw new InvalidOperationException( "An old project did not default normal compensation to zero." );
			}
		}

		private static CraftData DeserializeCraftData( XmlSerializer serializer, string szXml )
		{
			using( StringReader reader = new StringReader( szXml ) ) {
				CraftDataDTO dto = (CraftDataDTO)serializer.Deserialize( reader );
				return dto.ToCraftData();
			}
		}

		private static void TestLegacySizeDuplicate()
		{
			double[,] coordinates = { { 0, 0 }, { 0.0005, 0 }, { 4, 0 }, { 4, 4 }, { 0, 4 } };
			double[,] tangents = { { 1, 0 }, { 1, 0 }, { 0, 1 }, { -1, 0 }, { 0, -1 } };
			List<CADPoint> pointList = new List<CADPoint>();
			for( int i = 0; i < coordinates.GetLength( 0 ); i++ ) {
				pointList.Add( CreatePlanarPoint(
					new gp_Pnt( coordinates[ i, 0 ], coordinates[ i, 1 ], 0 ), tangents, i ) );
			}
			Dictionary<CADPoint, CADPoint> connectPointMap = new Dictionary<CADPoint, CADPoint> {
				{ pointList[ 0 ], CreatePlanarPoint( pointList[ 0 ].Point, tangents, 4 ) }
			};

			List<CADPoint> sizeResult = ContourOffsetHelper.ApplyOffset(
				pointList, connectPointMap, 1, 0, true, out List<int> sizeIndexMap );
			CheckLegacySizeDuplicate( sizeResult, sizeIndexMap );
			List<CADPoint> combinedResult = ContourOffsetHelper.ApplyOffset(
				pointList, connectPointMap, 1, 0, true, out List<int> combinedIndexMap );
			CheckLegacySizeDuplicate( combinedResult, combinedIndexMap );
		}

		private static void CheckLegacySizeDuplicate( List<CADPoint> result, List<int> indexMap )
		{
			if( result == null || indexMap == null ) {
				throw new InvalidOperationException( "The size compensation failed." );
			}
			int nIndex = result.FindIndex( point => point.Point.Distance( new gp_Pnt( 0, -1, 0 ) ) < 1e-7 );
			if( nIndex < 0 || indexMap[ nIndex ] != -2 || indexMap.Contains( 1 ) ) {
				throw new InvalidOperationException( "Size compensation did not retain the legacy duplicate point and index." );
			}
		}

		private static void TestLegacyFullyCollapsedSizeContour()
		{
			List<CADPoint> pointList = CreatePlanarCirclePoints();
			List<CADPoint> legacyResult = ContourOffsetHelper.ApplyOffset(
				pointList, null, -6, 0, true, out List<int> legacyIndexMap );
			List<CADPoint> combinedResult = ContourOffsetHelper.ApplyOffset(
				pointList, null, -6, 0, true, out List<int> combinedIndexMap );
			if( legacyResult == null || combinedResult == null
				|| legacyResult.Count != pointList.Count || combinedResult.Count != pointList.Count ) {
				throw new InvalidOperationException( "Size compensation no longer retains the legacy collapsed contour." );
			}
			for( int i = 0; i < pointList.Count; i++ ) {
				gp_Pnt expected = pointList[ i ].Point.Translated(
					new gp_Vec( pointList[ i ].TangentVec )
						.Crossed( new gp_Vec( pointList[ i ].NormalVec_1st ) ).Multiplied( -6 ) );
				if( legacyResult[ i ].Point.Distance( expected ) > 1e-7
					|| combinedResult[ i ].Point.Distance( expected ) > 1e-7
					|| legacyIndexMap[ i ] != i || combinedIndexMap[ i ] != i ) {
					throw new InvalidOperationException( string.Format(
						"The legacy collapsed contour changed at {0}: legacy={1}, combined={2}, index={3}/{4}.",
						i, legacyResult[ i ].Point.Distance( expected ), combinedResult[ i ].Point.Distance( expected ),
						legacyIndexMap[ i ], combinedIndexMap[ i ] ) );
				}
			}
		}

		private static void TestFailedSizeCompensationFallsBack()
		{
			double[,] tangents = { { 1, 0 }, { -1, 0 } };
			List<CADPoint> pointList = new List<CADPoint> {
				CreatePlanarPoint( new gp_Pnt( 0, 0, 0 ), tangents, 0 ),
				CreatePlanarPoint( new gp_Pnt( 2, 0, 0 ), tangents, 1 )
			};
			List<CADPoint> result = ContourOffsetHelper.ApplyOffset(
				pointList, null, 1, 0, true, out List<int> indexMap );
			if( result == null || result.Count != pointList.Count || indexMap == null
				|| indexMap.Count != pointList.Count
				|| ReferenceEquals( result[ 0 ], pointList[ 0 ] )
				|| result[ 0 ].Point.Distance( pointList[ 0 ].Point ) > 1e-7
				|| result[ 1 ].Point.Distance( pointList[ 1 ].Point ) > 1e-7
				|| indexMap[ 0 ] != 0 || indexMap[ 1 ] != 1 ) {
				throw new InvalidOperationException(
					"Failed size compensation did not fall back to the original contour." );
			}
		}

		private static void TestFailedSizeCompensationPreservesCorners()
		{
			double[,] coordinates = { { 5, 0 }, { 0, 5 }, { -5, 0 }, { 0, -5 } };
			double[,] tangents = { { 0, 1 }, { -1, 0 }, { 0, -1 }, { 1, 0 } };
			List<CADPoint> pointList = new List<CADPoint>();
			for( int i = 0; i < coordinates.GetLength( 0 ); i++ ) {
				pointList.Add( CreatePlanarPoint(
					new gp_Pnt( coordinates[ i, 0 ], coordinates[ i, 1 ], 0 ), tangents, i ) );
			}
			Dictionary<CADPoint, CADPoint> connectPointMap = new Dictionary<CADPoint, CADPoint> {
				{ pointList[ 0 ], new CADPoint( pointList[ 0 ].Point, new gp_Dir( 0, 1, 0 ),
					new gp_Dir( 1, 0, 0 ), new gp_Dir( 1, 0, 0 ) ) }
			};
			List<CADPoint> expected = ContourOffsetHelper.ApplyOffset(
				pointList, connectPointMap, 0, -2, true, out List<int> expectedIndexMap );
			if( expected == null || expected.Count != 6
				|| expected[ 0 ].Point.Distance( new gp_Pnt( 5, -2, 0 ) ) > 1e-7
				|| expected[ 2 ].Point.Distance( new gp_Pnt( 5, 0, -2 ) ) > 1e-7 ) {
				throw new InvalidOperationException( "The normal compensation corner test setup is invalid." );
			}

			List<CADPoint> result = ContourOffsetHelper.ApplyOffset(
				pointList, connectPointMap, -5, -2, true, out List<int> indexMap );
			if( result == null || indexMap == null || result.Count != expected.Count ) {
				throw new InvalidOperationException( "Size fallback lost the normal-compensation corner." );
			}
			for( int i = 0; i < expected.Count; i++ ) {
				if( result[ i ].Point.Distance( expected[ i ].Point ) > 1e-7
					|| indexMap[ i ] != expectedIndexMap[ i ] ) {
					throw new InvalidOperationException( "Size fallback changed a normal-compensation point or index." );
				}
			}

			List<CADPoint> invalidNormal = ContourOffsetHelper.ApplyOffset(
				pointList, connectPointMap, 0, 0.2, true, out _ );
			List<CADPoint> invalidCombined = ContourOffsetHelper.ApplyOffset(
				pointList, connectPointMap, -5, 0.2, true, out List<int> invalidIndexMap );
			if( invalidNormal != null || invalidCombined != null || invalidIndexMap != null ) {
				throw new InvalidOperationException( "Size fallback accepted a failed normal compensation." );
			}
		}

		private static void TestNormalCompensationCorners()
		{
			double[,] coordinates = { { 0, 0 }, { 4, 0 }, { 4, 4 }, { 0, 4 } };
			double[,] normals = { { 0, -1 }, { 1, 0 }, { 0, 1 }, { -1, 0 } };
			double[,] tangents = { { 1, 0 }, { 0, 1 }, { -1, 0 }, { 0, -1 } };
			double[,] expected = {
				{ -1, 0 }, { -1, -1 }, { 0, -1 }, { 4, -1 }, { 5, -1 }, { 5, 0 },
				{ 5, 4 }, { 5, 5 }, { 4, 5 }, { 0, 5 }, { -1, 5 }, { -1, 4 }
			};
			List<CADPoint> pointList = new List<CADPoint>();
			Dictionary<CADPoint, CADPoint> connectPointMap = new Dictionary<CADPoint, CADPoint>();
			for( int i = 0; i < 4; i++ ) {
				int nPrevious = ( i + 3 ) % 4;
				gp_Pnt point = new gp_Pnt( coordinates[ i, 0 ], coordinates[ i, 1 ], 0 );
				CADPoint outgoing = CreatePoint( point, normals, tangents, i );
				CADPoint incoming = CreatePoint( point, normals, tangents, nPrevious );
				pointList.Add( outgoing );
				connectPointMap.Add( outgoing, incoming );
			}

			List<CADPoint> result = ContourOffsetHelper.ApplyOffset(
				pointList, connectPointMap, 0, 1, true, out List<int> indexMap );
			if( result == null || result.Count != expected.GetLength( 0 ) ) {
				throw new InvalidOperationException( "Normal compensation did not produce the expected corners." );
			}
			for( int i = 0; i < result.Count; i++ ) {
				gp_Pnt point = result[ i ].Point;
				if( Math.Abs( point.X() - expected[ i, 0 ] ) > 0.001
					|| Math.Abs( point.Y() - expected[ i, 1 ] ) > 0.001
					|| Math.Abs( point.Z() ) > 0.001 ) {
					throw new InvalidOperationException( "Normal compensation produced an incorrect corner position." );
				}
				if( i % 3 == 1 && indexMap[ i ] != i / 3 ) {
					throw new InvalidOperationException( "Normal compensation lost a corner index." );
				}
			}

		}

		private static CADPoint CreatePoint( gp_Pnt point, double[,] normals, double[,] tangents, int nEdge )
		{
			return new CADPoint(
				point,
				new gp_Dir( normals[ nEdge, 0 ], normals[ nEdge, 1 ], 0 ),
				new gp_Dir( 0, 0, 1 ),
				new gp_Dir( tangents[ nEdge, 0 ], tangents[ nEdge, 1 ], 0 ) );
		}

		private static void TestClockwiseNormalCorner()
		{
			double[,] coordinates = { { 2, 0 }, { 0, 0 }, { 0, 2 }, { 2, 2 } };
			double[,] normals = { { 0, -1 }, { -1, 0 }, { 0, 1 }, { 1, 0 } };
			double[,] tangents = { { -1, 0 }, { 0, 1 }, { 1, 0 }, { 0, -1 } };
			List<CADPoint> pointList = new List<CADPoint>();
			Dictionary<CADPoint, CADPoint> connectPointMap = new Dictionary<CADPoint, CADPoint>();
			for( int i = 0; i < 4; i++ ) {
				gp_Pnt point = new gp_Pnt( coordinates[ i, 0 ], coordinates[ i, 1 ], 0 );
				CADPoint outgoing = CreatePoint( point, normals, tangents, i );
				pointList.Add( outgoing );
				connectPointMap.Add( outgoing, CreatePoint( point, normals, tangents, ( i + 3 ) % 4 ) );
			}

			List<CADPoint> result = ContourOffsetHelper.ApplyOffset(
				pointList, connectPointMap, 0, 1, true, out List<int> indexMap );
			if( result == null || result.Count != 12 || indexMap[ 4 ] != 1
				|| result[ 3 ].Point.Distance( new gp_Pnt( 0, -1, 0 ) ) > 1e-7
				|| result[ 4 ].Point.Distance( new gp_Pnt( -1, -1, 0 ) ) > 1e-7
				|| result[ 5 ].Point.Distance( new gp_Pnt( -1, 0, 0 ) ) > 1e-7 ) {
				throw new InvalidOperationException(
					"The clockwise normal corner did not retain both sides and their intersection." );
			}
		}

		private static void TestSkewNormalCorner()
		{
			double dSqrtHalf = 1 / Math.Sqrt( 2 );
			gp_Dir incomingNormal = new gp_Dir( 0, -dSqrtHalf, dSqrtHalf );
			gp_Dir outgoingNormal = new gp_Dir( 1, 0, 0 );
			List<CADPoint> pointList = new List<CADPoint> {
				new CADPoint( new gp_Pnt( 0, 0, 0 ), outgoingNormal, new gp_Dir( 0, 0, 1 ), new gp_Dir( 0, 1, 0 ) ),
				new CADPoint( new gp_Pnt( 0, 4, 0 ), outgoingNormal, new gp_Dir( 0, 0, 1 ), new gp_Dir( -1, 0, 0 ) ),
				new CADPoint( new gp_Pnt( -4, 4, 0 ), incomingNormal, new gp_Dir( 0, 0, 1 ), new gp_Dir( 0, -1, 0 ) ),
				new CADPoint( new gp_Pnt( -4, 0, 0 ), incomingNormal, new gp_Dir( 0, 0, 1 ), new gp_Dir( 1, 0, 0 ) )
			};
			Dictionary<CADPoint, CADPoint> connectPointMap = new Dictionary<CADPoint, CADPoint> {
				{ pointList[ 0 ], new CADPoint( pointList[ 0 ].Point, incomingNormal,
					new gp_Dir( 0, 0, 1 ), new gp_Dir( 1, 0, 0 ) ) }
			};
			List<CADPoint> result = ContourOffsetHelper.ApplyOffset(
				pointList, connectPointMap, 0, Math.Sqrt( 2 ), true, out List<int> indexMap );
			gp_Pnt expected = new gp_Pnt( Math.Sqrt( 2 ), -1, 0.5 );
			if( result == null || !result.Exists( point => point.Point.Distance( expected ) <= 0.001 ) ) {
				throw new InvalidOperationException( "The skew corner did not use the closest-points midpoint." );
			}
		}

		private static void TestSizeCompensationCorners()
		{
			double[,] coordinates = { { 0, 0 }, { 4, 0 }, { 4, 4 }, { 0, 4 } };
			double[,] tangents = { { 1, 0 }, { 0, 1 }, { -1, 0 }, { 0, -1 } };
			double[,] expected = {
				{ -1, 0 }, { -1, -1 }, { 0, -1 }, { 4, -1 }, { 5, -1 }, { 5, 0 },
				{ 5, 4 }, { 5, 5 }, { 4, 5 }, { 0, 5 }, { -1, 5 }, { -1, 4 }
			};
			List<CADPoint> pointList = new List<CADPoint>();
			Dictionary<CADPoint, CADPoint> connectPointMap = new Dictionary<CADPoint, CADPoint>();
			for( int i = 0; i < 4; i++ ) {
				int nPrevious = ( i + 3 ) % 4;
				gp_Pnt point = new gp_Pnt( coordinates[ i, 0 ], coordinates[ i, 1 ], 0 );
				CADPoint outgoing = CreatePlanarPoint( point, tangents, i );
				CADPoint incoming = CreatePlanarPoint( point, tangents, nPrevious );
				pointList.Add( outgoing );
				connectPointMap.Add( outgoing, incoming );
			}

			List<CADPoint> result = ContourOffsetHelper.ApplyOffset(
				pointList, connectPointMap, 1, 0, true, out List<int> indexMap );
			if( result == null || result.Count != expected.GetLength( 0 ) ) {
				throw new InvalidOperationException( "Size compensation did not produce the expected corners." );
			}
			for( int i = 0; i < result.Count; i++ ) {
				gp_Pnt point = result[ i ].Point;
				if( Math.Abs( point.X() - expected[ i, 0 ] ) > 0.001
					|| Math.Abs( point.Y() - expected[ i, 1 ] ) > 0.001
					|| Math.Abs( point.Z() ) > 0.001 ) {
					throw new InvalidOperationException( "Size compensation produced an incorrect corner position." );
				}
				if( i % 3 == 1 && indexMap[ i ] != i / 3 ) {
					throw new InvalidOperationException( "Size compensation lost a corner index." );
				}
			}

			List<CADPoint> normalResult = ContourOffsetHelper.ApplyOffset(
				pointList, connectPointMap, 0, 2, true, out List<int> normalIndexMap );
			if( normalResult == null || normalResult.Count != pointList.Count ) {
				throw new InvalidOperationException( "Uniform normal compensation did not retain the original corners." );
			}
			for( int i = 0; i < normalResult.Count; i++ ) {
				if( normalResult[ i ].Point.Distance( new gp_Pnt( coordinates[ i, 0 ], coordinates[ i, 1 ], 2 ) ) > 0.001
					|| normalIndexMap[ i ] != i ) {
					throw new InvalidOperationException( "Uniform normal compensation changed a corner or its index." );
				}
			}

			List<CADPoint> combinedResult = ContourOffsetHelper.ApplyOffset(
				pointList, connectPointMap, 1, 2, true, out List<int> combinedIndexMap );
			if( combinedResult == null || combinedResult.Count != expected.GetLength( 0 ) ) {
				throw new InvalidOperationException( "Combined compensation did not retain the size-compensated corners." );
			}
			for( int i = 0; i < combinedResult.Count; i++ ) {
				gp_Pnt point = combinedResult[ i ].Point;
				if( Math.Abs( point.X() - expected[ i, 0 ] ) > 0.001
					|| Math.Abs( point.Y() - expected[ i, 1 ] ) > 0.001
					|| Math.Abs( point.Z() - 2 ) > 0.001
					|| combinedIndexMap[ i ] != indexMap[ i ] ) {
					throw new InvalidOperationException( "Combined compensation changed a corner or its index." );
				}
			}
		}

		private static void TestCombinedVariableNormals()
		{
			double[,] coordinates = { { 0, 0 }, { 4, 0 }, { 4, 4 }, { 0, 4 } };
			double[,] normals = { { 0, -0.5 }, { 0.5, 0 }, { 0, 0.5 }, { -0.5, 0 } };
			double[,] tangents = { { 1, 0 }, { 0, 1 }, { -1, 0 }, { 0, -1 } };
			List<CADPoint> pointList = new List<CADPoint>();
			Dictionary<CADPoint, CADPoint> connectPointMap = new Dictionary<CADPoint, CADPoint>();
			for( int i = 0; i < 4; i++ ) {
				int nPrevious = ( i + 3 ) % 4;
				gp_Pnt point = new gp_Pnt( coordinates[ i, 0 ], coordinates[ i, 1 ], 0 );
				CADPoint outgoing = new CADPoint( point, new gp_Dir( normals[ i, 0 ], normals[ i, 1 ], 1 ),
					new gp_Dir( 0, 0, 1 ), new gp_Dir( tangents[ i, 0 ], tangents[ i, 1 ], 0 ) );
				CADPoint incoming = new CADPoint( point,
					new gp_Dir( normals[ nPrevious, 0 ], normals[ nPrevious, 1 ], 1 ),
					new gp_Dir( 0, 0, 1 ), new gp_Dir( tangents[ nPrevious, 0 ], tangents[ nPrevious, 1 ], 0 ) );
				pointList.Add( outgoing );
				connectPointMap.Add( outgoing, incoming );
			}
			List<CADPoint> sizeResult = ContourOffsetHelper.ApplyOffset(
				pointList, connectPointMap, 1, 0, true, out List<int> sizeIndexMap );
			List<CADPoint> combined = ContourOffsetHelper.ApplyOffset(
				pointList, connectPointMap, 1, 0.1, true, out List<int> combinedIndexMap );
			if( sizeResult == null || combined == null || sizeResult.Count != 12 || combined.Count != 12 ) {
				throw new InvalidOperationException( "Variable normals did not preserve the size-compensated corners." );
			}
			for( int i = 0; i < sizeResult.Count; i++ ) {
				gp_Pnt expected = sizeResult[ i ].Point.Translated(
					new gp_Vec( sizeResult[ i ].NormalVec_1st ).Multiplied( 0.1 ) );
				if( combined[ i ].Point.Distance( expected ) > 0.001 || combinedIndexMap[ i ] != sizeIndexMap[ i ] ) {
					throw new InvalidOperationException( "A size-generated point lost its normal or original index." );
				}
			}
		}

		private static void TestCombinedRetainsJoinedCornerSides()
		{
			double[,] coordinates = {
				{ 0, 0 }, { 0, 2 }, { 0, 4 }, { -2, 4 }, { -4, 4 }, { -4, 2 }, { -4, 0 }, { -2, 0 }
			};
			double[,] normals = { { 1, 0 }, { 0, 1 }, { -1, 0 }, { 0, -1 } };
			double[,] tangents = { { 0, 1 }, { -1, 0 }, { 0, -1 }, { 1, 0 } };
			List<CADPoint> pointList = new List<CADPoint>();
			List<CADPoint> translatedList = new List<CADPoint>();
			Dictionary<CADPoint, CADPoint> connectPointMap = new Dictionary<CADPoint, CADPoint>();
			Dictionary<CADPoint, CADPoint> translatedConnectMap = new Dictionary<CADPoint, CADPoint>();
			for( int i = 0; i < coordinates.GetLength( 0 ); i++ ) {
				int nEdgeIndex = i / 2;
				gp_Pnt point = new gp_Pnt( coordinates[ i, 0 ], coordinates[ i, 1 ], 0 );
				gp_Pnt translated = new gp_Pnt( coordinates[ i, 0 ], coordinates[ i, 1 ], -1 );
				CADPoint outgoing = CreatePoint( point, normals, tangents, nEdgeIndex );
				CADPoint translatedOutgoing = CreatePoint( translated, normals, tangents, nEdgeIndex );
				pointList.Add( outgoing );
				translatedList.Add( translatedOutgoing );
				if( i % 2 == 0 ) {
					int nPreviousEdgeIndex = ( nEdgeIndex + 3 ) % 4;
					connectPointMap.Add( outgoing, CreatePoint( point, normals, tangents, nPreviousEdgeIndex ) );
					translatedConnectMap.Add( translatedOutgoing,
						CreatePoint( translated, normals, tangents, nPreviousEdgeIndex ) );
				}
			}

			List<CADPoint> sizeList = ContourOffsetHelper.ApplyOffset(
				pointList, connectPointMap, 1, 0, true, out List<int> sizeIndexMap );
			if( sizeList == null || sizeList.Count != pointList.Count ) {
				throw new InvalidOperationException( "The size-only contour no longer preserves the eight-point baseline." );
			}
			for( int i = 0; i < sizeList.Count; i++ ) {
				if( sizeIndexMap[ i ] != i || sizeList[ i ].Point.Distance( translatedList[ i ].Point ) > 0.001 ) {
					throw new InvalidOperationException( $"The size-only baseline changed at point {i}." );
				}
			}

			List<CADPoint> expectedList = ContourOffsetHelper.ApplyOffset(
				translatedList, translatedConnectMap, 0, 1, true, out List<int> expectedIndexMap );
			List<CADPoint> combinedList = ContourOffsetHelper.ApplyOffset(
				pointList, connectPointMap, 1, 1, true, out List<int> combinedIndexMap );
			if( expectedList == null || expectedList.Count <= sizeList.Count ) {
				throw new InvalidOperationException( "The reference contour did not exercise the two corner sides." );
			}
			if( combinedList == null || combinedList.Count != expectedList.Count ) {
				throw new InvalidOperationException(
					$"The combined offset lost corner sides: expected {expectedList.Count}, got {combinedList?.Count}." );
			}
			for( int i = 0; i < expectedList.Count; i++ ) {
				if( combinedIndexMap[ i ] != expectedIndexMap[ i ]
					|| combinedList[ i ].Point.Distance( expectedList[ i ].Point ) > 0.001 ) {
					throw new InvalidOperationException( $"The combined offset changed the reference result at point {i}." );
				}
			}
		}

		private static void TestCombinedRetainsJoinedCornerSidesAfterDedup()
		{
			double[,] coordinates = { { 0, 0 }, { 0, 4 }, { -4, 4 }, { -4, 0 } };
			double[,] normals = { { 1, 0 }, { 0, 1 }, { -1, 0 }, { 0, -1 } };
			double[,] tangents = { { 0, 1 }, { -1, 0 }, { 0, -1 }, { 1, 0 } };
			for( int nCornerIndex = 0; nCornerIndex < 4; nCornerIndex++ ) {
				List<CADPoint> pointList = new List<CADPoint>();
				List<int> edgeIndexList = new List<int>();
				List<bool> cornerFlagList = new List<bool>();
				Dictionary<CADPoint, CADPoint> connectPointMap = new Dictionary<CADPoint, CADPoint>();
				int nRemovedIndex = -1;
				int nNearIndex = -1;
				for( int i = 0; i < 4; i++ ) {
					int nNextIndex = ( i + 1 ) % 4;
					int nPreviousIndex = ( i + 3 ) % 4;
					double dX = coordinates[ i, 0 ];
					double dY = coordinates[ i, 1 ];
					double dDeltaX = coordinates[ nNextIndex, 0 ] - dX;
					double dDeltaY = coordinates[ nNextIndex, 1 ] - dY;
					gp_Pnt point = new gp_Pnt( dX, dY, 0 );
					CADPoint outgoing = CreatePoint( point, normals, tangents, i );
					if( i == nCornerIndex ) {
						nRemovedIndex = pointList.Count;
					}
					pointList.Add( outgoing );
					edgeIndexList.Add( i );
					cornerFlagList.Add( true );
					connectPointMap.Add( outgoing, CreatePoint( point, normals, tangents, nPreviousIndex ) );
					pointList.Add( CreatePoint(
						new gp_Pnt( dX + dDeltaX / 2, dY + dDeltaY / 2, 0 ), normals, tangents, i ) );
					edgeIndexList.Add( i );
					cornerFlagList.Add( false );
					if( nNextIndex == nCornerIndex ) {
						nNearIndex = pointList.Count;
						pointList.Add( CreatePoint(
							new gp_Pnt( dX + dDeltaX * ( 1 - 0.0005 / 4 ),
								dY + dDeltaY * ( 1 - 0.0005 / 4 ), 0 ), normals, tangents, i ) );
						edgeIndexList.Add( i );
						cornerFlagList.Add( false );
					}
				}

				List<int> sizeIndices = new List<int>();
				for( int i = 0; i < pointList.Count; i++ ) {
					if( i != nRemovedIndex ) {
						sizeIndices.Add( i );
					}
				}
				List<CADPoint> sizeList = ContourOffsetHelper.ApplyOffset(
					pointList, connectPointMap, 1, 0, true, out List<int> sizeIndexMap );
				if( sizeList == null || sizeList.Count != sizeIndices.Count ) {
					throw new InvalidOperationException( "The size-only deduplication baseline changed." );
				}
				for( int i = 0; i < sizeIndices.Count; i++ ) {
					gp_Pnt expected = pointList[ sizeIndices[ i ] ].Point.Translated( new gp_Vec( 0, 0, -1 ) );
					if( sizeIndexMap[ i ] != sizeIndices[ i ] || sizeList[ i ].Point.Distance( expected ) > 0.001 ) {
						throw new InvalidOperationException( $"The size-only deduplication changed at point {i}." );
					}
				}

				List<CADPoint> referenceList = new List<CADPoint>();
				Dictionary<CADPoint, CADPoint> referenceConnectMap = new Dictionary<CADPoint, CADPoint>();
				foreach( int nIndex in sizeIndices ) {
					int nEdgeIndex = nIndex == nNearIndex
						? ( edgeIndexList[ nIndex ] + 1 ) % 4 : edgeIndexList[ nIndex ];
					gp_Pnt point = pointList[ nIndex ].Point.Translated( new gp_Vec( 0, 0, -1 ) );
					CADPoint outgoing = CreatePoint( point, normals, tangents, nEdgeIndex );
					referenceList.Add( outgoing );
					if( cornerFlagList[ nIndex ] || nIndex == nNearIndex ) {
						int nPreviousEdgeIndex = ( nEdgeIndex + 3 ) % 4;
						referenceConnectMap.Add( outgoing, CreatePoint( point, normals, tangents, nPreviousEdgeIndex ) );
					}
				}
				List<CADPoint> expectedList = ContourOffsetHelper.ApplyOffset(
					referenceList, referenceConnectMap, 0, 1, true, out List<int> expectedIndexMap );
				List<CADPoint> combinedList = ContourOffsetHelper.ApplyOffset(
					pointList, connectPointMap, 1, 1, true, out List<int> combinedIndexMap );
				if( expectedList == null || expectedList.Count != 16
					|| combinedList == null || combinedList.Count != expectedList.Count ) {
					throw new InvalidOperationException(
						$"Deduplication lost the corner sides: expected {expectedList?.Count}, got {combinedList?.Count}." );
				}
				for( int i = 0; i < expectedList.Count; i++ ) {
					int nExpectedIndex = expectedIndexMap[ i ] < 0
						? expectedIndexMap[ i ] : sizeIndices[ expectedIndexMap[ i ] ];
					if( combinedIndexMap[ i ] != nExpectedIndex
						|| combinedList[ i ].Point.Distance( expectedList[ i ].Point ) > 0.001 ) {
						throw new InvalidOperationException(
							$"The deduplicated corner {nCornerIndex} changed the reference result at point {i}." );
					}
				}
			}
		}

		private static CADPoint CreatePlanarPoint( gp_Pnt point, double[,] tangents, int nEdge )
		{
			return new CADPoint(
				point,
				new gp_Dir( 0, 0, 1 ),
				new gp_Dir( 1, 0, 0 ),
				new gp_Dir( tangents[ nEdge, 0 ], tangents[ nEdge, 1 ], 0 ) );
		}

		private static List<CADPoint> CreateRadialPoints()
		{
			List<CADPoint> pointList = new List<CADPoint>();
			for( int i = 0; i < 16; i++ ) {
				double dAngle = i * 2 * Math.PI / 16;
				double dX = Math.Cos( dAngle );
				double dY = Math.Sin( dAngle );
				pointList.Add( new CADPoint( new gp_Pnt( 5 * dX, 5 * dY, 0 ),
					new gp_Dir( dX, dY, 0 ), new gp_Dir( 0, 0, 1 ), new gp_Dir( -dY, dX, 0 ) ) );
			}
			return pointList;
		}

		private static List<CADPoint> CreatePlanarCirclePoints()
		{
			List<CADPoint> pointList = new List<CADPoint>();
			for( int i = 0; i < 16; i++ ) {
				double dAngle = i * 2 * Math.PI / 16;
				double dX = Math.Cos( dAngle );
				double dY = Math.Sin( dAngle );
				pointList.Add( new CADPoint( new gp_Pnt( 5 * dX, 5 * dY, 0 ),
					new gp_Dir( 0, 0, 1 ), new gp_Dir( 1, 0, 0 ), new gp_Dir( -dY, dX, 0 ) ) );
			}
			return pointList;
		}

		private static void TestNormalCornerThreshold()
		{
			CheckNormalCornerThreshold( 4 );
			CheckNormalCornerThreshold( 5 );
			CheckNormalCornerThreshold( 90 );
		}

		private static void CheckNormalCornerThreshold( double dAngleDeg )
		{
			double[,] coordinates = { { 0, 0 }, { 2, 0 }, { 2, 4 }, { -2, 4 }, { -2, 0 } };
			double[,] tangents = { { 1, 0 }, { 0, 1 }, { -1, 0 }, { 0, -1 }, { 1, 0 } };
			List<CADPoint> pointList = new List<CADPoint>();
			for( int i = 0; i < 5; i++ ) {
				gp_Pnt point = new gp_Pnt( coordinates[ i, 0 ], coordinates[ i, 1 ], 0 );
				pointList.Add( CreatePlanarPoint( point, tangents, i ) );
			}

			double dAngleRad = dAngleDeg * Math.PI / 180;
			CADPoint incoming = new CADPoint(
				pointList[ 0 ].Point,
				new gp_Dir( 0, Math.Sin( dAngleRad ), Math.Cos( dAngleRad ) ),
				new gp_Dir( 1, 0, 0 ),
				new gp_Dir( 1, 0, 0 ) );
			pointList[ 4 ] = new CADPoint(
				pointList[ 4 ].Point,
				incoming.NormalVec_1st,
				incoming.NormalVec_2nd,
				incoming.TangentVec );
			Dictionary<CADPoint, CADPoint> connectPointMap = new Dictionary<CADPoint, CADPoint>();
			connectPointMap.Add( pointList[ 0 ], incoming );
			List<CADPoint> result = ContourOffsetHelper.ApplyOffset(
				pointList, connectPointMap, 0, 1, true, out List<int> indexMap );
			if( result == null || result.Count != 5 || indexMap[ 0 ] != 0
				|| result[ 0 ].Point.Distance( new gp_Pnt( 0, 0, 1 ) ) > 1e-7 ) {
				throw new InvalidOperationException(
					$"A {dAngleDeg}-degree normal change expanded a continuous-tangent corner." );
			}
		}

		private static void TestSizeCompensationFiltersNormalOnlyCorner()
		{
			double[,] coordinates = { { 0, 0 }, { 2, 0 }, { 2, 4 }, { -2, 4 }, { -2, 0 } };
			double[,] tangents = { { 1, 0 }, { 0, 1 }, { -1, 0 }, { 0, -1 }, { 1, 0 } };
			List<CADPoint> pointList = new List<CADPoint>();
			for( int i = 0; i < 5; i++ ) {
				gp_Pnt point = new gp_Pnt( coordinates[ i, 0 ], coordinates[ i, 1 ], 0 );
				pointList.Add( CreatePlanarPoint( point, tangents, i ) );
			}

			CADPoint incoming = new CADPoint(
				pointList[ 0 ].Point, new gp_Dir( 0, 1, 0 ), new gp_Dir( 1, 0, 0 ), new gp_Dir( 1, 0, 0 ) );
			pointList[ 4 ] = new CADPoint(
				pointList[ 4 ].Point, incoming.NormalVec_1st, incoming.NormalVec_2nd, incoming.TangentVec );
			Dictionary<CADPoint, CADPoint> connectPointMap = new Dictionary<CADPoint, CADPoint>();
			connectPointMap.Add( pointList[ 0 ], incoming );

			List<CADPoint> sizeResult = ContourOffsetHelper.ApplyOffset(
				pointList, connectPointMap, 0.1, 0, true, out List<int> sizeIndexMap );
			if( sizeResult == null || sizeResult.Count != 5 || sizeIndexMap[ 0 ] != 0
				|| sizeResult[ 0 ].Point.Distance( new gp_Pnt( 0, -0.1, 0 ) ) > 0.001 ) {
				throw new InvalidOperationException( "The size compensation baseline changed." );
			}

			List<CADPoint> result = ContourOffsetHelper.ApplyOffset(
				pointList, connectPointMap, 0.1, 1, true, out List<int> indexMap );
			if( result == null || result.Count != 5
				|| result[ 0 ].Point.Distance( new gp_Pnt( 0, -0.1, 1 ) ) > 1e-7
				|| indexMap[ 0 ] != 0 ) {
				throw new InvalidOperationException( "Size compensation expanded a continuous-tangent corner." );
			}
		}

		private static void TestCollapsedNormalContour()
		{
			List<CADPoint> pointList = CreateRadialPoints();
			foreach( double dOffset in new[] { -2.0, 0.0, 1.0 } ) {
				List<CADPoint> adjusted = ContourOffsetHelper.ApplyOffset(
					pointList, null, 0, dOffset, true, out List<int> indexMap );
				if( adjusted == null || adjusted.Count != pointList.Count ) {
					throw new InvalidOperationException( "The radial contour was not retained." );
				}
				for( int i = 0; i < adjusted.Count; i++ ) {
					if( Math.Abs( adjusted[ i ].Point.Distance( new gp_Pnt( 0, 0, 0 ) ) - ( 5 + dOffset ) ) > 0.001
						|| indexMap[ i ] != i ) {
						throw new InvalidOperationException( "The radial normal offset or index is incorrect." );
					}
				}
			}
			List<CADPoint> result = ContourOffsetHelper.ApplyOffset(
				pointList, null, 0, -6, true, out _ );
			if( result != null ) {
				throw new InvalidOperationException( "A fully collapsed contour must be rejected." );
			}
		}

		private static void TestInvalidOffsetInputs()
		{
			List<CADPoint> pointList = CreateRadialPoints();
			CheckInvalidOffset( null, 0, 1, true );
			CheckInvalidOffset( new List<CADPoint>(), 0, 1, true );
			CheckInvalidOffset( new List<CADPoint> { null }, 0, 1, true );
			foreach( double dInvalid in new[] { double.NaN, double.NegativeInfinity, double.PositiveInfinity } ) {
				CheckInvalidOffset( pointList, dInvalid, 1, true );
				CheckInvalidOffset( pointList, 0, dInvalid, true );
			}
		}

		// a straight open path of three and of two points moves sideways as a whole; the ends are not extended
		private static void TestOpenContourLines()
		{
			double[,] tangents = { { 1, 0 } };
			foreach( int nPointCount in new[] { 2, 3 } ) {
				List<CADPoint> pointList = new List<CADPoint>();
				double[,] expected = new double[ nPointCount, 2 ];
				for( int i = 0; i < nPointCount; i++ ) {
					double dX = 10.0 * i / ( nPointCount - 1 );
					pointList.Add( CreatePlanarPoint( new gp_Pnt( dX, 0, 0 ), tangents, 0 ) );
					expected[ i, 0 ] = dX;
				}
				foreach( double dSize in new[] { 1.0, -1.0 } ) {
					for( int i = 0; i < nPointCount; i++ ) {
						expected[ i, 1 ] = -dSize;
					}
					CheckOpenOffset( pointList, null, dSize, 0, expected, "open line" );
					CheckOpenOffset( pointList, null, dSize, 2, expected, "open line with normal" );
				}
			}
		}

		// an open polyline joins its corner as a closed path does: the outer side meets at the intersection, the inner
		// side is trimmed; a size compensation that would trim away an end fails and falls back to the original
		private static void TestOpenContourCorner()
		{
			double[,] tangents = { { 1, 0 }, { 0, 1 } };
			gp_Pnt corner = new gp_Pnt( 4, 0, 0 );
			CADPoint outgoing = CreatePlanarPoint( corner, tangents, 1 );
			List<CADPoint> pointList = new List<CADPoint>
			{
				CreatePlanarPoint( new gp_Pnt( 0, 0, 0 ), tangents, 0 ),
				outgoing,
				CreatePlanarPoint( new gp_Pnt( 4, 4, 0 ), tangents, 1 )
			};
			Dictionary<CADPoint, CADPoint> connectPointMap = new Dictionary<CADPoint, CADPoint>
			{
				{ outgoing, CreatePlanarPoint( corner, tangents, 0 ) }
			};
			double[,] outer = { { 0, -1 }, { 4, -1 }, { 5, -1 }, { 5, 0 }, { 5, 4 } };
			double[,] inner = { { 0, 1 }, { 3, 1 }, { 3, 4 } };
			CheckOpenOffset( pointList, connectPointMap, 1, 0, outer, "open corner, outer side" );
			CheckOpenOffset( pointList, connectPointMap, -1, 0, inner, "open corner, inner side" );
			CheckOpenOffset( pointList, connectPointMap, 1, 2, outer, "open corner with normal" );
			double[,] original = { { 0, 0 }, { 4, 0 }, { 4, 4 } };
			CheckOpenOffset( pointList, connectPointMap, -5, 0, original, "open corner reversing an end segment" );
		}

		// an open quarter arc keeps its radius change everywhere and its end angles
		private static void TestOpenContourArc()
		{
			List<CADPoint> pointList = CreatePlanarCirclePoints().GetRange( 0, 5 );
			foreach( double dSize in new[] { 1.0, -1.0 } ) {
				double dRadius = 5 + dSize;
				double[,] expected = new double[ pointList.Count, 2 ];
				for( int i = 0; i < pointList.Count; i++ ) {
					double dAngle = i * 2 * Math.PI / 16;
					expected[ i, 0 ] = dRadius * Math.Cos( dAngle );
					expected[ i, 1 ] = dRadius * Math.Sin( dAngle );
				}
				CheckOpenOffset( pointList, null, dSize, 0, expected, "open arc" );
				CheckOpenOffset( pointList, null, dSize, 2, expected, "open arc with normal" );
			}
		}

		// the result matches the expected XY, lifted by the normal compensation as on a closed path
		private static void CheckOpenOffset( List<CADPoint> pointList, Dictionary<CADPoint, CADPoint> connectPointMap,
			double dSize, double dNormal, double[,] expected, string szName )
		{
			List<CADPoint> result = ContourOffsetHelper.ApplyOffset(
				pointList, connectPointMap, dSize, dNormal, false, out List<int> indexMap );
			if( result == null || indexMap == null || result.Count != expected.GetLength( 0 ) ) {
				throw new InvalidOperationException( szName + ": compensation did not produce the expected points." );
			}
			for( int i = 0; i < result.Count; i++ ) {
				gp_Pnt point = result[ i ].Point;
				if( Math.Abs( point.X() - expected[ i, 0 ] ) > 0.001
					|| Math.Abs( point.Y() - expected[ i, 1 ] ) > 0.001
					|| Math.Abs( point.Z() - dNormal ) > 0.001 ) {
					throw new InvalidOperationException( string.Format(
						"{0}: point {1} is at ({2:F3}, {3:F3}, {4:F3}).", szName, i, point.X(), point.Y(), point.Z() ) );
				}
			}

			// the ends keep their original index
			if( indexMap[ 0 ] != 0 || indexMap[ indexMap.Count - 1 ] != pointList.Count - 1 ) {
				throw new InvalidOperationException( szName + ": the ends lost their original index." );
			}
		}

		private static void CheckInvalidOffset(
			List<CADPoint> pointList, double dSize, double dNormal, bool isClosed )
		{
			List<CADPoint> result = ContourOffsetHelper.ApplyOffset(
				pointList, null, dSize, dNormal, isClosed, out List<int> indexMap );
			if( result != null || indexMap != null ) {
				throw new InvalidOperationException( "Invalid compensation input was accepted." );
			}
		}

		private static void TestStandardPatterns()
		{
			DataManager manager = CreateDataManager();

			foreach( bool isReversed in new[] { false, true } ) {
				gp_Ax1 axis = new gp_Ax1( new gp_Pnt( 0, 0, 0 ), new gp_Dir( 0, 0, 1 ) );
				CraftData craft = new CraftData();
				craft.CompensatedDistance = 1;
				StdPatternCacheBase[] cacheArray = {
					new CircleCache( new CircleGeomData( axis, 10, 0, isReversed ), craft ),
					new RectangleCache( new RectangleGeomData( axis, 10, 12, 0, 0, isReversed ), craft ),
					new PolygonCache( new PolygonGeomData( axis, 5, 10, 0, 0, isReversed ), craft ),
					new RunwayCache( new RunwayGeomData( axis, 12, 10, 0, isReversed ), craft )
				};
				if( Math.Abs( ( (CircleGeomData)cacheArray[ 0 ].ComputeGeomData ).Diameter - 12 ) > 0.001
					|| Math.Abs( ( (RectangleGeomData)cacheArray[ 1 ].ComputeGeomData ).Width - 12 ) > 0.001
					|| Math.Abs( ( (RunwayGeomData)cacheArray[ 3 ].ComputeGeomData ).Width - 12 ) > 0.001 ) {
					throw new InvalidOperationException( "Standard pattern size compensation was not applied." );
				}
				double dExpectedPolygonSide = 10 + 2 * Math.Tan( Math.PI / 5 );
				if( Math.Abs( ( (PolygonGeomData)cacheArray[ 2 ].ComputeGeomData ).SideLength - dExpectedPolygonSide ) > 0.001 ) {
					throw new InvalidOperationException( "Polygon size compensation was not applied." );
				}
				foreach( StdPatternCacheBase cache in cacheArray ) {
					gp_Pnt refBefore = cache.RefPoint.Point;
					gp_Pnt startBefore = cache.KeyCADPointList[ 0 ].Point;
					foreach( double dNormal in new[] { 2.0, -2.0, 0.0 } ) {
						craft.NormalCompensatedDistance = dNormal;
						double dExpected = isReversed ? -dNormal : dNormal;
						gp_Pnt refAfter = cache.RefPoint.Point;
						gp_Pnt startAfter = cache.KeyCADPointList[ 0 ].Point;
						if( refAfter.Distance( refBefore.Translated( new gp_Vec( 0, 0, dExpected ) ) ) > 0.001
							|| startAfter.Distance( startBefore.Translated( new gp_Vec( 0, 0, dExpected ) ) ) > 0.001
							|| cache.MainPathPointList.Count < 2
							|| cache.MainPathPointList[ 0 ].Point.Distance(
								cache.MainPathPointList[ cache.MainPathPointList.Count - 1 ].Point ) > 0.001 ) {
							throw new InvalidOperationException( "Standard pattern normal compensation is inconsistent." );
						}
					}

				}
			}
		}

		private static void TestContourCacheCompensation()
		{
			double[,] coordinates = { { 0, 0 }, { 4, 0 }, { 4, 4 }, { 0, 4 } };
			double[,] tangents = { { 1, 0 }, { 0, 1 }, { -1, 0 }, { 0, -1 } };
			List<CADPoint> pointList = new List<CADPoint>();
			Dictionary<CADPoint, CADPoint> connectPointMap = new Dictionary<CADPoint, CADPoint>();
			for( int i = 0; i < 4; i++ ) {
				gp_Pnt point = new gp_Pnt( coordinates[ i, 0 ], coordinates[ i, 1 ], 0 );
				CADPoint outgoing = CreatePlanarPoint( point, tangents, i );
				pointList.Add( outgoing );
				connectPointMap.Add( outgoing, CreatePlanarPoint( point, tangents, ( i + 3 ) % 4 ) );
			}
			CraftData craft = new CraftData();
			craft.CompensatedDistance = 1;
			ContourCache cache = new ContourCache( new ContourGeomData( pointList, connectPointMap, true ), craft );
			craft.NormalCompensatedDistance = 2;
			List<CAMPoint> lead = cache.LeadInPointList;
			if( cache.TrsfCADPointList.Count != 12 || cache.MainPathPointList.Count != 13
				|| cache.TrsfCADPointList.Exists( point => Math.Abs( point.Point.Z() - 2 ) > 0.001 )
				|| cache.MainPathPointList.Exists( point => Math.Abs( point.Point.Z() - 2 ) > 0.001 ) ) {
				throw new InvalidOperationException( "The contour cache did not rebuild the compensated path." );
			}
			craft.SetToolVecReverse( true );
			if( cache.MainPathPointList.Exists( point => Math.Abs( point.Point.Z() - 2 ) > 0.001 ) ) {
				throw new InvalidOperationException( "Tool direction reversal changed the normal compensation." );
			}
			List<gp_Pnt> beforeTransform = cache.TrsfCADPointList.ConvertAll( point => point.Point );
			gp_Trsf transform = new gp_Trsf();
			transform.SetRotation( new gp_Ax1( new gp_Pnt( 0, 0, 0 ), new gp_Dir( 0, 1, 0 ) ), Math.PI / 2 );
			craft.CumulativeTrsfMatrix = transform;
			for( int i = 0; i < beforeTransform.Count; i++ ) {
				if( cache.TrsfCADPointList[ i ].Point.Distance( beforeTransform[ i ].Transformed( transform ) ) > 0.001 ) {
					throw new InvalidOperationException( "The transformed contour lost normal compensation." );
				}
			}
			List<CADPoint> radialPointList = CreateRadialPoints();
			CraftData radialCraft = new CraftData();
			ContourCache radialCache = new ContourCache(
				new ContourGeomData( radialPointList, new Dictionary<CADPoint, CADPoint>(), true ), radialCraft );
			radialCraft.NormalCompensatedDistance = -6;
			for( int i = 0; i < 2; i++ ) {
				List<CADPoint> fallbackList = radialCache.TrsfCADPointList;
				if( fallbackList.Count != radialPointList.Count ) {
					throw new InvalidOperationException( "The contour cache did not fall back after collapsed compensation." );
				}
				for( int j = 0; j < fallbackList.Count; j++ ) {
					if( fallbackList[ j ].Point.Distance( radialPointList[ j ].Point ) > 0.001 ) {
						throw new InvalidOperationException( "The contour cache fallback changed the original contour." );
					}
				}
			}
			radialCraft.NormalCompensatedDistance = 0;
			if( radialCache.TrsfCADPointList.Count != radialPointList.Count ) {
				throw new InvalidOperationException( "The contour cache did not recover after an invalid result." );
			}
		}

		private static void TestCompensationActionRejectsInvalidBatch()
		{
			DataManager manager = CreateDataManager();
			double[,] coordinates = { { 0, 0 }, { 4, 0 }, { 4, 4 }, { 0, 4 } };
			double[,] tangents = { { 1, 0 }, { 0, 1 }, { -1, 0 }, { 0, -1 } };
			List<CADPoint> pointList = new List<CADPoint>();
			for( int i = 0; i < 4; i++ ) {
				pointList.Add( CreatePlanarPoint(
					new gp_Pnt( coordinates[ i, 0 ], coordinates[ i, 1 ], 0 ), tangents, i ) );
			}
			CraftData firstCraft = new CraftData();
			CraftData secondCraft = new CraftData();
			firstCraft.NormalCompensatedDistance = 1;
			secondCraft.NormalCompensatedDistance = 1;
			ContourGeomData geomData = new ContourGeomData( pointList, new Dictionary<CADPoint, CADPoint>(), true );
			Dictionary<string, IObject> objectMap = manager.ObjectMap;
			ContourPathObject firstPath = new ContourPathObject( "first", null, geomData, firstCraft );
			objectMap.Add( "first", firstPath );
			objectMap.Add( "missing", new ContourPathObject( "missing", null, geomData, secondCraft ) );

			PathCompensationAction action = new PathCompensationAction(
				manager, new List<string> { "first", "missing" } );
			objectMap.Remove( "missing" );

			// the logger has no setter, so the field is replaced to read the log from a panel
			FieldInfo loggerField = typeof( MyApp ).GetField( "m_Logger", BindingFlags.Static | BindingFlags.NonPublic );
			object previousLogger = loggerField.GetValue( null );
			using( Panel panel = new Panel() ) {
				try {
					loggerField.SetValue( null, new LogHandler( panel ) );
					MethodInfo validate = typeof( PathCompensationAction ).GetMethod(
						"IsGeomConstraintExceedsLimit", BindingFlags.Instance | BindingFlags.NonPublic );
					PathCompensateDlg.CompensationData candidate = new PathCompensateDlg.CompensationData {
						NormalIncrement = 1
					};
					bool isRejected = (bool)validate.Invoke( action, new object[] { candidate } );
					if( !isRejected || panel.Controls.Count != 1
						|| !panel.Controls[ 0 ].Text.Contains( "missing" )
						|| firstCraft.NormalCompensatedDistance != 1 || secondCraft.NormalCompensatedDistance != 1 ) {
						throw new InvalidOperationException( "Missing geometry was not logged and rejected as a batch." );
					}

					ContourGeomData sizeContourGeomData = new ContourGeomData(
						CreatePlanarCirclePoints(), new Dictionary<CADPoint, CADPoint>(), true );
					ContourPathObject sizeContourPath = new ContourPathObject(
						"missing", null, sizeContourGeomData, secondCraft );
					objectMap.Add( "missing", sizeContourPath );
					candidate.ResetSize = true;
					candidate.ResetNormal = true;
					candidate.SizeIncrement = -6;
					candidate.NormalIncrement = 0;
					isRejected = (bool)validate.Invoke( action, new object[] { candidate } );
					if( isRejected || panel.Controls.Count != 1
						|| firstCraft.NormalCompensatedDistance != 1 || secondCraft.NormalCompensatedDistance != 1 ) {
						throw new InvalidOperationException( "Legacy size compensation was rejected." );
					}

					objectMap.Remove( "missing" );
					ContourGeomData radialGeomData = new ContourGeomData(
						CreateRadialPoints(), new Dictionary<CADPoint, CADPoint>(), true );
					ContourPathObject radialPath = new ContourPathObject( "missing", null, radialGeomData, secondCraft );
					objectMap.Add( "missing", radialPath );
					gp_Pnt firstPoint = firstPath.ContourCache.TrsfCADPointList[ 0 ].Point;
					gp_Pnt radialPoint = radialPath.ContourCache.TrsfCADPointList[ 0 ].Point;
					candidate.ResetSize = true;
					candidate.ResetNormal = false;
					candidate.NormalIncrement = -7;
					isRejected = (bool)validate.Invoke( action, new object[] { candidate } );
					if( !isRejected || panel.Controls.Count != 2
						|| firstCraft.NormalCompensatedDistance != 1 || secondCraft.NormalCompensatedDistance != 1
						|| firstPath.ContourCache.TrsfCADPointList[ 0 ].Point.Distance( firstPoint ) > 1e-7
						|| radialPath.ContourCache.TrsfCADPointList[ 0 ].Point.Distance( radialPoint ) > 1e-7 ) {
						throw new InvalidOperationException( "Collapsed compensation was not logged and rejected as a batch." );
					}
					TestUnsupportedStandardPatternRejection(
						manager, objectMap, geomData, firstCraft, secondCraft, panel );
				}
				finally {
					loggerField.SetValue( null, previousLogger );
				}
			}
		}

		private static void TestUnsupportedStandardPatternRejection(
			DataManager manager, Dictionary<string, IObject> objectMap, ContourGeomData geomData,
			CraftData firstCraft, CraftData secondCraft, Panel panel )
		{
			CircleGeomData circle = new CircleGeomData(
				new gp_Ax1( new gp_Pnt( 0, 0, 0 ), new gp_Dir( 0, 0, 1 ) ), 10, 0, false );
			ContourPathObject contour = new ContourPathObject( "pattern", null, geomData, secondCraft );
			CirclePathObject pattern = new CirclePathObject( "pattern", circle, secondCraft, contour );
			objectMap.Add( "pattern", pattern );

			// the action wires its dialog in Start, which needs the main window; the wiring is repeated here
			Type actionType = typeof( PathCompensationAction );
			PathCompensationAction action = new PathCompensationAction(
				manager, new List<string> { "first", "pattern" } );
			Type dialogType = typeof( PathCompensateDlg );
			using( PathCompensateDlg dialog = new PathCompensateDlg() ) {
				FieldInfo dialogField = actionType.GetField( "m_Dlg", BindingFlags.Instance | BindingFlags.NonPublic );
				dialogField.SetValue( action, dialog );
				dialog.IsGeomConstraintExceedsLimit =
					CreateActionDelegate<Func<PathCompensateDlg.CompensationData, bool>>(
						action, "IsGeomConstraintExceedsLimit" );
				dialog.Preview = CreateActionDelegate<Action<PathCompensateDlg.CompensationData>>(
					action, "PreviewCompensatedDist" );
				dialog.Confirm = CreateActionDelegate<Action<PathCompensateDlg.CompensationData>>(
					action, "ConfirmCompensatedDist" );
				NumericUpDown sizeInput = (NumericUpDown)dialogType.GetField(
					"m_numCompensate", BindingFlags.Instance | BindingFlags.NonPublic ).GetValue( dialog );
				NumericUpDown normalInput = (NumericUpDown)dialogType.GetField(
					"m_numNormalCompensate", BindingFlags.Instance | BindingFlags.NonPublic ).GetValue( dialog );
				MethodInfo preview = dialogType.GetMethod( "PreviewValues", BindingFlags.Instance | BindingFlags.NonPublic );
				MethodInfo confirm = dialogType.GetMethod(
					"m_btnConfirm_Click", BindingFlags.Instance | BindingFlags.NonPublic );
				int nPreviousLogs = panel.Controls.Count;

				sizeInput.Value = 0.25m;
				normalInput.Value = 1;
				preview.Invoke( dialog, null );
				if( panel.Controls.Count != nPreviousLogs
					|| firstCraft.CompensatedDistance != 0.25 || secondCraft.CompensatedDistance != 0.25
					|| firstCraft.NormalCompensatedDistance != 2 || secondCraft.NormalCompensatedDistance != 2 ) {
					throw new InvalidOperationException( "A supported pattern preview was not applied to the batch." );
				}

				// The production factory cannot create an unsupported standard pattern, so inject one after setup.
				typeof( StdPatternObjectBase ).GetField( "m_GeomData", BindingFlags.Instance | BindingFlags.NonPublic )
					.SetValue( pattern, new UnsupportedStandardPatternGeomData() );
				sizeInput.Value = 0.5m;
				normalInput.Value = 2;
				preview.Invoke( dialog, null );
				CheckUnsupportedPatternRejection(
					panel, nPreviousLogs + 1, dialog, sizeInput, normalInput, firstCraft, secondCraft );

				sizeInput.Value = 0.75m;
				normalInput.Value = 3;
				confirm.Invoke( dialog, new object[] { null, EventArgs.Empty } );
				CheckUnsupportedPatternRejection(
					panel, nPreviousLogs + 2, dialog, sizeInput, normalInput, firstCraft, secondCraft );
				dialogField.SetValue( action, null );
			}
		}

		// the action's dialog handlers are private
		private static T CreateActionDelegate<T>( PathCompensationAction action, string szMethodName ) where T : Delegate
		{
			MethodInfo method = typeof( PathCompensationAction ).GetMethod(
				szMethodName, BindingFlags.Instance | BindingFlags.NonPublic );
			return (T)Delegate.CreateDelegate( typeof( T ), action, method );
		}

		private static void CheckUnsupportedPatternRejection(
			Panel panel, int nExpectedLogs, Form dialog, NumericUpDown sizeInput, NumericUpDown normalInput,
			CraftData firstCraft, CraftData secondCraft )
		{
			if( panel.Controls.Count != nExpectedLogs ) {
				throw new InvalidOperationException( "Unsupported geometry did not produce the expected warning." );
			}
			Control logEntry = panel.Controls[ nExpectedLogs - 1 ];
			PropertyInfo role = logEntry.GetType().GetProperty( "Role" );
			if( role == null || role.GetValue( logEntry ).ToString() != "Warning" || !logEntry.Text.Contains( "pattern" )
				|| dialog.IsDisposed || sizeInput.Value != 0.25m || normalInput.Value != 1
				|| firstCraft.CompensatedDistance != 0.25 || secondCraft.CompensatedDistance != 0.25
				|| firstCraft.NormalCompensatedDistance != 2 || secondCraft.NormalCompensatedDistance != 2 ) {
				throw new InvalidOperationException( "Unsupported geometry was not logged and rejected as a batch." );
			}
		}

		private sealed class UnsupportedStandardPatternGeomData : StdPatternGeomDataBase
		{
			public override PathType PathType => PathType.Circle;

			public override IGeomData Clone()
			{
				return new UnsupportedStandardPatternGeomData();
			}
		}

		private static void TestNCOutput()
		{
			DataManager manager = CreateDataManager();
			double[,] coordinates = { { 0, 0 }, { 4, 0 }, { 4, 4 }, { 0, 4 } };
			double[,] tangents = { { 1, 0 }, { 0, 1 }, { -1, 0 }, { 0, -1 } };
			List<CADPoint> pointList = new List<CADPoint>();
			Dictionary<CADPoint, CADPoint> connectPointMap = new Dictionary<CADPoint, CADPoint>();
			for( int i = 0; i < 4; i++ ) {
				gp_Pnt point = new gp_Pnt( coordinates[ i, 0 ], coordinates[ i, 1 ], 0 );
				CADPoint outgoing = CreatePlanarPoint( point, tangents, i );
				pointList.Add( outgoing );
				connectPointMap.Add( outgoing, CreatePlanarPoint( point, tangents, ( i + 3 ) % 4 ) );
			}
			CraftData craft = new CraftData();
			craft.CompensatedDistance = 0.5;
			craft.LeadData = new LeadData( 1, 0, 90, 1, 0, 90 );
			craft.OverCutLength = 0.5;
			ContourPathObject path = new ContourPathObject(
				"nc-path", null, new ContourGeomData( pointList, connectPointMap, true ), craft );
			manager.ObjectMap.Add( "nc-path", path );
			manager.SetSortedPathIDList( new List<string> { "nc-path" } );

			foreach( double dAngle in new[] { 0.0, Math.PI / 6 } ) {
				gp_Trsf transform = new gp_Trsf();
				transform.SetRotation( new gp_Ax1( new gp_Pnt( 0, 0, 0 ), new gp_Dir( 1, 0, 0 ) ), dAngle );
				craft.CumulativeTrsfMatrix = transform;
				craft.NormalCompensatedDistance = 0;
				List<gp_Pnt> baseline = ReadNCCuttingPoints( manager );
				foreach( double dNormal in new[] { 2.0, -2.0, 0.0 } ) {
					craft.NormalCompensatedDistance = dNormal;
					List<gp_Pnt> actual = ReadNCCuttingPoints( manager );
					List<CAMPoint> expected = new List<CAMPoint>();
					ContourCache cache = path.ContourCache;
					expected.AddRange( cache.LeadInPointList );
					expected.AddRange( cache.MainPathPointList );
					expected.AddRange( cache.OverCutPointList );
					expected.AddRange( cache.LeadOutPointList );
					if( cache.LeadInPointList.Count == 0 || cache.OverCutPointList.Count == 0
						|| cache.LeadOutPointList.Count == 0
						|| actual.Count != expected.Count || actual.Count != baseline.Count ) {
						throw new InvalidOperationException( string.Format(
							"NC section mismatch: angle={0}, normal={1}, actual={2}, expected={3}, "
							+ "baseline={4}, leads={5}/{6}, overcut={7}.",
							dAngle, dNormal, actual.Count, expected.Count, baseline.Count,
							cache.LeadInPointList.Count, cache.LeadOutPointList.Count, cache.OverCutPointList.Count ) );
					}
					gp_Vec offset = new gp_Vec( 0, 0, dNormal ).Transformed( transform );
					for( int i = 0; i < actual.Count; i++ ) {
						if( actual[ i ].Distance( expected[ i ].Point ) > 0.001
							|| actual[ i ].Distance( baseline[ i ].Translated( offset ) ) > 0.001 ) {
							throw new InvalidOperationException( "NC cutting coordinates differ from the compensated path." );
						}
					}
				}
			}
			Console.WriteLine( "NC output: planar/tilted contours, leads and overcut, normal +2/-2/0 passed." );
		}

		private static List<gp_Pnt> ReadNCCuttingPoints( DataManager manager )
		{
			NCWriter writer = new NCWriter( manager );
			string szFile = Path.GetTempFileName();
			try {
				bool isSuccess = writer.ConvertSuccess( "CompensationCheck.nc", szFile, true, out string szError );
				if( !isSuccess ) {
					throw new InvalidOperationException( "NC export failed: " + szError );
				}
				List<gp_Pnt> pointList = new List<gp_Pnt>();
				foreach( string szLine in File.ReadLines( szFile ) ) {
					// The feed-tagged G01 is the approach move, not a cutting-path point.
					if( !szLine.StartsWith( "G01 " ) || szLine.EndsWith( " F@10088;" ) ) {
						continue;
					}
					Match match = Regex.Match( szLine, @"^G01 X(\S+) Y(\S+) Z(\S+) " );
					if( !match.Success ) {
						throw new InvalidOperationException( "Unrecognized NC cutting command: " + szLine );
					}
					pointList.Add( new gp_Pnt(
						double.Parse( match.Groups[ 1 ].Value, CultureInfo.CurrentCulture ),
						double.Parse( match.Groups[ 2 ].Value, CultureInfo.CurrentCulture ),
						double.Parse( match.Groups[ 3 ].Value, CultureInfo.CurrentCulture ) ) );
				}
				if( pointList.Count == 0 ) {
					throw new InvalidOperationException( "NC export contains no cutting commands." );
				}
				return pointList;
			}
			finally {
				File.Delete( szFile );
			}
		}

		private static void TestProjectSerialization()
		{
			DataManager manager = CreateDataManager();
			double[,] coordinates = { { 0, 0 }, { 4, 0 }, { 4, 4 }, { 0, 4 } };
			double[,] tangents = { { 1, 0 }, { 0, 1 }, { -1, 0 }, { 0, -1 } };
			List<CADPoint> pointList = new List<CADPoint>();
			Dictionary<CADPoint, CADPoint> connectPointMap = new Dictionary<CADPoint, CADPoint>();
			for( int i = 0; i < 4; i++ ) {
				gp_Pnt point = new gp_Pnt( coordinates[ i, 0 ], coordinates[ i, 1 ], 0 );
				CADPoint outgoing = CreatePlanarPoint( point, tangents, i );
				pointList.Add( outgoing );
				connectPointMap.Add( outgoing, CreatePlanarPoint( point, tangents, ( i + 3 ) % 4 ) );
			}
			CraftData craft = new CraftData();
			craft.CompensatedDistance = 1;
			craft.NormalCompensatedDistance = 2;
			ContourPathObject path = new ContourPathObject(
				"path", null, new ContourGeomData( pointList, connectPointMap, true ), craft );
			manager.ObjectMap.Add( "path", path );
			gp_Ax2 cylinderAxis = new gp_Ax2( new gp_Pnt( 0, 0, 0 ), new gp_Dir( 0, 0, 1 ) );
			PartObject part = new PartObject( "part", new BRepPrimAPI_MakeCylinder( cylinderAxis, 5, 1 ).Shape() );
			manager.ObjectMap.Add( "part", part );
			manager.PartIDList.Add( "part" );
			manager.SetSortedPathIDList( new List<string> { "path" } );
			DataManagerDTO dto = new DataManagerDTO( manager );
			XmlSerializer serializer = new XmlSerializer( typeof( DataManagerDTO ) );
			string szXml;
			using( StringWriter writer = new StringWriter() ) {
				serializer.Serialize( writer, dto );
				szXml = writer.ToString();
			}
			ContourPathObject restored = DeserializeProjectPath( serializer, szXml );
			if( restored.CraftData.CompensatedDistance != 1 || restored.CraftData.NormalCompensatedDistance != 2
				|| restored.ContourCache.TrsfCADPointList.Count != 12
				|| restored.ContourCache.TrsfCADPointList.Exists( point => Math.Abs( point.Point.Z() - 2 ) > 0.001 ) ) {
				throw new InvalidOperationException( "The project did not preserve compensated path data." );
			}
			XmlDocument oldXml = new XmlDocument();
			oldXml.LoadXml( szXml );
			XmlNode normalNode = oldXml.SelectSingleNode( "//ContourPathObjectDTO/CraftData/NormalCompensatedDistance" );
			if( normalNode == null ) {
				throw new InvalidOperationException( "The project did not serialize normal compensation." );
			}
			normalNode.ParentNode.RemoveChild( normalNode );
			restored = DeserializeProjectPath( serializer, oldXml.OuterXml );
			if( restored.CraftData.CompensatedDistance != 1 || restored.CraftData.NormalCompensatedDistance != 0
				|| restored.ContourCache.TrsfCADPointList.Exists( point => Math.Abs( point.Point.Z() ) > 0.001 ) ) {
				throw new InvalidOperationException( "The old project did not retain its size-only path." );
			}
		}

		private static ContourPathObject DeserializeProjectPath( XmlSerializer serializer, string szXml )
		{
			DataManagerDTO dto;
			using( StringReader reader = new StringReader( szXml ) ) {
				dto = (DataManagerDTO)serializer.Deserialize( reader );
			}
			dto.DataMgrDTO2Data( out Dictionary<string, IObject> objectMap, out _, out _, out _, out _, out _, out _,
				out _ );
			return (ContourPathObject)objectMap[ "path" ];
		}
	}
}
