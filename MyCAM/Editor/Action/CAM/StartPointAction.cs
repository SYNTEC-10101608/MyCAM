using System.Collections.Generic;
using System.Linq;
using MyCAM.App;
using MyCAM.Data;
using MyCAM.Editor.Dialog;
using MyCAM.Helper;
using MyCAM.Helper.CAM;
using MyCAM.PathCache;
using OCC.TopoDS;

namespace MyCAM.Editor
{
	internal class StartPointAction : PointEditActionBase
	{
		public StartPointAction( EditorContext context )
			: base( context )
		{
		}

		public override EditActionType ActionType
		{
			get
			{
				return EditActionType.StartPoint;
			}
		}

		protected override void OnStart()
		{
			m_Dlg = new StartPointDlg();
			m_Dlg.ModeChanged += OnModeChanged;
			m_Dlg.ApplyRequested += OnApplyRequested;
			m_Dlg.AddOrRemoveStrategy += OnAddOrRemoveStrategy;
			m_Dlg.IncreaseOrDecreasePriority += OnIncreaseOrDecreasePriority;
			m_Dlg.ToleranceChanged += OnToleranceChanged;
			OpenDialog( m_Dlg );

			// one selected path is picked by hand, more are chosen automatically
			bool isManual = m_Context.Selection.GetSelectedIDs().Count == 1 && TrySwitchToSingle();
			SetPointMode( isManual );
			m_Param = new StartPointParam( !isManual, false, new List<StartPointSelectStrategy>(), 0.0 );
		}

		protected override void OnTargetsChanged( IReadOnlyList<string> targetIDList )
		{
			if( !TryLoadPaths( targetIDList ) ) {
				m_Dlg.SetEditEnabled( false, null );
				return;
			}
			m_Param.IsSingleSelectMode = targetIDList.Count == 1;
			m_Dlg.ResetParam( m_Param );
		}

		protected override void OnTargetsCleared()
		{
			m_CraftDataList.Clear();
			m_PathCacheList.Clear();
		}

		protected override void OnPointSelected( int nSelectIndex, TopoDS_Shape selectedVertex )
		{
			if( m_CraftDataList.Count != 1 ) {
				return;
			}
			SetStartPoint( EditingPathID, m_CraftDataList[ 0 ], nSelectIndex );
			RaisePathDataChanged( new List<string> { EditingPathID } );
			m_Context.Viewer.GetAISContext().ClearSelected( true );
		}

		protected override void OnEnd()
		{
			if( m_Dlg != null ) {
				m_Dlg.ModeChanged -= OnModeChanged;
				m_Dlg.ApplyRequested -= OnApplyRequested;
				m_Dlg.AddOrRemoveStrategy -= OnAddOrRemoveStrategy;
				m_Dlg.IncreaseOrDecreasePriority -= OnIncreaseOrDecreasePriority;
				m_Dlg.ToleranceChanged -= OnToleranceChanged;
			}
			base.OnEnd();
		}

		#region Path Selection

		bool TryLoadPaths( IReadOnlyList<string> pathIDList )
		{
			m_CraftDataList.Clear();
			m_PathCacheList.Clear();
			foreach( string pathID in pathIDList ) {
				if( !DataGettingHelper.GetCraftDataByID( pathID, out CraftData craftData )
					|| !DataGettingHelper.GetPathCacheByID( pathID, out IPathCache pathCache ) ) {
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

		void SetStartPoint( string pathID, CraftData craftData, int cadIndex )
		{
			craftData.SetStartPntIndex( cadIndex );

			// update coupler craft data
			if( m_DataManager.ObjectMap[ pathID ] is StdPatternObjectBase stdPatternObject && stdPatternObject.GeomData != null ) {
				StdPatternCraftCoupler stdPatternCraftCoupler = new StdPatternCraftCoupler();
				stdPatternCraftCoupler.HandleCouplerCraftForStartPoint( ref craftData, stdPatternObject.GeomData );
			}
		}

		#endregion

		#region Dialog Handling

		// picking takes one path, the automatic choice any number of paths
		void OnModeChanged()
		{
			if( m_Param.IsAutoMode ) {
				if( !TrySwitchToSingle() ) {
					m_Dlg.ResetParam( m_Param );
					return;
				}
				m_Param.IsAutoMode = false;
				SetPointMode( true );
			}
			else {
				SetPointMode( false );
				SwitchToMulti();
				m_Param.IsAutoMode = true;
			}
			m_Dlg.ResetParam( m_Param );
		}

		void OnApplyRequested()
		{
			if( !m_Param.IsAutoMode ) {
				return;
			}

			for( int i = 0; i < m_CraftDataList.Count; ++i ) {
				string pathID = TargetIDList[ i ];
				IPathCache pathCache = m_PathCacheList[ i ];
				CraftData craftdata = m_CraftDataList[ i ];

				string pathName = m_DataManager.GetPathName( pathID );

				List<CAMPoint> camPointList = null;
				List<StartPointSelectStrategy> strategies = m_Param.Strategies;

				if( pathCache is IStdPatternCache stdPatternCache ) {
					strategies = strategies
					.Where( strategy => strategy != StartPointSelectStrategy.LongestSegmentMidpoint )
					.ToList();
					camPointList = stdPatternCache.KeyCAMPointList;
				}
				else {
					camPointList = pathCache.MainPathPointList;
				}

				if( !StartPointHelper.TryChooseByPriority( camPointList, strategies, m_Param.Tolerance, out int camIndex ) ) {
					MyApp.Logger.ShowOnLogPanel( string.Format( m_LanguageManager.TryGetString( "CannotGetAutoStartPoint", CANNOT_GET_AUTO_START_POINT ), pathName ), MyApp.NoticeType.Warning );
					continue;
				}

				SetStartPoint( pathID, craftdata, camPointList[ camIndex ].InitPathIndex );
			}

			RaisePathDataChanged( TargetIDList );
		}

		void OnIncreaseOrDecreasePriority( StartPointSelectStrategy strategy, bool increaseOrDecrease )
		{
			if( !m_Param.IsAutoMode ) {
				return;
			}

			int offset = increaseOrDecrease ? -1 : 1;

			int oldIndex = m_Param.Strategies.IndexOf( strategy );
			int newIndex = oldIndex + offset;

			if( oldIndex < 0 || newIndex < 0 || newIndex >= m_Param.Strategies.Count ) {
				return;
			}

			m_Param.Strategies.RemoveAt( oldIndex );
			m_Param.Strategies.Insert( newIndex, strategy );

			m_Dlg.ResetParam( m_Param );
		}

		void OnAddOrRemoveStrategy( StartPointSelectStrategy strategy, bool addOrRemove )
		{
			if( !m_Param.IsAutoMode ) {
				return;
			}

			if( addOrRemove ) {
				if( !m_Param.Strategies.Contains( strategy ) ) {
					m_Param.Strategies.Add( strategy );
				}
			}
			else {
				m_Param.Strategies.Remove( strategy );
			}

			m_Dlg.ResetParam( m_Param );
		}

		void OnToleranceChanged( double dTolerance )
		{
			if( dTolerance < 0 ) {
				m_Dlg.ResetParam( m_Param );
				return;
			}
			m_Param.Tolerance = dTolerance;
		}

		#endregion

		// Path selection
		readonly List<CraftData> m_CraftDataList = new List<CraftData>();
		readonly List<IPathCache> m_PathCacheList = new List<IPathCache>();

		// Dialog Handling: the mode and the strategies stay while the targets change
		StartPointDlg m_Dlg = null;
		StartPointParam m_Param = null;

		readonly LanguageManager.LanguageManager m_LanguageManager = new LanguageManager.LanguageManager( "StartPointAction" );
		const string CANNOT_GET_PATH_CRAFT_INFO = "無法獲取路徑 {0} 的加工資訊";
		const string CANNOT_GET_AUTO_START_POINT = "無法計算路徑 {0} 的自動起點";
	}
}
