using System;
using System.Collections.Generic;
using System.Linq;
using MyCAM.App;
using MyCAM.Data;
using MyCAM.Editor.Dialog;
using MyCAM.Helper;
using MyCAM.PathCache;

namespace MyCAM.Editor
{
	internal class PathCompensationAction : PathTargetActionBase
	{
		public PathCompensationAction( EditorContext context )
			: base( context )
		{
		}

		public override EditActionType ActionType
		{
			get
			{
				return EditActionType.PathCompensation;
			}
		}

		protected override void OnStart()
		{
			m_Dlg = new PathCompensateDlg();
			m_Dlg.ParamChanged += OnParamChanged;
			OpenDialog( m_Dlg );
		}

		// the increments start from zero on the values the targets have now
		protected override void OnTargetsChanged( IReadOnlyList<string> targetIDList )
		{
			m_PathIDList.Clear();
			m_CraftDataList.Clear();
			m_BackupCompensatedDistList.Clear();
			m_BackupNormalCompensatedDistList.Clear();

			// the members of a fly cut group are compensated, not the group
			foreach( string szPathID in m_DataManager.GetEditablePathIDList( targetIDList.ToList() ) ) {
				if( DataGettingHelper.GetCraftDataByID( szPathID, out CraftData craftData ) == false ) {
					continue;
				}
				m_PathIDList.Add( szPathID );
				m_CraftDataList.Add( craftData );
				m_BackupCompensatedDistList.Add( craftData.CompensatedDistance );
				m_BackupNormalCompensatedDistList.Add( craftData.NormalCompensatedDistance );
			}
			m_AcceptedData = new PathCompensateDlg.CompensationData();
			m_Dlg.SetParam( m_AcceptedData );
			UpdateDialog();
		}

		protected override void OnEnd()
		{
			if( m_Dlg != null ) {
				m_Dlg.ParamChanged -= OnParamChanged;
			}
			base.OnEnd();
		}

		// a value any target cannot take is refused for all of them, and the dialog goes back to the accepted one
		void OnParamChanged( PathCompensateDlg.CompensationData data )
		{
			if( IsGeomConstraintExceedsLimit( data ) ) {
				m_Dlg.SetParam( m_AcceptedData );
				return;
			}
			m_AcceptedData = data;
			for( int i = 0; i < m_CraftDataList.Count; i++ ) {
				m_CraftDataList[ i ].CompensatedDistance =
					( data.ResetSize ? 0 : m_BackupCompensatedDistList[ i ] ) + data.SizeIncrement;
				m_CraftDataList[ i ].NormalCompensatedDistance =
					( data.ResetNormal ? 0 : m_BackupNormalCompensatedDistList[ i ] ) + data.NormalIncrement;
			}
			m_Dlg.SetParam( m_AcceptedData );
			UpdateDialog();
			RaisePathDataChanged( TargetIDList );
		}

		bool IsGeomConstraintExceedsLimit( PathCompensateDlg.CompensationData data )
		{
			for( int i = 0; i < m_PathIDList.Count; i++ ) {
				double dSize = ( data.ResetSize ? 0 : m_BackupCompensatedDistList[ i ] ) + data.SizeIncrement;
				double dNormal = ( data.ResetNormal ? 0 : m_BackupNormalCompensatedDistList[ i ] ) + data.NormalIncrement;
				if( !DataGettingHelper.GetGeomDataByID( m_PathIDList[ i ], out IGeomData geomData ) ) {
					ShowGeometryUnavailable( m_PathIDList[ i ] );
					return true;
				}
				bool isInvalid = double.IsNaN( dSize ) || double.IsInfinity( dSize )
					|| double.IsNaN( dNormal ) || double.IsInfinity( dNormal );
				if( geomData is ContourGeomData contour ) {
					if( contour.CADPointList.Count == 0 ) {
						ShowGeometryUnavailable( m_PathIDList[ i ] );
						return true;
					}
					isInvalid = isInvalid || ContourOffsetHelper.ApplyOffset(
						contour.CADPointList, contour.ConnectPointMap, dSize, dNormal, contour.IsClosed, out _ ) == null;
				}
				else if( geomData is IStdPatternGeomData stdPattern ) {
					if( !TryGetGeomDataMinCompensation( stdPattern, out double dMinimum ) ) {
						ShowGeometryUnavailable( m_PathIDList[ i ] );
						return true;
					}
					isInvalid = isInvalid || dSize <= dMinimum;
				}
				else {
					ShowGeometryUnavailable( m_PathIDList[ i ] );
					return true;
				}
				if( isInvalid ) {
					MyApp.Logger.ShowOnLogPanel(
						m_LanguageManager.TryGetString( "CompensationExceedsLimit", COMPENSATION_EXCEEDS_LIMIT ),
						MyApp.NoticeType.Warning, false );
					return true;
				}
			}
			return false;
		}

		void ShowGeometryUnavailable( string szPathID )
		{
			MyApp.Logger.ShowOnLogPanel(
				string.Format( m_LanguageManager.TryGetString( "CompensationGeometryUnavailable",
					COMPENSATION_GEOMETRY_UNAVAILABLE ), szPathID ),
				MyApp.NoticeType.Warning );
		}

		void UpdateDialog()
		{
			// no path to compensate, e.g. nothing selected or an empty fly cut group: no compensation is shown
			if( m_CraftDataList.Count == 0 ) {
				m_Dlg.SetTotalCompsensation( 0, 0 );
				return;
			}
			double reference = m_CraftDataList.First().CompensatedDistance;
			bool isAllSame = m_CraftDataList.All( craftData => Math.Abs( craftData.CompensatedDistance - reference ) <= GEOMETRY_TOLERANCE );
			double dNormalReference = m_CraftDataList.First().NormalCompensatedDistance;
			bool isNormalAllSame = m_CraftDataList.All(
				craftData => Math.Abs( craftData.NormalCompensatedDistance - dNormalReference ) <= GEOMETRY_TOLERANCE );
			m_Dlg.SetTotalCompsensation( isAllSame ? reference : (double?)null,
				isNormalAllSame ? dNormalReference : (double?)null );
		}

		bool TryGetGeomDataMinCompensation( IStdPatternGeomData geomData, out double dMinimum )
		{
			if( geomData is CircleGeomData circleGeomData ) {
				dMinimum = -circleGeomData.Diameter / 2.0;
			}
			else if( geomData is RectangleGeomData rectangleGeomData ) {
				double minDimension = Math.Min( rectangleGeomData.Width, rectangleGeomData.Length );
				dMinimum = -minDimension / 2.0;
			}
			else if( geomData is PolygonGeomData polygonGeomData ) {
				double angle = Math.PI / polygonGeomData.Sides;
				double apothem = polygonGeomData.SideLength / ( 2.0 * Math.Tan( angle ) );
				dMinimum = -apothem;
			}
			else if( geomData is RunwayGeomData runwayGeomData ) {
				double minDimension = Math.Min( runwayGeomData.Length, runwayGeomData.Width );
				dMinimum = -minDimension / 2.0;
			}
			else {
				dMinimum = 0;
				return false;
			}
			return true;
		}

		readonly List<string> m_PathIDList = new List<string>();
		readonly List<CraftData> m_CraftDataList = new List<CraftData>();
		readonly List<double> m_BackupCompensatedDistList = new List<double>();
		readonly List<double> m_BackupNormalCompensatedDistList = new List<double>();
		PathCompensateDlg.CompensationData m_AcceptedData;
		PathCompensateDlg m_Dlg;
		const string COMPENSATION_EXCEEDS_LIMIT = "路徑超出補償範圍，請調整補償數值";
		const string COMPENSATION_GEOMETRY_UNAVAILABLE = "路徑 {0} 的幾何資料不存在或不支援補償";
		readonly LanguageManager.LanguageManager m_LanguageManager = new LanguageManager.LanguageManager( "PathCompensationAction" );

		const double GEOMETRY_TOLERANCE = 1e-3;
	}
}
