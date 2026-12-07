using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using MyCAM.Data;
using MyCAM.PathCache;
using OCC.AIS;
using OCC.BRepBuilderAPI;
using OCC.gp;
using OCC.TopAbs;
using OCC.TopoDS;
using OCC.TopTools;
using OCCTool;
using OCCViewer;

namespace MyCAM.Editor
{
	/// <summary>
	/// Picks the CAM points of a path (the main path points of a contour without the generated ones, the key CAM
	/// points of a standard pattern).
	/// </summary>
	internal sealed class CAMIndexSelectComponent : IndexSelectComponentBase
	{
		public CAMIndexSelectComponent( DataManager dataManager, Viewer viewer, TreeView treeView,
			ViewManager viewManager, string pathID )
			: base( dataManager, viewer, treeView, viewManager, pathID )
		{
		}

		protected override List<gp_Pnt> GetPathPointList( string szPathID )
		{
			// get path type
			if( !DataGettingHelper.GetPathType( szPathID, out PathType pathType ) ) {
				return new List<gp_Pnt>();
			}

			if( pathType == PathType.Contour ) {
				if( !DataGettingHelper.GetPathCacheByID( szPathID, out IPathCache pathCache ) ) {
					return new List<gp_Pnt>();
				}

				return ( pathCache as ContourCache )?.MainPathPointList
					.Where( p => !SpecialPointIndex.IsGeneratedPointIndex( p.InitPathIndex ) )
					.Select( p => p.Point )
					.ToList() ?? new List<gp_Pnt>();
			}

			if( DataGettingHelper.IsStdPattern( pathType ) ) {
				if( !DataGettingHelper.GetStdPatternCacheByID( szPathID, out IStdPatternCache stdPatternCache ) ) {
					return new List<gp_Pnt>();
				}
				return stdPatternCache.KeyCAMPointList.Select( p => p.Point ).ToList() ?? new List<gp_Pnt>();
			}

			return new List<gp_Pnt>();
		}

		protected override List<int> GetIndexMap( string szPathID )
		{
			if( !DataGettingHelper.GetPathType( szPathID, out PathType pathType ) || pathType != PathType.Contour ) {
				return null;
			}

			if( !DataGettingHelper.GetPathCacheByID( szPathID, out IPathCache pathCache ) ) {
				return null;
			}

			return ( pathCache as ContourCache )?.MainPathPointList
					.Where( p => !SpecialPointIndex.IsGeneratedPointIndex( p.InitPathIndex ) )
					.Select( p => p.InitPathIndex )
					.ToList() ?? new List<int>();
		}
	}
}
