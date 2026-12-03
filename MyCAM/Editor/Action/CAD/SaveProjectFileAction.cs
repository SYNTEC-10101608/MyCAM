using System;
using System.IO;
using System.Windows.Forms;
using System.Xml.Serialization;
using MyCAM.App;
using MyCAM.Data;
using MyCAM.FileManager;
using MyCAM.Helper;
using MyCAM.LoadingManager;

namespace MyCAM.Editor
{
	internal class SaveProjectFileAction : EditActionBase
	{
		public event Action ActionCompleted;

		public bool IsSaveSuccess
		{
			get; private set;
		}

		public string SavedFileName
		{
			get; private set;
		}

		public SaveProjectFileAction( DataManager dataManager )
			: base( dataManager )
		{
			IsSaveSuccess = false;
			SavedFileName = string.Empty;
		}

		public override EditActionType ActionType
		{
			get
			{
				return EditActionType.SaveProjectFile;
			}
		}

		public override void Start()
		{
			if( m_DataManager.PartIDList.Count == 0 ) {
				MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "NoWorkpieceToExport", NO_WORKPIECE_TO_EXPORT ), MyApp.NoticeType.Warning );
				End();
				return;
			}
			string projectFilePath = GetProjectFileInfo();
			if( string.IsNullOrEmpty( projectFilePath ) ) {
				End();
				return;
			}

			try {
				SaveProjectFile( projectFilePath );
			}
			finally {
				End();
			}
		}

		private void SaveProjectFile( string projectFilePath )
		{
			string szErrorMessage = null;

			m_LoadingBarManager = new LoadingBarManager( MyApp.MainForm );
			m_LoadingBarManager.ShowProjectSave( Path.GetFileName( projectFilePath ) );
			m_LoadingBarManager.Report( LoadingStep.PrepareProjectSave );

			DataManagerDTO dataManagerDTO;
			XmlSerializer serializer;
			XmlSerializerNamespaces serializerNameSpace;
			try {
				dataManagerDTO = new DataManagerDTO( m_DataManager );
				serializer = new XmlSerializer( typeof( DataManagerDTO ) );
				serializerNameSpace = new XmlSerializerNamespaces();
				serializerNameSpace.Add( "", "" );
			}
			catch( Exception ex ) {
				szErrorMessage = GetSaveErrorMessage(
					SaveProjectFileHelper.SaveResult.PrepareProjectDataFailed, ex, null, null );
				MyApp.Logger.ShowOnLogPanel( szErrorMessage, MyApp.NoticeType.Error );
				return;
			}

			string backupPath = null;
			string retainedTempPath = null;
			bool tempCleanupFailed = false;
			try {
				Exception saveError;
				SaveProjectFileHelper.SaveResult saveResult = SaveProjectFileHelper.Save(
					projectFilePath, dataManagerDTO, serializer, serializerNameSpace,
					step => m_LoadingBarManager?.Report( step ), out saveError, out backupPath,
					out retainedTempPath, out tempCleanupFailed );

				if( saveResult != SaveProjectFileHelper.SaveResult.Success ) {
					szErrorMessage = GetSaveErrorMessage( saveResult, saveError, backupPath, retainedTempPath );
					MyApp.Logger.ShowOnLogPanel( szErrorMessage, MyApp.NoticeType.Error );
					if( tempCleanupFailed ) {
						string szWarningMessage = string.Format(
							m_LanguageManager.TryGetString( "CleanupProjectTempFailed", CLEANUP_PROJECT_TEMP_FAILED ),
							retainedTempPath );
						MyApp.Logger.ShowOnLogPanel( szWarningMessage, MyApp.NoticeType.Warning );
					}
					return;
				}

				IsSaveSuccess = true;
				SavedFileName = Path.GetFileName( projectFilePath );
				m_LoadingBarManager.Report( LoadingStep.ProjectSaveComplete );
			}
			catch( Exception ex ) {
				szErrorMessage = string.Format( m_LanguageManager.TryGetString( "SaveFileError", SAVE_FILE_ERROR ), ex.Message );
				IsSaveSuccess = false;
				SavedFileName = string.Empty;
				MyApp.Logger.ShowOnLogPanel( szErrorMessage, MyApp.NoticeType.Error );
				if( tempCleanupFailed ) {
					string szWarningMessage = string.Format(
						m_LanguageManager.TryGetString( "CleanupProjectTempFailed", CLEANUP_PROJECT_TEMP_FAILED ),
						retainedTempPath );
					MyApp.Logger.ShowOnLogPanel( szWarningMessage, MyApp.NoticeType.Warning );
				}
				return;
			}

			string szSuccessMessage = string.Format(
				m_LanguageManager.TryGetString( "SaveProjectSuccess", SAVE_PROJECT_SUCCESS ), projectFilePath );
			MyApp.Logger.ShowOnLogPanel( szSuccessMessage, MyApp.NoticeType.Hint );
			if( !string.IsNullOrEmpty( backupPath ) ) {
				string szWarningMessage = string.Format(
					m_LanguageManager.TryGetString( "CleanupProjectBackupFailed", CLEANUP_PROJECT_BACKUP_FAILED ),
					backupPath );
				MyApp.Logger.ShowOnLogPanel( szWarningMessage, MyApp.NoticeType.Warning );
			}
		}

		public override void End()
		{
			m_LoadingBarManager?.Dispose();
			m_LoadingBarManager = null;

			ActionCompleted?.Invoke();
			base.End();
		}

		private string GetProjectFileInfo()
		{
			using( SaveFileDialog fileDialog = new SaveFileDialog() ) {
				fileDialog.Filter = "SFA Files (*.sfa)|*.sfa";
				fileDialog.FileName = "";
				fileDialog.Title = m_LanguageManager.TryGetString( "SaveProjectTitle", SAVE_PROJECT_TITLE );
				fileDialog.OverwritePrompt = true;
				fileDialog.AddExtension = true;
				if( fileDialog.ShowDialog( MyApp.MainForm ) == DialogResult.OK ) {
					return fileDialog.FileName;
				}
				return string.Empty;
			}
		}

		private string GetSaveErrorMessage( SaveProjectFileHelper.SaveResult saveResult, Exception error,
			string backupPath, string retainedTempPath )
		{
			string szMessage;
			string szErrorMessage = ( error == null ) ? string.Empty : error.GetBaseException().Message;
			switch( saveResult ) {
				case SaveProjectFileHelper.SaveResult.PrepareProjectDataFailed:
					szMessage = m_LanguageManager.TryGetString( "PrepareProjectDataFailed", PREPARE_PROJECT_DATA_FAILED );
					break;
				case SaveProjectFileHelper.SaveResult.PathLengthExceeded:
					szMessage = m_LanguageManager.TryGetString( "PathLengthExceeded", PATH_LENGTH_EXCEEDED );
					break;
				case SaveProjectFileHelper.SaveResult.WriteTempFileFailed:
					szMessage = m_LanguageManager.TryGetString( "WriteTempFileFailed", WRITE_TEMP_FILE_FAILED );
					break;
				case SaveProjectFileHelper.SaveResult.VerifyTempXmlFailed:
					szMessage = m_LanguageManager.TryGetString( "VerifyTempXmlFailed", VERIFY_TEMP_XML_FAILED );
					break;
				case SaveProjectFileHelper.SaveResult.VerifyTempHashFailed:
					szMessage = m_LanguageManager.TryGetString( "VerifyTempHashFailed", VERIFY_TEMP_HASH_FAILED );
					break;
				case SaveProjectFileHelper.SaveResult.UpdateProjectFileFailed:
					szMessage = m_LanguageManager.TryGetString( "UpdateProjectFileFailed", UPDATE_PROJECT_FILE_FAILED );
					break;
				case SaveProjectFileHelper.SaveResult.VerifyProjectXmlFailed:
					szMessage = m_LanguageManager.TryGetString( "VerifyProjectXmlFailed", VERIFY_PROJECT_XML_FAILED );
					break;
				case SaveProjectFileHelper.SaveResult.VerifyProjectHashFailed:
					szMessage = m_LanguageManager.TryGetString( "VerifyProjectHashFailed", VERIFY_PROJECT_HASH_FAILED );
					break;
				default:
					return string.Format( m_LanguageManager.TryGetString( "SaveFileError", SAVE_FILE_ERROR ), szErrorMessage );
			}

			if( !string.IsNullOrEmpty( szErrorMessage ) ) {
				szMessage += Environment.NewLine + szErrorMessage;
			}

			bool needCheckFile = saveResult == SaveProjectFileHelper.SaveResult.UpdateProjectFileFailed
				|| saveResult == SaveProjectFileHelper.SaveResult.PathLengthExceeded
				|| saveResult == SaveProjectFileHelper.SaveResult.VerifyProjectXmlFailed
				|| saveResult == SaveProjectFileHelper.SaveResult.VerifyProjectHashFailed;

			if( needCheckFile ) {
				string szRecoveryFormat = m_LanguageManager.TryGetString( "ProjectFileRecoveryInfo", PROJECT_FILE_RECOVERY_INFO );
				string szBackupPath = string.IsNullOrEmpty( backupPath ) ? "-" : backupPath;
				string szTempPath = string.IsNullOrEmpty( retainedTempPath ) ? "-" : retainedTempPath;
				szMessage += Environment.NewLine + string.Format( szRecoveryFormat, szBackupPath, szTempPath );
			}
			return szMessage;
		}

		const string NO_WORKPIECE_TO_EXPORT = "尚無工件能夠匯出專案檔";
		const string SAVE_PROJECT_TITLE = "儲存專案";
		const string SAVE_FILE_ERROR = "儲存檔案時發生錯誤：\n{0}";
		const string PREPARE_PROJECT_DATA_FAILED = "準備專案資料失敗";
		const string PATH_LENGTH_EXCEEDED = "檔案路徑超出系統支援的長度限制";
		const string WRITE_TEMP_FILE_FAILED = "寫入暫存檔失敗";
		const string VERIFY_TEMP_XML_FAILED = "檢查暫存檔 XML 失敗";
		const string VERIFY_TEMP_HASH_FAILED = "檢查暫存檔 SHA-256 失敗";
		const string UPDATE_PROJECT_FILE_FAILED = "更新正式檔失敗";
		const string VERIFY_PROJECT_XML_FAILED = "檢查正式檔 XML 失敗";
		const string VERIFY_PROJECT_HASH_FAILED = "檢查正式檔 SHA-256 失敗";
		const string PROJECT_FILE_RECOVERY_INFO = "請確認備份檔（{0}）及暫存檔（{1}）是否存在。";
		const string SAVE_PROJECT_SUCCESS = "專案已儲存：{0}";
		const string CLEANUP_PROJECT_BACKUP_FAILED = "無法清除備份檔，請確認：{0}";
		const string CLEANUP_PROJECT_TEMP_FAILED = "無法清除暫存檔，請確認：{0}";
		LoadingBarManager m_LoadingBarManager = null;
		readonly LanguageManager.LanguageManager m_LanguageManager = new LanguageManager.LanguageManager( "SaveProjectFileAction" );
	}
}
