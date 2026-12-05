using System;
using System.Runtime.InteropServices;

namespace EditorActionCheck
{
	// A desktop that is never shown, assigned to the calling thread, so the main window and dialogs created on that
	// thread do not appear on the user's screen or take focus. The OpenGL 3D view stays empty there, but the viewer
	// still projects and picks, which is all the checks need.
	internal sealed class HiddenDesktop : IDisposable
	{
		/// <summary>
		/// Create a hidden desktop and move the calling thread to it; the thread must not own any window yet.
		/// </summary>
		/// <param name="szError">Reason when the desktop cannot be used.</param>
		/// <returns>The desktop, or null on failure.</returns>
		public static HiddenDesktop Create( out string szError )
		{
			// one desktop per process, so parallel runs do not share windows
			string szName = "EditorActionCheck_" + System.Diagnostics.Process.GetCurrentProcess().Id;
			IntPtr hDesktop = CreateDesktop( szName, IntPtr.Zero, IntPtr.Zero, 0, GENERIC_ALL, IntPtr.Zero );
			if( hDesktop == IntPtr.Zero ) {
				szError = "CreateDesktop failed: " + Marshal.GetLastWin32Error();
				return null;
			}

			// fails when the thread already has a window or hook
			if( SetThreadDesktop( hDesktop ) == false ) {
				szError = "SetThreadDesktop failed: " + Marshal.GetLastWin32Error();
				CloseDesktop( hDesktop );
				return null;
			}
			szError = null;
			return new HiddenDesktop( hDesktop );
		}

		public void Dispose()
		{
			// still in use by the thread's remaining windows; the system frees it with the process then
			CloseDesktop( m_hDesktop );
		}

		private HiddenDesktop( IntPtr hDesktop )
		{
			m_hDesktop = hDesktop;
		}

		private readonly IntPtr m_hDesktop;

		private const uint GENERIC_ALL = 0x10000000;

		[DllImport( "user32.dll", SetLastError = true, CharSet = CharSet.Unicode )]
		private static extern IntPtr CreateDesktop( string lpszDesktop, IntPtr lpszDevice, IntPtr pDevmode, int dwFlags,
			uint dwDesiredAccess, IntPtr lpsa );

		[DllImport( "user32.dll", SetLastError = true )]
		private static extern bool SetThreadDesktop( IntPtr hDesktop );

		[DllImport( "user32.dll" )]
		private static extern bool CloseDesktop( IntPtr hDesktop );
	}
}
