using System;
using System.Collections.Generic;
using System.Windows.Forms;
using CommonUI.Controls;
using CommonUI.Theme;
using MyCAM.Data;
using OCC.AIS;
using OCC.Aspect;
using OCC.Quantity;
using OCC.TopoDS;
using OCCViewer;

namespace MyCAM.Editor
{
	/// <summary>
	/// The selection shared by the tree and the canvas, kept as a set of IDs and mirrored to both.
	/// </summary>
	internal abstract class SelectObjectComponent : SelectionComponentBase
	{
		public Action SelectionChange;

		protected SelectObjectComponent( DataManager dataManager, Viewer viewer, TreeView treeView,
			ViewManager viewManager )
			: base( dataManager, viewer, treeView, viewManager )
		{
			// viewer
			m_RubberBand = new AIS_RubberBand( new Quantity_Color( Quantity_NameOfColor.Quantity_NOC_RED ),
				Aspect_TypeOfLine.Aspect_TOL_SOLID, 1 );

			// need to set initial rectangle
			m_RubberBand.SetRectangle( 0, 0, 0, 0 );
		}

		public void ChangeObjectVisibility()
		{
			foreach( string szUID in m_SelectedIDSet ) {
				ChangeObjectVisibility( szUID );
			}
			m_Viewer.UpdateView();
		}

		public void ClearSelection()
		{
			m_SelectedIDSet.Clear();
			SyncSelectionFromSet();
		}

		public List<string> GetSelectedIDs()
		{
			return new List<string>( m_SelectedIDSet );
		}

		/// <summary>
		/// Replace the selection and mirror it to the tree and the canvas again; for the editor to follow a change of
		/// the object list. <see cref="SelectionChange"/> is raised only when the selected objects differ.
		/// </summary>
		public void SetSelectedIDs( IEnumerable<string> idList )
		{
			HashSet<string> newIDSet = new HashSet<string>( idList );
			bool isChanged = !m_SelectedIDSet.SetEquals( newIDSet );
			m_SelectedIDSet.Clear();
			m_SelectedIDSet.UnionWith( newIDSet );
			MirrorSelection();
			if( isChanged ) {
				SelectionChange?.Invoke();
			}
		}

		protected override void OnStart()
		{
			ActivateObject();
			SyncSelectionFromSet();

			// display rubber band
			m_Viewer.GetAISContext().Display( m_RubberBand, true );
			SelectionTree.SelectionChanged += TreeViewSelectionChanged;
		}

		protected override void OnEnd()
		{
			DeactivateObject();

			// remove rubber band
			m_Viewer.GetAISContext().Remove( m_RubberBand, true );
			SelectionTree.SelectionChanged -= TreeViewSelectionChanged;
		}

		protected MultiSelectTreeView SelectionTree => (MultiSelectTreeView)m_TreeView;

		// in single select mode, disable XOR (Ctrl) selection so click always replaces
		protected virtual bool AllowXorSelection
		{
			get { return true; }
		}

		protected override void ViewerMouseClick( MouseEventArgs e )
		{
			// single select
			if( !m_IsDragging && e.Button == MouseButtons.Left ) {
				if( AllowXorSelection && ( Control.ModifierKeys & Keys.Control ) == Keys.Control ) {
					m_Viewer.Select( AIS_SelectionScheme.AIS_SelectionScheme_XOR );
				}
				else {
					m_Viewer.Select();
				}
				SyncSelectionFromView();
			}
		}

		protected override void ViewerMouseDown( MouseEventArgs e )
		{
			if( e.Button == MouseButtons.Left ) {

				// record initial mouse position for drag detection
				m_MouseDownX = e.X;
				m_MouseDownY = e.Y;
				m_IsDragging = false;

				// setup rubber band
				int modifiedY = m_Viewer.Height - e.Y;
				m_RubberBandStartX = e.X;
				m_RubberBandStartY = modifiedY;
				m_SelectStartX = e.X;
				m_SelectStartY = e.Y;
				m_RubberBand.SetRectangle( m_RubberBandStartX, m_RubberBandStartY, m_RubberBandStartX,
					m_RubberBandStartY );

				// UpdateView does not work here
				m_Viewer.GetAISContext().Redisplay( m_RubberBand, true );
			}
		}

		protected override void ViewerMouseMove( MouseEventArgs e )
		{
			if( e.Button == MouseButtons.Left ) {
				// check if mouse moved beyond drag threshold
				int deltaX = Math.Abs( e.X - m_MouseDownX );
				int deltaY = Math.Abs( e.Y - m_MouseDownY );

				// only set dragging if mouse moved more than threshold
				// because viewer reget focuse will trigger MouseMove even
				if( deltaX > DRAG_THRESHOLD || deltaY > DRAG_THRESHOLD ) {
					m_IsDragging = true;

					// update rubber band
					int modifiedY = m_Viewer.Height - e.Y;
					int minX = Math.Min( m_RubberBandStartX, e.X );
					int minY = Math.Min( m_RubberBandStartY, modifiedY );
					int maxX = Math.Max( m_RubberBandStartX, e.X );
					int maxY = Math.Max( m_RubberBandStartY, modifiedY );
					m_RubberBand.SetRectangle( minX, minY, maxX, maxY );

					// UpdateView does not work here
					m_Viewer.GetAISContext().Redisplay( m_RubberBand, true );
				}
			}
		}

		protected override void ViewerMouseUp( MouseEventArgs e )
		{
			if( m_IsDragging && e.Button == MouseButtons.Left ) {
				int modifiedY = m_Viewer.Height - e.Y;
				m_RubberBand.SetRectangle( e.X, modifiedY, e.X, modifiedY );

				// UpdateView does not work here
				m_Viewer.GetAISContext().Redisplay( m_RubberBand, true );

				// select shapes within rubber band
				int minX = Math.Min( m_SelectStartX, e.X );
				int minY = Math.Min( m_SelectStartY, e.Y );
				int maxX = Math.Max( m_SelectStartX, e.X );
				int maxY = Math.Max( m_SelectStartY, e.Y );
				if( ( Control.ModifierKeys & Keys.Control ) == Keys.Control ) {
					m_Viewer.SelectRectangle( minX, minY, maxX, maxY, AIS_SelectionScheme.AIS_SelectionScheme_XOR );
				}
				else {
					m_Viewer.SelectRectangle( minX, minY, maxX, maxY );
				}
				SyncSelectionFromView();
			}
			m_IsDragging = false;
		}

		protected override void ViewerKeyDown( KeyEventArgs e )
		{
			if( e.Control && e.KeyCode == Keys.A ) {
				SelectionTree.SelectAll();
			}
			else if( e.Control && e.KeyCode == Keys.R ) {
				SelectionTree.ReverseSelection();
			}
			OnKeyDown( e );
		}

		protected override void TreeViewKeyDown( KeyEventArgs e )
		{
			OnKeyDown( e );
		}

		protected abstract void ActivateObject();

		protected abstract void DeactivateObject();

		protected virtual void OnKeyDown( KeyEventArgs e )
		{
			if( e.KeyCode == Keys.Space ) {
				ChangeObjectVisibility();
			}
		}

		/// <summary>
		/// Whether the object can join the selection from the tree.
		/// </summary>
		protected virtual bool IsSelectable( string szUID )
		{
			return m_ViewManager.GetShapeByUID( szUID ) != null;
		}

		/// <summary>
		/// Check the selection just taken from the tree or the canvas before it is mirrored; may change the set.
		/// </summary>
		protected virtual void ValidateSelection( bool isFromTree )
		{
		}

		/// <summary>
		/// Whether the shape belongs to the selection a host action runs beside this one, e.g. a path point; a pick
		/// of such shapes only is that selection's and leaves this one as it is.
		/// </summary>
		protected virtual bool IsHostShape( TopoDS_Shape shape )
		{
			return false;
		}

		/// <summary>
		/// Whether a canvas pick that took the given objects leaves the selection as it is, e.g. one that missed the
		/// shapes a host action offers; by default every pick replaces the selection.
		/// </summary>
		/// <param name="pickedIDSet">IDs of the objects the pick hit, of any kind; empty for a blank pick.</param>
		protected virtual bool IsMissKept( IReadOnlyCollection<string> pickedIDSet )
		{
			return false;
		}

		protected void SyncSelectionFromView()
		{
			HashSet<string> pickedIDSet = new HashSet<string>();
			int nShapeCount = 0;
			int nHostShapeCount = 0;

			// get the selected ID
			m_Viewer.GetAISContext().InitSelected();
			while( m_Viewer.GetAISContext().MoreSelected() ) {
				TopoDS_Shape selectedShape = m_Viewer.GetAISContext().SelectedShape();
				if( selectedShape != null && !selectedShape.IsNull() ) {
					nShapeCount++;
					if( IsHostShape( selectedShape ) ) {
						nHostShapeCount++;
					}

					// find the corresponding UID
					string szUID = m_ViewManager.GetUIDByShape( selectedShape );
					if( !string.IsNullOrEmpty( szUID ) ) {
						pickedIDSet.Add( szUID );
					}
				}
				m_Viewer.GetAISContext().NextSelected();
			}

			// the host action's selection handles the same click
			bool isHostPick = nShapeCount > 0 && nHostShapeCount == nShapeCount;
			if( isHostPick || IsMissKept( pickedIDSet ) ) {
				return;
			}
			m_SelectedIDSet.Clear();
			m_SelectedIDSet.UnionWith( pickedIDSet );
			ValidateSelection( false );
			SyncSelectionFromSet();
		}

		protected void SyncSelectionFromTree()
		{
			if( m_bSuppressTreeViewSync ) {
				return;
			}
			m_SelectedIDSet.Clear();

			// get the selected ID
			foreach( TreeNode node in SelectionTree.SelectedNodes ) {

				// Tag holds the real data ID; display text is renumbered on every refresh and must not be used as an ID
				string dataID = node?.Tag as string;
				if( string.IsNullOrEmpty( dataID ) ) {
					continue;
				}
				if( IsSelectable( dataID ) ) {
					m_SelectedIDSet.Add( dataID );
				}
			}
			ValidateSelection( true );
			SyncSelectionFromSet();
		}

		protected void SyncSelectionFromSet()
		{
			MirrorSelection();
			SelectionChange?.Invoke();
		}

		// show the selected set on the tree and the canvas
		void MirrorSelection()
		{
			// sync to tree
			m_bSuppressTreeViewSync = true;
			SelectionTree.ClearSelection();
			foreach( string szUID in m_SelectedIDSet ) {
				if( !m_ViewManager.TreeNodeMap.ContainsKey( szUID ) ) {
					continue;
				}
				SelectionTree.SelectNode( m_ViewManager.TreeNodeMap[ szUID ] );
			}
			m_bSuppressTreeViewSync = false;

			// sync to view
			m_Viewer.GetAISContext().ClearSelected( false );
			foreach( string szUID in m_SelectedIDSet ) {
				if( !m_ViewManager.ViewObjectMap.ContainsKey( szUID ) ) {
					continue;
				}
				ViewObject viewObject = m_ViewManager.ViewObjectMap[ szUID ];
				if( viewObject == null || viewObject.AISHandle == null ) {
					continue;
				}
				m_Viewer.GetAISContext().AddOrRemoveSelected( viewObject.AISHandle, false );
			}
			m_Viewer.UpdateView();
		}

		void ChangeObjectVisibility( string szUID )
		{
			// toggle the visibility of the selected object
			if( string.IsNullOrEmpty( szUID )
				|| !m_ViewManager.ViewObjectMap.ContainsKey( szUID )
				|| !m_ViewManager.TreeNodeMap.ContainsKey( szUID ) ) {
				return;
			}
			ViewObject viewObject = m_ViewManager.ViewObjectMap[ szUID ];
			if( viewObject == null || viewObject.AISHandle == null ) {
				return;
			}
			TreeNode node = m_ViewManager.TreeNodeMap[ szUID ];
			if( node == null ) {
				return;
			}

			// toggle visibility
			viewObject.Visible = !viewObject.Visible;
			if( viewObject.Visible ) {
				node.ForeColor = ThemeColors.TEXT;
				m_Viewer.GetAISContext().Display( viewObject.AISHandle, false );
			}
			else {
				node.ForeColor = ThemeColors.TEXT_DISABLED;
				m_Viewer.GetAISContext().Erase( viewObject.AISHandle, false );
			}
		}

		void TreeViewSelectionChanged( object sender, EventArgs e )
		{
			SyncSelectionFromTree();
		}

		protected bool m_bSuppressTreeViewSync = false;

		// selection sync
		protected readonly HashSet<string> m_SelectedIDSet = new HashSet<string>();

		// viewer mouse action
		readonly AIS_RubberBand m_RubberBand;
		int m_RubberBandStartX = 0;
		int m_RubberBandStartY = 0;
		int m_SelectStartX = 0;
		int m_SelectStartY = 0;
		int m_MouseDownX = 0;
		int m_MouseDownY = 0;
		bool m_IsDragging = false;

		// pixels - prevent unintended drag from focus change
		const int DRAG_THRESHOLD = 3;
	}
}
