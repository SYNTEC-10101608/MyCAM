using System;
using MyCAM.Data;

namespace MyCAM.Editor
{
	/// <summary>
	/// Life cycle shared by all actions: ends once, owns at most one dialog and attempts to close it on end.
	/// </summary>
	internal abstract class EditActionBase : IEditorAction
	{
		/// <exception cref="ArgumentNullException">The context is null.</exception>
		protected EditActionBase( EditorContext context )
		{
			if( context == null ) {
				throw new ArgumentNullException( "EditActionBase constructing argument null" );
			}
			m_Context = context;
			m_DataManager = context.DataManager;
		}

		public abstract EditActionType ActionType
		{
			get;
		}

		public virtual bool UsesPathSelection => true;

		public Action<IEditorAction> EndAction
		{
			get; set;
		}

		public Action<IEditorAction> StartAction
		{
			get; set;
		}

		/// <summary>
		/// Start the action; called once by the editor after the running action ended, not by the entries. An
		/// override calls the base first, which raises <see cref="StartAction"/>.
		/// </summary>
		public virtual void Start()
		{
			m_isEnded = false;
			StartAction?.Invoke( this );
		}

		/// <summary>
		/// End the action; calls while ending or after it ended do nothing. Closing the dialog is always attempted,
		/// even when <see cref="OnEnd"/> throws, and <see cref="EndAction"/> is always raised, even when closing the
		/// dialog throws too; a failed close may leave the dialog open. Only the guarantee to attempt the close and
		/// to raise the end is kept, not every exception.
		/// </summary>
		/// <exception cref="Exception">A step failed; when several fail, the last one's exception is thrown and the
		/// earlier ones are lost.</exception>
		public virtual void End()
		{
			if( m_isEnded ) {
				return;
			}
			m_isEnded = true;

			// a failing clean-up still attempts to close the dialog, and a failing close still tells the editor; an
			// exception thrown in a finally replaces the one before it, so the caller gets the last one
			try {
				OnEnd();
			}
			finally {
				try {
					CloseDialog();
				}
				finally {
					EndAction?.Invoke( this );
				}
			}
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
		/// Show the action's dialog, owned by the context's dialog owner; the user closing it ends the action unless
		/// <see cref="OnDialogCloseRequested"/> is overridden. Call it at most once, while the action runs; the
		/// dialog is closed by <see cref="End"/>.
		/// </summary>
		/// <exception cref="ArgumentNullException">The dialog is null.</exception>
		/// <exception cref="InvalidOperationException">The action already has a dialog.</exception>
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
