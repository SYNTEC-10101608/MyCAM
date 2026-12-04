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
	internal class PathCompensationAction : EditCAMActionBase
	{
		public PathCompensationAction( DataManager dataManager, List<string> pathIDList )
			: base( dataManager, dataManager.GetEditablePathIDList( pathIDList ) )
		{
			m_SelectedPathIDList = new List<string>( pathIDList );
			BackupCompensatedDist();
		}

		public override EditActionType ActionType
		{
			get
			{
				return EditActionType.PathCompensation;
			}
		}

		void BackupCompensatedDist()
		{
			foreach( var craftData in m_CraftDataList ) {
				if( craftData == null ) {
					throw new ArgumentNullException( "PathEditAction constructing argument craftDataList contains null craftData" );
				}
				m_BackupCompensatedDistList.Add( craftData.CompensatedDistance );
				m_BackupNormalCompensatedDistList.Add( craftData.NormalCompensatedDistance );
			}
		}

		public override void Start()
		{
			base.Start();
			m_Dlg = new PathCompensateDlg();
			m_Dlg.Preview = PreviewCompensatedDist;
			m_Dlg.Confirm = ConfirmCompensatedDist;
			m_Dlg.Cancel += CancelCompensatedDist;
			m_Dlg.IsGeomConstraintExceedsLimit = IsGeomConstraintExceedsLimit;
			m_Dlg.Show( MyApp.MainForm );
			PropertyChanged?.Invoke( m_SelectedPathIDList );

			UpdateDialog();
		}

		public override void End()
		{
			if( !m_IsConfirmed ) {
				RestoreBackupData();
			}
			if( m_Dlg != null ) {
				m_Dlg.Preview = null;
				m_Dlg.Confirm = null;
				m_Dlg.Cancel = null;
				m_Dlg.IsGeomConstraintExceedsLimit = null;
				m_Dlg.Close();
				m_Dlg = null;
			}
			base.End();
		}

		void PreviewCompensatedDist( PathCompensateDlg.CompensationData data )
		{
			ApplyCompensatedDist( data );
			UpdateDialog();
		}

		void ConfirmCompensatedDist( PathCompensateDlg.CompensationData data )
		{
			ApplyCompensatedDist( data );
			m_IsConfirmed = true;
			End();
		}

		void ApplyCompensatedDist( PathCompensateDlg.CompensationData data )
		{
			for( int i = 0; i < m_CraftDataList.Count; i++ ) {
				m_CraftDataList[ i ].CompensatedDistance =
					( data.ResetSize ? 0 : m_BackupCompensatedDistList[ i ] ) + data.SizeIncrement;
				m_CraftDataList[ i ].NormalCompensatedDistance =
					( data.ResetNormal ? 0 : m_BackupNormalCompensatedDistList[ i ] ) + data.NormalIncrement;
			}
			PropertyChanged?.Invoke( m_SelectedPathIDList );
		}

		void CancelCompensatedDist()
		{
			End();
		}

		void RestoreBackupData()
		{
			for( int i = 0; i < m_CraftDataList.Count; i++ ) {
				m_CraftDataList[ i ].CompensatedDistance = m_BackupCompensatedDistList[ i ];
				m_CraftDataList[ i ].NormalCompensatedDistance = m_BackupNormalCompensatedDistList[ i ];
			}
			PropertyChanged?.Invoke( m_SelectedPathIDList );

			UpdateDialog();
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
					if( !contour.IsClosed || contour.CADPointList.Count == 0 ) {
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

		List<string> m_SelectedPathIDList;
		List<double> m_BackupCompensatedDistList = new List<double>();
		List<double> m_BackupNormalCompensatedDistList = new List<double>();
		bool m_IsConfirmed = false;
		PathCompensateDlg m_Dlg;
		const string COMPENSATION_EXCEEDS_LIMIT = "路徑超出補償範圍，請調整補償數值";
		const string COMPENSATION_GEOMETRY_UNAVAILABLE = "路徑 {0} 的幾何資料不存在或不支援補償";
		readonly LanguageManager.LanguageManager m_LanguageManager = new LanguageManager.LanguageManager( "PathCompensationAction" );

		const double GEOMETRY_TOLERANCE = 1e-3;
	}
}
