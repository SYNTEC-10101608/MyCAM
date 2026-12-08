using System;
using System.IO;
using System.Security.Cryptography;
using System.Xml;
using System.Xml.Serialization;
using MyCAM.Data;
using MyCAM.FileManager;

namespace MyCAM.Helper
{
	internal static class SaveProjectFileHelper
	{
		internal enum SaveResult
		{
			Success,
			PrepareProjectDataFailed,
			PathLengthExceeded,
			WriteTempFileFailed,
			VerifyTempXmlFailed,
			VerifyTempHashFailed,
			UpdateProjectFileFailed,
			VerifyProjectXmlFailed,
			VerifyProjectHashFailed,
			UnexpectedError
		}

		internal sealed class SaveOutcome
		{
			internal SaveOutcome( SaveResult result, Exception error, string szBackupFilePath, string szTempFilePath,
				bool isTempCleanupFailed )
			{
				Result = result;
				Error = error;
				BackupFilePath = szBackupFilePath;
				TempFilePath = szTempFilePath;
				IsTempCleanupFailed = isTempCleanupFailed;
			}

			/// <summary>
			/// The stage that failed, or Success.
			/// </summary>
			public SaveResult Result
			{
				get;
			}

			/// <summary>
			/// The cause of the failure; null when there is none.
			/// </summary>
			public Exception Error
			{
				get;
			}

			/// <summary>
			/// The backup of the original project file that is kept; null when none is left.
			/// </summary>
			public string BackupFilePath
			{
				get;
			}

			/// <summary>
			/// The temp file that is kept; null when none is left.
			/// </summary>
			public string TempFilePath
			{
				get;
			}

			/// <summary>
			/// True if the temp file should have been deleted but could not be.
			/// </summary>
			public bool IsTempCleanupFailed
			{
				get;
			}
		}

		internal static SaveOutcome Save( string szTargetPath, Func<DataManagerDTO> prepareData,
			Action<LoadingStep> reportProgress )
		{
			if( szTargetPath == null ) {
				throw new ArgumentNullException( nameof( szTargetPath ) );
			}
			if( prepareData == null ) {
				throw new ArgumentNullException( nameof( prepareData ) );
			}

			Exception error;
			string szBackupPath;
			string szRetainedTempPath;
			bool isTempCleanupFailed;
			SaveResult result = SaveProjectFile( szTargetPath, prepareData, reportProgress, out error,
				out szBackupPath, out szRetainedTempPath, out isTempCleanupFailed );
			return new SaveOutcome( result, error, szBackupPath, szRetainedTempPath, isTempCleanupFailed );
		}

		private static SaveResult SaveProjectFile( string szTargetPath, Func<DataManagerDTO> prepareData,
			Action<LoadingStep> reportProgress, out Exception error, out string szBackupPath,
			out string szRetainedTempPath, out bool isTempCleanupFailed )
		{
			error = null;
			szBackupPath = null;
			szRetainedTempPath = null;
			isTempCleanupFailed = false;
			string szTempPath = null;
			bool bTempFileCreated = false;
			try {
				// prepare project data
				Report( reportProgress, LoadingStep.PrepareProjectSave );
				DataManagerDTO dataManagerDTO;
				XmlSerializer serializer;
				XmlSerializerNamespaces serializerNamespaces;
				if( !PrepareProjectData( prepareData, out dataManagerDTO, out serializer, out serializerNamespaces,
					out error ) ) {
					return SaveResult.PrepareProjectDataFailed;
				}

				// the temp and backup file names must fit the file system, check before creating any file
				try {
					szTempPath = CreateSiblingPath( szTargetPath, TEMP_FILE_EXTENSION );
				}
				catch( PathTooLongException ex ) {
					error = ex;
					return SaveResult.PathLengthExceeded;
				}

				// write and verify temp file
				Report( reportProgress, LoadingStep.WriteProjectTemp );
				byte[] expectedHashArray;
				if( !WriteTempFile( szTempPath, dataManagerDTO, serializer, serializerNamespaces, reportProgress,
					out expectedHashArray, out error, out bTempFileCreated ) ) {
					if( error is PathTooLongException ) {
						return SaveResult.PathLengthExceeded;
					}
					return SaveResult.WriteTempFileFailed;
				}

				Report( reportProgress, LoadingStep.VerifyProjectTempXml );
				if( !IsXmlValid( szTempPath, out error ) ) {
					return SaveResult.VerifyTempXmlFailed;
				}

				Report( reportProgress, LoadingStep.VerifyProjectTempHash );
				if( !IsHashValid( szTempPath, expectedHashArray, out error ) ) {
					return SaveResult.VerifyTempHashFailed;
				}

				// update project file
				Report( reportProgress, LoadingStep.ReplaceProjectFile );

				// preserve the files if an update fails after partially changing them
				bTempFileCreated = false;
				string szCreatedBackupPath;
				bool isUpdated = UpdateProjectFile( szTempPath, szTargetPath, out szCreatedBackupPath, out error );
				szBackupPath = szCreatedBackupPath;
				if( !isUpdated ) {
					szRetainedTempPath = szTempPath;
					if( error is PathTooLongException ) {
						return SaveResult.PathLengthExceeded;
					}
					return SaveResult.UpdateProjectFileFailed;
				}

				// verify project file, keep the backup if it fails
				Report( reportProgress, LoadingStep.VerifyProjectFileXml );
				if( !IsXmlValid( szTargetPath, out error ) ) {
					return SaveResult.VerifyProjectXmlFailed;
				}

				Report( reportProgress, LoadingStep.VerifyProjectFileHash );
				if( !IsHashValid( szTargetPath, expectedHashArray, out error ) ) {
					return SaveResult.VerifyProjectHashFailed;
				}

				// clean up backup file, keep reporting its path if it cannot be deleted
				Report( reportProgress, LoadingStep.CleanupProjectBackup );
				if( szCreatedBackupPath == null || CleanupFile( szCreatedBackupPath ) ) {
					szBackupPath = null;
				}

				Report( reportProgress, LoadingStep.ProjectSaveComplete );
				return SaveResult.Success;
			}
			catch( ProgressReportException ex ) {
				// a failing progress callback is not a failure of any save stage
				error = ex.InnerException;
				return SaveResult.UnexpectedError;
			}
			finally {
				if( bTempFileCreated && !CleanupFile( szTempPath ) ) {
					szRetainedTempPath = szTempPath;
					isTempCleanupFailed = true;
				}
			}
		}

		private static bool PrepareProjectData( Func<DataManagerDTO> prepareData, out DataManagerDTO dataManagerDTO,
			out XmlSerializer serializer, out XmlSerializerNamespaces serializerNamespaces, out Exception error )
		{
			dataManagerDTO = null;
			serializer = null;
			serializerNamespaces = null;
			error = null;
			try {
				dataManagerDTO = prepareData();
				if( dataManagerDTO == null ) {
					error = new InvalidOperationException( "The project data is not available." );
					return false;
				}
				serializer = new XmlSerializer( typeof( DataManagerDTO ) );

				// to remove unnecessary namespaces in XML (xmlns:xsd and xmlns:xsi)
				serializerNamespaces = new XmlSerializerNamespaces();
				serializerNamespaces.Add( "", "" );
			}
			catch( Exception ex ) {
				error = ex;
				return false;
			}
			return true;
		}

		private static bool WriteTempFile( string szTempPath, DataManagerDTO dataManagerDTO, XmlSerializer serializer,
			XmlSerializerNamespaces serializerNamespaces, Action<LoadingStep> reportProgress,
			out byte[] expectedHashArray, out Exception error, out bool bTempFileCreated )
		{
			expectedHashArray = null;
			error = null;
			bTempFileCreated = false;
			try {
				using( SHA256 sha256 = SHA256.Create() )
				using( FileStream fileStream = new FileStream(
					szTempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None ) ) {
					bTempFileCreated = true;
					using( CryptoStream cryptoStream = new CryptoStream(
						fileStream, sha256, CryptoStreamMode.Write, true ) ) {
						serializer.Serialize( cryptoStream, dataManagerDTO, serializerNamespaces );
						Report( reportProgress, LoadingStep.SyncProjectTemp );
						cryptoStream.FlushFinalBlock();
						fileStream.Flush( true );
						expectedHashArray = (byte[])sha256.Hash.Clone();
					}
				}
			}
			catch( ProgressReportException ) {
				throw;
			}
			catch( Exception ex ) {
				error = ex;
				return false;
			}
			return true;
		}

		private static bool IsXmlValid( string szFilePath, out Exception error )
		{
			error = null;
			try {
				XmlReaderSettings settings = new XmlReaderSettings()
				{
					DtdProcessing = DtdProcessing.Prohibit,
					XmlResolver = null
				};
				char[] valueBufferArray = new char[ 4096 ];
				using( FileStream fileStream = new FileStream(
					szFilePath, FileMode.Open, FileAccess.Read, FileShare.Read ) )
				using( XmlReader xmlReader = XmlReader.Create( fileStream, settings ) ) {
					while( xmlReader.Read() ) {
						if( xmlReader.CanReadValueChunk
							&& ( xmlReader.NodeType == XmlNodeType.Text || xmlReader.NodeType == XmlNodeType.CDATA
								|| xmlReader.NodeType == XmlNodeType.Whitespace
								|| xmlReader.NodeType == XmlNodeType.SignificantWhitespace ) ) {
							while( xmlReader.ReadValueChunk( valueBufferArray, 0, valueBufferArray.Length ) > 0 ) {
							}
						}
					}
				}
			}
			catch( Exception ex ) {
				error = ex;
				return false;
			}
			return true;
		}

		private static bool IsHashValid( string szFilePath, byte[] expectedHashArray, out Exception error )
		{
			error = null;
			byte[] actualHashArray;
			try {
				using( SHA256 sha256 = SHA256.Create() )
				using( FileStream fileStream = new FileStream(
					szFilePath, FileMode.Open, FileAccess.Read, FileShare.Read ) ) {
					actualHashArray = sha256.ComputeHash( fileStream );
				}
			}
			catch( Exception ex ) {
				error = ex;
				return false;
			}
			return IsHashEqual( expectedHashArray, actualHashArray );
		}

		private static bool UpdateProjectFile( string szTempPath, string szTargetPath, out string szBackupPath,
			out Exception error )
		{
			szBackupPath = null;
			error = null;
			try {
				if( File.Exists( szTargetPath ) ) {
					string szNewBackupPath = CreateSiblingPath( szTargetPath, BACKUP_FILE_EXTENSION );
					szBackupPath = szNewBackupPath;
					File.Replace( szTempPath, szTargetPath, szNewBackupPath );
				}
				else {
					File.Move( szTempPath, szTargetPath );
				}
			}
			catch( Exception ex ) {
				error = ex;
				return false;
			}
			return true;
		}

		private static bool CleanupFile( string szFilePath )
		{
			try {
				File.Delete( szFilePath );
				return true;
			}
			catch( Exception ) {
				// just keep the file if it cannot be deleted
				return false;
			}
		}

		private static string CreateSiblingPath( string szTargetPath, string szExtension )
		{
			string szFullPath = Path.GetFullPath( szTargetPath );
			string szDirectory = Path.GetDirectoryName( szFullPath );
			string szFileName = Path.GetFileName( szFullPath ) + "." + Guid.NewGuid().ToString( "N" ) + szExtension;
			if( szFileName.Length > MAX_FILE_NAME_LENGTH ) {
				throw new PathTooLongException( "The generated file name exceeds the supported component length." );
			}
			return Path.Combine( szDirectory, szFileName );
		}

		private static bool IsHashEqual( byte[] leftArray, byte[] rightArray )
		{
			if( leftArray == null || rightArray == null || leftArray.Length != rightArray.Length ) {
				return false;
			}
			int nDifference = 0;
			for( int i = 0; i < leftArray.Length; i++ ) {
				nDifference |= leftArray[ i ] ^ rightArray[ i ];
			}
			return nDifference == 0;
		}

		private static void Report( Action<LoadingStep> reportProgress, LoadingStep step )
		{
			try {
				reportProgress?.Invoke( step );
			}
			catch( Exception ex ) {
				throw new ProgressReportException( ex );
			}
		}

		// Marks an exception thrown by the progress callback, so it is not taken as a failure of a save stage.
		private sealed class ProgressReportException : Exception
		{
			public ProgressReportException( Exception innerException )
				: base( innerException.Message, innerException )
			{
			}
		}

		private const string TEMP_FILE_EXTENSION = ".tmp";
		private const string BACKUP_FILE_EXTENSION = ".bak";
		private const int MAX_FILE_NAME_LENGTH = 255;
	}
}
