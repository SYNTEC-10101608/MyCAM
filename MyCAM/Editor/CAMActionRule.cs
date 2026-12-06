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

		/// <summary>
		/// How many selected paths the entry works on. The entry is pressable whatever the count; pressing it checks
		/// the count, and the running action limits the selection to it. An action with two modes (start point, G
		/// code) is <see cref="EPathSelectionMode.Multi"/> here and switches to single inside.
		/// </summary>
		public EPathSelectionMode SelectionMode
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

		CAMActionRule( EPathSelectionMode selectionMode, Func<string, bool> isSupported )
		{
			SelectionMode = selectionMode;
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

		static CAMActionRule Rule( EPathSelectionMode selectionMode, Func<string, bool> isSupported )
		{
			return new CAMActionRule( selectionMode, isSupported );
		}

		static bool Any( string szPathID )
		{
			return true;
		}

		readonly Func<string, bool> m_IsSupported;

		// the start point and G code enter with several paths and switch to one inside the action
		static readonly Dictionary<EditActionType, CAMActionRule> m_RuleMap =
			new Dictionary<EditActionType, CAMActionRule>
		{
			{ EditActionType.RemovePath, Rule( EPathSelectionMode.Multi, Any ) },
			{ EditActionType.TechLayer, Rule( EPathSelectionMode.Multi, Any ) },
			{ EditActionType.ProcessPath, Rule( EPathSelectionMode.Multi, Any ) },
			{ EditActionType.PathReverse,
				Rule( EPathSelectionMode.Multi, id => !IsStandardPattern( id ) && !IsFlyCut( id ) ) },
			{ EditActionType.ToolVecReverse, Rule( EPathSelectionMode.Multi, id => !IsStandardPattern( id ) ) },
			{ EditActionType.OptimizeIK, Rule( EPathSelectionMode.None, Any ) },
			{ EditActionType.ConvertNC, Rule( EPathSelectionMode.None, Any ) },
			{ EditActionType.StartPoint,
				Rule( EPathSelectionMode.Multi, id => !IsOpenContour( id ) && !IsFlyCut( id ) ) },
			{ EditActionType.SetLead, Rule( EPathSelectionMode.Multi,
				id => !IsOpenContour( id ) && !IsFlyCut( id ) ) },
			{ EditActionType.OverCut, Rule( EPathSelectionMode.Multi,
				id => !IsOpenContour( id ) && !IsFlyCut( id ) ) },
			{ EditActionType.SetPattern,
				Rule( EPathSelectionMode.Multi, id => !IsOpenContour( id ) && !IsFlyCut( id ) ) },
			{ EditActionType.FlyCut,
				Rule( EPathSelectionMode.Multi, id => !IsOpenContour( id ) && !IsStandardPattern( id ) ) },
			{ EditActionType.SpecialToolVecEdit,
				Rule( EPathSelectionMode.Multi, id => !IsOpenContour( id ) && !IsStandardPattern( id ) ) },
			{ EditActionType.ToolVec, Rule( EPathSelectionMode.Single,
				id => !IsStandardPattern( id ) && !IsFlyCut( id ) && !IsHolePosture( id ) ) },
			{ EditActionType.MicroJoint,
				Rule( EPathSelectionMode.Single, id => !IsStandardPattern( id ) && !IsFlyCut( id ) ) },
			{ EditActionType.RCorner,
				Rule( EPathSelectionMode.Single, id => !IsStandardPattern( id ) && !IsFlyCut( id ) ) },
			{ EditActionType.ContourEdit,
				Rule( EPathSelectionMode.Single, id => !IsStandardPattern( id ) && !IsFlyCut( id ) ) },
			{ EditActionType.SplitPath,
				Rule( EPathSelectionMode.Single, id => !IsStandardPattern( id ) && !IsFlyCut( id ) ) },
			{ EditActionType.ExtendedGCode,
				Rule( EPathSelectionMode.Multi, id => !IsStandardPattern( id ) && !IsFlyCut( id ) ) },
			{ EditActionType.SetTraverse, Rule( EPathSelectionMode.Multi, Any ) },
			{ EditActionType.PathEdit, Rule( EPathSelectionMode.Multi, Any ) },
			{ EditActionType.PathCompensation, Rule( EPathSelectionMode.Multi, Any ) },
			{ EditActionType.SetEntryAndExitParam, Rule( EPathSelectionMode.None, Any ) },
			{ EditActionType.PathOrder, Rule( EPathSelectionMode.None, Any ) },
			{ EditActionType.Measure, Rule( EPathSelectionMode.None, Any ) },
			{ EditActionType.AddPath, Rule( EPathSelectionMode.None, Any ) },
			{ EditActionType.ThreePointCalibration, Rule( EPathSelectionMode.None, Any ) }
		};
	}
}
