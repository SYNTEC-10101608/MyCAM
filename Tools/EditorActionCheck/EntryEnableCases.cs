using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using MyCAM.Editor;

namespace EditorActionCheck
{
	// TEST-5: an entry is enabled exactly when every selected path suits it (Spec 1.5, kept here independently of
	// CAMActionRule so the two are compared); pressing it checks the count. CAD entries need a part, sewing a selected
	// part.
	internal static class EntryEnableCases
	{
		/// <summary>
		/// Cases that need the program as it starts, before the test data exists.
		/// </summary>
		public static void AddBeforeData( CaseList caseList, TestSession session )
		{
			caseList.Add( "CAD entries without a part", () => CheckCADWithoutPart( session ) );
		}

		public static void Add( CaseList caseList, TestSession session )
		{
			caseList.Add( "CAM entry enabling follows the rule table", () => CheckCAMEnables( session ) );
			caseList.Add( "CAM entry buttons follow the editor", () => CheckCAMButtons( session ) );
			caseList.Add( "single path entries refuse several paths", () => CheckSingleEntries( session ) );
			caseList.Add( "one shot entries need a selection", () => CheckOneShotNeedsSelection( session ) );
			caseList.Add( "CAD entries with a part, sewing with a selected part", () => CheckCADWithPart( session ) );
		}

		private static void CheckCADWithoutPart( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			CaseList.Check( driver.DataManager.PartIDList.Count == 0, "the program started with a part" );
			// the CAD page is shown at start; its buttons were set when it started
			List<string> enabledList = CAD_BUTTON_NAME_ARRAY.Where( szName => Button( driver,
				szName ).Enabled ).ToList();
			CaseList.Check( enabledList.Count == 0, "enabled without a part: " + string.Join( ", ", enabledList ) );
		}

		private static void CheckCAMEnables( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			TestPathFactory.TestPathSet pathSet = session.RequirePathSet();
			driver.ResetCAM();
			List<string> problemList = new List<string>();
			foreach( KeyValuePair<string, string[]> selection in GetSelections( pathSet ) ) {
				// start from another selection, so selecting reports even when the result is empty
				driver.SelectPaths( pathSet.ClosedIDList[ 1 ] );
				Dictionary<EditActionType, bool> enableMap = CaptureEnables( driver.CAMEditor,
					() => driver.SelectPaths( selection.Value ) );
				HashSet<EPathKind> kindSet = new HashSet<EPathKind>( selection.Value.Select( id => GetKind( pathSet,
					id ) ) );
				foreach( KeyValuePair<EditActionType, EPathKind[]> rule in UNSUPPORTED_KIND_MAP ) {
					bool isExpected = rule.Value.Any( kindSet.Contains ) == false;
					if( enableMap.TryGetValue( rule.Key, out bool isEnabled ) == false ) {
						problemList.Add( rule.Key + " missing" );
						continue;
					}
					if( isEnabled != isExpected ) {
						problemList.Add( selection.Key + ": " + rule.Key + " is " + ( isEnabled ? "enabled" : "disabled" ) );
					}
				}
			}
			driver.ResetCAM();
			CaseList.Check( problemList.Count == 0, string.Join( "; ", problemList.Distinct() ) );
		}

		private static void CheckCAMButtons( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			TestPathFactory.TestPathSet pathSet = session.RequirePathSet();
			driver.ResetCAM();
			driver.SelectPaths( pathSet.OpenIDList[ 0 ] );
			CaseList.Check( Button( driver, "m_tsbSetLead" ).Enabled == false, "lead is enabled for an open path" );
			CaseList.Check( Button( driver, "m_tsbPathEdit" ).Enabled, "position compensation is disabled" );
			driver.SelectPaths( pathSet.PatternIDList[ 0 ] );
			CaseList.Check( Button( driver, "m_tsbReverse" ).Enabled == false, "reverse is enabled for a pattern" );
			CaseList.Check( Button( driver, "m_tsbSetLead" ).Enabled, "lead is disabled for a pattern" );
			driver.ResetCAM();
			CaseList.Check( Button( driver, "m_tsbSetLead" ).Enabled, "lead is disabled without a selection" );
		}

		private static void CheckSingleEntries( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			List<string> problemList = new List<string>();
			foreach( ActionEntry entry in ActionEntry.CreateCAMEntries() ) {
				if( SINGLE_TYPE_SET.Contains( entry.ActionType ) == false ) {
					continue;
				}
				driver.ResetCAM();
				driver.SelectPaths( session.RequirePathSet().ClosedIDList.ToArray() );
				int nLogCount = driver.LogCount;
				entry.Invoke( session );
				if( driver.CurrentCAMAction != null ) {
					problemList.Add( entry.Name + " entered" );
				}
				if( driver.LogCount <= nLogCount ) {
					problemList.Add( entry.Name + " showed no hint" );
				}
			}
			driver.ResetCAM();
			CaseList.Check( problemList.Count == 0, string.Join( "; ", problemList ) );
		}

		private static void CheckOneShotNeedsSelection( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			driver.ResetCAM();
			int nPathCount = driver.DataManager.PathIDList.Count;
			int nLogCount = driver.LogCount;
			driver.CAMEditor.RemovePath();
			MainWindowDriver.Wait( 100 );
			CaseList.Check( driver.DataManager.PathIDList.Count == nPathCount,
				"removing without a selection removed paths" );
			CaseList.Check( driver.LogCount > nLogCount, "removing without a selection showed no hint" );
		}

		private static void CheckCADWithPart( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			string szPartID = session.RequirePathSet().PartID;
			try {
				Dictionary<EditActionType, bool> enableMap = CaptureEnables( driver.CADEditor,
					() => driver.Click( "m_tsmiCAD" ) );
				List<string> disabledList = enableMap.Where( entry => entry.Value == false && entry.Key != EditActionType.SewPart )
					.Select( entry => entry.Key.ToString() ).ToList();
				CaseList.Check( disabledList.Count == 0, "disabled with a part: " + string.Join( ", ", disabledList ) );
				CaseList.Check( enableMap[ EditActionType.SewPart ] == false, "sewing is enabled without a selection" );
				enableMap = CaptureEnables( driver.CADEditor,
					() => driver.TreeView.SelectNode( driver.GetTreeNode( szPartID ) ) );
				CaseList.Check( enableMap[ EditActionType.SewPart ], "sewing is disabled with a selected part" );
			}
			finally {
				driver.TreeView.ClearSelection();
				driver.Click( "m_tsmiCAM" );
			}
		}

		// the last entry enabling the editor reports while the action runs
		private static Dictionary<EditActionType, bool> CaptureEnables( EditorBase editor, Action change )
		{
			Dictionary<EditActionType, bool> captured = null;
			Action<IReadOnlyDictionary<EditActionType, bool>> handler =
				enableMap => captured = new Dictionary<EditActionType,
					bool>( enableMap.ToDictionary( entry => entry.Key,
					entry => entry.Value ) );
			editor.EntryEnableChanged += handler;
			try {
				change();
				MainWindowDriver.Wait( 100 );
			}
			finally {
				editor.EntryEnableChanged -= handler;
			}
			CaseList.Check( captured != null, "the editor reported no entry enabling" );
			return captured;
		}

		private static IEnumerable<KeyValuePair<string, string[]>> GetSelections( TestPathFactory.TestPathSet pathSet )
		{
			yield return Selection( "empty" );
			yield return Selection( "closed", pathSet.ClosedIDList[ 0 ] );
			yield return Selection( "open", pathSet.OpenIDList[ 0 ] );
			yield return Selection( "pattern", pathSet.PatternIDList[ 0 ] );
			yield return Selection( "fly cut", pathSet.FlyCutIDList[ 0 ] );
			yield return Selection( "hole posture", pathSet.HolePostureIDList[ 0 ] );
			yield return Selection( "closed and fly cut", pathSet.ClosedIDList[ 0 ], pathSet.FlyCutIDList[ 0 ] );

			// an open path before a pattern stopped the old check early
			yield return Selection( "open then pattern", pathSet.OpenIDList[ 0 ], pathSet.PatternIDList[ 0 ] );
		}

		private static KeyValuePair<string, string[]> Selection( string szName, params string[] szIDArray )
		{
			return new KeyValuePair<string, string[]>( szName, szIDArray );
		}

		private static EPathKind GetKind( TestPathFactory.TestPathSet pathSet, string szID )
		{
			if( pathSet.OpenIDList.Contains( szID ) ) {
				return EPathKind.Open;
			}
			if( pathSet.PatternIDList.Contains( szID ) ) {
				return EPathKind.Pattern;
			}
			if( pathSet.FlyCutIDList.Contains( szID ) ) {
				return EPathKind.FlyCut;
			}
			if( pathSet.HolePostureIDList.Contains( szID ) ) {
				return EPathKind.HolePosture;
			}
			return EPathKind.Closed;
		}

		private static ToolStripItem Button( MainWindowDriver driver, string szName )
		{
			return Reflect.GetField<ToolStripItem>( driver.MainForm, szName );
		}

		private enum EPathKind
		{
			Closed,
			Open,
			Pattern,
			FlyCut,
			HolePosture
		}

		// Spec 1.5: the kinds of selected path each entry does not support
		private static readonly Dictionary<EditActionType, EPathKind[]> UNSUPPORTED_KIND_MAP =
			new Dictionary<EditActionType, EPathKind[]>
		{
			{ EditActionType.RemovePath, new EPathKind[ 0 ] },
			{ EditActionType.TechLayer, new EPathKind[ 0 ] },
			{ EditActionType.ProcessPath, new EPathKind[ 0 ] },
			{ EditActionType.PathReverse, new[] { EPathKind.Pattern, EPathKind.FlyCut } },
			{ EditActionType.ToolVecReverse, new[] { EPathKind.Pattern } },
			{ EditActionType.StartPoint, new[] { EPathKind.Open, EPathKind.FlyCut } },
			{ EditActionType.SetLead, new[] { EPathKind.Open, EPathKind.FlyCut } },
			{ EditActionType.OverCut, new[] { EPathKind.Open, EPathKind.FlyCut } },
			{ EditActionType.SetPattern, new[] { EPathKind.Open, EPathKind.FlyCut } },
			{ EditActionType.FlyCut, new[] { EPathKind.Open, EPathKind.Pattern } },
			{ EditActionType.SpecialToolVecEdit, new[] { EPathKind.Open, EPathKind.Pattern } },
			{ EditActionType.ToolVec, new[] { EPathKind.Pattern, EPathKind.FlyCut, EPathKind.HolePosture } },
			{ EditActionType.MicroJoint, new[] { EPathKind.Pattern, EPathKind.FlyCut } },
			{ EditActionType.RCorner, new[] { EPathKind.Pattern, EPathKind.FlyCut } },
			{ EditActionType.ContourEdit, new[] { EPathKind.Pattern, EPathKind.FlyCut } },
			{ EditActionType.SplitPath, new[] { EPathKind.Pattern, EPathKind.FlyCut } },
			{ EditActionType.ExtendedGCode, new[] { EPathKind.Pattern, EPathKind.FlyCut } },
			{ EditActionType.SetTraverse, new EPathKind[ 0 ] },
			{ EditActionType.PathEdit, new EPathKind[ 0 ] },
			{ EditActionType.PathCompensation, new EPathKind[ 0 ] },
			{ EditActionType.SetEntryAndExitParam, new EPathKind[ 0 ] },
			{ EditActionType.OptimizeIK, new EPathKind[ 0 ] },
			{ EditActionType.ConvertNC, new EPathKind[ 0 ] },
			{ EditActionType.ManualOrder, new EPathKind[ 0 ] },
			{ EditActionType.AutoSortPath, new EPathKind[ 0 ] }
		};

		// CAD entries that need a part
		private static readonly string[] CAD_BUTTON_NAME_ARRAY =
		{
			"m_tsbSewPart", "m_tsbAddPoint_AcrCenter", "m_tsbAddPoint_EdgeCenter", "m_tsbAddPoint_PointCenter",
			"m_tsbAddPoint_BoundingBoxCenter", "m_tsbAddLine_TwoVertexConnect", "m_tsbAxisTransform",
				"m_tsb3PntTransform",
			"m_tsbManualTransform", "m_tsbMeasureCAD", "m_tsbWireDiscreteVertex", "m_tsbDesignSupportBracket"
		};

		// entries that work on one path only
		private static readonly HashSet<EditActionType> SINGLE_TYPE_SET = new HashSet<EditActionType>
		{
			EditActionType.ToolVec, EditActionType.MicroJoint, EditActionType.RCorner, EditActionType.ContourEdit,
			EditActionType.SplitPath
		};
	}
}
