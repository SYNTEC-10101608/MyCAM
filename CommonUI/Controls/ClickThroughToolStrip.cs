using System;
using System.Windows.Forms;

namespace CommonUI.Controls
{
	/// <summary>
	/// Tool bar whose items take the click that activates its window, as a button does. A plain tool strip only
	/// activates the window with that click, so a tool bar in a dialog needs a second click after the user worked in
	/// the main window.
	/// </summary>
	public class ClickThroughToolStrip : ToolStrip
	{
		protected override void WndProc( ref Message m )
		{
			base.WndProc( ref m );

			// the tool strip activates the window and drops the click; the click goes on to the item instead
			bool isEatenActivation = m.Msg == WM_MOUSEACTIVATE && m.Result == (IntPtr)MA_ACTIVATEANDEAT;
			if( isEatenActivation ) {
				m.Result = (IntPtr)MA_ACTIVATE;
			}
		}

		// Win32 mouse activation message and its results
		private const int WM_MOUSEACTIVATE = 0x0021;
		private const int MA_ACTIVATE = 1;
		private const int MA_ACTIVATEANDEAT = 2;
	}
}
