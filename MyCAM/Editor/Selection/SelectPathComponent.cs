using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using MyCAM.App;
using MyCAM.Data;
using OCC.TopoDS;
using OCCViewer;

namespace MyCAM.Editor
{
	/// <summary>
	/// The shared path selection of the CAM and simulation editors, started and stopped only by the editor. A
	/// running action limits it with <see cref="ApplyConstraint"/> and never changes the selected paths itself.
	/// </summary>
	internal class SelectPathComponent : SelectObjectComponent
	{
		/// <summary>
		/// Delete was pressed; the editor handles it as the remove entry.
		/// </summary>
		public Action RemovePath;

		/// <summary>
		/// The user tried to select a path the applied constraint rejects; the path stays unselected.
		/// </summary>
		public Action WithPathCantSelect;

		// single select mode: only allow one path to be selected at a time
		public bool isSingleSelectMode
		{
			get { return m_SingleSelectMode; }
			set
			{
				m_SingleSelectMode = value;

				// sync TreeView's multi-select permission
				SelectionTree.isAllowMultiSelect = !value;
			}
		}

		public SelectPathComponent( DataManager dataManager, Viewer viewer, TreeView treeView, ViewManager viewManager )
			: base( dataManager, viewer, treeView, viewManager )
		{
		}

		/// <summary>
		/// Limit what the user can select while an action runs; disposing the result restores the previous state.
		/// Neither applying nor disposing changes the selected paths.
		/// </summary>
		/// <exception cref="InvalidOperationException">Another constraint is applied.</exception>
		public IDisposable ApplyConstraint( SelectionConstraint constraint )
		{
			if( constraint == null ) {
				throw new ArgumentNullException( "ApplyConstraint argument null" );
			}

			// only one action limits the selection at a time
			if( m_Constraint != null ) {
				throw new InvalidOperationException( "A selection constraint is already applied" );
			}
			m_Constraint = constraint;
			m_WasSingleSelectMode = isSingleSelectMode;
			if( constraint.IsSingleSelect ) {
				isSingleSelectMode = true;
			}
			UpdateCanvasPickability();
			return new ConstraintScope( this );
		}

		public void SelectPathByID( string pathID )
		{
			if( !IsSelectable( pathID ) ) {
				return;
			}

			// enforce single select: clear previous selection first
			if( isSingleSelectMode ) {
				m_SelectedIDSet.Clear();
			}

			if( !m_SelectedIDSet.Contains( pathID ) ) {
				m_SelectedIDSet.Add( pathID );
				SyncSelectionFromSet();
			}
		}

		public static bool IsStdPatternPath( string pathID )
		{
			if( !DataGettingHelper.GetPathType( pathID, out PathType pathType ) ) {
				return false;
			}
			return DataGettingHelper.IsStdPattern( pathType );
		}

		public static bool IsSpecialPath( string pathID )
		{
			if( string.IsNullOrEmpty( pathID ) ) {
				return false;
			}
			if( !DataGettingHelper.GetGeomDataByID( pathID, out IGeomData geomData ) ) {
				return false;
			}
			if( geomData.PathType != PathType.Contour ) {
				return false;
			}
			if( !DataGettingHelper.GetCraftDataByID( pathID, out CraftData craftData ) ) {
				return false;
			}
			SpecialToolVecData specialToolVecData = craftData.SpecialToolVecData;
			if( specialToolVecData == null ) {
				return false;
			}
			return specialToolVecData.Mode != ToolVecMode.Interpolate;
		}

		protected override void OnStart()
		{
			base.OnStart();

			// the constraint outlives a restart, so the paths it rejects are deactivated again
			UpdateCanvasPickability();
		}

		protected override void ActivateObject()
		{
			m_ViewManager.ActivePaths( m_DataManager.PathIDList );
		}

		protected override void DeactivateObject()
		{
			m_ViewManager.DeactivePaths( m_DataManager.PathIDList );
		}

		protected override bool IsSelectable( string pathID )
		{
			if( string.IsNullOrEmpty( pathID ) ) {
				return false;
			}
			bool isRejected = m_Constraint != null && m_Constraint.IsSelectable( pathID ) == false;
			if( isRejected ) {
				WithPathCantSelect?.Invoke();
				return false;
			}
			return true;
		}

		protected override void OnKeyDown( KeyEventArgs e )
		{
			if( e.KeyCode == Keys.Delete ) {
				RemovePath?.Invoke();
			}
		}

		// block Ctrl+A / Ctrl+R in single select mode
		protected override void ViewerKeyDown( KeyEventArgs e )
		{
			if( isSingleSelectMode ) {
				// only forward non-select-all key events
				OnKeyDown( e );
				return;
			}
			base.ViewerKeyDown( e );
		}

		// block rubber band drag in single select mode
		protected override void ViewerMouseDown( MouseEventArgs e )
		{
			if( isSingleSelectMode ) {
				// do not setup rubber band, just record position for click detection
				return;
			}
			base.ViewerMouseDown( e );
		}

		protected override void ViewerMouseMove( MouseEventArgs e )
		{
			if( isSingleSelectMode ) {
				// do not draw rubber band
				return;
			}
			base.ViewerMouseMove( e );
		}

		// in single select mode, disable XOR (Ctrl) selection so click always replaces
		protected override bool AllowXorSelection
		{
			get { return !isSingleSelectMode; }
		}

		// the action picking points of a path tells which shapes are its points
		protected override bool IsHostShape( TopoDS_Shape shape )
		{
			return m_Constraint != null && m_Constraint.IsHostShape( shape );
		}

		// while the action offers its own shapes, a pick hitting no path missed them and keeps the selection
		protected override bool IsMissKept( IReadOnlyCollection<string> pickedIDSet )
		{
			bool isHostShapeOffered = m_Constraint != null && m_Constraint.HasHostShape;
			if( isHostShapeOffered == false ) {
				return false;
			}
			bool isPathPicked = pickedIDSet.Any( m_DataManager.PathIDList.Contains );
			return isPathPicked == false;
		}

		protected override void ViewerMouseUp( MouseEventArgs e )
		{
			if( isSingleSelectMode ) {
				// do not perform rectangle selection
				return;
			}
			base.ViewerMouseUp( e );
		}

		protected override void ValidateSelection( bool isFromTree )
		{
			if( !isSingleSelectMode || m_SelectedIDSet.Count <= 1 ) {
				return;
			}
			string szMessage = isFromTree
				? m_LanguageManager.TryGetString( "Log_MultiSelectError_Tree", LOG_MULTI_SELECT_ERROR_TREE )
				: m_LanguageManager.TryGetString( "Log_MultiSelectError_View", LOG_MULTI_SELECT_ERROR_VIEW );
			MyApp.Logger.ShowOnLogPanel( string.Format( szMessage, m_SelectedIDSet.Count ), MyApp.NoticeType.Hint );

			// Clear all selections to restore valid state
			m_SelectedIDSet.Clear();
		}

		// paths that cannot be picked are deactivated on the canvas, the others activated
		void UpdateCanvasPickability()
		{
			if( IsRunning == false ) {
				return;
			}
			foreach( string pathID in m_DataManager.PathIDList ) {
				bool isPickable = m_Constraint == null
					|| ( m_Constraint.IsSelectable( pathID ) && !m_Constraint.UnpickableIDSet.Contains( pathID ) );
				if( isPickable ) {
					m_ViewManager.ActivePath( pathID );
				}
				else {
					m_ViewManager.DeactivePath( pathID );
				}
			}
		}

		void ReleaseConstraint()
		{
			m_Constraint = null;
			isSingleSelectMode = m_WasSingleSelectMode;
			UpdateCanvasPickability();
		}

		bool m_SingleSelectMode = false;
		bool m_WasSingleSelectMode;
		SelectionConstraint m_Constraint;
		readonly LanguageManager.LanguageManager m_LanguageManager =
			new LanguageManager.LanguageManager( "SelectPathComponent" );
		const string LOG_MULTI_SELECT_ERROR_VIEW = "[選取異常] 路徑單選模式下偵測到多重選取 ({0} 個項目)，已自動清除";
		const string LOG_MULTI_SELECT_ERROR_TREE = "[選取異常] 路徑單選模式下從路徑樹偵測到多重選取 ({0} 個項目)，已自動清除";

		sealed class ConstraintScope : IDisposable
		{
			public ConstraintScope( SelectPathComponent owner )
			{
				m_Owner = owner;
			}

			public void Dispose()
			{
				// disposing twice must not release a later constraint
				if( m_Owner == null ) {
					return;
				}
				m_Owner.ReleaseConstraint();
				m_Owner = null;
			}

			SelectPathComponent m_Owner;
		}
	}
}
