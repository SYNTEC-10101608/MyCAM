using System;
using System.Collections.Generic;
using System.Linq;
using MyCAM.App;
using MyCAM.Data;
using MyCAM.PathCache;
using OCC.TopoDS;

namespace MyCAM.Editor
{
	internal class ExtendedGCodeAction : PointEditActionBase
	{
		public ExtendedGCodeAction( EditorContext context )
			: base( context )
		{
		}

		public override EditActionType ActionType
		{
			get
			{
				return EditActionType.ExtendedGCode;
			}
		}

		protected override void OnStart()
		{
			// the positions on whole paths come first, the control points are picked after switching to them
			SetPointMode( false );
			m_Dlg = new ExtendedGCodeDlg();
			m_Dlg.AddRequested += OnAddRequested;
			m_Dlg.DeleteRequested += OnDeleteRequested;
			m_Dlg.PositionChanged += OnPositionChanged;
			m_Dlg.ContentChanged += OnContentChanged;
			m_Dlg.ToStartOrEndRequested += OnToStartOrEndRequested;
			OpenDialog( m_Dlg );
		}

		protected override void OnTargetsChanged( IReadOnlyList<string> targetIDList )
		{
			// the text typed for the old targets is kept before they change
			m_Dlg.FlushContent();
			m_nSelectCADIndex = null;
			m_Param = null;
			if( !TryLoadPaths( targetIDList ) ) {
				m_Dlg.SetEditEnabled( false, null );
				return;
			}

			// the control points wait for a pick
			if( m_GCodeType == ExtendedGCodeType.ControlPoint ) {
				m_Dlg.ShowControlPointWithoutPick();
				return;
			}
			m_Param = BuildExtendedGCodeParameter( m_GCodeType, null, null );
			m_Dlg.ResetParam( m_Param );
		}

		protected override void OnTargetsCleared()
		{
			m_Dlg.FlushContent();
			m_nSelectCADIndex = null;
			m_Param = null;
			m_CraftDataList.Clear();
			m_PathCacheList.Clear();
			m_Dlg.ResetParam( null );
		}

		protected override void OnPointSelected( int nSelectIndex, TopoDS_Shape selectedVertex )
		{
			if( nSelectIndex == m_nSelectCADIndex ) {
				return;
			}
			m_Dlg.FlushContent();
			m_nSelectCADIndex = nSelectIndex;
			if( TryBuildExtendedGCodeParameter( ExtendedGCodeType.ControlPoint, m_nSelectCADIndex ) ) {
				m_Dlg.ResetParam( m_Param );
			}
		}

		protected override void OnEnd()
		{
			if( m_Dlg != null ) {
				m_Dlg.FlushContent();
				m_Dlg.AddRequested -= OnAddRequested;
				m_Dlg.DeleteRequested -= OnDeleteRequested;
				m_Dlg.PositionChanged -= OnPositionChanged;
				m_Dlg.ContentChanged -= OnContentChanged;
				m_Dlg.ToStartOrEndRequested -= OnToStartOrEndRequested;
			}
			base.OnEnd();
		}

		#region Path Selection

		bool IsSinglePathSelected => TargetIDList.Count == 1;

		readonly List<CraftData> m_CraftDataList = new List<CraftData>();
		readonly List<ContourCache> m_PathCacheList = new List<ContourCache>();

		const string CANNOT_GET_PATH_CRAFT_INFO = "無法獲取路徑 {0} 的加工資訊";

		bool TryLoadPaths( IReadOnlyList<string> pathIDList )
		{
			m_CraftDataList.Clear();
			m_PathCacheList.Clear();
			foreach( string pathID in pathIDList ) {
				if( !DataGettingHelper.GetCraftDataByID( pathID, out CraftData craftData )
					|| !DataGettingHelper.GetContourCacheByID( pathID, out ContourCache pathCache ) ) {
					string szMessage = string.Format( m_LanguageManager.TryGetString( "CannotGetPathCraftInfo",
						CANNOT_GET_PATH_CRAFT_INFO ), m_DataManager.GetPathName( pathID ) );
					MyApp.Logger.ShowOnLogPanel( szMessage, MyApp.NoticeType.Warning );
					m_CraftDataList.Clear();
					m_PathCacheList.Clear();
					return false;
				}
				m_CraftDataList.Add( craftData );
				m_PathCacheList.Add( pathCache );
			}
			return true;
		}

		#endregion

		#region Point Selection

		// point index control
		int? m_nSelectCADIndex = null;

		int? GetCurrentStoredIndex()
		{
			if( m_Param == null || m_Param.GCodeType != ExtendedGCodeType.ControlPoint || m_nSelectCADIndex == null ) {
				return null;
			}
			return GetStoredIndex( m_nSelectCADIndex.Value, m_Param.IsPathStartPoint );
		}

		int GetStoredIndex( int cadIndex, bool? isPathStartPoint )
		{
			// end point and start point share the same CAD index,
			// use closed point index to distinguish the end point
			if( isPathStartPoint == false ) {
				return SpecialPointIndex.CLOSED_POINT_INDEX;
			}
			return cadIndex;
		}
		#endregion

		#region Dialog Handling

		ExtendedGCodeDlg m_Dlg = null;
		ExtendedGCodeParam m_Param = null;

		// the position edited; kept while nothing is selected
		ExtendedGCodeType m_GCodeType = ExtendedGCodeType.TraverseHead;

		bool TryBuildExtendedGCodeParameter( ExtendedGCodeType gCodeType, int? cadIndex, bool? isPathStartPoint = null )
		{
			if( gCodeType != ExtendedGCodeType.ControlPoint ) {
				m_Param = BuildExtendedGCodeParameter( gCodeType, null, null );
				return true;
			}

			// must have CAD index for control point
			if( cadIndex == null ) {
				return false;
			}

			// only closed path start point can toggle between start and end
			if( !IsClosedPathStartPoint( cadIndex.Value ) ) {
				isPathStartPoint = null;
			}
			else if( isPathStartPoint == null ) {
				isPathStartPoint = true;
			}

			int nStoredIndex = GetStoredIndex( cadIndex.Value, isPathStartPoint );
			m_Param = BuildExtendedGCodeParameter( gCodeType, nStoredIndex, isPathStartPoint );

			return true;
		}

		ExtendedGCodeParam BuildExtendedGCodeParameter( ExtendedGCodeType gCodeType, int? cadIndex, bool? isPathStartPoint )
		{
			Tuple<ExtendedGCodeType, int?> key = Tuple.Create( gCodeType, cadIndex );

			if( IsSinglePathSelected ) {
				CraftData craftData = m_CraftDataList.First();

				if( craftData.ExtendedGCodeMap.TryGetValue( key, out string content ) ) {
					return new ExtendedGCodeParam( true, gCodeType, content, isPathStartPoint, true );
				}

				return new ExtendedGCodeParam( false, gCodeType, string.Empty, isPathStartPoint, true );
			}

			// mixed multi path values are blank but remain editable when any path has data
			bool hasAnyValue = false;
			bool allHaveValue = true;
			string firstContent = null;
			bool hasSameContent = true;
			foreach( CraftData data in m_CraftDataList ) {
				if( data.ExtendedGCodeMap.TryGetValue( key, out string content ) ) {
					if( !hasAnyValue ) {
						firstContent = content;
					}
					else if( firstContent != content ) {
						hasSameContent = false;
						break;
					}
					hasAnyValue = true;
				}
				else {
					allHaveValue = false;
				}
			}

			string displayContnet = ( hasAnyValue && allHaveValue && hasSameContent ) ? firstContent : string.Empty;
			bool isMixData = hasAnyValue && ( !allHaveValue || !hasSameContent );
			return new ExtendedGCodeParam( hasAnyValue, gCodeType, displayContnet, isPathStartPoint, false, isMixData );
		}

		bool IsClosedPathStartPoint( int cadIndex )
		{
			if( m_PathCacheList.First().MainPathPointList.Count == 0 ) {
				return false;
			}

			return SpecialPointIndex.IsClosedPointIndex( m_PathCacheList.First().MainPathPointList.Last().InitPathIndex )
				&& ( cadIndex == m_PathCacheList.First().MainPathPointList.First().InitPathIndex );
		}

		void OnAddRequested()
		{
			if( m_Param == null ) {
				return;
			}

			m_Param.IsModified = true;
			foreach( CraftData craftData in m_CraftDataList ) {
				craftData.SetExtendedGCode( m_Param.GCodeType, GetCurrentStoredIndex(), m_Param.Content );
			}
			RaisePathDataChanged( TargetIDList );
		}

		void OnDeleteRequested()
		{
			if( m_Param == null ) {
				return;
			}

			foreach( CraftData craftData in m_CraftDataList ) {
				craftData.RemoveExtendedGCode( m_Param.GCodeType, GetCurrentStoredIndex() );
			}
			m_Param.IsModified = false;
			m_Param.Content = string.Empty;
			RaisePathDataChanged( TargetIDList );
		}

		// the control points take one path, the other positions any number of paths
		void OnPositionChanged( ExtendedGCodeType gCodeType )
		{
			if( TargetIDList.Count == 0 ) {
				return;
			}
			if( gCodeType == ExtendedGCodeType.ControlPoint ) {
				if( !TrySwitchToSingle() ) {
					m_Dlg.ResetParam( m_Param );
					return;
				}
				m_GCodeType = gCodeType;
				m_nSelectCADIndex = null;
				m_Param = null;
				SetPointMode( true );
				m_Dlg.ShowControlPointWithoutPick();
				return;
			}
			if( m_GCodeType == ExtendedGCodeType.ControlPoint ) {
				SetPointMode( false );
				SwitchToMulti();
				m_nSelectCADIndex = null;
			}
			m_GCodeType = gCodeType;
			m_Param = BuildExtendedGCodeParameter( gCodeType, null, null );
			m_Dlg.ResetParam( m_Param );
		}

		void OnContentChanged( string content )
		{
			if( m_Param == null || !m_Param.IsModified || m_Param.Content == content ) {
				return;
			}

			m_Param.Content = content;
			foreach( CraftData craftData in m_CraftDataList ) {
				craftData.SetExtendedGCode( m_Param.GCodeType, GetCurrentStoredIndex(), m_Param.Content );
			}
			RaisePathDataChanged( TargetIDList );
		}

		// only a single path in the control point mode
		void OnToStartOrEndRequested()
		{
			bool isToggleable = EditingPathID != null && m_Param != null && m_Param.IsPathStartPoint != null
				&& m_PathCacheList.Count == 1 && m_PathCacheList[ 0 ].MainPathPointList.Count > 0;
			if( isToggleable == false ) {
				return;
			}

			bool toStart = ( m_Param.IsPathStartPoint != true );
			if( TryBuildExtendedGCodeParameter( ExtendedGCodeType.ControlPoint, m_nSelectCADIndex, toStart ) ) {
				m_Dlg.ResetParam( m_Param );
			}
		}

		#endregion

		readonly LanguageManager.LanguageManager m_LanguageManager =
			new LanguageManager.LanguageManager( "ExtendedGCodeAction" );
	}
}
