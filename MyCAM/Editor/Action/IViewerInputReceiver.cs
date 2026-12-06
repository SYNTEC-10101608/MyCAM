using System.Windows.Forms;

namespace MyCAM.Editor
{
	/// <summary>
	/// Receives the canvas and tree input a <see cref="ViewerInputHook"/> forwards. Each method gets the event
	/// arguments of the control event of the same name unchanged, on the UI thread, only while the hook is attached;
	/// the receiver decides itself whether to handle the input.
	/// </summary>
	internal interface IViewerInputReceiver
	{
		/// <summary>
		/// The canvas <c>MouseDown</c> event.
		/// </summary>
		void OnViewerMouseDown( MouseEventArgs e );

		/// <summary>
		/// The canvas <c>MouseMove</c> event, raised with or without a button down.
		/// </summary>
		void OnViewerMouseMove( MouseEventArgs e );

		/// <summary>
		/// The canvas <c>MouseUp</c> event.
		/// </summary>
		void OnViewerMouseUp( MouseEventArgs e );

		/// <summary>
		/// The canvas <c>MouseClick</c> event.
		/// </summary>
		void OnViewerMouseClick( MouseEventArgs e );

		/// <summary>
		/// The canvas <c>MouseDoubleClick</c> event.
		/// </summary>
		void OnViewerMouseDoubleClick( MouseEventArgs e );

		/// <summary>
		/// The canvas <c>KeyDown</c> event, while the canvas has the focus (e.g. Esc, Delete).
		/// </summary>
		void OnViewerKeyDown( KeyEventArgs e );

		/// <summary>
		/// The tree <c>KeyDown</c> event, while the tree has the focus. The tree's selection and node events are not
		/// forwarded; who needs them subscribes to the tree directly.
		/// </summary>
		void OnTreeViewKeyDown( KeyEventArgs e );
	}
}
