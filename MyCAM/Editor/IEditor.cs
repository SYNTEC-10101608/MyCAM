using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using MyCAM.Data;
using OCCViewer;

namespace MyCAM.Editor
{
	enum EEditorType
	{
		CAD,
		CAM,
		Simulation,
	}

	internal interface IEditor
	{
		EEditorType Type
		{
			get;
		}

		void EditStart();

		void EditEnd();
	}

	internal abstract class EditorBase : IEditor
	{
		protected EditorBase( DataManager dataManager, Viewer viewer, TreeView treeView, ViewManager viewManager,
			IWin32Window dialogOwner )
		{
			if( viewer == null || treeView == null || dataManager == null || viewManager == null ) {
				throw new ArgumentNullException( "EditorBase consturcting argument null." );
			}
			m_Viewer = viewer;
			m_TreeView = treeView;
			m_DataManager = dataManager;
			m_ViewManager = viewManager;
			m_Context = new EditorContext( dataManager, viewer, treeView, viewManager, dialogOwner );
		}

		/// <summary>
		/// An action of this editor started or ended; the main window lights its entry.
		/// </summary>
		public event Action<EditActionType, EActionStatus> ActionStatusChanged;

		/// <summary>
		/// Which entries can be pressed changed: on selection change, action start and end, and path data change.
		/// </summary>
		public event Action<IReadOnlyDictionary<EditActionType, bool>> EntryEnableChanged;

		public abstract EEditorType Type
		{
			get;
		}

		/// <summary>
		/// The running user action; null while the editor is idle.
		/// </summary>
		public IEditorAction CurrentAction => m_CurrentAction;

		public virtual void EditStart()
		{
			m_CurrentAction = null;
			m_SelectionComponent.Start();
			m_SelectionComponent.ClearSelection();
			RaiseEntryEnableChanged();
		}

		public virtual void EditEnd()
		{
			EndCurrentAction();
			m_SelectionComponent.End();
			m_SelectionComponent.ClearSelection();
		}

		/// <summary>
		/// End the running action, if any; the editor becomes idle.
		/// </summary>
		public void EndCurrentAction()
		{
			if( m_CurrentAction == null ) {
				return;
			}
			m_CurrentAction.End();
		}

		/// <summary>
		/// The shared selection the editor runs while idle.
		/// </summary>
		protected void SetSelectionComponent( SelectObjectComponent selectionComponent )
		{
			m_SelectionComponent = selectionComponent;
			m_Context.SetSelection( selectionComponent );
		}

		/// <summary>
		/// Pressing the entry of the running action brings it to the front instead of starting it again.
		/// </summary>
		/// <returns>True when the action of this type is running and was activated.</returns>
		protected bool TryActivate( EditActionType actionType )
		{
			if( m_CurrentAction == null || m_CurrentAction.ActionType != actionType ) {
				return false;
			}
			m_CurrentAction.Activate();
			return true;
		}

		/// <summary>
		/// The single way into an action: pressing the entry of the running action brings it to the front; otherwise
		/// the running action ends first, then the new one is created and started.
		/// </summary>
		/// <param name="actionType">Type of the entry pressed.</param>
		/// <param name="createAction">Creates the action after the running one ended.</param>
		protected void StartEditAction( EditActionType actionType, Func<IEditorAction> createAction )
		{
			if( m_CurrentAction != null && m_CurrentAction.ActionType == actionType ) {
				m_CurrentAction.Activate();
				return;
			}
			EndCurrentAction();
			IEditorAction action = createAction();
			StartEditAction( action );
		}

		/// <summary>
		/// Start an action created by the caller, with the same rules as the overload taking a factory.
		/// </summary>
		protected void StartEditAction( IEditorAction action )
		{
			if( action == null ) {
				return;
			}
			if( m_CurrentAction != null && m_CurrentAction.ActionType == action.ActionType ) {
				m_CurrentAction.Activate();
				return;
			}

			// the next action takes over right away, so the selection and tree are not restored in between
			m_IsNextAction = true;
			try {
				EndCurrentAction();
			}
			finally {
				m_IsNextAction = false;
			}
			m_CurrentAction = action;
			action.StartAction += OnEditActionStart;
			action.EndAction += OnEditActionEnd;
			ApplySelectionState( action );
			action.Start();
		}

		/// <summary>
		/// An entry that edits at once and has no action: the running action ends first, without exception.
		/// </summary>
		protected void RunOneShot( Action oneShot )
		{
			EndCurrentAction();
			oneShot?.Invoke();
		}

		/// <summary>
		/// A one shot entry on the selected objects: the running action ends first, then the entry runs if the
		/// selection suits it.
		/// </summary>
		protected void RunOneShot( EditActionType actionType, Action<List<string>> oneShot )
		{
			EndCurrentAction();
			if( ValidateEntry( actionType, false, out List<string> selectedIDList ) ) {
				oneShot?.Invoke( selectedIDList );
			}
		}

		/// <summary>
		/// Check the selection against the entry's rule before entering; shows why when the entry cannot run.
		/// The running action is left as it is.
		/// </summary>
		/// <param name="actionType">The entry pressed.</param>
		/// <param name="isEmptyAllowed">The action handles an empty selection itself (it asks for a selection).</param>
		/// <param name="selectedIDList">The selected objects.</param>
		protected bool ValidateEntry( EditActionType actionType, bool isEmptyAllowed, out List<string> selectedIDList )
		{
			selectedIDList = m_SelectionComponent.GetSelectedIDs();
			if( TryGetEntryRule( actionType, out EPathSelectionMode selectionMode, out Func<string, bool> isSupported )
				== false || selectionMode == EPathSelectionMode.None ) {
				return true;
			}

			// an entry with an unsupported object selected is disabled; pressing it by other means does nothing
			if( selectedIDList.Any( szID => isSupported( szID ) == false ) ) {
				ShowEntryHint( EEntryHint.Unsupported );
				return false;
			}
			if( selectedIDList.Count == 0 ) {
				if( isEmptyAllowed ) {
					return true;
				}
				ShowEntryHint( EEntryHint.SelectFirst );
				return false;
			}
			if( selectionMode == EPathSelectionMode.Single && selectedIDList.Count > 1 ) {
				ShowEntryHint( EEntryHint.SingleOnly );
				return false;
			}
			return true;
		}

		/// <summary>
		/// What an entry accepts; the CAM entries come from <see cref="CAMActionRule"/>.
		/// </summary>
		/// <returns>False for an entry without conditions.</returns>
		protected virtual bool TryGetEntryRule( EditActionType actionType, out EPathSelectionMode selectionMode,
			out Func<string, bool> isSupported )
		{
			if( CAMActionRule.TryGet( actionType, out CAMActionRule rule ) ) {
				selectionMode = rule.SelectionMode;
				isSupported = rule.IsSupported;
				return true;
			}
			selectionMode = EPathSelectionMode.None;
			isSupported = null;
			return false;
		}

		/// <summary>
		/// Tell the user why an entry did not run.
		/// </summary>
		protected virtual void ShowEntryHint( EEntryHint hint )
		{
		}

		/// <summary>
		/// Which entries can be pressed now.
		/// </summary>
		protected virtual Dictionary<EditActionType, bool> ComputeEntryEnables()
		{
			return new Dictionary<EditActionType, bool>();
		}

		/// <summary>
		/// Whether every selected object suits the entry; the count is checked when the entry is pressed.
		/// </summary>
		protected bool IsEntryEnabled( EditActionType actionType, List<string> selectedIDList )
		{
			if( TryGetEntryRule( actionType, out EPathSelectionMode selectionMode, out Func<string, bool> isSupported )
				== false || selectionMode == EPathSelectionMode.None ) {
				return true;
			}
			return selectedIDList.All( szID => isSupported( szID ) );
		}

		protected void RaiseEntryEnableChanged()
		{
			EntryEnableChanged?.Invoke( ComputeEntryEnables() );
		}

		protected virtual void OnEditActionStart( IEditorAction action )
		{
			ActionStatusChanged?.Invoke( action.ActionType, EActionStatus.Start );
			RaiseEntryEnableChanged();
		}

		protected virtual void OnEditActionEnd( IEditorAction action )
		{
			action.StartAction -= OnEditActionStart;
			action.EndAction -= OnEditActionEnd;
			ActionStatusChanged?.Invoke( action.ActionType, EActionStatus.End );

			// an action started from this callback is already the current one
			if( m_CurrentAction != action ) {
				return;
			}
			m_CurrentAction = null;
			ShowSelectionAgain();
			if( m_IsNextAction == false ) {
				RestoreSelectionState();
			}
			RaiseEntryEnableChanged();
		}

		// the ended action may have cleared how the selection shows on the canvas, e.g. by hiding and showing a
		// selected object or by picking points of its own; a stopped selection shows itself when it starts again
		void ShowSelectionAgain()
		{
			if( m_SelectionComponent.IsRunning == false ) {
				return;
			}
			m_SelectionComponent.SetSelectedIDs( m_SelectionComponent.GetSelectedIDs() );
		}

		// the shared selection keeps running for an action that uses it; otherwise it stops and the tree is disabled
		void ApplySelectionState( IEditorAction action )
		{
			if( action.UsesPathSelection ) {
				m_SelectionComponent.Start();
				m_TreeView.Enabled = true;
				return;
			}
			m_SelectionComponent.End();
			m_TreeView.Enabled = false;
		}

		void RestoreSelectionState()
		{
			m_SelectionComponent.Start();
			m_TreeView.Enabled = true;
		}

		// editor properties
		protected readonly Viewer m_Viewer;
		protected readonly TreeView m_TreeView;
		protected readonly DataManager m_DataManager;
		protected readonly ViewManager m_ViewManager;
		protected readonly EditorContext m_Context;

		// action properties
		protected SelectObjectComponent m_SelectionComponent;
		protected IEditorAction m_CurrentAction;
		bool m_IsNextAction = false;
	}
}
