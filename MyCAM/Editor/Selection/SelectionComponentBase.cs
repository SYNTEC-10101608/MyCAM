using System;
using System.Windows.Forms;
using MyCAM.Data;
using OCCViewer;

namespace MyCAM.Editor
{
	/// <summary>
	/// Selection on the canvas and the tree. A selection component is not an action: the editor runs the shared one,
	/// a host action runs the ones it owns (path points, faces, wires).
	/// </summary>
	internal abstract class SelectionComponentBase : IViewerInputReceiver
	{
		protected SelectionComponentBase( DataManager dataManager, Viewer viewer, TreeView treeView,
			ViewManager viewManager )
		{
			if( dataManager == null || viewer == null || treeView == null || viewManager == null ) {
				throw new ArgumentNullException( "SelectionComponentBase constructing argument null" );
			}
			m_DataManager = dataManager;
			m_Viewer = viewer;
			m_TreeView = treeView;
			m_ViewManager = viewManager;
			m_InputHook = new ViewerInputHook( viewer, treeView, this );
		}

		public bool IsRunning
		{
			get;
			private set;
		}

		/// <summary>
		/// Start selecting; starting a running component does nothing.
		/// </summary>
		public void Start()
		{
			if( IsRunning ) {
				return;
			}
			IsRunning = true;
			m_InputHook.Attach();
			OnStart();
		}

		/// <summary>
		/// Stop selecting; ending a stopped component does nothing.
		/// </summary>
		public void End()
		{
			if( IsRunning == false ) {
				return;
			}
			IsRunning = false;
			m_InputHook.Detach();
			OnEnd();
		}

		protected virtual void OnStart()
		{
		}

		protected virtual void OnEnd()
		{
		}

		protected virtual void ViewerMouseDown( MouseEventArgs e )
		{
		}

		protected virtual void ViewerMouseMove( MouseEventArgs e )
		{
		}

		protected virtual void ViewerMouseUp( MouseEventArgs e )
		{
		}

		protected virtual void ViewerMouseClick( MouseEventArgs e )
		{
		}

		protected virtual void ViewerMouseDoubleClick( MouseEventArgs e )
		{
		}

		protected virtual void ViewerKeyDown( KeyEventArgs e )
		{
		}

		protected virtual void TreeViewKeyDown( KeyEventArgs e )
		{
		}

		void IViewerInputReceiver.OnViewerMouseDown( MouseEventArgs e )
		{
			ViewerMouseDown( e );
		}

		void IViewerInputReceiver.OnViewerMouseMove( MouseEventArgs e )
		{
			ViewerMouseMove( e );
		}

		void IViewerInputReceiver.OnViewerMouseUp( MouseEventArgs e )
		{
			ViewerMouseUp( e );
		}

		void IViewerInputReceiver.OnViewerMouseClick( MouseEventArgs e )
		{
			ViewerMouseClick( e );
		}

		void IViewerInputReceiver.OnViewerMouseDoubleClick( MouseEventArgs e )
		{
			ViewerMouseDoubleClick( e );
		}

		void IViewerInputReceiver.OnViewerKeyDown( KeyEventArgs e )
		{
			ViewerKeyDown( e );
		}

		void IViewerInputReceiver.OnTreeViewKeyDown( KeyEventArgs e )
		{
			TreeViewKeyDown( e );
		}

		protected readonly DataManager m_DataManager;
		protected readonly Viewer m_Viewer;
		protected readonly TreeView m_TreeView;
		protected readonly ViewManager m_ViewManager;
		readonly ViewerInputHook m_InputHook;
	}
}
