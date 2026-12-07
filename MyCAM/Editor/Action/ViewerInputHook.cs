using System;
using System.Windows.Forms;
using OCCViewer;

namespace MyCAM.Editor
{
	/// <summary>
	/// Attaches a receiver to the canvas mouse and key events and the tree key events, and detaches it again; shared
	/// by the selection components and the actions that pick on the canvas.
	/// </summary>
	internal sealed class ViewerInputHook
	{
		/// <summary>
		/// Created detached; the owner of the receiver attaches it when it starts and detaches it when it ends.
		/// </summary>
		/// <exception cref="ArgumentNullException">Any argument is null.</exception>
		public ViewerInputHook( Viewer viewer, TreeView treeView, IViewerInputReceiver receiver )
		{
			if( viewer == null || treeView == null || receiver == null ) {
				throw new ArgumentNullException( "ViewerInputHook constructing argument null" );
			}
			m_Viewer = viewer;
			m_TreeView = treeView;
			m_Receiver = receiver;
		}

		public bool IsAttached
		{
			get;
			private set;
		}

		/// <summary>
		/// Start forwarding input; attaching twice has no effect.
		/// </summary>
		public void Attach()
		{
			if( IsAttached ) {
				return;
			}
			m_Viewer.MouseDown += m_Receiver.OnViewerMouseDown;
			m_Viewer.MouseMove += m_Receiver.OnViewerMouseMove;
			m_Viewer.MouseUp += m_Receiver.OnViewerMouseUp;
			m_Viewer.MouseClick += m_Receiver.OnViewerMouseClick;
			m_Viewer.MouseDoubleClick += m_Receiver.OnViewerMouseDoubleClick;
			m_Viewer.KeyDown += m_Receiver.OnViewerKeyDown;
			m_TreeView.KeyDown += OnTreeViewKeyDown;
			IsAttached = true;
		}

		/// <summary>
		/// Stop forwarding input; detaching twice has no effect. Detach before the receiver is dropped, otherwise the
		/// canvas and the tree keep it alive and keep calling it.
		/// </summary>
		public void Detach()
		{
			if( IsAttached == false ) {
				return;
			}
			m_Viewer.MouseDown -= m_Receiver.OnViewerMouseDown;
			m_Viewer.MouseMove -= m_Receiver.OnViewerMouseMove;
			m_Viewer.MouseUp -= m_Receiver.OnViewerMouseUp;
			m_Viewer.MouseClick -= m_Receiver.OnViewerMouseClick;
			m_Viewer.MouseDoubleClick -= m_Receiver.OnViewerMouseDoubleClick;
			m_Viewer.KeyDown -= m_Receiver.OnViewerKeyDown;
			m_TreeView.KeyDown -= OnTreeViewKeyDown;
			IsAttached = false;
		}

		void OnTreeViewKeyDown( object sender, KeyEventArgs e )
		{
			m_Receiver.OnTreeViewKeyDown( e );
		}

		readonly Viewer m_Viewer;
		readonly TreeView m_TreeView;
		readonly IViewerInputReceiver m_Receiver;
	}
}
