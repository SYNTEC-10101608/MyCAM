using System;
using System.Collections.Generic;
using MyCAM.Editor;

namespace EditorActionCheck
{
	// An entry of the CAM page that starts an action, with a selection it accepts.
	internal sealed class ActionEntry
	{
		public ActionEntry( string szName, EditActionType actionType, Func<TestSession, string[]> getSelection,
			Action<CAMEditor> invoke )
		{
			Name = szName;
			ActionType = actionType;
			m_GetSelection = getSelection;
			m_Invoke = invoke;
		}

		public string Name
		{
			get;
		}

		public EditActionType ActionType
		{
			get;
		}

		/// <summary>
		/// Select what the entry accepts.
		/// </summary>
		public void SelectOnly( TestSession session )
		{
			session.Driver.SelectPaths( m_GetSelection( session ) );
		}

		/// <summary>
		/// Press the entry without changing the selection.
		/// </summary>
		public void Invoke( TestSession session )
		{
			m_Invoke( session.Driver.CAMEditor );
			MainWindowDriver.Wait( 100 );
		}

		/// <summary>
		/// The CAM entries that start an action.
		/// </summary>
		public static List<ActionEntry> CreateCAMEntries()
		{
			return new List<ActionEntry>
			{
				new ActionEntry( "start point", EditActionType.StartPoint, Closed, editor => editor.SetStartPoint() ),
				new ActionEntry( "lead", EditActionType.SetLead, Closed, editor => editor.SetLeadLine() ),
				new ActionEntry( "over cut", EditActionType.OverCut, Closed, editor => editor.SetOverCut() ),
				new ActionEntry( "edge posture", EditActionType.ToolVec, Closed, editor => editor.SetToolVec() ),
				new ActionEntry( "hole posture", EditActionType.SpecialToolVecEdit, Closed,
					editor => editor.SetFixedToolVec2() ),
				new ActionEntry( "traverse", EditActionType.SetTraverse, Closed, editor => editor.SetTraverseData() ),
				new ActionEntry( "fly cut", EditActionType.FlyCut, TwoClosed, editor => editor.SetFlyCut() ),
				new ActionEntry( "entry and exit", EditActionType.SetEntryAndExitParam, None,
					editor => editor.SetEntryAndExitParam() ),
				new ActionEntry( "standard pattern", EditActionType.SetPattern, Closed,
					editor => editor.SetStandardPattern() ),
				new ActionEntry( "position compensation", EditActionType.PathEdit, Closed,
					editor => editor.SetPathEdit() ),
				new ActionEntry( "size compensation", EditActionType.PathCompensation, Closed,
					editor => editor.SetPathCompensation() ),
				new ActionEntry( "contour edit", EditActionType.ContourEdit, Closed,
					editor => editor.SetContourEdit() ),
				new ActionEntry( "micro joint", EditActionType.MicroJoint, Closed, editor => editor.SetMicroJoint() ),
				new ActionEntry( "G code", EditActionType.ExtendedGCode, Closed, editor => editor.SetExtendedGCode() ),
				new ActionEntry( "R corner", EditActionType.RCorner, Closed, editor => editor.SetRCorner() ),
				new ActionEntry( "split path", EditActionType.SplitPath, Closed, editor => editor.StartSplitPath() ),
				new ActionEntry( "manual order", EditActionType.ManualOrder, None, editor => editor.SetManualOrder() ),
				new ActionEntry( "auto sort", EditActionType.AutoSortPath, None, editor => editor.AutoSortProcess() ),
				new ActionEntry( "measure", EditActionType.Measure, None, editor => editor.StartMeasure() ),
				new ActionEntry( "add path", EditActionType.AddPath, None, editor => editor.StartAddPath() )
			};
		}

		private static string[] Closed( TestSession session )
		{
			return new[] { session.RequirePathSet().ClosedIDList[ 0 ] };
		}

		private static string[] TwoClosed( TestSession session )
		{
			return session.RequirePathSet().ClosedIDList.ToArray();
		}

		private static string[] None( TestSession session )
		{
			return new string[ 0 ];
		}

		private readonly Func<TestSession, string[]> m_GetSelection;
		private readonly Action<CAMEditor> m_Invoke;
	}
}
