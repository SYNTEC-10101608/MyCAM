using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using CommonUI.Controls;
using MyCAM;
using MyCAM.Data;
using MyCAM.Editor;
using OCCViewer;

namespace EditorActionCheck
{
	// Drives the main window the way the user does (menus, tool bar buttons, tree, canvas) and reads the editor state.
	// The main window keeps its editors and controls in private fields, read by reflection.
	internal sealed class MainWindowDriver
	{
		public MainWindowDriver( StartupForm mainForm )
		{
			MainForm = mainForm;
		}

		public StartupForm MainForm
		{
			get;
		}

		public DataManager DataManager => Reflect.GetField<DataManager>( MainForm, "m_DataManager" );

		public CAMEditor CAMEditor => Reflect.GetField<CAMEditor>( MainForm, "m_CAMEditor" );

		public ViewManager ViewManager => Reflect.GetField<ViewManager>( MainForm, "m_ViewManager" );

		public Viewer Viewer => Reflect.GetField<Viewer>( MainForm, "m_Viewer" );

		public MultiSelectTreeView TreeView => Reflect.GetField<MultiSelectTreeView>( MainForm, "m_TreeView" );

		/// <summary>
		/// The editor the main window shows.
		/// </summary>
		public IEditor CurrentEditor => Reflect.GetField<IEditor>( MainForm, "m_CurrentEditor" );

		/// <summary>
		/// The running action of the CAM editor.
		/// </summary>
		public IEditorAction CurrentCAMAction => Reflect.GetField<IEditorAction>( CAMEditor, "m_CurrentAction" );

		/// <summary>
		/// Path IDs the CAM editor treats as selected.
		/// </summary>
		public List<string> GetSelectedPathIDList()
		{
			return Reflect.Invoke<List<string>>( CAMEditor, "GetSelectedIDList" );
		}

		/// <summary>
		/// Click a menu item or tool bar button of the main window by its field name.
		/// </summary>
		public void Click( string szItemName )
		{
			ToolStripItem item = Reflect.GetField<ToolStripItem>( MainForm, szItemName );

			// a disabled item ignores PerformClick, which would hide a wrong entry state
			CaseList.Check( item.Enabled, szItemName + " is disabled" );
			item.PerformClick();
			Wait( UI_SETTLE_MS );
		}

		/// <summary>
		/// Tree node of a path or part.
		/// </summary>
		public TreeNode GetTreeNode( string szUID )
		{
			Dictionary<string, TreeNode> nodeMap = ViewManager.TreeNodeMap;
			CaseList.Check( nodeMap.ContainsKey( szUID ), szUID + " has no tree node" );
			return nodeMap[ szUID ];
		}

		/// <summary>
		/// Move the mouse over the canvas and click, through the viewer's own mouse handling.
		/// </summary>
		public void ClickCanvas( Point point )
		{
			SendCanvasMouse( "OnMouseMove", MouseButtons.None, point, 0 );
			SendCanvasMouse( "OnMouseClick", MouseButtons.Left, point, 1 );
			Wait( UI_SETTLE_MS );
		}

		/// <summary>
		/// Drag a selection rectangle on the canvas, through the viewer's own mouse handling.
		/// </summary>
		public void DragOnCanvas( Point start, Point end )
		{
			SendCanvasMouse( "OnMouseMove", MouseButtons.None, start, 0 );
			SendCanvasMouse( "OnMouseDown", MouseButtons.Left, start, 1 );
			SendCanvasMouse( "OnMouseMove", MouseButtons.Left, end, 0 );
			SendCanvasMouse( "OnMouseUp", MouseButtons.Left, end, 1 );
			Wait( UI_SETTLE_MS );
		}

		/// <summary>
		/// Canvas pixel of a model point in the current view.
		/// </summary>
		public Point ToCanvas( double dX, double dY, double dZ )
		{
			int nX = 0;
			int nY = 0;
			Viewer.Convert( dX, dY, dZ, ref nX, ref nY );
			return new Point( nX, nY );
		}

		/// <summary>
		/// Let queued UI messages run, as the user waiting does.
		/// </summary>
		public static void Wait( int nMilliseconds )
		{
			DateTime end = DateTime.Now.AddMilliseconds( nMilliseconds );
			do {
				Application.DoEvents();
				Thread.Sleep( 10 );
			} while( DateTime.Now < end );
		}

		// the viewer's mouse handlers are private; calling them runs the same path as a real mouse
		private void SendCanvasMouse( string szHandlerName, MouseButtons button, Point point, int nClicks )
		{
			Reflect.Invoke( Viewer, szHandlerName, new MouseEventArgs( button, nClicks, point.X, point.Y, 0 ) );
		}

		private const int UI_SETTLE_MS = 100;
	}
}
