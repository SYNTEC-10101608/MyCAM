using System.Collections.Generic;
using OCC.TopoDS;

namespace MyCAM.Editor
{
	/// <summary>
	/// An action editing the points of one selected path. While exactly one path is the target and the point mode
	/// is on, its points can be picked on the canvas and the path itself cannot, though it stays selected.
	/// </summary>
	internal abstract class PointEditActionBase : PathTargetActionBase
	{
		protected PointEditActionBase( EditorContext context )
			: base( context )
		{
		}

		/// <summary>
		/// The path whose points can be picked; null when none.
		/// </summary>
		protected string EditingPathID => m_EditingPathID;

		/// <summary>
		/// The picking of the points of <see cref="EditingPathID"/>; null when none.
		/// </summary>
		protected IndexSelectComponentBase PointSelection => m_PointSelection;

		/// <summary>
		/// Whether the points are offered; on by default, an action with a mode working on whole paths turns it off.
		/// </summary>
		protected bool IsPointMode => m_IsPointMode;

		/// <summary>
		/// Turn the point picking on or off while the action runs.
		/// </summary>
		protected void SetPointMode( bool isPointMode )
		{
			if( m_IsPointMode == isPointMode ) {
				return;
			}
			m_IsPointMode = isPointMode;
			RebuildPointSelection();
		}

		/// <summary>
		/// A point of <see cref="EditingPathID"/> was picked.
		/// </summary>
		/// <param name="nIndex">Index of the point, as the point selection numbers it.</param>
		/// <param name="selectedVertex">The vertex picked, e.g. to highlight it.</param>
		protected abstract void OnPointSelected( int nIndex, TopoDS_Shape selectedVertex );

		/// <summary>
		/// Create the picking of the points of the path; by default its CAD points.
		/// </summary>
		protected virtual IndexSelectComponentBase CreatePointSelection( string szPathID )
		{
			return new IndexSelectComponent( m_DataManager, m_Context.Viewer, m_Context.TreeView,
				m_Context.ViewManager, szPathID );
		}

		protected sealed override void OnTargetsTaken()
		{
			RebuildPointSelection();
		}

		protected override void OnEnd()
		{
			DestroyPointSelection();
			base.OnEnd();
		}

		// the points follow the single target; any other target leaves no points to pick
		void RebuildPointSelection()
		{
			DestroyPointSelection();
			bool isEditable = m_IsPointMode && TargetIDList.Count == 1 && IsEnded == false;
			if( isEditable == false ) {
				SetUnpickablePaths( null, null );
				return;
			}
			m_EditingPathID = TargetIDList[ 0 ];
			SetUnpickablePaths( new List<string> { m_EditingPathID }, IsEditingPoint );
			m_PointSelection = CreatePointSelection( m_EditingPathID );
			m_PointSelection.IndexChanged += OnPointIndexChanged;
			m_PointSelection.Start();
		}

		// the points are rebuilt after the constraint is applied, so the current point selection is asked each time
		bool IsEditingPoint( TopoDS_Shape shape )
		{
			return m_PointSelection != null && m_PointSelection.IsPointShape( shape );
		}

		void DestroyPointSelection()
		{
			m_EditingPathID = null;
			if( m_PointSelection == null ) {
				return;
			}
			m_PointSelection.IndexChanged -= OnPointIndexChanged;
			m_PointSelection.End();
			m_PointSelection = null;
		}

		void OnPointIndexChanged( int nIndex, TopoDS_Shape selectedVertex )
		{
			if( IsEnded ) {
				return;
			}
			OnPointSelected( nIndex, selectedVertex );
		}

		IndexSelectComponentBase m_PointSelection;
		string m_EditingPathID;
		bool m_IsPointMode = true;
	}
}
