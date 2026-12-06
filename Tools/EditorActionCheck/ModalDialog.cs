using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace EditorActionCheck
{
	// Answers the modal common dialogs (message boxes, file dialogs) the program shows on the UI thread, which no user
	// answers on the hidden desktop.
	internal static class ModalDialog
	{
		/// <summary>
		/// Run the action; once a modal dialog of this thread shows, answer it and stop looking.
		/// </summary>
		/// <param name="action">Shows the dialog, directly or later on the UI thread.</param>
		/// <param name="answer">Called with the dialog's handle while it shows.</param>
		/// <param name="nWaitMs">How long to let the UI run after the action.</param>
		/// <returns>Whether a dialog showed.</returns>
		public static bool Answer( Action action, Action<IntPtr> answer, int nWaitMs )
		{
			bool isSeen = false;
			using( Timer timer = new Timer { Interval = POLL_MS } ) {
				timer.Tick += ( sender, e ) =>
				{
					IntPtr hDialog = Find();
					if( hDialog == IntPtr.Zero ) {
						return;
					}
					timer.Stop();
					isSeen = true;
					answer( hDialog );
				};
				timer.Start();
				action();
				MainWindowDriver.Wait( nWaitMs );
			}
			return isSeen;
		}

		/// <summary>
		/// Press a button of a message box, e.g. <see cref="DialogResult.Yes"/>.
		/// </summary>
		public static void Press( IntPtr hDialog, DialogResult button )
		{
			PostMessage( hDialog, WM_COMMAND, (IntPtr)(int)button, IntPtr.Zero );
		}

		/// <summary>
		/// Close a dialog that can be cancelled, as its title bar X does.
		/// </summary>
		public static void Close( IntPtr hDialog )
		{
			PostMessage( hDialog, WM_CLOSE, IntPtr.Zero, IntPtr.Zero );
		}

		/// <summary>
		/// Whether the dialog takes a file name, as a file dialog does and a message box does not.
		/// </summary>
		public static bool IsFileDialog( IntPtr hDialog )
		{
			return FindVisibleEdit( hDialog ) != IntPtr.Zero;
		}

		/// <summary>
		/// Whether the dialog is a message box with the title showing the message, both compared in full.
		/// </summary>
		public static bool IsMessageBox( IntPtr hDialog, string szTitle, string szMessage )
		{
			if( GetText( hDialog ) != szTitle ) {
				return false;
			}

			// a message box shows its message in a static control
			bool isFound = false;
			EnumChildWindows( hDialog, ( hWnd, lParam ) =>
			{
				StringBuilder className = new StringBuilder( 64 );
				GetClassName( hWnd, className, className.Capacity );
				isFound = className.ToString() == STATIC_CLASS_NAME && GetText( hWnd ) == szMessage;
				return isFound == false;
			}, IntPtr.Zero );
			return isFound;
		}

		/// <summary>
		/// Type the file name into a file dialog and confirm it, as the user pressing Save does.
		/// </summary>
		public static void ConfirmFileName( IntPtr hDialog, string szFilePath )
		{
			SendMessage( FindVisibleEdit( hDialog ), WM_SETTEXT, IntPtr.Zero, szFilePath );
			Press( hDialog, DialogResult.OK );
		}

		/// <summary>
		/// A common dialog (class #32770) owned by this thread; zero when none shows.
		/// </summary>
		public static IntPtr Find()
		{
			IntPtr hFound = IntPtr.Zero;
			EnumThreadWindows( GetCurrentThreadId(), ( hWnd, lParam ) =>
			{
				StringBuilder className = new StringBuilder( 64 );
				GetClassName( hWnd, className, className.Capacity );
				if( className.ToString() == DIALOG_CLASS_NAME && IsWindowVisible( hWnd ) ) {
					hFound = hWnd;
					return false;
				}
				return true;
			}, IntPtr.Zero );
			return hFound;
		}

		// the file name box is the only edit box a file dialog shows; the address bar's one stays hidden
		private static IntPtr FindVisibleEdit( IntPtr hDialog )
		{
			IntPtr hFound = IntPtr.Zero;
			EnumChildWindows( hDialog, ( hWnd, lParam ) =>
			{
				StringBuilder className = new StringBuilder( 64 );
				GetClassName( hWnd, className, className.Capacity );
				if( className.ToString() == EDIT_CLASS_NAME && IsWindowVisible( hWnd ) ) {
					hFound = hWnd;
					return false;
				}
				return true;
			}, IntPtr.Zero );
			return hFound;
		}

		private static string GetText( IntPtr hWnd )
		{
			StringBuilder text = new StringBuilder( GetWindowTextLength( hWnd ) + 1 );
			GetWindowText( hWnd, text, text.Capacity );
			return text.ToString();
		}

		private const string DIALOG_CLASS_NAME = "#32770";
		private const string EDIT_CLASS_NAME = "Edit";
		private const string STATIC_CLASS_NAME = "Static";
		private const uint WM_SETTEXT = 0x000C;
		private const uint WM_CLOSE = 0x0010;
		private const uint WM_COMMAND = 0x0111;
		private const int POLL_MS = 100;

		private delegate bool EnumThreadWindowsProc( IntPtr hWnd, IntPtr lParam );

		[DllImport( "user32.dll" )]
		private static extern bool EnumThreadWindows( uint dwThreadId, EnumThreadWindowsProc lpfn, IntPtr lParam );

		[DllImport( "user32.dll" )]
		private static extern bool EnumChildWindows( IntPtr hWndParent, EnumThreadWindowsProc lpfn, IntPtr lParam );

		[DllImport( "user32.dll", CharSet = CharSet.Unicode )]
		private static extern IntPtr SendMessage( IntPtr hWnd, uint msg, IntPtr wParam, string lParam );

		[DllImport( "user32.dll", CharSet = CharSet.Unicode )]
		private static extern int GetClassName( IntPtr hWnd, StringBuilder lpClassName, int nMaxCount );

		[DllImport( "user32.dll", CharSet = CharSet.Unicode )]
		private static extern int GetWindowText( IntPtr hWnd, StringBuilder lpString, int nMaxCount );

		[DllImport( "user32.dll", CharSet = CharSet.Unicode )]
		private static extern int GetWindowTextLength( IntPtr hWnd );

		[DllImport( "user32.dll" )]
		private static extern bool IsWindowVisible( IntPtr hWnd );

		[DllImport( "user32.dll" )]
		private static extern bool PostMessage( IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam );

		[DllImport( "kernel32.dll" )]
		private static extern uint GetCurrentThreadId();
	}
}
