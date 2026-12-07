using System.Windows.Forms;
using OCCViewer;

namespace MyCAM.Editor
{
	/// <summary>
	/// An action that picks features on the part or drives a manipulator. It takes the canvas over, so the editor
	/// stops the shared selection and disables the tree while it runs; without a dialog, Esc on the canvas ends it.
	/// </summary>
	internal abstract class FeaturePickActionBase : EditActionBase, IViewerInputReceiver
	{
		protected FeaturePickActionBase( EditorContext context )
			: base( context )
		{
			m_Viewer = context.Viewer;
			m_ViewManager = context.ViewManager;
			m_InputHook = new ViewerInputHook( context.Viewer, context.TreeView, this );
		}

		public override bool UsesPathSelection => false;

		public override void Start()
		{
			base.Start();
			m_InputHook.Attach();
		}

		protected override void OnEnd()
		{
			m_InputHook.Detach();
			base.OnEnd();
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

		/// <summary>
		/// Esc ends an action without a dialog; with a dialog, closing the dialog ends it.
		/// </summary>
		protected virtual void ViewerKeyDown( KeyEventArgs e )
		{
			if( e.KeyCode == Keys.Escape && Dialog == null ) {
				End();
			}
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

		protected readonly Viewer m_Viewer;
		protected readonly ViewManager m_ViewManager;
		readonly ViewerInputHook m_InputHook;
	}
}
