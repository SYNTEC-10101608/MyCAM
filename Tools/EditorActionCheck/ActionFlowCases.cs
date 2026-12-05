using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using MyCAM.Data;
using MyCAM.Editor;

namespace EditorActionCheck
{
	// TEST-2: how actions end and are interrupted. Pressing the running action's entry again keeps it; another entry
	// or a one shot entry ends it first; End runs once; an entry pressed while an action ends leaves one action.
	internal static class ActionFlowCases
	{
		public static void Add( CaseList caseList, TestSession session )
		{
			foreach( ActionEntry entry in ActionEntry.CreateCAMEntries() ) {
				caseList.Add( "entry, same entry again and another entry: " + entry.Name,
					() => CheckEntryFlow( session, entry ) );
			}
			caseList.Add( "a one shot entry ends the running action first", () => CheckOneShot( session ) );
			caseList.Add( "End twice ends the action once", () => CheckEndTwice( session ) );
			caseList.Add( "an entry pressed while the action ends leaves one action",
				() => CheckEntryWhileEnding( session ) );
		}

		private static void CheckEntryFlow( TestSession session, ActionEntry entry )
		{
			MainWindowDriver driver = session.Driver;
			driver.ResetCAM();
			List<string> selectedBeforeList = SelectFor( session, entry );
			entry.Invoke( session );
			IEditorAction action = driver.CurrentCAMAction;
			CaseList.Check( action != null && action.ActionType == entry.ActionType,
				"the entry started " + Describe( action ) );
			EndCounter endCounter = CountEnds( action );
			List<Form> dialogList = driver.GetOwnedDialogs();

			// the same entry keeps the running action and its dialog
			entry.Invoke( session );
			CaseList.Check( driver.CurrentCAMAction == action, "pressing the entry again replaced the action" );
			CaseList.Check( dialogList.All( dialog => dialog.Visible && dialog.IsDisposed == false ),
				"pressing the entry again closed the dialog" );

			// another entry ends the running action before its own starts
			ActionEntry otherEntry = GetOtherEntry( entry );
			otherEntry.Invoke( session );
			CaseList.Check( endCounter.Count == 1,
				"the interrupted action did not end once but " + endCounter.Count + " times" );
			IEditorAction otherAction = driver.CurrentCAMAction;
			CaseList.Check( otherAction != null && otherAction.ActionType == otherEntry.ActionType,
				"the other entry started " + Describe( driver.CurrentCAMAction ) );
			CaseList.Check( dialogList.All( dialog => dialog.IsDisposed || dialog.Visible == false ),
				"the interrupted action left its dialog open" );

			// ending leaves the editor idle with the selection it had
			driver.CAMEditor.EndCurrentAction();
			MainWindowDriver.Wait( 100 );
			CaseList.Check( driver.CurrentCAMAction == null, "the editor is not idle after ending" );
			// AUTO-24118: actions not yet migrated may still change the selection themselves
			bool isSelectionKept =
				new HashSet<string>( selectedBeforeList ).SetEquals( driver.GetSelectedPathIDList() );
			CaseList.Check( isSelectionKept || IsLegacy( action ), "the selection changed across the action" );
		}

		private static void CheckOneShot( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			string szPathID = session.RequirePathSet().ClosedIDList[ 0 ];
			driver.ResetCAM();
			driver.SelectPaths( szPathID );
			driver.CAMEditor.SetLeadLine();
			IEditorAction action = driver.CurrentCAMAction;
			CaseList.Check( action != null, "the lead action did not start" );
			EndCounter endCounter = CountEnds( action );
			DataGettingHelper.GetCraftDataByID( szPathID, out CraftData craftData );
			bool isReversed = craftData.IsPathReverse;

			driver.CAMEditor.SetReverse();
			MainWindowDriver.Wait( 100 );
			CaseList.Check( endCounter.Count == 1 && driver.CurrentCAMAction == null,
				"the one shot left the action running" );
			CaseList.Check( craftData.IsPathReverse != isReversed, "the one shot did not run" );

			// undo the test change
			driver.SelectPaths( szPathID );
			driver.CAMEditor.SetReverse();
		}

		private static void CheckEndTwice( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			driver.ResetCAM();
			driver.SelectPaths( session.RequirePathSet().ClosedIDList[ 0 ] );
			driver.CAMEditor.SetLeadLine();
			IEditorAction action = driver.CurrentCAMAction;
			CaseList.Check( action != null, "the lead action did not start" );
			EndCounter endCounter = CountEnds( action );
			action.End();
			action.End();
			MainWindowDriver.Wait( 100 );
			CaseList.Check( endCounter.Count == 1, "End ran " + endCounter.Count + " times" );
			CaseList.Check( driver.CurrentCAMAction == null, "the editor is not idle" );
		}

		private static void CheckEntryWhileEnding( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			driver.ResetCAM();
			driver.SelectPaths( session.RequirePathSet().ClosedIDList[ 0 ] );
			driver.CAMEditor.SetLeadLine();
			IEditorAction action = driver.CurrentCAMAction;
			CaseList.Check( action != null, "the lead action did not start" );
			action.EndAction += ended => driver.CAMEditor.SetOverCut();
			driver.CAMEditor.EndCurrentAction();
			MainWindowDriver.Wait( 100 );
			IEditorAction current = driver.CurrentCAMAction;
			CaseList.Check( current != null && current.ActionType == EditActionType.OverCut,
				"the entry pressed while ending started " + Describe( current ) );
			CaseList.Check( driver.GetOwnedDialogs().Count <= 1, "more than one dialog is open" );
			driver.ResetCAM();
		}

		private static List<string> SelectFor( TestSession session, ActionEntry entry )
		{
			entry.SelectOnly( session );
			return session.Driver.GetSelectedPathIDList();
		}

		// an entry that needs no selection and differs from the given one
		private static ActionEntry GetOtherEntry( ActionEntry entry )
		{
			EditActionType otherType = entry.ActionType == EditActionType.SetEntryAndExitParam
				? EditActionType.Measure : EditActionType.SetEntryAndExitParam;
			return ActionEntry.CreateCAMEntries().First( candidate => candidate.ActionType == otherType );
		}

		private static EndCounter CountEnds( IEditorAction action )
		{
			EndCounter counter = new EndCounter();
			action.EndAction += ended => counter.Count++;
			return counter;
		}

		private sealed class EndCounter
		{
			public int Count
			{
				get;
				set;
			}
		}

		private static bool IsLegacy( IEditorAction action )
		{
			return action is EditActionBase actionBase && actionBase.IsLegacy;
		}

		private static string Describe( IEditorAction action )
		{
			return action == null ? "no action" : action.GetType().Name;
		}
	}
}
