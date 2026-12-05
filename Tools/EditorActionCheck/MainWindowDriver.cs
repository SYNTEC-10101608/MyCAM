using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using CommonUI.Controls;
using OCCViewer;

namespace EditorActionCheck
{
	// Drives the main window the way the user does (menus, tool bar buttons, tree, canvas) and reads the editor state.
	internal sealed class MainWindowDriver
	{
		public MainWindowDriver( Form mainForm )
		{
			MainForm = mainForm;
		}

		public Form MainForm
		{
			get;
		}

		/// <summary>
		/// MyCAM.Data.DataManager of the main window.
		/// </summary>
		public object DataManager => Reflect.GetField( MainForm, "m_DataManager" );

		/// <summary>
		/// MyCAM.Editor.CAMEditor of the main window.
		/// </summary>
		public object CAMEditor => Reflect.GetField( MainForm, "m_CAMEditor" );

		/// <summary>
		/// MyCAM.Editor.ViewManager of the main window.
		/// </summary>
		public object ViewManager => Reflect.GetField( MainForm, "m_ViewManager" );

		public Viewer Viewer => (Viewer)Reflect.GetField( MainForm, "m_Viewer" );

		public MultiSelectTreeView TreeView => (MultiSelectTreeView)Reflect.GetField( MainForm, "m_TreeView" );

		/// <summary>
		/// The editor the main window shows (MyCAM.Editor.IEditor).
		/// </summary>
		public object CurrentEditor => Reflect.GetField( MainForm, "m_CurrentEditor" );

		/// <summary>
		/// The running action of the CAM editor (MyCAM.Editor.IEditorAction).
		/// </summary>
		public object CurrentCAMAction => Reflect.GetField( CAMEditor, "m_CurrentAction" );

		/// <summary>
		/// Path IDs the CAM editor treats as selected.
		/// </summary>
		public List<string> GetSelectedPathIDList()
		{
			return (List<string>)Reflect.Invoke( CAMEditor, "GetSelectedIDList" );
		}

		/// <summary>
		/// Click a menu item or tool bar button of the main window by its field name.
		/// </summary>
		public void Click( string szItemName )
		{
			ToolStripItem item = (ToolStripItem)Reflect.GetField( MainForm, szItemName );

			// a disabled item ignores PerformClick, which would hide a wrong entry state
			CaseList.Check( item.Enabled, szItemName + " is disabled" );
			item.PerformClick();
			Wait( UI_SETTLE_MS );
		}

		/// <summary>
		/// Tree node of a path or part (MyCAM.Editor.ViewManager.TreeNodeMap).
		/// </summary>
		public TreeNode GetTreeNode( string szUID )
		{
			Dictionary<string, TreeNode> nodeMap =
				(Dictionary<string, TreeNode>)Reflect.GetProperty( ViewManager, "TreeNodeMap" );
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

		private void SendCanvasMouse( string szHandlerName, MouseButtons button, Point point, int nClicks )
		{
			Reflect.Invoke( Viewer, szHandlerName, new MouseEventArgs( button, nClicks, point.X, point.Y, 0 ) );
		}

		private const int UI_SETTLE_MS = 100;
	}
}
