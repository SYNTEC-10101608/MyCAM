using System.Windows.Forms;

namespace MyCAM.Editor
{
	/// <summary>
	/// Receives the canvas and tree input a <see cref="ViewerInputHook"/> forwards.
	/// </summary>
	internal interface IViewerInputReceiver
	{
		void OnViewerMouseDown( MouseEventArgs e );

		void OnViewerMouseMove( MouseEventArgs e );

		void OnViewerMouseUp( MouseEventArgs e );

		void OnViewerMouseClick( MouseEventArgs e );

		void OnViewerMouseDoubleClick( MouseEventArgs e );

		void OnViewerKeyDown( KeyEventArgs e );

		void OnTreeViewKeyDown( KeyEventArgs e );
	}
}
