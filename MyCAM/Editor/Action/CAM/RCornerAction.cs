using System.Collections.Generic;
using System.Linq;
using MyCAM.App;
using MyCAM.Data;
using MyCAM.Editor.Renderer;
using MyCAM.PathCache;
using OCC.AIS;
using OCC.Aspect;
using OCC.Prs3d;
using OCC.Quantity;
using OCC.TopoDS;
using OCCViewer;

namespace MyCAM.Editor
{
	internal class RCornerAction : PointEditActionBase
	{
		public RCornerAction( EditorContext context )
			: base( context )
		{
			m_Viewer = context.Viewer;
		}

		public override EditActionType ActionType
		{
			get
			{
				return EditActionType.RCorner;
			}
		}

		protected override void OnStart()
		{
			m_Dlg = new RCornerDlg();
			m_Dlg.DeleteRequested += OnDeleteRequested;
			m_Dlg.SwitchStartOrEndRequested += OnSwitchStartOrEndRequested;
			OpenDialog( m_Dlg );
			m_RCornerRenderer = new RCornerRenderer( m_Viewer, m_DataManager );
		}

		protected override void OnTargetsChanged( IReadOnlyList<string> targetIDList )
		{
			ResetPointSelection();
			m_RCornerRenderer.Remove( true );
			if( !TryLoadPath( EditingPathID ) ) {
				m_Dlg.SetEditEnabled( false, null );
				return;
			}
			m_RCornerRenderer.Show( new List<string> { EditingPathID }, true );
			UpdateDialogState();
		}

		protected override void OnTargetsCleared()
		{
			ResetPointSelection();
			m_RCornerRenderer.Remove( true );
			m_CraftData = null;
			m_PathCache = null;
		}

		protected override void OnEnd()
		{
			HideSelectedVertexHighlight();
			m_RCornerRenderer?.Remove( true );
			m_RCornerRenderer = null;
			if( m_Dlg != null ) {
				m_Dlg.DeleteRequested -= OnDeleteRequested;
				m_Dlg.SwitchStartOrEndRequested -= OnSwitchStartOrEndRequested;
			}
			base.OnEnd();
		}

		bool TryLoadPath( string szPathID )
		{
			m_CraftData = null;
			m_PathCache = null;
			bool isLoaded = DataGettingHelper.GetCraftDataByID( szPathID, out CraftData craftData )
				&& DataGettingHelper.GetContourCacheByID( szPathID, out m_PathCache );
			if( isLoaded == false ) {
				m_PathCache = null;
				MyApp.Logger.ShowOnLogPanel( string.Format( m_LanguageManager.TryGetString( "CannotGetPathCraftInfo",
					CANNOT_GET_PATH_CRAFT_INFO ), szPathID ), MyApp.NoticeType.Warning );
				return false;
			}
			m_CraftData = craftData;
			return true;
		}

		#region Point Selection

		int? m_FirstSelectedCADIndex = null;
		RCornerData m_SelectedRange = null;
		AIS_Shape m_SelectedVertexHighlight = null;
		RCornerRenderer m_RCornerRenderer = null;

		void ResetPointSelection()
		{
			m_FirstSelectedCADIndex = null;
			m_SelectedRange = null;
			HideSelectedVertexHighlight();
		}

		protected override void OnPointSelected( int nSelectIndex, TopoDS_Shape selectedVertex )
		{
			// no valid path data; nothing to do
			if( m_CraftData == null ) {
				return;
			}
			m_Viewer.GetAISContext().ClearSelected( true );

			if( m_FirstSelectedCADIndex == null ) {
				// before click: no point is selected; select an existing range or start a new point
				SelectRangeOrSelectFirstPoint( nSelectIndex, selectedVertex );
			}
			else {
				// before click: the first point is selected; add a range or cancel the selected point
				AddRangeOrCancelFirstPoint( nSelectIndex );
			}
			UpdateDialogState();
			m_Viewer.UpdateView();
		}

		void SelectRangeOrSelectFirstPoint( int nSelectIndex, TopoDS_Shape selectedVertex )
		{
			// check if the clicked point is inside an existing range or on the boundary of a range
			m_PathCache.TryGetRCornerSelectionInfo(
				nSelectIndex,
				out RCornerData rangeContainingPoint,
				out RCornerData rangeWithPointAtBoundary );
			bool isOnExistingRCornerRange = rangeContainingPoint != null;
			bool isOnExistingRCornerBoundary = rangeWithPointAtBoundary != null;

			// middle of an existing range: pure select (for delete)
			if( isOnExistingRCornerRange && !isOnExistingRCornerBoundary ) {
				m_SelectedRange = rangeContainingPoint;
				m_FirstSelectedCADIndex = null;
				ShowSelectedVertexHighlight( selectedVertex );
				return;
			}

			// end point of a range (select it and use it as the first point), or a blank point (select it as the first point)
			m_SelectedRange = isOnExistingRCornerBoundary ? rangeWithPointAtBoundary : null;
			m_FirstSelectedCADIndex = nSelectIndex;
			ShowSelectedVertexHighlight( selectedVertex );
		}

		void AddRangeOrCancelFirstPoint( int nSelectIndex )
		{
			int firstIndex = m_FirstSelectedCADIndex.Value;
			int secondIndex = nSelectIndex;

			// click the same first point again: cancel the first point selection
			if( firstIndex == secondIndex ) {
				ResetPointSelection();
				return;
			}

			bool isClosedPath = IsClosedPath();
			RCornerData newRCornerRange = BuildRCornerRange( firstIndex, secondIndex, isClosedPath );
			if( !m_PathCache.TryBuildAddRCornerChange( newRCornerRange,
				out List<RCornerData> rangesToRemove, out RCornerData rangeToAdd )
				|| !m_CraftData.ApplyRCornerChange( rangesToRemove, rangeToAdd ) ) {
				MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "RCornerAddFail", RCORNER_ADD_FAIL ), MyApp.NoticeType.Warning );
			}
			FinishAddPoint();
		}

		RCornerData BuildRCornerRange( int firstIndex, int secondIndex, bool isClosedPath )
		{
			bool firstIsClosedPathStartOrEndPoint = isClosedPath && IsClosedPathStartOrEndPoint( firstIndex );
			bool secondIsClosedPathStartOrEndPoint = isClosedPath && IsClosedPathStartOrEndPoint( secondIndex );

			// one of the points is the start or end point of a closed path
			if( firstIsClosedPathStartOrEndPoint && !secondIsClosedPathStartOrEndPoint ) {
				return BuildPathStartOrEndPointRange( otherIndex: secondIndex );
			}
			if( secondIsClosedPathStartOrEndPoint && !firstIsClosedPathStartOrEndPoint ) {
				return BuildPathStartOrEndPointRange( otherIndex: firstIndex );
			}

			// both are the closed path start/end point: whole path
			if( firstIsClosedPathStartOrEndPoint && secondIsClosedPathStartOrEndPoint ) {
				return new RCornerData( GetPathStartCADIndex(), SpecialPointIndex.CLOSED_POINT_INDEX );
			}

			// both normal: store real CAD indices; ordering is resolved in CAM space
			return new RCornerData( firstIndex, secondIndex );
		}

		// build a range that touches the start or end point of a closed path
		RCornerData BuildPathStartOrEndPointRange( int otherIndex )
		{
			RCornerData asStart = new RCornerData( GetPathStartCADIndex(), otherIndex );
			RCornerData asEnd = new RCornerData( otherIndex, SpecialPointIndex.CLOSED_POINT_INDEX );

			if( m_PathCache.CanAddRCorner( asStart ) ) {
				return asStart;
			}
			return asEnd;
		}

		// the CAD index of the current machining start point (start-point-change aware)
		int GetPathStartCADIndex()
		{
			if( m_PathCache == null || m_PathCache.MainPathPointList.Count == 0 ) {
				return 0;
			}
			return m_PathCache.MainPathPointList.First().InitPathIndex;
		}

		void FinishAddPoint()
		{
			ResetPointSelection();
			RaisePathDataChanged( new List<string> { EditingPathID } );
			RefreshSegmentRenderer();
		}

		bool IsClosedPath()
		{
			if( m_PathCache == null || m_PathCache.MainPathPointList.Count == 0 ) {
				return false;
			}
			return SpecialPointIndex.IsClosedPointIndex( m_PathCache.MainPathPointList.Last().InitPathIndex );
		}

		// the start or end point is the CAD point whose index equals the first main path point's init index on a closed path
		bool IsClosedPathStartOrEndPoint( int nCADIndex )
		{
			if( m_PathCache == null || m_PathCache.MainPathPointList.Count == 0 ) {
				return false;
			}
			return nCADIndex == m_PathCache.MainPathPointList.First().InitPathIndex;
		}

		// maintain highlight the selected vertex with a green ball
		void ShowSelectedVertexHighlight( TopoDS_Shape selectedVertex )
		{
			// clear previous highlight
			HideSelectedVertexHighlight();

			if( selectedVertex == null || selectedVertex.IsNull() ) {
				return;
			}

			// highlight the selected vertex with a green ball
			m_SelectedVertexHighlight = new AIS_Shape( selectedVertex );
			Prs3d_PointAspect pointAspect = new Prs3d_PointAspect(
				Aspect_TypeOfMarker.Aspect_TOM_BALL,
				new Quantity_Color( Quantity_NameOfColor.Quantity_NOC_GREEN ),
				3.0f
			);
			m_SelectedVertexHighlight.Attributes().SetPointAspect( pointAspect );

			m_Viewer.GetAISContext().Display( m_SelectedVertexHighlight, false );
		}

		void HideSelectedVertexHighlight()
		{
			if( m_SelectedVertexHighlight != null ) {
				m_Viewer.GetAISContext().Remove( m_SelectedVertexHighlight, false );
				m_SelectedVertexHighlight = null;
			}
		}

		void RefreshSegmentRenderer()
		{
			if( m_RCornerRenderer != null && !string.IsNullOrEmpty( EditingPathID ) ) {
				m_RCornerRenderer.Show( new List<string>() { EditingPathID }, true );
			}
		}

		#endregion

		#region Dialog Handling

		RCornerDlg m_Dlg = null;

		const string RCORNER_ADD_FAIL = "無法新增：與現有區段重疊";
		const string STATUS_SELECT_MODE = "點選端點新增，點區段中間選取";
		const string STATUS_ADD_SECOND = "請點選第二點";
		const string CANNOT_GET_PATH_CRAFT_INFO = "無法獲取路徑 {0} 的加工資訊";

		void OnDeleteRequested()
		{
			if( m_SelectedRange == null || m_CraftData == null ) {
				return;
			}
			if( m_CraftData.RemoveRCorner( m_SelectedRange ) ) {
				ResetPointSelection();
				RaisePathDataChanged( new List<string> { EditingPathID } );
				RefreshSegmentRenderer();
			}
			UpdateDialogState();
		}

		void OnSwitchStartOrEndRequested()
		{
			if( m_SelectedRange == null || m_CraftData == null ) {
				return;
			}

			// build and apply the switch atomically; the old range is kept if validation fails
			if( !m_PathCache.TryBuildSwitchRCornerChange( m_SelectedRange, GetPathStartCADIndex(),
				out List<RCornerData> rangesToRemove, out RCornerData rangeToAdd )
				|| !m_CraftData.ApplyRCornerChange( rangesToRemove, rangeToAdd ) ) {
				MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "RCornerAddFail", RCORNER_ADD_FAIL ),
					MyApp.NoticeType.Warning );
				return;
			}

			// back to state 0 (clear selection and highlight)
			ResetPointSelection();

			RaisePathDataChanged( new List<string> { EditingPathID } );
			RefreshSegmentRenderer();
			UpdateDialogState();
		}

		void UpdateDialogState()
		{
			// status text
			if( m_FirstSelectedCADIndex != null ) {
				m_Dlg.SetStatus( m_LanguageManager.TryGetString( "StatusAddSecond", STATUS_ADD_SECOND ) );
			}
			else {
				m_Dlg.SetStatus( m_LanguageManager.TryGetString( "StatusSelectMode", STATUS_SELECT_MODE ) );
			}

			// delete button: only with a selected range
			m_Dlg.SetDeleteEnabled( m_SelectedRange != null );

			// switch button: only when the selected range touches a path start/end point and is not the whole path
			m_Dlg.SetSwitchEnabled( m_SelectedRange != null && !IsWholePath( m_SelectedRange )
				&& RangeContainsPathStartOrEndPoint( m_SelectedRange ) );
		}

		bool IsWholePath( RCornerData range )
		{
			return range.StartIndex == GetPathStartCADIndex() && range.EndIndex == SpecialPointIndex.CLOSED_POINT_INDEX;
		}

		bool RangeContainsPathStartOrEndPoint( RCornerData range )
		{
			return range.StartIndex == GetPathStartCADIndex() || range.EndIndex == SpecialPointIndex.CLOSED_POINT_INDEX;
		}

		#endregion

		CraftData m_CraftData;
		ContourCache m_PathCache;

		readonly Viewer m_Viewer;
		readonly LanguageManager.LanguageManager m_LanguageManager = new LanguageManager.LanguageManager( "RCornerAction" );
	}
}
