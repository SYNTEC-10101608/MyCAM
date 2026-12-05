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

		/// <summary>
		/// The editor's shared selection; actions read it and limit it, only the editor starts and stops it.
		/// </summary>
		public SelectObjectComponent Selection
		{
			get;
			private set;
		}

		/// <summary>
		/// Set once by the editor after it created its shared selection.
		/// </summary>
		public void SetSelection( SelectObjectComponent selection )
		{
			if( selection == null ) {
				throw new ArgumentNullException( "SetSelection argument null" );
			}
			if( Selection != null ) {
				throw new InvalidOperationException( "The shared selection is already set" );
			}
			Selection = selection;
		}
	}
}
