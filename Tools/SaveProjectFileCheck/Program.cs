using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Serialization;
using MyCAM.App;
using MyCAM.Data;
using MyCAM.Editor;
using MyCAM.FileManager;
using MyCAM.Helper;
using NoticeMessage = System.Collections.Generic.KeyValuePair<MyCAM.App.MyApp.NoticeType, string>;

namespace SaveProjectFileCheck
{
	// Runs the project save flow of MyCAM on real files. Each case calls SaveProjectFileHelper.Save in its own folder
	// under the system temp folder, injects a fault from the progress callback at a chosen step, and compares the
	// result, the kept files and the messages composed by SaveProjectFileAction.ShowResult.
	//
	// Usage: SaveProjectFileCheck.exe
	internal static class Program
	{
		private enum Scenario
		{
			NewFile,
			Overwrite,
			PrepareDataFailure,
			SerializationFailure,
			TempXmlFailure,
			TempHashFailure,
			UpdateFailure,
			ProjectXmlFailure,
			ProjectHashFailure,
			BackupCleanupFailure,
			TempXmlAndCleanupFailure,
			CallbackAndCleanupFailure,
			NameAtLimit,
			NameOverLimit
		}

		private static int Main( string[] args )
		{
			if( args.Length != 0 ) {
				Console.Error.WriteLine( "usage: SaveProjectFileCheck.exe" );
				return 2;
			}

			// nothing can run without the save flow, the serializer of the project data and the temp folder
			string szParent = Path.GetTempPath();
			try {
				CheckEnvironment( szParent );
			}
			catch( Exception exception ) {
				Console.Error.WriteLine( "Cannot run the checks: " + exception );
				return 2;
			}

			int nFailCount = 0;
			Array scenarioArray = Enum.GetValues( typeof( Scenario ) );
			foreach( Scenario scenario in scenarioArray ) {
				string szCaseName = GetCaseName( scenario );
				try {
					RunCase( szParent, scenario );
					Console.WriteLine( "PASS  " + szCaseName );
				}
				catch( Exception exception ) {
					nFailCount++;
					Console.WriteLine( "FAIL  " + szCaseName );
					PrintException( exception );
				}
			}
			Console.WriteLine( "{0} cases, {1} failed", scenarioArray.Length, nFailCount );
			return nFailCount == 0 ? 0 : 1;
		}

		// kept out of Main, so a missing MyCAM assembly is reported here instead of failing Main itself
		[MethodImpl( MethodImplOptions.NoInlining )]
		private static void CheckEnvironment( string szParent )
		{
			if( Directory.Exists( szParent ) == false ) {
				throw new DirectoryNotFoundException( szParent );
			}
			RuntimeHelpers.RunClassConstructor( typeof( SaveProjectFileAction ).TypeHandle );
			Serialize( CreateProjectData() );
		}

		private static void RunCase( string szParent, Scenario scenario )
		{
			string szDirectory = ReserveDirectory( szParent );
			SaveCase saveCase = new SaveCase( scenario, szDirectory );
			Exception caseError = null;
			try {
				saveCase.Run();
			}
			catch( Exception exception ) {
				caseError = exception;
			}

			// a file the save flow still holds cannot be deleted, which is a failure of its own
			try {
				saveCase.DeleteOwnedFiles();
			}
			catch( Exception exception ) {
				if( caseError == null ) {
					caseError = new InvalidOperationException( "Cannot delete the case files: " + exception.Message,
						exception );
				}
			}
			if( caseError != null ) {
				ExceptionDispatchInfo.Capture( caseError ).Throw();
			}
		}

		private static string GetCaseName( Scenario scenario )
		{
			switch( scenario ) {
				case Scenario.NewFile:
					return "save to a new file";
				case Scenario.Overwrite:
					return "overwrite an existing file";
				case Scenario.PrepareDataFailure:
					return "preparing the project data throws";
				case Scenario.SerializationFailure:
					return "serialization throws";
				case Scenario.TempXmlFailure:
					return "temp file XML is invalid";
				case Scenario.TempHashFailure:
					return "temp file hash differs";
				case Scenario.UpdateFailure:
					return "project file is locked when updated";
				case Scenario.ProjectXmlFailure:
					return "project file XML is invalid";
				case Scenario.ProjectHashFailure:
					return "project file hash differs";
				case Scenario.BackupCleanupFailure:
					return "backup file cannot be cleaned up";
				case Scenario.TempXmlAndCleanupFailure:
					return "temp file XML is invalid and the temp file cannot be cleaned up";
				case Scenario.CallbackAndCleanupFailure:
					return "progress callback throws and the temp file cannot be cleaned up";
				case Scenario.NameAtLimit:
					return "file name of 218 code units";
				case Scenario.NameOverLimit:
					return "file name of 219 code units";
				default:
					throw new ArgumentOutOfRangeException( nameof( scenario ) );
			}
		}

		// the project data has no part shapes, so it needs no geometry; the text covers XML escaping and encoding
		private static DataManagerDTO CreateProjectData()
		{
			DataManagerDTO projectData = new DataManagerDTO();
			projectData.PartIDList.Add( "part <&> 零件" );
			projectData.PathIDList.Add( "path-1" );
			projectData.PathIDList.Add( "path-2" );
			return projectData;
		}

		// serialized the way the save flow did before it was moved, so the saved file must match byte for byte
		private static byte[] Serialize( DataManagerDTO projectData )
		{
			XmlSerializer serializer = new XmlSerializer( typeof( DataManagerDTO ) );
			XmlSerializerNamespaces serializerNamespaces = new XmlSerializerNamespaces();
			serializerNamespaces.Add( "", "" );
			using( MemoryStream stream = new MemoryStream() ) {
				serializer.Serialize( stream, projectData, serializerNamespaces );
				return stream.ToArray();
			}
		}

		private static string ReserveDirectory( string szParent )
		{
			// CreateDirectory fails on an existing folder, so the folder is surely created by this case
			for( int i = 0; i < MAX_RESERVE_COUNT; i++ ) {
				string szFolderName = "MyCAM-SaveProjectFileCheck-" + Guid.NewGuid().ToString( "N" );
				string szPath = Path.Combine( szParent, szFolderName );
				if( CreateDirectory( szPath, IntPtr.Zero ) ) {
					return szPath;
				}
				int nError = Marshal.GetLastWin32Error();
				if( nError != ERROR_ALREADY_EXISTS ) {
					throw new System.ComponentModel.Win32Exception( nError,
						"Cannot create the case folder: " + szPath );
				}
			}
			throw new IOException( "Cannot create a unique case folder." );
		}

		private static void PrintException( Exception exception )
		{
			for( Exception error = exception; error != null; error = error.InnerException ) {
				Console.WriteLine( "      " + error.Message );

				// an unmet expectation needs no stack
				if( error is CheckFailedException ) {
					continue;
				}
				Console.WriteLine( "      " + error.GetType().FullName );
				Console.WriteLine( error.StackTrace );
			}
		}

		private static void Check( bool isHolding, string szMessage )
		{
			if( isHolding == false ) {
				throw new CheckFailedException( szMessage );
			}
		}

		[DllImport( "kernel32.dll", EntryPoint = "CreateDirectoryW", CharSet = CharSet.Unicode, SetLastError = true )]
		[return: MarshalAs( UnmanagedType.Bool )]
		private static extern bool CreateDirectory( string szPath, IntPtr securityAttributes );

		private const int MAX_RESERVE_COUNT = 10;
		private const int ERROR_ALREADY_EXISTS = 183;
		private const string ORIGINAL_CONTENT = "previous project";
		private const string PREPARE_DATA_ERROR = "Injected project data failure";
		private const string CALLBACK_ERROR = "Injected progress callback failure";
		private const string INVALID_XML = "<invalid";

		// the saved file names are at most 218 code units, so the side files of 255 code units fit the file system
		private const int MAX_FILE_NAME_LENGTH = 218;

		// the messages are the default texts of SaveProjectFileAction: the tool folder has no language file
		private const string SAVE_PROJECT_SUCCESS = "專案已儲存：{0}";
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
		private const string CLEANUP_PROJECT_BACKUP_FAILED = "無法清除備份檔，請確認：{0}";
		private const string CLEANUP_PROJECT_TEMP_FAILED = "無法清除暫存檔，請確認：{0}";

		// the steps reported by a successful save, in order; a failed save reports a prefix of them
		private static readonly LoadingStep[] SAVE_STEP_ARRAY = {
			LoadingStep.PrepareProjectSave,
			LoadingStep.WriteProjectTemp,
			LoadingStep.SyncProjectTemp,
			LoadingStep.VerifyProjectTempXml,
			LoadingStep.VerifyProjectTempHash,
			LoadingStep.ReplaceProjectFile,
			LoadingStep.VerifyProjectFileXml,
			LoadingStep.VerifyProjectFileHash,
			LoadingStep.CleanupProjectBackup,
			LoadingStep.ProjectSaveComplete
		};

		// One save in its own folder: injects the fault of the scenario, then checks the outcome, files and messages.
		private sealed class SaveCase
		{
			public SaveCase( Scenario scenario, string szDirectory )
			{
				m_Scenario = scenario;
				m_szDirectory = szDirectory;
				m_szFileName = "project.sfa";

				// the extended path lifts the full path limit, so only the file name length is checked
				bool isNameBoundary = scenario == Scenario.NameAtLimit || scenario == Scenario.NameOverLimit;
				if( isNameBoundary ) {
					m_szDirectory = @"\\?\" + szDirectory;
					int nNameLength = scenario == Scenario.NameAtLimit
						? MAX_FILE_NAME_LENGTH
						: MAX_FILE_NAME_LENGTH + 1;
					m_szFileName = new string( 'a', nNameLength - ".sfa".Length ) + ".sfa";
				}
				m_szTargetPath = Path.Combine( m_szDirectory, m_szFileName );
			}

			/// <summary>
			/// Save with the injected fault and check the outcome, the kept files and the messages.
			/// </summary>
			public void Run()
			{
				// a new file case starts from an empty folder, the others overwrite the original content
				if( m_Scenario != Scenario.NewFile ) {
					WriteOriginalFile();
				}
				SaveProjectFileHelper.SaveOutcome outcome;
				try {
					outcome = SaveProjectFileHelper.Save( m_szTargetPath, PrepareData, OnProgress );
				}
				finally {
					FindSideFiles();
					m_LockedStream?.Dispose();
					m_LockedStream = null;
				}
				List<NoticeMessage> messageList =
					new List<NoticeMessage>();
				SaveProjectFileAction.ShowResult( outcome, m_szTargetPath, ( szMessage, noticeType ) =>
					messageList.Add( new NoticeMessage( noticeType, szMessage ) ) );

				CheckOutcome( outcome );
				CheckSteps();
				CheckFiles( outcome );
				CheckMessages( outcome, messageList );
			}

			/// <summary>
			/// Delete only the files this case created, then its empty folder.
			/// </summary>
			public void DeleteOwnedFiles()
			{
				m_LockedStream?.Dispose();
				m_LockedStream = null;
				FindSideFiles();
				foreach( string szFilePath in m_OwnedFileSet ) {
					if( File.Exists( szFilePath ) ) {
						File.Delete( szFilePath );
					}
				}

				// never delete recursively: a file left by the save flow must surface as a failure
				Directory.Delete( m_szDirectory, false );
			}

			private DataManagerDTO PrepareData()
			{
				switch( m_Scenario ) {
					case Scenario.PrepareDataFailure:
						throw new InvalidOperationException( PREPARE_DATA_ERROR );

					// the serializer rejects a type it was not created for
					case Scenario.SerializationFailure:
						return new RejectedProjectData();
					default:
						m_ProjectData = CreateProjectData();
						return m_ProjectData;
				}
			}

			private void OnProgress( LoadingStep step )
			{
				m_StepList.Add( step );
				FindSideFiles();
				switch( step ) {
					case LoadingStep.VerifyProjectTempXml:
						InjectAtTempXml();
						break;
					case LoadingStep.VerifyProjectTempHash:
						if( m_Scenario == Scenario.TempHashFailure ) {
							File.AppendAllText( m_szTempPath, " " );
						}
						break;
					case LoadingStep.ReplaceProjectFile:
						if( m_Scenario == Scenario.UpdateFailure ) {
							m_LockedStream = new FileStream( m_szTargetPath, FileMode.Open, FileAccess.Read,
								FileShare.None );
						}
						break;
					case LoadingStep.VerifyProjectFileXml:
						if( m_Scenario == Scenario.ProjectXmlFailure ) {
							File.WriteAllText( m_szTargetPath, INVALID_XML );
						}
						break;
					case LoadingStep.VerifyProjectFileHash:
						if( m_Scenario == Scenario.ProjectHashFailure ) {
							File.AppendAllText( m_szTargetPath, " " );
						}
						break;
					case LoadingStep.CleanupProjectBackup:
						if( m_Scenario == Scenario.BackupCleanupFailure ) {
							Check( m_szBackupPath != null, "The backup file was not created before the cleanup." );
							m_LockedStream = new FileStream( m_szBackupPath, FileMode.Open, FileAccess.Read,
								FileShare.Read );
						}
						break;
					default:
						break;
				}
			}

			private void InjectAtTempXml()
			{
				bool isXmlBroken = m_Scenario == Scenario.TempXmlFailure
					|| m_Scenario == Scenario.TempXmlAndCleanupFailure;
				bool isTempLocked = m_Scenario == Scenario.TempXmlAndCleanupFailure
					|| m_Scenario == Scenario.CallbackAndCleanupFailure;
				if( isXmlBroken || isTempLocked ) {
					Check( m_szTempPath != null, "The temp file was not created before its XML check." );
				}
				if( isXmlBroken ) {
					File.WriteAllText( m_szTempPath, INVALID_XML );
				}

				// a reader without delete sharing keeps the temp file from being cleaned up
				if( isTempLocked ) {
					m_LockedStream = new FileStream( m_szTempPath, FileMode.Open, FileAccess.Read, FileShare.Read );
				}
				if( m_Scenario == Scenario.CallbackAndCleanupFailure ) {
					throw new IOException( CALLBACK_ERROR );
				}
			}

			private void CheckOutcome( SaveProjectFileHelper.SaveOutcome outcome )
			{
				SaveProjectFileHelper.SaveResult expectedResult = GetExpectedResult();
				Check( outcome.Result == expectedResult,
					"Result: expected " + expectedResult + ", actual " + outcome.Result
					+ FormatError( outcome.Error ) );
				CheckError( outcome.Error );

				bool isTempKept = IsTempKept();
				Check( IsSamePath( outcome.TempFilePath, isTempKept ? m_szTempPath : null ),
					"Kept temp file: expected " + ( isTempKept ? m_szTempPath : "none" ) + ", actual "
					+ ( outcome.TempFilePath ?? "none" ) );
				bool isCleanupFailureExpected = m_Scenario == Scenario.TempXmlAndCleanupFailure
					|| m_Scenario == Scenario.CallbackAndCleanupFailure;
				Check( outcome.IsTempCleanupFailed == isCleanupFailureExpected,
					"IsTempCleanupFailed: expected " + isCleanupFailureExpected + ", actual "
					+ outcome.IsTempCleanupFailed );

				// a failed update reports the backup name it tried, the file may exist if the update partly ran
				if( m_Scenario == Scenario.UpdateFailure ) {
					Check( outcome.BackupFilePath != null && IsSideFileName( outcome.BackupFilePath, "bak" ),
						"A failed update must report the backup path it used, actual "
						+ ( outcome.BackupFilePath ?? "none" ) );
					return;
				}
				bool isBackupKept = IsBackupKept();
				Check( IsSamePath( outcome.BackupFilePath, isBackupKept ? m_szBackupPath : null ),
					"Kept backup file: expected " + ( isBackupKept ? m_szBackupPath : "none" ) + ", actual "
					+ ( outcome.BackupFilePath ?? "none" ) );
			}

			private void CheckError( Exception error )
			{
				switch( m_Scenario ) {
					case Scenario.PrepareDataFailure:
						Check( error is InvalidOperationException && error.Message == PREPARE_DATA_ERROR,
							"Error: expected the injected data failure" + FormatError( error ) );
						break;
					case Scenario.SerializationFailure:
						bool isRejected = error != null
							&& error.GetBaseException().Message.Contains( nameof( RejectedProjectData ) );
						Check( isRejected, "Error: expected the serializer to reject " + nameof( RejectedProjectData )
							+ FormatError( error ) );
						break;
					case Scenario.TempXmlFailure:
					case Scenario.TempXmlAndCleanupFailure:
					case Scenario.ProjectXmlFailure:
						Check( error is XmlException, "Error: expected an XmlException" + FormatError( error ) );
						break;
					case Scenario.UpdateFailure:
						Check( error is IOException, "Error: expected an IOException" + FormatError( error ) );
						break;
					case Scenario.CallbackAndCleanupFailure:
						Check( error is IOException && error.Message == CALLBACK_ERROR,
							"Error: expected the injected callback failure" + FormatError( error ) );
						break;
					case Scenario.NameOverLimit:
						Check( error is PathTooLongException,
							"Error: expected a PathTooLongException" + FormatError( error ) );
						break;

					// a successful save and a hash mismatch have no exception
					default:
						Check( error == null, "Error: expected none" + FormatError( error ) );
						break;
				}
			}

			private void CheckSteps()
			{
				int nExpectedCount = GetExpectedStepCount();
				Check( m_StepList.Count == nExpectedCount,
					"Progress steps: expected " + nExpectedCount + ", actual " + m_StepList.Count + " ("
					+ string.Join( ", ", m_StepList ) + ")" );
				for( int i = 0; i < nExpectedCount; i++ ) {
					Check( m_StepList[ i ] == SAVE_STEP_ARRAY[ i ],
						"Progress step " + i + ": expected " + SAVE_STEP_ARRAY[ i ] + ", actual " + m_StepList[ i ] );
				}
			}

			private void CheckFiles( SaveProjectFileHelper.SaveOutcome outcome )
			{
				// only the project file and the side files the scenario keeps are left in the folder
				HashSet<string> expectedFileSet = new HashSet<string>( StringComparer.OrdinalIgnoreCase );
				bool isTargetExpected = m_Scenario != Scenario.NewFile
					|| outcome.Result == SaveProjectFileHelper.SaveResult.Success;
				if( isTargetExpected ) {
					expectedFileSet.Add( Path.GetFileName( m_szTargetPath ) );
				}
				if( IsTempKept() ) {
					Check( m_szTempPath != null, "The temp file to keep was never created." );
					expectedFileSet.Add( Path.GetFileName( m_szTempPath ) );
				}
				if( IsBackupKept() ) {
					Check( m_szBackupPath != null, "The backup file to keep was never created." );
					expectedFileSet.Add( Path.GetFileName( m_szBackupPath ) );
				}
				HashSet<string> actualFileSet = new HashSet<string>( StringComparer.OrdinalIgnoreCase );
				foreach( string szFilePath in Directory.GetFiles( m_szDirectory ) ) {
					actualFileSet.Add( Path.GetFileName( szFilePath ) );
				}
				Check( actualFileSet.SetEquals( expectedFileSet ),
					"Files left: expected [" + string.Join( ", ", expectedFileSet ) + "], actual ["
					+ string.Join( ", ", actualFileSet ) + "]" );
				if( m_Scenario == Scenario.NameOverLimit ) {
					Check( m_szTempPath == null && m_szBackupPath == null, "An over-limit name created a side file." );
				}
				CheckFileContents( outcome );
			}

			private void CheckFileContents( SaveProjectFileHelper.SaveOutcome outcome )
			{
				if( outcome.Result == SaveProjectFileHelper.SaveResult.Success ) {
					CheckSavedContent();
				}

				// the verification failed after the update, the new file stays and the backup keeps the old one
				else if( m_Scenario == Scenario.ProjectXmlFailure || m_Scenario == Scenario.ProjectHashFailure ) {
					Check( ReadText( m_szTargetPath ) != ORIGINAL_CONTENT, "The project file was not updated." );
				}
				else {
					Check( ReadText( m_szTargetPath ) == ORIGINAL_CONTENT, "The original project file was changed." );
				}
				if( IsBackupKept() ) {
					Check( ReadText( m_szBackupPath ) == ORIGINAL_CONTENT,
						"The backup does not hold the original content." );
				}

				// the kept temp file can restore the project
				if( m_Scenario == Scenario.UpdateFailure ) {
					XmlDocument document = new XmlDocument();
					document.Load( m_szTempPath );
					Check( IsSameBytes( File.ReadAllBytes( m_szTempPath ), Serialize( m_ProjectData ) ),
						"The kept temp file differs from the serialized project data." );
				}
			}

			private void CheckSavedContent()
			{
				byte[] savedArray = File.ReadAllBytes( m_szTargetPath );
				Check( IsSameBytes( savedArray, Serialize( m_ProjectData ) ),
					"The saved file differs from serializing the same project data directly." );
				DataManagerDTO restoredData;
				using( MemoryStream stream = new MemoryStream( savedArray ) ) {
					restoredData = (DataManagerDTO)new XmlSerializer( typeof( DataManagerDTO ) ).Deserialize( stream );
				}
				Check( string.Join( "|", restoredData.PartIDList ) == string.Join( "|", m_ProjectData.PartIDList )
					&& string.Join( "|", restoredData.PathIDList ) == string.Join( "|", m_ProjectData.PathIDList ),
					"The saved file does not read back to the same project data." );
			}

			private void CheckMessages( SaveProjectFileHelper.SaveOutcome outcome,
				List<NoticeMessage> messageList )
			{
				List<NoticeMessage> expectedList = GetExpectedMessages( outcome );
				Check( messageList.Count == expectedList.Count, "Messages: expected " + expectedList.Count + ", actual "
					+ messageList.Count + Environment.NewLine + FormatMessages( messageList ) );
				for( int i = 0; i < expectedList.Count; i++ ) {
					bool isSame = messageList[ i ].Key == expectedList[ i ].Key
						&& messageList[ i ].Value == expectedList[ i ].Value;
					Check( isSame, "Message " + i + ": expected" + Environment.NewLine
						+ FormatMessages( expectedList.GetRange( i, 1 ) ) + Environment.NewLine + "actual"
						+ Environment.NewLine + FormatMessages( messageList.GetRange( i, 1 ) ) );
				}
			}

			private List<NoticeMessage> GetExpectedMessages( SaveProjectFileHelper.SaveOutcome outcome )
			{
				List<NoticeMessage> expectedList = new List<NoticeMessage>();
				if( GetExpectedResult() == SaveProjectFileHelper.SaveResult.Success ) {
					expectedList.Add( new NoticeMessage( MyApp.NoticeType.Hint,
						string.Format( SAVE_PROJECT_SUCCESS, m_szTargetPath ) ) );
					if( m_Scenario == Scenario.BackupCleanupFailure ) {
						expectedList.Add( new NoticeMessage( MyApp.NoticeType.Warning,
							string.Format( CLEANUP_PROJECT_BACKUP_FAILED, m_szBackupPath ) ) );
					}
					return expectedList;
				}
				expectedList.Add( new NoticeMessage( MyApp.NoticeType.Error,
					GetExpectedErrorMessage( outcome ) ) );
				if( outcome.IsTempCleanupFailed ) {
					expectedList.Add( new NoticeMessage( MyApp.NoticeType.Warning,
						string.Format( CLEANUP_PROJECT_TEMP_FAILED, m_szTempPath ) ) );
				}
				return expectedList;
			}

			private string GetExpectedErrorMessage( SaveProjectFileHelper.SaveOutcome outcome )
			{
				string szReason = outcome.Error == null ? string.Empty : outcome.Error.GetBaseException().Message;
				if( m_Scenario == Scenario.CallbackAndCleanupFailure ) {
					return string.Format( SAVE_FILE_ERROR, CALLBACK_ERROR );
				}
				string szMessage = GetExpectedStageText();

				// an over-limit name shows only the stage text
				bool isReasonShown = szReason != string.Empty && m_Scenario != Scenario.NameOverLimit;
				if( isReasonShown ) {
					szMessage += Environment.NewLine + szReason;
				}

				// these failures leave the user to check the backup and temp files, "-" for a file that is not kept
				string szBackupPath;
				string szTempPath;
				switch( m_Scenario ) {
					case Scenario.UpdateFailure:
						szBackupPath = outcome.BackupFilePath;
						szTempPath = m_szTempPath;
						break;
					case Scenario.ProjectXmlFailure:
					case Scenario.ProjectHashFailure:
						szBackupPath = m_szBackupPath;
						szTempPath = "-";
						break;
					case Scenario.NameOverLimit:
						szBackupPath = "-";
						szTempPath = "-";
						break;
					default:
						return szMessage;
				}
				return szMessage + Environment.NewLine
					+ string.Format( PROJECT_FILE_RECOVERY_INFO, szBackupPath, szTempPath );
			}

			private string GetExpectedStageText()
			{
				switch( m_Scenario ) {
					case Scenario.PrepareDataFailure:
						return PREPARE_PROJECT_DATA_FAILED;
					case Scenario.SerializationFailure:
						return WRITE_TEMP_FILE_FAILED;
					case Scenario.TempXmlFailure:
					case Scenario.TempXmlAndCleanupFailure:
						return VERIFY_TEMP_XML_FAILED;
					case Scenario.TempHashFailure:
						return VERIFY_TEMP_HASH_FAILED;
					case Scenario.UpdateFailure:
						return UPDATE_PROJECT_FILE_FAILED;
					case Scenario.ProjectXmlFailure:
						return VERIFY_PROJECT_XML_FAILED;
					case Scenario.ProjectHashFailure:
						return VERIFY_PROJECT_HASH_FAILED;
					case Scenario.NameOverLimit:
						return PATH_LENGTH_EXCEEDED;
					default:
						throw new InvalidOperationException( "No failure is expected for " + m_Scenario );
				}
			}

			private SaveProjectFileHelper.SaveResult GetExpectedResult()
			{
				switch( m_Scenario ) {
					case Scenario.NewFile:
					case Scenario.Overwrite:
					case Scenario.BackupCleanupFailure:
					case Scenario.NameAtLimit:
						return SaveProjectFileHelper.SaveResult.Success;
					case Scenario.PrepareDataFailure:
						return SaveProjectFileHelper.SaveResult.PrepareProjectDataFailed;
					case Scenario.SerializationFailure:
						return SaveProjectFileHelper.SaveResult.WriteTempFileFailed;
					case Scenario.TempXmlFailure:
					case Scenario.TempXmlAndCleanupFailure:
						return SaveProjectFileHelper.SaveResult.VerifyTempXmlFailed;
					case Scenario.TempHashFailure:
						return SaveProjectFileHelper.SaveResult.VerifyTempHashFailed;
					case Scenario.UpdateFailure:
						return SaveProjectFileHelper.SaveResult.UpdateProjectFileFailed;
					case Scenario.ProjectXmlFailure:
						return SaveProjectFileHelper.SaveResult.VerifyProjectXmlFailed;
					case Scenario.ProjectHashFailure:
						return SaveProjectFileHelper.SaveResult.VerifyProjectHashFailed;
					case Scenario.CallbackAndCleanupFailure:
						return SaveProjectFileHelper.SaveResult.UnexpectedError;
					case Scenario.NameOverLimit:
						return SaveProjectFileHelper.SaveResult.PathLengthExceeded;
					default:
						throw new ArgumentOutOfRangeException( nameof( m_Scenario ) );
				}
			}

			// the number of steps reported until the save stops; the injected callback failure is counted
			private int GetExpectedStepCount()
			{
				switch( m_Scenario ) {
					case Scenario.PrepareDataFailure:
					case Scenario.NameOverLimit:
						return 1;
					case Scenario.SerializationFailure:
						return 2;
					case Scenario.TempXmlFailure:
					case Scenario.TempXmlAndCleanupFailure:
					case Scenario.CallbackAndCleanupFailure:
						return 4;
					case Scenario.TempHashFailure:
						return 5;
					case Scenario.UpdateFailure:
						return 6;
					case Scenario.ProjectXmlFailure:
						return 7;
					case Scenario.ProjectHashFailure:
						return 8;
					default:
						return SAVE_STEP_ARRAY.Length;
				}
			}

			private bool IsTempKept()
			{
				return m_Scenario == Scenario.UpdateFailure || m_Scenario == Scenario.TempXmlAndCleanupFailure
					|| m_Scenario == Scenario.CallbackAndCleanupFailure;
			}

			private bool IsBackupKept()
			{
				return m_Scenario == Scenario.ProjectXmlFailure || m_Scenario == Scenario.ProjectHashFailure
					|| m_Scenario == Scenario.BackupCleanupFailure;
			}

			private void WriteOriginalFile()
			{
				using( FileStream stream = new FileStream( m_szTargetPath, FileMode.CreateNew, FileAccess.Write,
					FileShare.None ) ) {
					m_OwnedFileSet.Add( m_szTargetPath );
					byte[] contentArray = Encoding.UTF8.GetBytes( ORIGINAL_CONTENT );
					stream.Write( contentArray, 0, contentArray.Length );
				}
			}

			// the side files are named <file name>.<GUID>.tmp or .bak, created by the save flow in this case's folder
			private void FindSideFiles()
			{
				m_OwnedFileSet.Add( m_szTargetPath );
				foreach( string szFilePath in Directory.GetFiles( m_szDirectory ) ) {
					if( IsSideFileName( szFilePath, "tmp" ) ) {
						m_OwnedFileSet.Add( szFilePath );
						Check( m_szTempPath == null || IsSamePath( m_szTempPath, szFilePath ),
							"More than one temp file was created." );
						m_szTempPath = szFilePath;
					}
					else if( IsSideFileName( szFilePath, "bak" ) ) {
						m_OwnedFileSet.Add( szFilePath );
						Check( m_szBackupPath == null || IsSamePath( m_szBackupPath, szFilePath ),
							"More than one backup file was created." );
						m_szBackupPath = szFilePath;
					}
				}
			}

			private bool IsSideFileName( string szFilePath, string szExtension )
			{
				bool isInFolder = IsSamePath( Path.GetDirectoryName( szFilePath ),
					Path.GetDirectoryName( m_szTargetPath ) );
				string szPattern = "^" + Regex.Escape( m_szFileName ) + @"\.[0-9a-f]{32}\." + szExtension + "$";
				bool isNameMatched = Regex.IsMatch( Path.GetFileName( szFilePath ), szPattern,
					RegexOptions.CultureInvariant );
				return isInFolder && isNameMatched;
			}

			private static string ReadText( string szFilePath )
			{
				return Encoding.UTF8.GetString( File.ReadAllBytes( szFilePath ) );
			}

			private static bool IsSamePath( string szLeft, string szRight )
			{
				return string.Equals( szLeft, szRight, StringComparison.OrdinalIgnoreCase );
			}

			private static bool IsSameBytes( byte[] leftArray, byte[] rightArray )
			{
				if( leftArray.Length != rightArray.Length ) {
					return false;
				}
				for( int i = 0; i < leftArray.Length; i++ ) {
					if( leftArray[ i ] != rightArray[ i ] ) {
						return false;
					}
				}
				return true;
			}

			private static string FormatError( Exception error )
			{
				if( error == null ) {
					return " (no error)";
				}
				return " (" + error.GetType().Name + ": " + error.GetBaseException().Message + ")";
			}

			private static string FormatMessages( List<NoticeMessage> messageList )
			{
				StringBuilder builder = new StringBuilder();
				foreach( NoticeMessage message in messageList ) {
					builder.AppendLine( "        [" + message.Key + "] " + message.Value.Replace( "\n", "\\n" ) );
				}
				return builder.ToString().TrimEnd();
			}

			private readonly Scenario m_Scenario;
			private readonly string m_szDirectory;
			private readonly string m_szFileName;
			private readonly string m_szTargetPath;
			private readonly HashSet<string> m_OwnedFileSet = new HashSet<string>( StringComparer.OrdinalIgnoreCase );
			private readonly List<LoadingStep> m_StepList = new List<LoadingStep>();
			private DataManagerDTO m_ProjectData;
			private FileStream m_LockedStream;
			private string m_szTempPath;
			private string m_szBackupPath;
		}

		// A project data type the serializer of DataManagerDTO was not created for, so serializing it throws.
		internal sealed class RejectedProjectData : DataManagerDTO
		{
		}

		private sealed class CheckFailedException : Exception
		{
			public CheckFailedException( string szMessage )
				: base( szMessage )
			{
			}
		}
	}
}
