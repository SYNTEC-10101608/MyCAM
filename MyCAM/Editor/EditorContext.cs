using System;
using System.Windows.Forms;
using MyCAM.Data;
using OCCViewer;

namespace MyCAM.Editor
{
	/// <summary>
	/// What an editor shares with the actions it starts; every action is constructed with it.
	/// </summary>
	internal sealed class EditorContext
	{
		public EditorContext( DataManager dataManager, Viewer viewer, TreeView treeView, ViewManager viewManager,
			IWin32Window dialogOwner )
		{
			bool hasNull = dataManager == null || viewer == null || treeView == null || viewManager == null
				|| dialogOwner == null;
			if( hasNull ) {
				throw new ArgumentNullException( "EditorContext constructing argument null" );
			}
			DataManager = dataManager;
			Viewer = viewer;
			TreeView = treeView;
			ViewManager = viewManager;
			DialogOwner = dialogOwner;
		}

		public DataManager DataManager
		{
			get;
		}

		public Viewer Viewer
		{
			get;
		}

		public TreeView TreeView
		{
			get;
		}

		public ViewManager ViewManager
		{
			get;
		}

		/// <summary>
		/// Owner of the action dialogs, so actions do not reach for the main window.
		/// </summary>
		public IWin32Window DialogOwner
		{
			get;
		}
	}
}
