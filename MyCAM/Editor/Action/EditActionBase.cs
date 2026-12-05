using System;
using MyCAM.Data;

namespace MyCAM.Editor
{
	/// <summary>
	/// Life cycle shared by all actions: ends once, owns at most one dialog and closes it on end.
	/// </summary>
	internal abstract class EditActionBase : IEditorAction
	{
		protected EditActionBase( EditorContext context )
		{
			if( context == null ) {
				throw new ArgumentNullException( "EditActionBase constructing argument null" );
			}
			m_Context = context;
			m_DataManager = context.DataManager;
		}

		// AUTO-24118: constructor of the actions not yet built on EditorContext, removed once all are migrated
		protected EditActionBase( DataManager dataManager )
		{
			if( dataManager == null ) {
				throw new ArgumentNullException( "EditActionBase constructing argument null" );
			}
			m_DataManager = dataManager;
		}

		public abstract EditActionType ActionType
		{
			get;
		}

		public virtual bool UsesPathSelection => true;

		// AUTO-24118: built on the old constructor; the editor keeps the old selection flow for it until migrated
		internal bool IsLegacy => m_Context == null;

		public Action<IEditorAction> EndAction
		{
			get; set;
		}

		public Action<IEditorAction> StartAction
		{
			get; set;
		}

		public virtual void Start()
		{
			m_isEnded = false;
			StartAction?.Invoke( this );
		}

		/// <summary>
		/// End the action; calls while ending or after it ended do nothing.
		/// </summary>
		public virtual void End()
		{
			if( m_isEnded ) {
				return;
			}
			m_isEnded = true;
			OnEnd();
			CloseDialog();
			EndAction?.Invoke( this );
		}

		/// <summary>
		/// Bring the dialog to the front.
		/// </summary>
		public virtual void Activate()
		{
			if( m_Dialog == null || m_Dialog.IsDisposed ) {
				return;
			}
			m_Dialog.Activate();
		}

		/// <summary>
		/// Clean up the action; runs once, before the dialog closes.
		/// </summary>
		protected virtual void OnEnd()
		{
		}

		/// <summary>
		/// Show the action's dialog; the user closing it ends the action unless
		/// <see cref="OnDialogCloseRequested"/> is overridden.
		/// </summary>
		protected void OpenDialog( ActionDialogBase dialog )
		{
			if( dialog == null ) {
				throw new ArgumentNullException( "OpenDialog argument null" );
			}

			// an action owns at most one dialog
			if( m_Dialog != null ) {
				throw new InvalidOperationException( "The action already has a dialog" );
			}
			m_Dialog = dialog;
			m_Dialog.CloseRequested += OnDialogCloseRequested;
			m_Dialog.Show( m_Context.DialogOwner );
		}

		protected ActionDialogBase Dialog => m_Dialog;

		/// <summary>
		/// Whether the action has ended or is ending.
		/// </summary>
		protected bool IsEnded => m_isEnded;

		protected virtual void OnDialogCloseRequested()
		{
			End();
		}

		void CloseDialog()
		{
			if( m_Dialog == null ) {
				return;
			}
			m_Dialog.CloseRequested -= OnDialogCloseRequested;
			m_Dialog.CloseByAction();
			m_Dialog = null;
		}

		protected readonly EditorContext m_Context;
		protected DataManager m_DataManager;
		ActionDialogBase m_Dialog;
		bool m_isEnded;
	}
}
