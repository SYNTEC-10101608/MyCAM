using System;
using System.Windows.Forms;
using CommonUI.Controls;
using MyCAM.App;

namespace MyCAM.Editor
{
	/// <summary>
	/// Behavior base of the dialogs an action owns: the dialog only raises events and the action decides; the dialog
	/// never changes data, never closes itself and does not know when the edit ends.
	/// </summary>
	internal class ActionDialogBase : FormBase
	{
		/// <summary>
		/// The user closed the dialog (title bar X, "Close" or "Done"); the dialog stays open until the action calls
		/// <see cref="CloseByAction"/>.
		/// </summary>
		public event Action CloseRequested;

		protected ActionDialogBase()
		{
			FormClosing += OnFormClosing;
		}

		/// <summary>
		/// Close the dialog without raising <see cref="CloseRequested"/>.
		/// </summary>
		public void CloseByAction()
		{
			if( IsDisposed ) {
				return;
			}
			m_isClosingByAction = true;
			Close();

			// a dialog that was never shown is not disposed by Close
			if( IsDisposed == false ) {
				Dispose();
			}
		}

		/// <summary>
		/// Enable or disable editing; while disabled only closing the dialog stays available.
		/// </summary>
		/// <param name="isEnabled">Whether the parameters can be edited.</param>
		/// <param name="szHint">Shown as a hint when editing is disabled, e.g. what to select; null for none.</param>
		public void SetEditEnabled( bool isEnabled, string szHint )
		{
			SetChildrenEnabled( this, isEnabled );
			if( isEnabled == false && string.IsNullOrEmpty( szHint ) == false ) {
				MyApp.Logger.ShowOnLogPanel( szHint, MyApp.NoticeType.Hint );
			}
		}

		/// <summary>
		/// Start filling controls from data; until the returned scope is disposed, control events are not passed to
		/// the action. Scopes nest, only the outermost one ends the fill.
		/// </summary>
		/// <remarks>
		/// Numeric inputs raise their events after a debounce delay, so they are still set with SilentSetValue.
		/// </remarks>
		public IDisposable BeginFill()
		{
			m_nFillDepth++;
			return new FillScope( this );
		}

		/// <summary>
		/// Whether controls are being filled from data, so their events must not reach the action.
		/// </summary>
		protected bool IsFilling => m_nFillDepth > 0;

		/// <summary>
		/// Raise an event to the action unless controls are being filled.
		/// </summary>
		protected void RaiseToAction( Action raise )
		{
			if( IsFilling ) {
				return;
			}
			raise?.Invoke();
		}

		/// <summary>
		/// The "Close" or "Done" button of a dialog without an explicit end, same as closing the window.
		/// </summary>
		protected void RequestClose()
		{
			CloseRequested?.Invoke();
		}

		/// <summary>
		/// Controls that stay enabled while editing is disabled; by default the "Close" and "Done" buttons.
		/// </summary>
		protected virtual bool IsAlwaysEnabled( Control control )
		{
			ThemedButton button = control as ThemedButton;
			return button != null
				&& ( button.CommonText == CommonButtonText.Close || button.CommonText == CommonButtonText.Complete );
		}

		void OnFormClosing( object sender, FormClosingEventArgs e )
		{
			// the owner closing or the system shutting down still closes the dialog
			if( m_isClosingByAction || e.CloseReason != CloseReason.UserClosing ) {
				return;
			}
			e.Cancel = true;

			// the action closes the dialog in response, which cannot happen inside this closing
			BeginInvoke( new Action( RequestClose ) );
		}

		void SetChildrenEnabled( Control parent, bool isEnabled )
		{
			foreach( Control child in parent.Controls ) {
				if( IsAlwaysEnabled( child ) ) {
					continue;
				}

				// a container holding an always enabled control is entered instead of disabled as a whole
				if( ContainsAlwaysEnabled( child ) ) {
					SetChildrenEnabled( child, isEnabled );
					continue;
				}
				child.Enabled = isEnabled;
			}
		}

		bool ContainsAlwaysEnabled( Control parent )
		{
			foreach( Control child in parent.Controls ) {
				if( IsAlwaysEnabled( child ) || ContainsAlwaysEnabled( child ) ) {
					return true;
				}
			}
			return false;
		}

		void EndFill()
		{
			m_nFillDepth--;
		}

		bool m_isClosingByAction;
		int m_nFillDepth;

		sealed class FillScope : IDisposable
		{
			public FillScope( ActionDialogBase dialog )
			{
				m_Dialog = dialog;
			}

			public void Dispose()
			{
				// disposing twice must not end an outer scope
				if( m_Dialog == null ) {
					return;
				}
				m_Dialog.EndFill();
				m_Dialog = null;
			}

			ActionDialogBase m_Dialog;
		}
	}
}
