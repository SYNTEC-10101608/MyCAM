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
		/// <summary>
		/// Created by the editor; the shared selection is set afterwards with <see cref="SetSelection"/>.
		/// </summary>
		/// <exception cref="ArgumentNullException">Any argument is null.</exception>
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
		/// The editor's shared selection; actions read it and limit it, only the editor starts and stops it. A path
		/// selection for the CAM and simulation editors, a part selection for the CAD editor; null until set.
		/// </summary>
		public SelectObjectComponent Selection
		{
			get;
			private set;
		}

		/// <summary>
		/// Set once by the editor after it created its shared selection, before it creates any action: the actions
		/// on the selected paths take the selection in their constructors.
		/// </summary>
		/// <exception cref="ArgumentNullException">The selection is null.</exception>
		/// <exception cref="InvalidOperationException">The selection was already set.</exception>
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
