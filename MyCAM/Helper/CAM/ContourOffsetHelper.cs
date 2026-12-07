using System;
using System.Collections.Generic;
using System.Linq;
using MyCAM.Data;
using OCC.gp;
using OCCTool;

namespace MyCAM.Helper
{
	public static class ContourOffsetHelper
	{
		/// <summary>
		/// Applies size compensation followed by compensation along the first normal.
		/// </summary>
		/// <returns>Null when the input is invalid or normal compensation cannot be produced.</returns>
		public static List<CADPoint> ApplyOffset(
			List<CADPoint> cadPointList,
			Dictionary<CADPoint, CADPoint> connectPointMap,
			double sizeDistance,
			double normalDistance,
			bool isClosed,
			out List<int> originalIndexMap )
		{
			originalIndexMap = null;
			if( cadPointList == null || cadPointList.Count == 0
				|| cadPointList.Any( point => point == null )
				|| double.IsNaN( sizeDistance ) || double.IsInfinity( sizeDistance )
				|| double.IsNaN( normalDistance ) || double.IsInfinity( normalDistance ) ) {
				return null;
			}

			bool hasNormalOffset = Math.Abs( normalDistance ) >= GEOM_TOLERANCE;
			bool hasSizeOffset = Math.Abs( sizeDistance ) >= GEOM_TOLERANCE;
			List<CADPoint> normalInputList = cadPointList;
			Dictionary<CADPoint, CADPoint> normalConnectPointMap = connectPointMap;
			List<int> sizeIndexMap = null;
			Dictionary<int, CornerSides> sizeCornerMap = null;
			bool isSizeOffsetApplied = false;

			if( hasSizeOffset ) {
				List<CADPoint> sizeResult = ApplyOffsetCore(
					cadPointList, connectPointMap, sizeDistance, isClosed, false, false,
					out sizeIndexMap, out sizeCornerMap, hasNormalOffset );
				if( sizeResult != null ) {
					normalInputList = sizeResult;
					isSizeOffsetApplied = true;
					originalIndexMap = sizeIndexMap;
					if( !hasNormalOffset ) {
						return sizeResult;
					}
					normalConnectPointMap = BuildSizeConnectPointMap( sizeResult, sizeCornerMap );
				}
			}

			List<CADPoint> normalResult = ApplyOffsetCore(
				normalInputList, normalConnectPointMap, normalDistance, isClosed, true, true,
				out List<int> normalIndexMap, out _ );
			if( normalResult == null ) {
				originalIndexMap = null;
				return null;
			}

			originalIndexMap = isSizeOffsetApplied
				? normalIndexMap.Select( nIndex => nIndex < 0 ? nIndex : sizeIndexMap[ nIndex ] ).ToList()
				: normalIndexMap;
			return normalResult;
		}

		static List<CADPoint> ApplyOffsetCore(
			List<CADPoint> cadPointList,
			Dictionary<CADPoint, CADPoint> connectPointMap,
			double offsetDistance,
			bool isClosed,
			bool isNormalOffset,
			bool rejectFullyCollapsed,
			out List<int> originalIndexMap,
			out Dictionary<int, CornerSides> joinedCornerMap,
			bool trackJoinedCorners = false )
		{
			originalIndexMap = null;
			joinedCornerMap = null;

			// invalid input
			if( cadPointList == null || cadPointList.Count == 0 ) {
				return cadPointList;
			}

			// no offset
			if( Math.Abs( offsetDistance ) < GEOM_TOLERANCE ) {
				originalIndexMap = Enumerable.Range( 0, cadPointList.Count ).ToList();
				return cadPointList.Select( p => p.Clone() ).ToList();
			}

			// Step A: find corner indices from ConnectPointMap
			Dictionary<int, CADPoint> cornerConnectMap = BuildCornerIndexMap( cadPointList, connectPointMap, isClosed );

			// Step B: 5-degree check to filter out false corners
			FilterFalseCorners( cadPointList, cornerConnectMap );

			// Step C: offset all points, expanding corners into 2 points
			List<OffsetPoint> offsetPoints = BuildOffsetPointList( cadPointList, cornerConnectMap, offsetDistance, isNormalOffset );
			OffsetContext context = new OffsetContext( isClosed );
			if( offsetPoints.Count < context.MinPointCount ) {
				return null;
			}

			// Step D: detect collapsed arc regions and mark as corner pairs
			if( !DetectCollapsedArcs( ref offsetPoints, rejectFullyCollapsed, context ) ) {
				return null;
			}

			// Step E: resolve corner intersections
			if( !ResolveCornerIntersections( ref offsetPoints, trackJoinedCorners, context ) ) {
				return null;
			}

			// Step F: mark duplicate points as removed
			if( !MarkDuplicatePoints( ref offsetPoints, context ) ) {
				return null;
			}

			// Step G: collect surviving points and their original index mapping
			List<CADPoint> result = new List<CADPoint>();
			List<int> indexMap = new List<int>();
			Dictionary<int, CornerSides> cornerMap = trackJoinedCorners ? new Dictionary<int, CornerSides>() : null;
			for( int i = 0; i < offsetPoints.Count; i++ ) {
				if( !offsetPoints[ i ].IsRemoved ) {
					if( trackJoinedCorners && offsetPoints[ i ].JoinedSides != null ) {
						cornerMap.Add( result.Count, offsetPoints[ i ].JoinedSides );
					}
					result.Add( offsetPoints[ i ].Point );
					indexMap.Add( offsetPoints[ i ].OriginalIndex );
				}
			}

			// result points count validation
			if( result.Count < context.MinPointCount ) {
				return null;
			}
			originalIndexMap = indexMap;
			joinedCornerMap = cornerMap;
			return result;
		}

		private static Dictionary<CADPoint, CADPoint> BuildSizeConnectPointMap(
			List<CADPoint> sizePointList, Dictionary<int, CornerSides> sizeCornerMap )
		{
			Dictionary<CADPoint, CADPoint> connectPointMap = new Dictionary<CADPoint, CADPoint>();
			foreach( KeyValuePair<int, CornerSides> entry in sizeCornerMap ) {
				int nIndex = entry.Key;
				gp_Pnt position = sizePointList[ nIndex ].Point;
				CADPoint outgoing = CopyDirectionsAt( entry.Value.Outgoing, position );
				sizePointList[ nIndex ] = outgoing;
				connectPointMap.Add( outgoing, CopyDirectionsAt( entry.Value.Incoming, position ) );
			}
			return connectPointMap;
		}

		private static CADPoint CopyDirectionsAt( CADPoint point, gp_Pnt position )
		{
			return new CADPoint( position, point.NormalVec_1st, point.NormalVec_2nd, point.TangentVec );
		}

		#region Step A: Build corner index map

		static Dictionary<int, CADPoint> BuildCornerIndexMap(
			List<CADPoint> cadPointList,
			Dictionary<CADPoint, CADPoint> connectPointMap,
			bool isClosed )
		{
			Dictionary<int, CADPoint> cornerMap = new Dictionary<int, CADPoint>();
			if( connectPointMap == null || connectPointMap.Count == 0 ) {
				return cornerMap;
			}

			for( int i = 0; i < cadPointList.Count; i++ ) {
				// the ends of an open path are offset along their own normal, never joined as a corner
				bool isOpenEnd = !isClosed && ( i == 0 || i == cadPointList.Count - 1 );
				if( !isOpenEnd && connectPointMap.ContainsKey( cadPointList[ i ] ) ) {
					cornerMap[ i ] = connectPointMap[ cadPointList[ i ] ];
				}
			}
			return cornerMap;
		}

		#endregion

		#region Step B: Filter false corners (tangent change < threshold)

		static void FilterFalseCorners(
			List<CADPoint> cadPointList,
			Dictionary<int, CADPoint> cornerConnectMap )
		{
			List<int> falseCorners = new List<int>();
			foreach( var kvp in cornerConnectMap ) {
				int cornerIndex = kvp.Key;
				CADPoint incomingPoint = kvp.Value;
				CADPoint outgoingPoint = cadPointList[ cornerIndex ];

				double angleDeg = GetAngleBetweenDirs( incomingPoint.TangentVec, outgoingPoint.TangentVec );
				if( angleDeg < CORNER_ANGLE_THRESHOLD_DEG ) {
					falseCorners.Add( cornerIndex );
				}
			}
			foreach( int idx in falseCorners ) {
				cornerConnectMap.Remove( idx );
			}
		}

		#endregion

		#region Step C: Build offset point list

		static List<OffsetPoint> BuildOffsetPointList(
			List<CADPoint> cadPointList,
			Dictionary<int, CADPoint> cornerConnectMap,
			double offsetDistance,
			bool isNormalOffset )
		{
			// to record all data needed for offset process
			List<OffsetPoint> result = new List<OffsetPoint>();

			// offset each point
			for( int i = 0; i < cadPointList.Count; i++ ) {

				// the point is a corner
				if( cornerConnectMap.ContainsKey( i ) ) {

					// by cureent design, the souce point of corner is always the outgoing point, and the incoming point is from ConnectPointMap
					CADPoint incomingPoint = cornerConnectMap[ i ];
					CADPoint outgoingPoint = cadPointList[ i ];

					// Equal normal displacements retain the original corner without creating a coincident pair.
					if( isNormalOffset && HasSameNormal( incomingPoint, outgoingPoint ) ) {
						CADPoint offsetPoint = OffsetSinglePoint( outgoingPoint, offsetDistance, true );
						result.Add( new OffsetPoint( offsetPoint, i, false, false, INVALID_CORNER_INDEX ) );
						continue;
					}

					// add offset incoming point first (corner, incoming)
					CADPoint offsetIncoming = OffsetSinglePoint( incomingPoint, offsetDistance, isNormalOffset );
					result.Add( new OffsetPoint( offsetIncoming, SpecialPointIndex.OFFSET_GENERATED_POINT_INDEX, true, false, i ) );

					// add offset outgoing point second (corner, outgoing)
					CADPoint offsetOutgoing = OffsetSinglePoint( outgoingPoint, offsetDistance, isNormalOffset );
					result.Add( new OffsetPoint( offsetOutgoing, SpecialPointIndex.OFFSET_GENERATED_POINT_INDEX, true, true, i ) );
				}

				// the point is not a corner, just offset normally
				else {
					CADPoint offsetPoint = OffsetSinglePoint( cadPointList[ i ], offsetDistance, isNormalOffset );
					result.Add( new OffsetPoint( offsetPoint, i, false, false, INVALID_CORNER_INDEX ) );
				}
			}
			return result;
		}

		static bool HasSameNormal( CADPoint first, CADPoint second )
		{
			gp_Dir firstNormal = first.NormalVec_1st;
			gp_Dir secondNormal = second.NormalVec_1st;
			return Math.Abs( firstNormal.X() - secondNormal.X() ) < NORMAL_DIRECTION_TOLERANCE
				&& Math.Abs( firstNormal.Y() - secondNormal.Y() ) < NORMAL_DIRECTION_TOLERANCE
				&& Math.Abs( firstNormal.Z() - secondNormal.Z() ) < NORMAL_DIRECTION_TOLERANCE;
		}

		static CADPoint OffsetSinglePoint( CADPoint point, double distance, bool isNormalOffset )
		{
			gp_Vec tangent = new gp_Vec( point.TangentVec );
			gp_Vec normal = new gp_Vec( point.NormalVec_1st );
			gp_Vec offsetDir = isNormalOffset ? normal : tangent.Crossed( normal );

			double mag = offsetDir.Magnitude();
			if( mag < GEOM_TOLERANCE ) {
				return point.Clone();
			}
			offsetDir.Normalize();

			gp_Vec displacement = offsetDir * distance;
			CADPoint result = point.Clone();
			result.Translate( displacement );
			return result;
		}

		#endregion

		#region Step D: Detect collapsed arc regions

		static bool DetectCollapsedArcs( ref List<OffsetPoint> points, bool rejectFullyCollapsed,
			OffsetContext context )
		{
			int count = points.Count;
			if( count < context.MinPointCount ) {
				return false;
			}

			// compute "leaving direction flipped" flag for each alive point
			bool[] isFlipped = new bool[ count ];
			int nFlippedPointCount = 0;
			for( int i = 0; i < count; i++ ) {

				// should not happened in current design, just a safety check
				if( points[ i ].IsRemoved ) {
					isFlipped[ i ] = false;
					continue;
				}
				int nextIdx = FindNextAlive( points, i, context );
				if( nextIdx < 0 ) {
					isFlipped[ i ] = false;
					continue;
				}
				gp_Vec actualDir = new gp_Vec( points[ i ].Point.Point, points[ nextIdx ].Point.Point );
				if( actualDir.Magnitude() < GEOM_TOLERANCE ) {
					isFlipped[ i ] = false;
					continue;
				}
				gp_Vec storedTangent = new gp_Vec( points[ i ].Point.TangentVec );
				double dot = actualDir.Dot( storedTangent );
				isFlipped[ i ] = dot < 0;
				if( isFlipped[ i ] ) {
					nFlippedPointCount++;
				}
			}

			// the last point of an open path leaves along no segment
			int nSegmentCount = context.IsClosed ? count : count - 1;
			if( rejectFullyCollapsed && nFlippedPointCount == nSegmentCount ) {
				return false;
			}

			// find collapsed regions based on flipped flags (Pin is the first flipped point, Pout is the first non-flipped point)
			List<Tuple<int, int>> collapsedRegions = FindCollapsedRegions( points, isFlipped, context );

			// process each collapsed region
			foreach( var region in collapsedRegions ) {
				int pinIdx = region.Item1;
				int poutIdx = region.Item2;
				MarkCollapsedRegion( points, pinIdx, poutIdx, context );
			}

			return points.Count( p => !p.IsRemoved ) >= context.MinPointCount;
		}

		static List<Tuple<int, int>> FindCollapsedRegions( List<OffsetPoint> points, bool[] isFlipped,
			OffsetContext context )
		{
			// tuple(in, out)
			List<Tuple<int, int>> regions = new List<Tuple<int, int>>();
			int count = points.Count;

			// find a starting point that is alive and not flipped (to avoid starting inside a collapsed region);
			// an open path is scanned from its first point, and its last point is never flipped
			int startScan = -1;
			for( int i = 0; i < count; i++ ) {

				// in current design, there should be no removed point at this stage, just a safety check
				bool isStart = !context.IsClosed || !isFlipped[ i ];
				if( !points[ i ].IsRemoved && isStart ) {
					startScan = i;
					break;
				}
			}
			if( startScan < 0 ) {

				// all points flipped: entire path collapsed
				return regions;
			}

			// scan circularly from startScan
			const int NORMAL_STATE_INDEX = -1;
			int pinIdx = NORMAL_STATE_INDEX;
			int scanned = 0;
			int current = startScan;

			int nScanCount = context.IsClosed ? count : count - startScan;
			while( scanned < nScanCount ) {

				// in current design, there should be no removed point at this stage, just a safety check
				if( points[ current ].IsRemoved ) {
					current = ( current + 1 ) % count;
					scanned++;
					continue;
				}

				if( pinIdx == NORMAL_STATE_INDEX ) {

					// NORMAL state: looking for collapse start
					if( isFlipped[ current ] ) {

						// current is Pin (its leaving edge is flipped)
						pinIdx = current;
					}
				}
				else {

					// COLLAPSED state: looking for collapse end
					if( !isFlipped[ current ] ) {

						// current point is Pout (it has flipped arrival but valid leaving)
						regions.Add( new Tuple<int, int>( pinIdx, current ) );
						pinIdx = NORMAL_STATE_INDEX;
					}
				}

				current = ( current + 1 ) % count;
				scanned++;
			}

			// if we ended in collapsed state, the region wraps around; an open path does not wrap
			if( pinIdx != NORMAL_STATE_INDEX && context.IsClosed ) {

				// pout is the first non-flipped alive point we started scanning from
				regions.Add( new Tuple<int, int>( pinIdx, startScan ) );
			}

			return regions;
		}

		static void MarkCollapsedRegion( List<OffsetPoint> points, int pinIdx, int poutIdx, OffsetContext context )
		{
			// determine the InheritedCornerIndex from the outgoing point (consistent with Step C convention)
			int cornerIdx = points[ poutIdx ].OriginalIndex;

			// should not happened in current design, just a safety check
			if( cornerIdx == SpecialPointIndex.OFFSET_GENERATED_POINT_INDEX ) {
				cornerIdx = points[ poutIdx ].InheritedCornerIndex;
			}

			// mark Pin as corner incoming
			points[ pinIdx ].IsCorner = true;
			points[ pinIdx ].IsOutgoing = false;
			points[ pinIdx ].InheritedCornerIndex = cornerIdx;

			// mark Pout as corner outgoing
			points[ poutIdx ].IsCorner = true;
			points[ poutIdx ].IsOutgoing = true;
			points[ poutIdx ].InheritedCornerIndex = cornerIdx;

			// remove all points between Pin and Pout (exclusive, circular)
			int current = FindNextAlive( points, pinIdx, context );
			while( current != IVALID_SEARCH_INDEX && current != poutIdx ) {
				points[ current ].IsRemoved = true;
				current = FindNextAlive( points, current, context );
				if( current == pinIdx ) {
					break;
				}
			}
		}

		#endregion

		#region Step E: Resolve corner intersections

		static bool ResolveCornerIntersections( ref List<OffsetPoint> points, bool trackJoinedCorners,
			OffsetContext context )
		{
			int maxIterations = points.Count * MAX_ITERATION_FACTOR;
			int iteration = 0;

			while( iteration < maxIterations ) {
				iteration++;

				// to check if we need a next iteration
				bool foundUnresolved = false;

				// solve each corner pair
				for( int i = 0; i < points.Count; i++ ) {

					// find the out going index
					if( points[ i ].IsRemoved || !points[ i ].IsCorner || !points[ i ].IsOutgoing ) {
						continue;
					}

					// find the corresponding incoming index
					int incomingIdx = FindPrevAlive( points, i, context );
					if( incomingIdx < 0 || !points[ incomingIdx ].IsCorner || points[ incomingIdx ].IsOutgoing ) {
						continue;
					}

					// find the corresponding previous of oincoming and next of outgoing; at the ends of an open path
					// there is none, and the side runs along the end point's own tangent
					int prevOfIncoming = FindPrevAlive( points, incomingIdx, context );
					int nextOfOutgoing = FindNextAlive( points, i, context );
					bool isIncomingEnd = prevOfIncoming < 0;
					bool isOutgoingEnd = nextOfOutgoing < 0;
					if( context.IsClosed && ( isIncomingEnd || isOutgoingEnd ) ) {
						continue;
					}

					// i is the out going index
					gp_Pnt p2 = points[ incomingIdx ].Point.Point;
					gp_Pnt p3 = points[ i ].Point.Point;
					gp_Pnt p1 = isIncomingEnd
						? p2.Translated( new gp_Vec( points[ incomingIdx ].Point.TangentVec ).Reversed() )
						: points[ prevOfIncoming ].Point.Point;
					gp_Pnt p4 = isOutgoingEnd
						? p3.Translated( new gp_Vec( points[ i ].Point.TangentVec ) )
						: points[ nextOfOutgoing ].Point.Point;

					// for the definition of API，we need to put line2 as P4-P3
					gp_Pnt intersection = GeometryTool.FindIntersectPoint(
						p1, p2, p4, p3,
						out IntersectType typeL1, out IntersectType typeL2 );
					OffsetPoint incoming = points[ incomingIdx ];
					OffsetPoint outgoing = points[ i ];
					CornerTrim trim = incoming.Trim == outgoing.Trim ? incoming.Trim : null;

					// basicly should not happened, just a safety check
					if( typeL1 == IntersectType.NoIntersect ) {
						// Deduplication keeps the incoming point if these two ends coincide.
						double dCornerGap = p2.Distance( p3 );
						if( trackJoinedCorners && dCornerGap < DUPLICATE_POINT_TOLERANCE ) {
							incoming.JoinedSides = new CornerSides( incoming.Point, outgoing.Point );
						}
						points[ incomingIdx ].IsCorner = false;
						points[ i ].IsCorner = false;
						foundUnresolved = true;
						continue;
					}


					// the convex corner
					if( typeL1 == IntersectType.Extend && typeL2 == IntersectType.Extend ) {

						// insert a new point at the intersection
						double distFromIncoming = points[ incomingIdx ].Point.Point.Distance( intersection );
						double distFromOutgoing = points[ i ].Point.Point.Distance( intersection );
						double t = ( distFromIncoming + distFromOutgoing ) > GEOM_TOLERANCE
							? distFromIncoming / ( distFromIncoming + distFromOutgoing )
							: CORNER_INTERPOLATION_PARAM;
						CADPoint interpPoint = InterpolateCADPoint(
							points[ incomingIdx ].Point, points[ i ].Point, t, intersection );

						// the new point inherits the corner index from the outgoing point
						int inheritedIdx = points[ i ].InheritedCornerIndex;
						OffsetPoint insertedPoint = new OffsetPoint( interpPoint, inheritedIdx, false, false, inheritedIdx );

						// Only a single replacement for both trimmed ends carries both directions forward.
						if( trim != null && trim.IncomingTrimmed && trim.OutgoingTrimmed ) {
							insertedPoint.JoinedSides = new CornerSides( incoming.Point, outgoing.Point );
						}

						// mark corner pair as resolved, keep them alive
						points[ incomingIdx ].IsCorner = false;
						points[ i ].IsCorner = false;

						// insert intersection point between incoming and outgoing
						points.Insert( i, insertedPoint );
						foundUnresolved = true;
						break;
					}

					// the concave corner
					else {
						bool trimIncoming = typeL1 == IntersectType.Inbetween || typeL1 == IntersectType.ReverseExtend;
						bool trimOutgoing = typeL2 == IntersectType.Inbetween || typeL2 == IntersectType.ReverseExtend;

						// the corner would eat an end of the open path, which is never moved or dropped
						if( ( trimIncoming && isIncomingEnd ) || ( trimOutgoing && isOutgoingEnd ) ) {
							return false;
						}
						if( trackJoinedCorners && ( trimIncoming || trimOutgoing ) ) {
							trim = trim ?? new CornerTrim();
							trim.IncomingTrimmed |= trimIncoming;
							trim.OutgoingTrimmed |= trimOutgoing;
							points[ trimIncoming ? prevOfIncoming : incomingIdx ].Trim = trim;
							points[ trimOutgoing ? nextOfOutgoing : i ].Trim = trim;
						}

						// L1 self-intersection: remove incoming, promote prevOfIncoming as new corner incoming
						if( trimIncoming ) {
							points[ incomingIdx ].IsRemoved = true;
							points[ prevOfIncoming ].IsCorner = true;
							points[ prevOfIncoming ].IsOutgoing = false;
							points[ prevOfIncoming ].InheritedCornerIndex = points[ incomingIdx ].InheritedCornerIndex;
						}

						// L2 self-intersection: remove outgoing, promote nextOfOutgoing as new corner outgoing
						if( trimOutgoing ) {
							points[ i ].IsRemoved = true;
							points[ nextOfOutgoing ].IsCorner = true;
							points[ nextOfOutgoing ].IsOutgoing = true;
							points[ nextOfOutgoing ].InheritedCornerIndex = points[ i ].InheritedCornerIndex;
						}

						foundUnresolved = true;
						break;
					}
				}

				if( !foundUnresolved ) {
					break;
				}

				if( points.Count( p => !p.IsRemoved ) < context.MinPointCount ) {
					return false;
				}
			}

			return points.Count( p => !p.IsRemoved ) >= context.MinPointCount;
		}

		static int FindPrevAlive( List<OffsetPoint> points, int currentIdx, OffsetContext context )
		{
			int count = points.Count;
			for( int step = 1; step < count; step++ ) {
				int idx = currentIdx - step;

				// an open path has nothing before its first point
				if( idx < 0 && !context.IsClosed ) {
					break;
				}
				idx = ( idx + count ) % count;
				if( !points[ idx ].IsRemoved ) {
					return idx;
				}
			}
			return IVALID_SEARCH_INDEX;
		}

		static int FindNextAlive( List<OffsetPoint> points, int currentIdx, OffsetContext context )
		{
			int count = points.Count;
			for( int step = 1; step < count; step++ ) {
				int idx = currentIdx + step;

				// an open path has nothing after its last point
				if( idx >= count && !context.IsClosed ) {
					break;
				}
				idx %= count;
				if( !points[ idx ].IsRemoved ) {
					return idx;
				}
			}
			return IVALID_SEARCH_INDEX;
		}

		#endregion

		#region Step F: Mark duplicate points

		static bool MarkDuplicatePoints( ref List<OffsetPoint> points, OffsetContext context )
		{
			if( points == null || points.Count <= 1 ) {
				return false;
			}

			int count = points.Count;
			for( int i = 0; i < count; i++ ) {
				if( points[ i ].IsRemoved ) {
					continue;
				}
				while( true ) {
					int nextIdx = FindNextAlive( points, i, context );
					if( nextIdx < 0 || nextIdx == i ) {
						break;
					}
					double dist = points[ i ].Point.Point.Distance( points[ nextIdx ].Point.Point );
					if( dist < DUPLICATE_POINT_TOLERANCE ) {
						// Keep the outer directions when deduplication merges joined corners.
						CornerSides retainedSides = points[ i ].JoinedSides;
						CornerSides duplicateSides = points[ nextIdx ].JoinedSides;
						if( duplicateSides != null ) {
							points[ i ].JoinedSides = retainedSides == null
								? duplicateSides
								: new CornerSides( retainedSides.Incoming, duplicateSides.Outgoing );
						}
						points[ nextIdx ].IsRemoved = true;
					}
					else {
						break;
					}
				}
			}

			return points.Count( p => !p.IsRemoved ) >= context.MinPointCount;
		}

		#endregion

		#region Utilities

		static CADPoint InterpolateCADPoint( CADPoint a, CADPoint b, double t, gp_Pnt overridePosition )
		{
			gp_Dir normal1st = LerpDir( a.NormalVec_1st, b.NormalVec_1st, t );
			gp_Dir normal2nd = LerpDir( a.NormalVec_2nd, b.NormalVec_2nd, t );
			gp_Dir tangent = LerpDir( a.TangentVec, b.TangentVec, t );

			return new CADPoint( overridePosition, normal1st, normal2nd, tangent );
		}

		static gp_Dir LerpDir( gp_Dir a, gp_Dir b, double t )
		{
			double x = a.X() * ( 1.0 - t ) + b.X() * t;
			double y = a.Y() * ( 1.0 - t ) + b.Y() * t;
			double z = a.Z() * ( 1.0 - t ) + b.Z() * t;
			double mag = Math.Sqrt( x * x + y * y + z * z );
			if( mag < GEOM_TOLERANCE ) {
				return new gp_Dir( a.XYZ() );
			}
			return new gp_Dir( x / mag, y / mag, z / mag );
		}

		static double GetAngleBetweenDirs( gp_Dir a, gp_Dir b )
		{
			double dot = a.X() * b.X() + a.Y() * b.Y() + a.Z() * b.Z();
			dot = Math.Max( -1.0, Math.Min( 1.0, dot ) );
			return Math.Acos( dot ) * 180.0 / Math.PI;
		}

		#endregion

		#region Internal types

		private sealed class CornerSides
		{
			public CornerSides( CADPoint incoming, CADPoint outgoing )
			{
				Incoming = incoming;
				Outgoing = outgoing;
			}

			public readonly CADPoint Incoming;
			public readonly CADPoint Outgoing;
		}

		// whether neighbors wrap around, and how few points still make a path
		private sealed class OffsetContext
		{
			public OffsetContext( bool isClosed )
			{
				IsClosed = isClosed;
				MinPointCount = isClosed ? MIN_VALID_POINT_COUNT : MIN_VALID_OPEN_POINT_COUNT;
			}

			public readonly bool IsClosed;
			public readonly int MinPointCount;
		}

		private sealed class CornerTrim
		{
			public bool IncomingTrimmed;
			public bool OutgoingTrimmed;
		}

		class OffsetPoint
		{
			public OffsetPoint( CADPoint point, int originalIndex, bool isCorner, bool isOutgoing, int inheritedCornerIndex )
			{
				Point = point;
				OriginalIndex = originalIndex;
				IsCorner = isCorner;
				IsOutgoing = isOutgoing;
				IsRemoved = false;
				InheritedCornerIndex = inheritedCornerIndex;
			}

			public CADPoint Point;
			public int OriginalIndex;
			public int InheritedCornerIndex;
			public bool IsCorner;
			public bool IsOutgoing;
			public bool IsRemoved;
			public CornerTrim Trim;
			public CornerSides JoinedSides;
		}

		#endregion

		#region Constants

		const int INVALID_CORNER_INDEX = -3;
		const int IVALID_SEARCH_INDEX = -1;
		const double GEOM_TOLERANCE = 1e-3;
		const double DUPLICATE_POINT_TOLERANCE = 1e-3;
		const double CORNER_ANGLE_THRESHOLD_DEG = 5.0;
		const double NORMAL_DIRECTION_TOLERANCE = 1e-12;
		const double CORNER_INTERPOLATION_PARAM = 0.5;
		const int MIN_VALID_POINT_COUNT = 3;
		const int MIN_VALID_OPEN_POINT_COUNT = 2;
		const int MAX_ITERATION_FACTOR = 100;

		#endregion
	}
}
