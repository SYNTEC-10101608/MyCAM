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
	/// Picks the CAD points of a path (the transformed CAD points of a contour, the key CAD points of a standard
	/// pattern).
	/// </summary>
	internal sealed class IndexSelectComponent : IndexSelectComponentBase
	{
		public IndexSelectComponent( DataManager dataManager, Viewer viewer, TreeView treeView,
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
				return ( pathCache as ContourCache )?.TrsfCADPointList.Select( p => p.Point ).ToList()
					?? new List<gp_Pnt>();
			}

			if( DataGettingHelper.IsStdPattern( pathType ) ) {
				if( !DataGettingHelper.GetStdPatternCacheByID( szPathID, out IStdPatternCache stdPatternCache ) ) {
					return new List<gp_Pnt>();
				}
				return stdPatternCache.KeyCADPointList.Select( p => p.Point ).ToList() ?? new List<gp_Pnt>();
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

			return ( pathCache as ContourCache )?.OriginalIndexMap ?? new List<int>();
		}
	}
}
