using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using CncManager;
using CncManager.CNCCore;
using CncManager.Definition;
using MyCAM.App;
using MyCAM.Data;
using MyCAM.Editor.Renderer;
using MyCAM.LoadingManager;
using MyCAM.PathCache;
using MyCAM.Post;
using OCC.gp;
using OCC.V3d;
using OCCViewer;

namespace MyCAM.Editor
{
	internal class CAMEditor : EditorBase
	{
		public CAMEditor( DataManager dataManager, Viewer viewer, TreeView treeView, ViewManager viewManager,
			IWin32Window dialogOwner )
			: base( dataManager, viewer, treeView, viewManager, dialogOwner )
		{
			// the shared selection runs while the editor is idle
			SelectPathComponent selectPathComponent =
				new SelectPathComponent( m_DataManager, m_Viewer, m_TreeView, m_ViewManager );
			selectPathComponent.SelectionChange += OnPathSelectionChange;
			selectPathComponent.RemovePath += RemovePath;
			SetSelectionComponent( selectPathComponent );

			// Initialize renderers
			m_IndexRenderer = new IndexRenderer( m_Viewer, m_DataManager );
			m_OrientationRenderer = new OrientationRenderer( m_Viewer, m_DataManager );
			m_CraftRenderer = new CraftRenderer( m_Viewer, m_DataManager );
			m_ToolVecRenderer = new ToolVecRenderer( m_Viewer, m_DataManager );
			m_TraverseRenderer = new TraverseRenderer( m_Viewer, m_DataManager );
			m_MainPathRenderer = new PathRenderer( m_Viewer, m_DataManager );
			m_MachineRender = MachineRenderFactory.Create( m_Viewer, m_DataManager );
			m_MarkerRenderer = new MarkerRenderer( m_Viewer, m_DataManager );
		}

		public const int PATH_NODE_PREFIX_LENGTH = 5;

		// Renderers
		IndexRenderer m_IndexRenderer;
		OrientationRenderer m_OrientationRenderer;
		CraftRenderer m_CraftRenderer;
		ToolVecRenderer m_ToolVecRenderer;
		TraverseRenderer m_TraverseRenderer;
		PathRenderer m_MainPathRenderer;
		MachineRenderBase m_MachineRender;
		MarkerRenderer m_MarkerRenderer;

		// editor
		public override EEditorType Type
		{
			get
			{
				return EEditorType.CAM;
			}
		}

		public override void EditStart()
		{
			// the paths changed while another editor ran are caught up by the full sync below
			m_DataManager.PathListChanged += OnPathListChanged;
			base.EditStart();

			// init tree; the selection was cleared above, so the rebuilt tree has nothing to mirror
			m_TreeView.Nodes.Add( m_ViewManager.PathNode );
			SyncPathList();
			ShowAllCAMData();
		}

		public override void EditEnd()
		{
			m_DataManager.PathListChanged -= OnPathListChanged;
			base.EditEnd();

			// clear tree
			m_TreeView.Nodes.Clear();

			RemoveAllCAMData();
		}

		// view API
		public void SetShowToolVec( bool isShowToolVec )
		{
			m_ToolVecRenderer.SetShow( isShowToolVec );
			m_ToolVecRenderer.Show( true );
		}

		public void SetShowOrientation( bool isShowOrientation )
		{
			m_OrientationRenderer.SetShow( isShowOrientation );
			m_OrientationRenderer.Show( true );
		}

		public void SetShowOrder( bool isShowOrder )
		{
			m_IndexRenderer.SetShow( isShowOrder );
			m_IndexRenderer.Show( true );
		}

		public void SetShowTraversePath( bool isShowTraversePath )
		{
			m_TraverseRenderer.SetShow( isShowTraversePath );
			m_TraverseRenderer.Show( true );
		}

		public void SetShowMarker( bool isShowMarker )
		{
			m_MarkerRenderer.SetShow( isShowMarker );
			m_MarkerRenderer.Show( true );
		}

		public void StartThreePointCalibration()
		{
			if( m_DataManager.PartIDList.Count == 0 ) {
				return;
			}
			if( TryActivate( EditActionType.ThreePointCalibration ) ) {
				return;
			}
			StartEditAction( EditActionType.ThreePointCalibration,
				() => new CNCThreePointAction( m_Context, CncManager.CncClient.Instance ) );
		}

		// add/ remove path API

		public void StartAddPath()
		{
			if( TryActivate( EditActionType.AddPath ) ) {
				return;
			}

			// no workpiece protect
			if( m_DataManager.PartIDList.Count == 0 ) {
				MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "PleaseAddWorkpiece", PLEASE_ADD_WORKPIECE ), MyApp.NoticeType.Hint );
				return;
			}
			StartEditAction( EditActionType.AddPath,
				() => new AddPathAction( m_Context ) );
		}

		public void StartMeasure()
		{
			if( TryActivate( EditActionType.Measure ) ) {
				return;
			}

			StartEditAction( EditActionType.Measure, () =>
			{
				MeasureAction action = new MeasureAction( m_Context );
				return action;
			} );
		}

		public void RemovePath()
		{
			// stop current action
			RunOneShot( EditActionType.RemovePath, szPathIDList =>
			{
				// the view follows the single change reported for all removed paths
				using( m_DataManager.BeginPathListChange() ) {
					foreach( string szPathID in szPathIDList ) {
						m_DataManager.RemovePath( szPathID );
					}
				}
			} );
		}

		#region Set CAM

		public void OptimizeIKContinuityData()
		{
			List<string> pathIDList = m_DataManager.PathIDList.ToList();

			if( pathIDList.Count == 0 ) {
				return;
			}

			double prevMaster_rad = 0;
			double prevSlave_rad = 0;

			List<string> nonProcessPathList = new List<string>();
			List<string> processPathList = new List<string>();

			foreach( string szPathID in pathIDList ) {
				if( !DataGettingHelper.GetCraftDataByID( szPathID, out CraftData craftData ) ) {
					continue;
				}
				if( craftData.ProcessPath == false ) {
					nonProcessPathList.AddRange( m_DataManager.GetEditablePathIDList( new List<string> { szPathID } ) );
				}
				else {
					processPathList.AddRange( m_DataManager.GetEditablePathIDList( new List<string> { szPathID } ) );
				}
			}

			foreach( string szPathID in nonProcessPathList ) {
				if( !DataGettingHelper.GetCraftDataByID( szPathID, out CraftData craftData ) ) {
					continue;
				}

				craftData.InitMaster_rad = 0;
				craftData.InitSlave_rad = 0;

				// trigger cache rebuild
				craftData.CAMFactorChanged?.Invoke();
			}

			foreach( string szPathID in processPathList ) {
				if( !DataGettingHelper.GetCraftDataByID( szPathID, out CraftData craftData ) ) {
					continue;
				}

				// write previous path end MS as initial value for this path's IK solve
				craftData.InitMaster_rad = prevMaster_rad;
				craftData.InitSlave_rad = prevSlave_rad;

				// trigger cache rebuild
				craftData.CAMFactorChanged?.Invoke();

				// read this path's end MS for next path
				if( CacheHelper.GetMainPathEndMS( szPathID, out double endMaster_rad, out double endSlave_rad ) ) {
					prevMaster_rad = endMaster_rad;
					prevSlave_rad = endSlave_rad;
				}
			}
		}

		public void SetStartPoint()
		{
			// action edit, multi edit supported
			if( TryActivate( EditActionType.StartPoint ) ) {
				return;
			}
			if( !ValidateEntry( EditActionType.StartPoint, true, out _ ) ) {
				return;
			}
			StartEditAction( EditActionType.StartPoint, () => new StartPointAction( m_Context ) );
		}

		public void SetReverse()
		{
			// one shot edit, muti edit supported
			RunOneShot( EditActionType.PathReverse, szPathIDList =>
			{
				foreach( string szPathID in szPathIDList ) {
					if( !DataGettingHelper.GetCraftDataByID( szPathID, out CraftData craftData ) ) {
						continue;
					}

					// toggle reverse state
					craftData.IsPathReverse = !craftData.IsPathReverse;
				}
				ShowCAMData( szPathIDList );
			} );
		}

		public void SetOverCut()
		{
			// action edit, multi edit supported
			if( TryActivate( EditActionType.OverCut ) ) {
				return;
			}
			if( !ValidateEntry( EditActionType.OverCut, true, out _ ) ) {
				return;
			}
			StartEditAction( EditActionType.OverCut, () => new OverCutAction( m_Context ) );
		}

		public void SetLeadLine()
		{
			// action edit, multi edit supported
			if( TryActivate( EditActionType.SetLead ) ) {
				return;
			}
			if( !ValidateEntry( EditActionType.SetLead, true, out _ ) ) {
				return;
			}
			StartEditAction( EditActionType.SetLead, () => new LeadAction( m_Context ) );
		}

		public void SetToolVec()
		{
			// action edit, no multi edit supported
			if( TryActivate( EditActionType.ToolVec ) ) {
				return;
			}
			if( !ValidateEntry( EditActionType.ToolVec, true, out _ ) ) {
				return;
			}
			StartEditAction( EditActionType.ToolVec, () =>
			{
				ToolVectorAction action = new ToolVectorAction( m_Context );

				// register before init, cause init will change select node to start point, machine need to translate
				action.RaiseTrans += SetTrans;
				action.RaiseActionStart += ToolVecActionStartIO;
				action.NeedOptimizedIK += DoOptimizeIKContinuity;

				// trigger select on star point and translate machine
				return action;
			} );
		}

		void ToolVecActionStartIO( bool isStart, bool isUpdatView = true )
		{
			if( isStart ) {
				m_MachineRender.Show();
				m_MainPathRenderer.SetPauseRefreshAndHide( true );
				m_ToolVecRenderer.SetPauseRefreshAndHide( true );
				m_TraverseRenderer.SetPauseRefreshAndHide( true );
			}
			else {
				m_MainPathRenderer.SetPauseRefreshAndHide( false );
				m_ToolVecRenderer.SetPauseRefreshAndHide( false );
				m_TraverseRenderer.SetPauseRefreshAndHide( false );
				m_MachineRender.Remove();
				m_ToolVecRenderer.Reset();
				m_TraverseRenderer.Reset();
				m_OrientationRenderer.Reset();
				m_IndexRenderer.Reset();
				m_MarkerRenderer.Reset();
				m_ViewManager.ShowPathTrsf( new gp_Trsf() );
				m_MainPathRenderer.Reset();
				m_CraftRenderer.Reset();
				SetWorkPieceDisplayTransform( new gp_Trsf() );
				DoOptimizeIKContinuity();
			}
			if( isUpdatView ) {
				m_Viewer.UpdateView();
			}
		}

		void SetWorkPieceDisplayTransform( gp_Trsf trsf = null, bool isUnLockViewerUpdate = true )
		{
			if( trsf == null ) {
				return;
			}

			// backup previous transformation for camera update
			gp_Trsf prevTrsf = null;
			if( m_DataManager.PartIDList.Count > 0 ) {
				prevTrsf = m_ViewManager.ViewObjectMap[ m_DataManager.PartIDList.First() ]?.AISHandle?.LocalTransformation();
			}
			if( prevTrsf == null ) {
				prevTrsf = new gp_Trsf();
			}

			// transform the workpiece display
			m_ViewManager.ShowPartsTrsf( m_DataManager.PartIDList, trsf );

			// apply camera follow
			V3d_View view = m_Viewer.GetView();
			if( view == null ) {
				return;
			}

			// calculate relative transformation (delta)
			// deltaTrsf = newTrsf * oldTrsf^-1
			gp_Trsf inversePrevious = prevTrsf.Inverted();
			gp_Trsf deltaTrsf = trsf.Multiplied( inversePrevious );

			// get current camera parameters
			double eyeX = 0, eyeY = 0, eyeZ = 0;
			double atX = 0, atY = 0, atZ = 0;
			double upX = 0, upY = 0, upZ = 0;

			view.Eye( ref eyeX, ref eyeY, ref eyeZ );
			view.At( ref atX, ref atY, ref atZ );
			view.Up( ref upX, ref upY, ref upZ );

			// apply only the delta transformation to camera
			gp_Pnt oldEye = new gp_Pnt( eyeX, eyeY, eyeZ );
			gp_Pnt oldAt = new gp_Pnt( atX, atY, atZ );
			gp_Dir oldUp = new gp_Dir( upX, upY, upZ );

			gp_Pnt newEye = oldEye.Transformed( deltaTrsf );
			gp_Pnt newAt = oldAt.Transformed( deltaTrsf );
			gp_Dir newUp = oldUp.Transformed( deltaTrsf );

			// disable immediate view update to prevent flickering
			bool previousImmediateUpdate = view.SetImmediateUpdate( false );

			// apply new camera parameters
			view.SetEye( newEye.X(), newEye.Y(), newEye.Z() );
			view.SetAt( newAt.X(), newAt.Y(), newAt.Z() );
			view.SetUp( newUp.X(), newUp.Y(), newUp.Z() );

			if( isUnLockViewerUpdate ) {
				// restore immediate update and update view once
				view.SetImmediateUpdate( previousImmediateUpdate );
			}
		}

		public void SetToolVecReverse()
		{
			// one shot edit, multi edit supported
			RunOneShot( EditActionType.ToolVecReverse, szPathIDList =>
			{
				List<string> editablePathIDs = m_DataManager.GetEditablePathIDList( szPathIDList );

				foreach( string szPathID in editablePathIDs ) {
					if( !DataGettingHelper.GetCraftDataByID( szPathID, out CraftData craftData ) ) {
						continue;
					}

					// toggle reverse state
					craftData.SetToolVecReverse( !craftData.IsToolVecReverse );
				}
				ShowCAMData( szPathIDList );
			} );
		}

		public void SetFixedToolVec2()
		{
			// action edit, multi edit supported
			if( TryActivate( EditActionType.SpecialToolVecEdit ) ) {
				return;
			}

			if( !ValidateEntry( EditActionType.SpecialToolVecEdit, true, out _ ) ) {
				return;
			}
			StartEditAction( EditActionType.SpecialToolVecEdit, () =>
			{
				LockABAction action = new LockABAction( m_Context );
				action.RaiseTrans += SetTrans;
				action.RaiseActionStart += ToolVecActionStartIO;
				action.HideMachine += HideMachine;
				action.ResetPartUI += ResetPartDisplay;
				action.NeedOptimizedIK += DoOptimizeIKContinuity;
				// trigger translate machine
				return action;
			} );
		}

		public void SetTraverseData()
		{
			// action edit, multi edit supported
			if( TryActivate( EditActionType.SetTraverse ) ) {
				return;
			}
			if( !ValidateEntry( EditActionType.SetTraverse, true, out _ ) ) {
				return;
			}
			StartEditAction( EditActionType.SetTraverse, () => new TraverseAction( m_Context ) );
		}

		public void SetFlyCut()
		{
			// action edit, multi edit supported
			if( TryActivate( EditActionType.FlyCut ) ) {
				return;
			}
			if( !ValidateEntry( EditActionType.FlyCut, true, out _ ) ) {
				return;
			}
			StartEditAction( EditActionType.FlyCut, () => new FlyCutAction( m_Context ) );
		}

		public void SetEntryAndExitParam()
		{
			// action edit, not depends on path
			if( TryActivate( EditActionType.SetEntryAndExitParam ) ) {
				return;
			}
			StartEditAction( EditActionType.SetEntryAndExitParam, () =>
			{
				EntryAndExitAction action = new EntryAndExitAction( m_Context );

				// false means no need to refresh tree, because set entry dose not need to change tree node color
				action.DataChanged += () => ShowAllCAMData( false );
				return action;
			} );
		}

		public void SetStandardPattern()
		{
			if( TryActivate( EditActionType.SetPattern ) ) {
				return;
			}
			if( !ValidateEntry( EditActionType.SetPattern, true, out _ ) ) {
				return;
			}
			StartEditAction( EditActionType.SetPattern, () => new PatternAction( m_Context ) );
		}

		public void SetPathEdit()
		{
			if( TryActivate( EditActionType.PathEdit ) ) {
				return;
			}
			if( !ValidateEntry( EditActionType.PathEdit, true, out _ ) ) {
				return;
			}
			StartEditAction( EditActionType.PathEdit, () => new PathEditAction( m_Context ) );
		}

		public void SetPathCompensation()
		{
			if( TryActivate( EditActionType.PathCompensation ) ) {
				return;
			}
			if( !ValidateEntry( EditActionType.PathCompensation, true, out _ ) ) {
				return;
			}
			StartEditAction( EditActionType.PathCompensation, () => new PathCompensationAction( m_Context ) );
		}

		public void SetContourEdit()
		{
			// action edit, no multi edit supported
			if( TryActivate( EditActionType.ContourEdit ) ) {
				return;
			}
			if( !ValidateEntry( EditActionType.ContourEdit, true, out _ ) ) {
				return;
			}
			StartEditAction( EditActionType.ContourEdit, () => new ContourEditAction( m_Context ) );
		}

		public void SetProcessPath( bool isNeedProcess )
		{
			// one shot edit, multi edit supported
			RunOneShot( EditActionType.ProcessPath, szPathIDList =>
			{
				foreach( string szPathID in szPathIDList ) {
					if( !DataGettingHelper.GetCraftDataByID( szPathID, out CraftData craftData ) ) {
						continue;
					}
					craftData.ProcessPath = isNeedProcess;
				}

				// will trigger showallcamdata, but tree node color dosen't change
				AutoOptimizeIKContinuity();

				// update tree node color to reflect layer change
				UpdatePathTreeNodeColors( szPathIDList );
			} );
		}

		public void SetPathLayer( int nTechLayer )
		{
			// one shot edit, multi edit supported
			RunOneShot( EditActionType.TechLayer, szPathIDList =>
			{
				foreach( string szPathID in szPathIDList ) {
					if( !DataGettingHelper.GetPathType( szPathID, out PathType pathType ) ) {
						continue;
					}
					if( !DataGettingHelper.GetCraftDataByID( szPathID, out CraftData craftData ) ) {
						continue;
					}
					craftData.TechLayer = nTechLayer;
				}

				m_ViewManager.UpdatePaths( szPathIDList );
				m_MainPathRenderer.Show( szPathIDList );
			} );
		}

		public void SetMicroJoint()
		{
			if( TryActivate( EditActionType.MicroJoint ) ) {
				return;
			}
			if( !ValidateEntry( EditActionType.MicroJoint, true, out _ ) ) {
				return;
			}
			StartEditAction( EditActionType.MicroJoint, () => new MicroJointAction( m_Context ) );
		}

		public void SetExtendedGCode()
		{
			if( TryActivate( EditActionType.ExtendedGCode ) ) {
				return;
			}
			if( !ValidateEntry( EditActionType.ExtendedGCode, true, out _ ) ) {
				return;
			}
			StartEditAction( EditActionType.ExtendedGCode, () => new ExtendedGCodeAction( m_Context ) );
		}

		public void SetRCorner()
		{
			if( TryActivate( EditActionType.RCorner ) ) {
				return;
			}
			if( !ValidateEntry( EditActionType.RCorner, true, out _ ) ) {
				return;
			}
			StartEditAction( EditActionType.RCorner, () => new RCornerAction( m_Context ) );
		}

		#endregion

		// split the contour path
		public void StartSplitPath()
		{
			if( TryActivate( EditActionType.SplitPath ) ) {
				return;
			}
			if( !ValidateEntry( EditActionType.SplitPath, true, out _ ) ) {
				return;
			}
			StartEditAction( EditActionType.SplitPath, () => new SplitPathAction( m_Context ) );
		}

		// sort API
		public void StartPathOrder()
		{
			if( TryActivate( EditActionType.PathOrder ) ) {
				return;
			}
			StartEditAction( EditActionType.PathOrder, () => new PathOrderAction( m_Context ) );
		}

		public void AutoOptimizeIKContinuity()
		{
			// one-shot action, no path selection required
			RunOneShot( EditActionType.OptimizeIK, selectedIDList => DoOptimizeIKContinuity() );
		}

		// convert NC
		public async Task ConvertNCAsync()
		{
			// stop current action
			EndCurrentAction();
			string szSaveFilePath = AskNCFilePath();
			if( szSaveFilePath == null ) {
				return;
			}

			// the loading bar disables the main window until the export ends: the entry cannot start a second export
			// and no data changes while the controller is answering
			Action showResult;
			LoadingBarManager loadingBarManager = new LoadingBarManager( MyApp.MainForm );
			try {
				loadingBarManager.ShowNCExport( Path.GetFileName( szSaveFilePath ) );
				showResult = await ExportAndTransmitNCAsync( szSaveFilePath, loadingBarManager );
			}
			finally {
				loadingBarManager.Dispose();
			}

			// the result may show a message box, which must not compete with the loading bar for the main window
			showResult();
		}

		string AskNCFilePath()
		{
			const string NC_FILE_DEFAULT_NAME = "FiveAxisProgram.nc";
			using( SaveFileDialog saveFileDialog = new SaveFileDialog() ) {
				saveFileDialog.Filter = "NC Files (*.nc)|*.nc|All Files (*.*)|*.*";
				saveFileDialog.DefaultExt = "nc";
				saveFileDialog.FileName = NC_FILE_DEFAULT_NAME;
				saveFileDialog.Title = m_LanguageManager.TryGetString( "SaveNCFileTitle", SAVE_NC_FILE_TITLE );
				saveFileDialog.RestoreDirectory = true;
				bool isConfirmed = saveFileDialog.ShowDialog( MyApp.MainForm ) == DialogResult.OK;
				return isConfirmed ? saveFileDialog.FileName : null;
			}
		}

		// export the NC file and send it to the controller when one is set; returns how to report the result
		async Task<Action> ExportAndTransmitNCAsync( string szSaveFilePath, LoadingBarManager loadingBarManager )
		{
			if( ExportNC( szSaveFilePath, out string szCreateErrorMessage ) == false ) {
				string szExportFailedMessage = string.Format( m_LanguageManager.TryGetString(
					"NCExportFailedAndTransferFailed", NC_EXPORT_FAILED_AND_TRANSFER_FAILED ), szCreateErrorMessage );
				return () => MyApp.Logger.ShowOnLogPanel( szExportFailedMessage, MyApp.NoticeType.Error );
			}

			// without a controller the file is only saved
			string szCncIP = MyApp.CNCIP;
			if( string.IsNullOrWhiteSpace( szCncIP ) ) {
				string szNoControllerMessage = m_LanguageManager.TryGetString( "NCExportSuccessNoController",
					NC_EXPORT_SUCCESS_NO_CONTROLLER );
				return () => MyApp.Logger.ShowOnLogPanel( szNoControllerMessage, MyApp.NoticeType.Warning, true );
			}
			loadingBarManager.Report( LoadingStep.TransmitNC );
			string szFileName = Path.GetFileName( szSaveFilePath );
			bool isTransmitted = FTPTransmission.FileTransmit( szSaveFilePath, szCncIP, szFileName,
				out string szTransmitErrorMessage );
			if( isTransmitted == false ) {
				string szTransmitFailedMessage = string.Format( m_LanguageManager.TryGetString(
					"NCExportSuccessTransferFailed", NC_EXPORT_SUCCESS_TRANSFER_FAILED ), szTransmitErrorMessage );
				return () => MyApp.Logger.ShowOnLogPanel( szTransmitFailedMessage, MyApp.NoticeType.Warning, true );
			}

			// the main program is assigned only on the controller the file was sent to
			string szTransferMessage = m_LanguageManager.TryGetString( "NCExportAndTransferSuccess",
				NC_EXPORT_AND_TRANSFER_SUCCESS );
			CncClient client = CncClient.Instance;
			bool isSentController = client.IsConnected && client.IP == szCncIP;
			if( isSentController == false ) {
				return () => MyApp.Logger.ShowOnLogPanel( szTransferMessage, MyApp.NoticeType.Hint, true );
			}
			loadingBarManager.Report( LoadingStep.AssignMainProgram );
			CncResult<bool> assignment = await CncApi.AssignMainProgramAsync( szFileName, CancellationToken.None );
			string szAssignmentMessage = assignment.IsSuccess
				? string.Format( m_LanguageManager.TryGetString( "MainProgramAssignSuccess",
					MAIN_PROGRAM_ASSIGN_SUCCESS ), szFileName )
				: string.Format( m_LanguageManager.TryGetString( "MainProgramAssignFailed",
					MAIN_PROGRAM_ASSIGN_FAILED ), assignment.ErrorMessage );
			MyApp.NoticeType noticeType = assignment.IsSuccess ? MyApp.NoticeType.Hint : MyApp.NoticeType.Warning;
			return () => MyApp.Logger.ShowOnLogPanel( szTransferMessage + Environment.NewLine + szAssignmentMessage,
				noticeType, true );
		}

		public bool ExportNC( string filePath, out string error )
		{
			error = null;
			string tempPath = null;
			try {
				bool drawingOnly = m_DataManager.CalibrationData.DrawingOnly;
				tempPath = Path.GetTempFileName();
				NCWriter writer = new NCWriter( m_DataManager );
				if( !writer.ConvertSuccess( Path.GetFileName( filePath ), tempPath, drawingOnly, out error ) ) {
					return false;
				}
				File.Copy( tempPath, filePath, true );
				return true;
			}
			catch( Exception ex ) {
				error = ex.Message;
				return false;
			}
			finally {
				if( tempPath != null ) {
					try {
						File.Delete( tempPath );
					}
					catch( Exception ex ) {
						System.Diagnostics.Trace.TraceWarning( "NC temporary file cleanup failed: {0}", ex );
					}
				}
			}
		}

		// the path list changed: sync the view, follow the selection, and optimize when paths came or went
		void OnPathListChanged( PathListChange change )
		{
			List<string> selectedIDList = GetSelectedIDList();
			if( change.IsReset ) {
				RemoveAllCAMData();
				SyncPathList();
				ShowAllCAMData();
				m_SelectionComponent.SetSelectedIDs( new List<string>() );
				RaiseEntryEnableChanged();
				return;
			}

			// clear what the renderers drew for the paths gone from the list; the list sync below removes their shapes
			List<string> goneIDList = change.Removed.Concat( change.Replacement.Keys ).ToList();
			if( goneIDList.Count > 0 ) {
				RemovePathCAMData( goneIDList, false );
			}
			if( change.HasMembershipChange ) {
				OptimizeIKContinuityData();
			}

			// rebuilding the tree drops its selection, so the selection is mirrored again
			SyncPathList();
			ShowAllCAMData();
			m_SelectionComponent.SetSelectedIDs( FollowSelection( selectedIDList, change ) );
			RaiseEntryEnableChanged();
		}

		// removed paths leave the selection, replaced ones pass it to their successors
		List<string> FollowSelection( List<string> selectedIDList, PathListChange change )
		{
			bool isSingleSelect = m_SelectionComponent is SelectPathComponent selectPath
				&& selectPath.isSingleSelectMode;
			List<string> followedIDList = new List<string>();
			bool isReplaced = false;
			foreach( string pathID in selectedIDList ) {
				if( change.Replacement.TryGetValue( pathID, out IReadOnlyList<string> successorIDList ) ) {
					followedIDList.AddRange( successorIDList );
					isReplaced = true;
				}
				else if( !change.Removed.Contains( pathID ) ) {
					followedIDList.Add( pathID );
				}
			}
			List<string> distinctIDList = followedIDList.Distinct().ToList();

			// only successors can bring more paths than a single select function allows, and it keeps the first
			// one; a reorder or removal leaves the rest of the selection as it is, also several paths
			if( isReplaced && isSingleSelect ) {
				return distinctIDList.Take( 1 ).ToList();
			}
			return distinctIDList;
		}

		// selection changed
		void OnPathSelectionChange()
		{
			// the entries depend on what is selected, also while an action runs
			RaiseEntryEnableChanged();
		}

		// a running action wrote path data; the entries follow, since a path may have changed its type
		void OnPathDataChanged( IReadOnlyList<string> pathIDList )
		{
			ShowCAMData( pathIDList );
			RaiseEntryEnableChanged();
		}

		// the path order wrote the tech layer or the machining state, or took the flag off a path; the axes are optimized
		// at its end
		private void OnPathOrderDataChanged( IReadOnlyList<string> pathIDList )
		{
			// the main paths stay as they are while the order runs, except the written ones
			m_MainPathRenderer.SetPauseRefresh( false );
			try {
				ShowCAMData( pathIDList );
			}
			finally {
				m_MainPathRenderer.SetPauseRefresh( true );
			}
			UpdatePathTreeNodeColors( pathIDList.ToList() );
			RaiseEntryEnableChanged();
		}

		void DoOptimizeIKContinuity()
		{
			IReadOnlyList<string> IDList = m_DataManager.PathIDList;
			if( IDList.Count == 0 ) {
				return;
			}
			OptimizeIKContinuityData();
			ShowAllCAMData();
			MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "CAMEditor_OptimizeIKContinuityCompleted", OPTIMIZE_IK_CONTINUITY_COMPLETED ), MyApp.NoticeType.Hint );
		}

		#region Show CAM

		// rebuild the canvas paths and the tree from the path list, only when the list changed; the rebuilt tree has
		// no selection, so the caller mirrors the selection again
		void SyncPathList()
		{
			m_ViewManager.SyncPaths( m_DataManager.PathIDList.ToList() );
			m_ViewManager.SyncPathTree( m_DataManager.GetPathTree() );
			m_ViewManager.PathNode.ExpandAll();
		}

		// redraw every path; the path list, the tree and the selection are left as they are
		void ShowAllCAMData( bool needUpdateTreeColor = false )
		{
			// take all path IDs
			List<string> pathIDList = m_DataManager.PathIDList.ToList();
			m_ViewManager.UpdatePaths( pathIDList );
			m_MainPathRenderer.Show();
			m_MarkerRenderer.Show();
			m_ToolVecRenderer.Show();
			m_OrientationRenderer.Show();
			m_IndexRenderer.Show();
			m_CraftRenderer.Show();
			m_TraverseRenderer.Show();
			if( needUpdateTreeColor ) {
				UpdatePathTreeNodeColors( pathIDList );
			}
			m_Viewer.UpdateView();
		}

		void ShowCAMData( IReadOnlyList<string> pathIDList )
		{
			m_ViewManager.UpdatePaths( pathIDList );

			m_MainPathRenderer.Show( pathIDList );
			m_MarkerRenderer.Show( pathIDList );
			m_ToolVecRenderer.Show( pathIDList );
			m_OrientationRenderer.Show( pathIDList );
			m_IndexRenderer.Show();
			m_CraftRenderer.Show( pathIDList );
			m_TraverseRenderer.Show();
			m_Viewer.UpdateView();
		}

		void ManualStartIO( bool isStart )
		{
			if( isStart ) {
				m_ToolVecRenderer.SetPauseRefreshAndHide( true );
				m_MainPathRenderer.SetPauseRefresh( true );
				m_TraverseRenderer.SetPauseRefreshAndHide( true );
				m_CraftRenderer.SetPauseRefreshAndHide( true );
				m_OrientationRenderer.SetPauseRefreshAndHide( true );
				m_MarkerRenderer.SetPauseRefreshAndHide( true );
			}
			else {

				// re-display all data
				m_ToolVecRenderer.SetPauseRefreshAndHide( false );
				m_MainPathRenderer.SetPauseRefresh( false );
				m_TraverseRenderer.SetPauseRefreshAndHide( false );
				m_CraftRenderer.SetPauseRefreshAndHide( false );
				m_OrientationRenderer.SetPauseRefreshAndHide( false );
				m_MarkerRenderer.SetPauseRefreshAndHide( false );

				ShowAllCAMData();
				return;
			}
			m_Viewer.UpdateView();
		}

		void UpdatePathTreeNodeColors( List<string> pathIDList )
		{
			if( pathIDList == null ) {
				return;
			}
			foreach( string pathID in pathIDList ) {
				bool isNoneProcess = DataGettingHelper.GetCraftDataByID( pathID, out CraftData craftData ) &&
					craftData != null && craftData.ProcessPath == false;
				m_ViewManager.UpdatePathNodeForeColor( pathID, isNoneProcess );
			}
		}

		void ShowTransedCAMData( gp_Trsf trsf )
		{
			// draw with translated location
			m_ViewManager.ShowPathTrsf( trsf );
			m_MainPathRenderer.ShowTrans( trsf );
			m_ToolVecRenderer.ShowTrans( trsf );
			m_IndexRenderer.ShowTrans( trsf );

			// do not need to redraw ,just need trsf
			m_OrientationRenderer.Trans( trsf );
			m_CraftRenderer.Trans( trsf );
			m_TraverseRenderer.Trans( trsf );
			m_MarkerRenderer.Trans( trsf );
		}

		void SetTrans( Dictionary<MachineComponentType, List<gp_Trsf>> transMap, bool isUnLockViewerUpdate = true )
		{
			// update camera FIRST before setting any transformations
			gp_Trsf workPieceTrsf = transMap[ MachineComponentType.WorkPiece ].Last();

			// show
			m_MachineRender.ShowToolVecEditResult( transMap );
			ShowTransedCAMData( workPieceTrsf );
			SetWorkPieceDisplayTransform( workPieceTrsf, isUnLockViewerUpdate );
			m_Viewer.UpdateView();
		}

		void HideMachine()
		{
			m_MachineRender.Remove();
			m_Viewer.UpdateView();
		}

		// reset Part display (path / workpiece) back to un-transformed state without touching machine render
		void ResetPartDisplay()
		{
			gp_Trsf identity = new gp_Trsf();
			ShowTransedCAMData( identity );
			SetWorkPieceDisplayTransform( identity, true );
		}

		void RemoveAllCAMData()
		{
			m_MainPathRenderer.Remove();
			m_MarkerRenderer.Remove();
			m_ToolVecRenderer.Remove();
			m_CraftRenderer.Remove();
			m_OrientationRenderer.Remove();
			m_IndexRenderer.Remove();
			m_TraverseRenderer.Remove();
			m_Viewer.UpdateView();
		}

		void RemovePathCAMData( IReadOnlyList<string> pathIDList, bool refresh = true )
		{
			m_MainPathRenderer.Remove( pathIDList );
			m_MarkerRenderer.Remove( pathIDList );
			m_ToolVecRenderer.Remove( pathIDList );
			m_CraftRenderer.Remove( pathIDList );
			m_OrientationRenderer.Remove( pathIDList );
			m_TraverseRenderer.Remove();

			if( !refresh ) {
				return;
			}
			// those info are not recorded on each path, need to refresh all not remove
			m_IndexRenderer.Show();
			m_TraverseRenderer.Show();
			m_Viewer.UpdateView();
		}

		#endregion

		// methods
		List<string> GetSelectedIDList()
		{
			return m_SelectionComponent.GetSelectedIDs();
		}

		protected override void ShowEntryHint( EEntryHint hint )
		{
			switch( hint ) {
				case EEntryHint.SelectFirst:
					MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "PleaseSelectPath",
						PLEASE_SELECT_PATH ),
						MyApp.NoticeType.Hint );
					break;
				case EEntryHint.SingleOnly:
					MyApp.Logger.ShowOnLogPanel(
						m_LanguageManager.TryGetString( "OnlySinglePathEdit", ONLY_SINGLE_PATH_EDIT ),
							MyApp.NoticeType.Hint );
					break;
				case EEntryHint.Unsupported:
					MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "UnsupportedPath", UNSUPPORTED_PATH ),
						MyApp.NoticeType.Hint );
					break;
				default:
					throw new ArgumentOutOfRangeException( nameof( hint ) );
			}
		}

		protected override Dictionary<EditActionType, bool> ComputeEntryEnables()
		{
			List<string> selectedIDList = GetSelectedIDList();
			Dictionary<EditActionType, bool> enableMap = new Dictionary<EditActionType, bool>();
			foreach( EditActionType actionType in CAMActionRule.ActionTypes ) {
				enableMap[ actionType ] = IsEntryEnabled( actionType, selectedIDList );
			}
			return enableMap;
		}

		// edit actions
		protected override void OnEditActionStart( IEditorAction action )
		{
			base.OnEditActionStart( action );
			if( action is PathTargetActionBase pathTargetAction ) {
				pathTargetAction.PathDataChanged += OnPathDataChanged;
			}

			// the path order shows only the paths and their order numbers
			if( action is PathOrderAction pathOrderAction ) {
				pathOrderAction.PathDataChanged += OnPathOrderDataChanged;
				ManualStartIO( true );
			}
		}

		protected override void OnEditActionEnd( IEditorAction action )
		{
			if( action is PathTargetActionBase pathTargetAction ) {
				pathTargetAction.PathDataChanged -= OnPathDataChanged;
			}

			// a reorder or a machining state written in the path order is not optimized when it happens, so a change
			// of either is optimized once at the end
			if( action is PathOrderAction pathOrderAction ) {
				pathOrderAction.PathDataChanged -= OnPathOrderDataChanged;
				if( pathOrderAction.IsOrderChanged || pathOrderAction.IsProcessChanged ) {
					DoOptimizeIKContinuity();
				}
				ManualStartIO( false );

				// the flag mark left the tree with its own color, which hides whether the path is machined
				UpdatePathTreeNodeColors( m_DataManager.PathIDList.ToList() );
			}
			base.OnEditActionEnd( action );
		}

		const string PLEASE_ADD_WORKPIECE = "[操作提醒]請先新增工件";
		const string PLEASE_SELECT_PATH = "[操作提醒]請先選擇路徑";
		const string ONLY_SINGLE_PATH_EDIT = "[操作提醒]只能選擇一個路徑進行編輯";
		const string UNSUPPORTED_PATH = "[操作提醒]選中的路徑不支援此功能";
		const string NC_EXPORT_FAILED_AND_TRANSFER_FAILED = "[NC轉出狀態]轉出NC失敗: {0}\n[檔案傳輸狀態]傳輸NC檔案失敗";
		const string NC_EXPORT_SUCCESS_NO_CONTROLLER = "[NC轉出狀態]成功轉出NC\n[檔案傳輸狀態]未與控制器進行連線，檔案無法傳輸";
		const string NC_EXPORT_AND_TRANSFER_SUCCESS = "[NC轉出狀態]成功轉出NC\n[檔案傳輸狀態]傳輸NC檔案成功";
		const string MAIN_PROGRAM_ASSIGN_SUCCESS = "[加工檔指定狀態]已指定加工檔：{0}";
		const string MAIN_PROGRAM_ASSIGN_FAILED = "[加工檔指定狀態]指定加工檔失敗：{0}";
		const string NC_EXPORT_SUCCESS_TRANSFER_FAILED = "[NC轉出狀態]成功轉出NC\n[檔案傳輸狀態]傳輸NC檔案失敗：{0}";
		const string OPTIMIZE_IK_CONTINUITY_COMPLETED = "[操作完成]已完成起點旋轉軸自動優化";
		const string SAVE_NC_FILE_TITLE = "儲存 NC 檔案";
		readonly LanguageManager.LanguageManager m_LanguageManager = new LanguageManager.LanguageManager( "CAMEditor" );
	}
}
