using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using MyCAM;
using MyCAM.App;
using MyCAM.Editor;

namespace EditorActionCheck
{
	// TEST-1: actions belong to the base of what they operate on, selection components are not actions, actions are
	// constructed with EditorContext only, and neither actions nor their dialogs reach for the main window, the tree's
	// enabled state or the shared selection.
	internal static class ArchitectureCases
	{
		public static void Add( CaseList caseList )
		{
			caseList.Add( "every action is a known one", CheckKnownActions );
			caseList.Add( "actions derive from the base of their target", CheckActionBases );
			caseList.Add( "actions are constructed with EditorContext only", CheckActionConstructors );
			caseList.Add( "actions and dialogs leave the main window, tree and selection alone", CheckReferences );
			caseList.Add( "selection components are not actions", CheckSelectionComponents );
		}

		private static void CheckSelectionComponents()
		{
			List<string> problemList = GetMyCAMTypes()
				.Where( type => type.IsSubclassOf( typeof( SelectionComponentBase ) )
					&& typeof( IEditorAction ).IsAssignableFrom( type ) )
				.Select( type => type.Name + " is an action" ).ToList();
			string[] actionTypeNameArray = Enum.GetNames( typeof( EditActionType ) );
			problemList.AddRange( REMOVED_ACTION_TYPE_ARRAY.Where( szName => actionTypeNameArray.Contains( szName ) )
				.Select( szName => "EditActionType still has " + szName ) );
			CaseList.Check( problemList.Count == 0, string.Join( "; ", problemList ) );
		}

		private static void CheckKnownActions()
		{
			List<string> unknownList = GetActionTypes()
				.Where( type => EXPECTED_BASE_MAP.ContainsKey( type.Name ) == false
					&& OUT_OF_SCOPE_SET.Contains( type.Name ) == false )
				.Select( type => type.Name ).ToList();
			CaseList.Check( unknownList.Count == 0,
				"actions missing from the architecture table: " + string.Join( ", ", unknownList ) );
		}

		private static void CheckActionBases()
		{
			List<string> problemList = new List<string>();
			foreach( Type type in GetCheckedActionTypes() ) {
				if( EXPECTED_BASE_MAP.TryGetValue( type.Name, out string szExpectedBase ) == false ) {
					continue;
				}
				if( type.BaseType.Name != szExpectedBase ) {
					problemList.Add(
						type.Name + " derives from " + type.BaseType.Name + ", expected " + szExpectedBase );
				}
			}
			CaseList.Check( problemList.Count == 0, string.Join( "; ", problemList ) );
		}

		private static void CheckActionConstructors()
		{
			List<string> problemList = new List<string>();
			foreach( Type type in GetCheckedActionTypes() ) {
				foreach( ConstructorInfo constructor in type.GetConstructors() ) {
					ParameterInfo[] parameterArray = constructor.GetParameters();
					if( parameterArray.Length == 0 || parameterArray[ 0 ].ParameterType != typeof( EditorContext ) ) {
						problemList.Add( type.Name + " has a constructor not starting with EditorContext" );
					}

					// the targets come from the current selection, never from the caller
					if( parameterArray.Any( parameter => IsPathList( parameter.ParameterType ) ) ) {
						problemList.Add( type.Name + " is constructed with a path list" );
					}
				}
			}
			CaseList.Check( problemList.Count == 0, string.Join( "; ", problemList ) );
		}

		private static void CheckReferences()
		{
			List<Type> checkedTypeList = GetCheckedActionTypes().ToList();
			checkedTypeList.AddRange(
				GetMyCAMTypes().Where( type => type.IsSubclassOf( typeof( ActionDialogBase ) ) ) );
			List<string> problemList = new List<string>();
			foreach( Type type in checkedTypeList ) {
				List<MemberInfo> memberList = ILReferenceScanner.GetReferencedMembers( type );
				for( int i = 0; i < memberList.Count; i++ ) {
					string szProblem = GetForbiddenReference( memberList, i );
					if( szProblem != null ) {
						problemList.Add( type.Name + " " + szProblem );
					}
				}
			}
			CaseList.Check( problemList.Count == 0, string.Join( "; ", problemList.Distinct() ) );
		}

		private static string GetForbiddenReference( List<MemberInfo> memberList, int nIndex )
		{
			MemberInfo member = memberList[ nIndex ];
			Type declaringType = member as Type ?? member.DeclaringType;
			if( declaringType == typeof( StartupForm ) ) {
				return "refers to StartupForm";
			}
			if( declaringType == typeof( MyApp ) && member.Name.EndsWith( "MainForm", StringComparison.Ordinal ) ) {
				return "refers to MyApp.MainForm";
			}

			// the selection belongs to the editor; actions only read it
			if( member is MethodInfo && ( member.Name == "ClearSelection" || member.Name == "SelectPathByID" ) ) {
				return "calls " + member.Name;
			}

			// TreeView.Enabled compiles to Control.set_Enabled right after the tree is loaded
			bool isSetEnabled = member is MethodInfo && member.Name == "set_Enabled";
			if( isSetEnabled && nIndex > 0 && IsTreeViewValue( memberList[ nIndex - 1 ] ) ) {
				return "sets TreeView.Enabled";
			}
			return null;
		}

		private static bool IsTreeViewValue( MemberInfo member )
		{
			Type valueType = null;
			if( member is FieldInfo field ) {
				valueType = field.FieldType;
			}
			else if( member is MethodInfo method ) {
				valueType = method.ReturnType;
			}
			return valueType != null && typeof( TreeView ).IsAssignableFrom( valueType );
		}

		private static bool IsPathList( Type type )
		{
			return type != typeof( string ) && typeof( IEnumerable<string> ).IsAssignableFrom( type );
		}

		private static IEnumerable<Type> GetMyCAMTypes()
		{
			return typeof( StartupForm ).Assembly.GetTypes();
		}

		private static IEnumerable<Type> GetActionTypes()
		{
			return GetMyCAMTypes().Where( type => type.IsClass && type.IsAbstract == false
				&& typeof( IEditorAction ).IsAssignableFrom( type ) );
		}

		// every action except the file actions, which keep their structure
		private static IEnumerable<Type> GetCheckedActionTypes()
		{
			return GetActionTypes().Where( type => OUT_OF_SCOPE_SET.Contains( type.Name ) == false );
		}

		// the base each action belongs to, by what it operates on
		private static readonly Dictionary<string, string> EXPECTED_BASE_MAP = new Dictionary<string, string>
		{
			{ "LeadAction", "PathTargetActionBase" },
			{ "OverCutAction", "PathTargetActionBase" },
			{ "TraverseAction", "PathTargetActionBase" },
			{ "PathCompensationAction", "PathTargetActionBase" },
			{ "PathEditAction", "PathTargetActionBase" },
			{ "PatternAction", "PathTargetActionBase" },
			{ "FlyCutAction", "PathTargetActionBase" },
			{ "LockABAction", "PathTargetActionBase" },
			{ "MicroJointAction", "PointEditActionBase" },
			{ "RCornerAction", "PointEditActionBase" },
			{ "ContourEditAction", "PointEditActionBase" },
			{ "ToolVectorAction", "PointEditActionBase" },
			{ "SplitPathAction", "PointEditActionBase" },
			{ "StartPointAction", "PointEditActionBase" },
			{ "ExtendedGCodeAction", "PointEditActionBase" },
			{ "AddPointAction", "FeaturePickActionBase" },
			{ "AddLineAction", "FeaturePickActionBase" },
			{ "WireDiscreteVertexAction", "FeaturePickActionBase" },
			{ "ThreePtTransformAction", "FeaturePickActionBase" },
			{ "AxisTransformAction", "FeaturePickActionBase" },
			{ "ManualTransformAction", "FeaturePickActionBase" },
			{ "MeasureAction", "FeaturePickActionBase" },
			{ "AddPathAction", "FeaturePickActionBase" },
			{ "DesignSupportBracketAction", "FeaturePickActionBase" },
			{ "CNCThreePointAction", "FeaturePickActionBase" },
			{ "SewPartAction", "EditActionBase" },
			{ "EntryAndExitAction", "EditActionBase" },
			{ "PathOrderAction", "EditActionBase" }
		};

		// file actions keep their structure
		private static readonly HashSet<string> OUT_OF_SCOPE_SET = new HashSet<string>
		{
			"ReadProjectFileAction", "SaveProjectFileAction", "GlassDXFImportAction", "PlaceRingShapeAction"
		};

		// selection is a component, the two sort entries are one, the calibration reference action is gone
		private static readonly string[] REMOVED_ACTION_TYPE_ARRAY =
		{
			"SelectObject", "ManualOrder", "AutoSortPath", "CalibrationREF"
		};
	}
}
