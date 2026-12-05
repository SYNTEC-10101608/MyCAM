using System;
using System.Collections.Generic;
using MyCAM.Data;

namespace MyCAM.Editor
{
	/// <summary>
	/// The single source of what each CAM entry accepts: entry enabling, entry validation and the selection
	/// constraint of the running action all come from here.
	/// </summary>
	internal sealed class CAMActionRule
	{
		/// <summary>
		/// The rule of an entry.
		/// </summary>
		/// <returns>False for an entry that has no rule (CAD and file entries).</returns>
		public static bool TryGet( EditActionType actionType, out CAMActionRule rule )
		{
			return m_RuleMap.TryGetValue( actionType, out rule );
		}

		/// <summary>
		/// Entry types with a rule.
		/// </summary>
		public static IEnumerable<EditActionType> ActionTypes => m_RuleMap.Keys;

		public EPathSelectionMode SelectionMode
		{
			get;
		}

		/// <summary>
		/// An entry that edits at once and starts no action.
		/// </summary>
		public bool IsOneShot
		{
			get;
		}

		/// <summary>
		/// Whether the entry can work on the path; a selection with any path it cannot work on disables the entry.
		/// </summary>
		public bool IsSupported( string szPathID )
		{
			return m_IsSupported( szPathID );
		}

		CAMActionRule( EPathSelectionMode selectionMode, bool isOneShot, Func<string, bool> isSupported )
		{
			SelectionMode = selectionMode;
			IsOneShot = isOneShot;
			m_IsSupported = isSupported;
		}

		static bool IsOpenContour( string szPathID )
		{
			return DataGettingHelper.GetPathType( szPathID, out PathType pathType ) && pathType == PathType.Contour
				&& DataGettingHelper.GetGeomDataByID( szPathID, out IGeomData geomData ) && geomData.IsClosed == false;
		}

		static bool IsFlyCut( string szPathID )
		{
			return DataGettingHelper.GetPathType( szPathID, out PathType pathType ) && pathType == PathType.FlyCutGroup;
		}

		static bool IsStandardPattern( string szPathID )
		{
			return SelectPathComponent.IsStdPatternPath( szPathID );
		}

		static bool IsHolePosture( string szPathID )
		{
			return SelectPathComponent.IsSpecialPath( szPathID );
		}

		static CAMActionRule Action( EPathSelectionMode selectionMode, Func<string, bool> isSupported )
		{
			return new CAMActionRule( selectionMode, false, isSupported );
		}

		static CAMActionRule OneShot( EPathSelectionMode selectionMode, Func<string, bool> isSupported )
		{
			return new CAMActionRule( selectionMode, true, isSupported );
		}

		static bool Any( string szPathID )
		{
			return true;
		}

		readonly Func<string, bool> m_IsSupported;

		// Spec 1.5: the start point and G code enter with several paths and switch to one inside the action
		static readonly Dictionary<EditActionType, CAMActionRule> m_RuleMap =
			new Dictionary<EditActionType, CAMActionRule>
		{
			{ EditActionType.RemovePath, OneShot( EPathSelectionMode.Multi, Any ) },
			{ EditActionType.TechLayer, OneShot( EPathSelectionMode.Multi, Any ) },
			{ EditActionType.ProcessPath, OneShot( EPathSelectionMode.Multi, Any ) },
			{ EditActionType.PathReverse,
				OneShot( EPathSelectionMode.Multi, id => !IsStandardPattern( id ) && !IsFlyCut( id ) ) },
			{ EditActionType.ToolVecReverse, OneShot( EPathSelectionMode.Multi, id => !IsStandardPattern( id ) ) },
			{ EditActionType.OptimizeIK, OneShot( EPathSelectionMode.None, Any ) },
			{ EditActionType.ConvertNC, OneShot( EPathSelectionMode.None, Any ) },
			{ EditActionType.StartPoint,
				Action( EPathSelectionMode.Multi, id => !IsOpenContour( id ) && !IsFlyCut( id ) ) },
			{ EditActionType.SetLead, Action( EPathSelectionMode.Multi,
				id => !IsOpenContour( id ) && !IsFlyCut( id ) ) },
			{ EditActionType.OverCut, Action( EPathSelectionMode.Multi,
				id => !IsOpenContour( id ) && !IsFlyCut( id ) ) },
			{ EditActionType.SetPattern,
				Action( EPathSelectionMode.Multi, id => !IsOpenContour( id ) && !IsFlyCut( id ) ) },
			{ EditActionType.FlyCut,
				Action( EPathSelectionMode.Multi, id => !IsOpenContour( id ) && !IsStandardPattern( id ) ) },
			{ EditActionType.SpecialToolVecEdit,
				Action( EPathSelectionMode.Multi, id => !IsOpenContour( id ) && !IsStandardPattern( id ) ) },
			{ EditActionType.ToolVec, Action( EPathSelectionMode.Single,
				id => !IsStandardPattern( id ) && !IsFlyCut( id ) && !IsHolePosture( id ) ) },
			{ EditActionType.MicroJoint,
				Action( EPathSelectionMode.Single, id => !IsStandardPattern( id ) && !IsFlyCut( id ) ) },
			{ EditActionType.RCorner,
				Action( EPathSelectionMode.Single, id => !IsStandardPattern( id ) && !IsFlyCut( id ) ) },
			{ EditActionType.ContourEdit,
				Action( EPathSelectionMode.Single, id => !IsStandardPattern( id ) && !IsFlyCut( id ) ) },
			{ EditActionType.SplitPath,
				Action( EPathSelectionMode.Single, id => !IsStandardPattern( id ) && !IsFlyCut( id ) ) },
			{ EditActionType.ExtendedGCode,
				Action( EPathSelectionMode.Multi, id => !IsStandardPattern( id ) && !IsFlyCut( id ) ) },
			{ EditActionType.SetTraverse, Action( EPathSelectionMode.Multi, Any ) },
			{ EditActionType.PathEdit, Action( EPathSelectionMode.Multi, Any ) },
			{ EditActionType.PathCompensation, Action( EPathSelectionMode.Multi, Any ) },
			{ EditActionType.SetEntryAndExitParam, Action( EPathSelectionMode.None, Any ) },
			{ EditActionType.ManualOrder, Action( EPathSelectionMode.None, Any ) },
			{ EditActionType.AutoSortPath, Action( EPathSelectionMode.None, Any ) },
			{ EditActionType.Measure, Action( EPathSelectionMode.None, Any ) },
			{ EditActionType.AddPath, Action( EPathSelectionMode.None, Any ) },
			{ EditActionType.ThreePointCalibration, Action( EPathSelectionMode.None, Any ) }
		};
	}
}
