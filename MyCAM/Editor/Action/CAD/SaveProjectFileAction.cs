using System;
using System.IO;
using System.Windows.Forms;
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

		public SaveProjectFileAction( EditorContext context )
			: base( context )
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
			base.Start();
			if( m_DataManager.PartIDList.Count == 0 ) {
				MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "NoWorkpieceToExport",
					NO_WORKPIECE_TO_EXPORT ), MyApp.NoticeType.Warning );
				End();
				return;
			}

			// cancelling the file dialog means leaving the action
			string szProjectFilePath = GetProjectFileInfo();
			if( string.IsNullOrEmpty( szProjectFilePath ) ) {
				End();
				return;
			}
			SaveProjectFile( szProjectFilePath );
			End();
		}

		/// <summary>
		/// Show the messages of a save result: the success hint or the failure, followed by cleanup warnings.
		/// </summary>
		/// <param name="outcome">Result of <see cref="SaveProjectFileHelper.Save"/>.</param>
		/// <param name="szTargetPath">The project file path that was saved to.</param>
		/// <param name="showMessage">Shows one message with its notice type.</param>
		internal static void ShowResult( SaveProjectFileHelper.SaveOutcome outcome, string szTargetPath,
			Action<string, MyApp.NoticeType> showMessage )
		{
			if( outcome == null ) {
				throw new ArgumentNullException( nameof( outcome ) );
			}
			if( showMessage == null ) {
				throw new ArgumentNullException( nameof( showMessage ) );
			}

			// the backup that cannot be removed does not fail the save
			if( outcome.Result == SaveProjectFileHelper.SaveResult.Success ) {
				showMessage( string.Format( m_LanguageManager.TryGetString( "SaveProjectSuccess",
					SAVE_PROJECT_SUCCESS ), szTargetPath ), MyApp.NoticeType.Hint );
				if( !string.IsNullOrEmpty( outcome.BackupFilePath ) ) {
					showMessage( string.Format( m_LanguageManager.TryGetString( "CleanupProjectBackupFailed",
						CLEANUP_PROJECT_BACKUP_FAILED ), outcome.BackupFilePath ), MyApp.NoticeType.Warning );
				}
				return;
			}
			showMessage( GetSaveErrorMessage( outcome ), MyApp.NoticeType.Error );
			if( outcome.IsTempCleanupFailed ) {
				showMessage( string.Format( m_LanguageManager.TryGetString( "CleanupProjectTempFailed",
					CLEANUP_PROJECT_TEMP_FAILED ), outcome.TempFilePath ), MyApp.NoticeType.Warning );
			}
		}

		protected override void OnEnd()
		{
			CloseLoadingBar();
			ActionCompleted?.Invoke();
			base.OnEnd();
		}

		private void SaveProjectFile( string szProjectFilePath )
		{
			// the save flow reports its own failures, an invalid path still throws
			SaveProjectFileHelper.SaveOutcome outcome = null;
			try {
				m_LoadingBarManager = new LoadingBarManager( m_Context.DialogOwner as Form );
				m_LoadingBarManager.ShowProjectSave( Path.GetFileName( szProjectFilePath ) );
				outcome = SaveProjectFileHelper.Save( szProjectFilePath,
					() => new DataManagerDTO( m_DataManager ), step => m_LoadingBarManager?.Report( step ) );
				IsSaveSuccess = outcome.Result == SaveProjectFileHelper.SaveResult.Success;
				SavedFileName = IsSaveSuccess ? Path.GetFileName( szProjectFilePath ) : string.Empty;

				// an error message opens a message box, which must not compete with the loading bar for the main window
				CloseLoadingBar();
				ShowResult( outcome, szProjectFilePath,
					( szMessage, noticeType ) => MyApp.Logger.ShowOnLogPanel( szMessage, noticeType ) );
			}
			catch( Exception ex ) {
				// a file that is saved and verified stays saved even if showing its result fails
				if( outcome == null ) {
					IsSaveSuccess = false;
					SavedFileName = string.Empty;
				}
				CloseLoadingBar();
				MyApp.Logger.ShowOnLogPanel( string.Format( m_LanguageManager.TryGetString( "SaveFileError",
					SAVE_FILE_ERROR ), ex.Message ), MyApp.NoticeType.Error );
			}
		}

		private void CloseLoadingBar()
		{
			m_LoadingBarManager?.Dispose();
			m_LoadingBarManager = null;
		}

		private string GetProjectFileInfo()
		{
			using( SaveFileDialog fileDialog = new SaveFileDialog() ) {
				fileDialog.Filter = "SFA Files (*.sfa)|*.sfa";
				fileDialog.FileName = "";
				fileDialog.Title = m_LanguageManager.TryGetString( "SaveProjectTitle", SAVE_PROJECT_TITLE );
				fileDialog.OverwritePrompt = true;
				fileDialog.AddExtension = true;
				if( fileDialog.ShowDialog( m_Context.DialogOwner ) == DialogResult.OK ) {
					return fileDialog.FileName;
				}
				return string.Empty;
			}
		}

		private static string GetSaveErrorMessage( SaveProjectFileHelper.SaveOutcome outcome )
		{
			string szReason = outcome.Error == null ? string.Empty : outcome.Error.GetBaseException().Message;
			string szMessage;
			switch( outcome.Result ) {
				case SaveProjectFileHelper.SaveResult.PrepareProjectDataFailed:
					szMessage = m_LanguageManager.TryGetString( "PrepareProjectDataFailed",
						PREPARE_PROJECT_DATA_FAILED );
					break;
				// the stage text explains it, the exception message is not localized
				case SaveProjectFileHelper.SaveResult.PathLengthExceeded:
					szMessage = m_LanguageManager.TryGetString( "PathLengthExceeded", PATH_LENGTH_EXCEEDED );
					szReason = string.Empty;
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

				// not a failure of any save stage, or an unknown result
				case SaveProjectFileHelper.SaveResult.UnexpectedError:
				default:
					return string.Format( m_LanguageManager.TryGetString( "SaveFileError", SAVE_FILE_ERROR ),
						szReason );
			}
			if( !string.IsNullOrEmpty( szReason ) ) {
				szMessage += Environment.NewLine + szReason;
			}

			// the project file may be changed or the update did not finish, the user checks the kept files
			bool isFileCheckNeeded = outcome.Result == SaveProjectFileHelper.SaveResult.UpdateProjectFileFailed
				|| outcome.Result == SaveProjectFileHelper.SaveResult.PathLengthExceeded
				|| outcome.Result == SaveProjectFileHelper.SaveResult.VerifyProjectXmlFailed
				|| outcome.Result == SaveProjectFileHelper.SaveResult.VerifyProjectHashFailed;
			if( isFileCheckNeeded ) {
				string szBackupPath = string.IsNullOrEmpty( outcome.BackupFilePath ) ? "-" : outcome.BackupFilePath;
				string szTempPath = string.IsNullOrEmpty( outcome.TempFilePath ) ? "-" : outcome.TempFilePath;
				szMessage += Environment.NewLine + string.Format( m_LanguageManager.TryGetString(
					"ProjectFileRecoveryInfo", PROJECT_FILE_RECOVERY_INFO ), szBackupPath, szTempPath );
			}
			return szMessage;
		}

		private const string NO_WORKPIECE_TO_EXPORT = "尚無工件能夠匯出專案檔";
		private const string SAVE_PROJECT_TITLE = "儲存專案";
		private const string SAVE_FILE_ERROR = "儲存檔案時發生錯誤：\n{0}";
		private const string PREPARE_PROJECT_DATA_FAILED = "準備專案資料失敗";
		private const string PATH_LENGTH_EXCEEDED = "檔案路徑超出系統支援的長度限制";
		private const string WRITE_TEMP_FILE_FAILED = "寫入暫存檔失敗";
		private const string VERIFY_TEMP_XML_FAILED = "檢查暫存檔 XML 失敗";
		private const string VERIFY_TEMP_HASH_FAILED = "檢查暫存檔 SHA-256 失敗";
		private const string UPDATE_PROJECT_FILE_FAILED = "更新正式檔失敗";
		private const string VERIFY_PROJECT_XML_FAILED = "檢查正式檔 XML 失敗";
		private const string VERIFY_PROJECT_HASH_FAILED = "檢查正式檔 SHA-256 失敗";
		private const string PROJECT_FILE_RECOVERY_INFO = "請確認備份檔（{0}）及暫存檔（{1}）是否存在。";
		private const string SAVE_PROJECT_SUCCESS = "專案已儲存：{0}";
		private const string CLEANUP_PROJECT_BACKUP_FAILED = "無法清除備份檔，請確認：{0}";
		private const string CLEANUP_PROJECT_TEMP_FAILED = "無法清除暫存檔，請確認：{0}";
		private static readonly LanguageManager.LanguageManager m_LanguageManager =
			new LanguageManager.LanguageManager( "SaveProjectFileAction" );
		private LoadingBarManager m_LoadingBarManager;
	}
}
