using System;
using System.Collections.Generic;
using System.Linq;
using MyCAM.App;
using OCC.TopoDS;

namespace MyCAM.Editor
{
	/// <summary>
	/// An action whose targets are the selected paths. The targets follow the shared selection while the action
	/// runs; the action limits what can be selected by its entry rule and restores the selection on end.
	/// </summary>
	internal abstract class PathTargetActionBase : EditActionBase
	{
		/// <exception cref="ArgumentNullException">The context is null.</exception>
		/// <exception cref="ArgumentException">The context has no shared path selection yet, or a part selection.
		/// </exception>
		protected PathTargetActionBase( EditorContext context )
			: base( context )
		{
			m_Selection = context.Selection as SelectPathComponent;
			if( m_Selection == null ) {
				throw new ArgumentException( "PathTargetActionBase needs the shared path selection" );
			}
		}

		/// <summary>
		/// Data of these paths changed; the editor redraws them.
		/// </summary>
		public event Action<IReadOnlyList<string>> PathDataChanged;

		/// <summary>
		/// Apply the entry rule to the shared selection, create the dialog and take the selected paths as targets.
		/// </summary>
		/// <exception cref="InvalidOperationException">The action type has no rule in <see cref="CAMActionRule"/>.
		/// </exception>
		public override void Start()
		{
			base.Start();
			if( CAMActionRule.TryGet( ActionType, out m_Rule ) == false ) {
				throw new InvalidOperationException( "No entry rule for " + ActionType );
			}
			m_IsSingleSelect = m_Rule.SelectionMode == EPathSelectionMode.Single;
			ApplyConstraint();
			m_Selection.SelectionChange += OnSelectionChange;
			m_Selection.WithPathCantSelect += ShowUnselectableHint;

			// the action may end itself while starting, e.g. without machine data
			OnStart();
			if( IsEnded ) {
				return;
			}
			TakeTargets();
		}

		/// <summary>
		/// The selected paths in path list order; empty when nothing is selected.
		/// </summary>
		protected IReadOnlyList<string> TargetIDList => m_TargetIDList;

		/// <summary>
		/// Whether only one path can be selected now.
		/// </summary>
		protected bool IsSingleSelect => m_IsSingleSelect;

		/// <summary>
		/// Create the dialog; the targets are taken right after.
		/// </summary>
		protected abstract void OnStart();

		/// <summary>
		/// The targets were taken or changed; fill the dialog with their representative values. The list is empty
		/// when nothing is selected, unless <see cref="OnTargetsCleared"/> is overridden.
		/// </summary>
		protected abstract void OnTargetsChanged( IReadOnlyList<string> targetIDList );

		/// <summary>
		/// Nothing is selected: the action keeps running with editing disabled until paths are selected again. It
		/// drops the data of the previous targets and fills the dialog with the values of no target, by default as
		/// <see cref="OnTargetsChanged"/> does with an empty list.
		/// </summary>
		protected virtual void OnTargetsCleared()
		{
			OnTargetsChanged( m_TargetIDList );
		}

		/// <summary>
		/// For the bases built on this one: the targets were taken, before <see cref="OnTargetsChanged"/> or
		/// <see cref="OnTargetsCleared"/>.
		/// </summary>
		protected virtual void OnTargetsTaken()
		{
		}

		protected override void OnEnd()
		{
			m_Selection.SelectionChange -= OnSelectionChange;
			m_Selection.WithPathCantSelect -= ShowUnselectableHint;
			m_ConstraintScope?.Dispose();
			m_ConstraintScope = null;
			base.OnEnd();
		}

		/// <summary>
		/// Tell the editor that data of these paths was written.
		/// </summary>
		protected void RaisePathDataChanged( IReadOnlyList<string> pathIDList )
		{
			PathDataChanged?.Invoke( pathIDList );
		}

		/// <summary>
		/// Allow only one selected path.
		/// </summary>
		/// <returns>False when several paths are selected; the selection is not changed.</returns>
		protected bool TrySwitchToSingle()
		{
			if( m_TargetIDList.Count > 1 ) {
				return false;
			}
			m_IsSingleSelect = true;
			ApplyConstraint();
			return true;
		}

		/// <summary>
		/// Allow several selected paths.
		/// </summary>
		protected void SwitchToMulti()
		{
			m_IsSingleSelect = false;
			ApplyConstraint();
		}

		/// <summary>
		/// Paths that cannot be picked on the canvas but stay selected, e.g. the one whose points are being edited.
		/// </summary>
		/// <param name="pathIDList">The paths; null for none.</param>
		/// <param name="isHostShape">Shapes the action picks itself in their place, e.g. the points; a pick of them
		/// leaves the selection as it is. Null for none.</param>
		protected void SetUnpickablePaths( IEnumerable<string> pathIDList, Func<TopoDS_Shape, bool> isHostShape )
		{
			m_UnpickableIDList = pathIDList?.ToList() ?? new List<string>();
			m_IsHostShape = isHostShape;
			ApplyConstraint();
		}

		/// <summary>
		/// The value all targets agree on, otherwise the fallback, which only represents them.
		/// </summary>
		protected static TValue GetRepresentative<TValue>( IEnumerable<TValue> valueList, TValue fallback )
		{
			List<TValue> distinctList = valueList.Distinct().Take( 2 ).ToList();
			return distinctList.Count == 1 ? distinctList[ 0 ] : fallback;
		}

		void ApplyConstraint()
		{
			// applying goes over every path on the canvas, so an unchanged constraint is kept
			bool isUnchanged = m_ConstraintScope != null && m_AppliedConstraint != null
				&& m_AppliedConstraint.IsSingleSelect == m_IsSingleSelect
				&& m_AppliedUnpickableIDSet.SetEquals( m_UnpickableIDList )
				&& Equals( m_AppliedHostShape, m_IsHostShape );
			if( isUnchanged ) {
				return;
			}

			// only one constraint can be applied, so a new mode replaces the old constraint
			m_ConstraintScope?.Dispose();
			m_AppliedConstraint = new SelectionConstraint( m_Rule.IsSupported, m_IsSingleSelect, m_UnpickableIDList,
				m_IsHostShape );
			m_AppliedHostShape = m_IsHostShape;
			m_AppliedUnpickableIDSet = new HashSet<string>( m_UnpickableIDList );
			m_ConstraintScope = m_Selection.ApplyConstraint( m_AppliedConstraint );
		}

		void OnSelectionChange()
		{
			if( IsEnded ) {
				return;
			}
			TakeTargets();
		}

		void TakeTargets()
		{
			HashSet<string> selectedIDSet = new HashSet<string>( m_Selection.GetSelectedIDs() );
			m_TargetIDList = m_DataManager.PathIDList.Where( selectedIDSet.Contains ).ToList();
			OnTargetsTaken();
			if( m_TargetIDList.Count == 0 ) {
				Dialog?.SetEditEnabled( false,
					m_LanguageManager.TryGetString( "PleaseSelectPath", PLEASE_SELECT_PATH ) );
				OnTargetsCleared();
				return;
			}

			// enable all first; the action then disables what its targets do not support
			Dialog?.SetEditEnabled( true, null );
			OnTargetsChanged( m_TargetIDList );
		}

		void ShowUnselectableHint()
		{
			MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "PathCannotSelect", PATH_CANNOT_SELECT ),
				MyApp.NoticeType.Warning );
		}

		readonly SelectPathComponent m_Selection;
		CAMActionRule m_Rule;
		IDisposable m_ConstraintScope;
		SelectionConstraint m_AppliedConstraint;
		Func<TopoDS_Shape, bool> m_AppliedHostShape;
		HashSet<string> m_AppliedUnpickableIDSet = new HashSet<string>();
		bool m_IsSingleSelect;
		List<string> m_TargetIDList = new List<string>();
		List<string> m_UnpickableIDList = new List<string>();
		Func<TopoDS_Shape, bool> m_IsHostShape;

		const string PLEASE_SELECT_PATH = "[操作提醒]請選擇路徑";
		const string PATH_CANNOT_SELECT = "[操作提醒]選取的路徑不支援此功能";
		readonly LanguageManager.LanguageManager m_LanguageManager =
			new LanguageManager.LanguageManager( "PathTargetActionBase" );
	}
}
