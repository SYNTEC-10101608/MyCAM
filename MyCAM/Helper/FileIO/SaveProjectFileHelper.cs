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
			VerifyProjectHashFailed
		}

		internal static SaveResult Save( string targetPath, DataManagerDTO dataManagerDTO, XmlSerializer serializer,
			XmlSerializerNamespaces serializerNamespaces, Action<LoadingStep> reportProgress, out Exception error, out string backupPath,
			out string retainedTempPath, out bool tempCleanupFailed )
		{
			error = null;
			backupPath = null;
			retainedTempPath = null;
			tempCleanupFailed = false;
			if( dataManagerDTO == null || serializer == null || serializerNamespaces == null ) {
				throw new ArgumentNullException();
			}

			string tempPath;
			try {
				tempPath = CreateSiblingPath( targetPath, TEMP_FILE_EXTENSION );
			}
			catch( PathTooLongException ex ) {
				error = ex;
				return SaveResult.PathLengthExceeded;
			}

			string szBackupPath = null;
			bool bTempFileCreated = false;
			try {
				reportProgress?.Invoke( LoadingStep.WriteProjectTemp );
				byte[] expectedHash;
				if( !WriteTempFile( tempPath, dataManagerDTO, serializer, serializerNamespaces, reportProgress,
					out expectedHash, out error, out bTempFileCreated ) ) {
					if( error is PathTooLongException ) {
						return SaveResult.PathLengthExceeded;
					}
					return SaveResult.WriteTempFileFailed;
				}

				reportProgress?.Invoke( LoadingStep.VerifyProjectTempXml );
				if( !ValidateXml( tempPath, out error ) ) {
					return SaveResult.VerifyTempXmlFailed;
				}

				reportProgress?.Invoke( LoadingStep.VerifyProjectTempHash );
				if( !ValidateHash( tempPath, expectedHash, out error ) ) {
					return SaveResult.VerifyTempHashFailed;
				}

				reportProgress?.Invoke( LoadingStep.ReplaceProjectFile );

				// Preserve the files if an update fails after partially changing them.
				bTempFileCreated = false;
				if( !UpdateProjectFile( tempPath, targetPath, out szBackupPath, out error ) ) {
					backupPath = szBackupPath;
					retainedTempPath = tempPath;
					if( error is PathTooLongException ) {
						return SaveResult.PathLengthExceeded;
					}
					return SaveResult.UpdateProjectFileFailed;
				}
				backupPath = szBackupPath;

				reportProgress?.Invoke( LoadingStep.VerifyProjectFileXml );
				if( !ValidateXml( targetPath, out error ) ) {
					return SaveResult.VerifyProjectXmlFailed;
				}

				reportProgress?.Invoke( LoadingStep.VerifyProjectFileHash );
				if( !ValidateHash( targetPath, expectedHash, out error ) ) {
					return SaveResult.VerifyProjectHashFailed;
				}

				reportProgress?.Invoke( LoadingStep.CleanupProjectBackup );
				if( szBackupPath == null || CleanupFile( szBackupPath ) ) {
					backupPath = null;
				}
				return SaveResult.Success;
			}
			finally {
				if( bTempFileCreated && !CleanupFile( tempPath ) ) {
					retainedTempPath = tempPath;
					tempCleanupFailed = true;
				}
			}
		}

		private static bool WriteTempFile( string tempPath, DataManagerDTO dataManagerDTO, XmlSerializer serializer,
			XmlSerializerNamespaces serializerNamespaces, Action<LoadingStep> reportProgress,
			out byte[] expectedHash, out Exception error, out bool bTempFileCreated )
		{
			expectedHash = null;
			error = null;
			bTempFileCreated = false;
			bool bReportingProgress = false;
			try {
				using( SHA256 sha256 = SHA256.Create() )
				using( FileStream fileStream = new FileStream(
					tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None ) ) {
					bTempFileCreated = true;
					using( CryptoStream cryptoStream = new CryptoStream( fileStream, sha256, CryptoStreamMode.Write, true ) ) {
						serializer.Serialize( cryptoStream, dataManagerDTO, serializerNamespaces );
						bReportingProgress = true;
						reportProgress?.Invoke( LoadingStep.SyncProjectTemp );
						bReportingProgress = false;
						cryptoStream.FlushFinalBlock();
						fileStream.Flush( true );
						expectedHash = (byte[])sha256.Hash.Clone();
					}
				}
			}
			catch( Exception ex ) {
				if( bReportingProgress ) {
					throw;
				}
				error = ex;
				return false;
			}
			return true;
		}

		private static bool ValidateXml( string filePath, out Exception error )
		{
			error = null;
			try {
				XmlReaderSettings settings = new XmlReaderSettings()
				{
					DtdProcessing = DtdProcessing.Prohibit,
					XmlResolver = null
				};
				char[] valueBuffer = new char[ 4096 ];
				using( FileStream fileStream = new FileStream( filePath, FileMode.Open, FileAccess.Read, FileShare.Read ) )
				using( XmlReader xmlReader = XmlReader.Create( fileStream, settings ) ) {
					while( xmlReader.Read() ) {
						if( xmlReader.CanReadValueChunk
							&& ( xmlReader.NodeType == XmlNodeType.Text || xmlReader.NodeType == XmlNodeType.CDATA
								|| xmlReader.NodeType == XmlNodeType.Whitespace
								|| xmlReader.NodeType == XmlNodeType.SignificantWhitespace ) ) {
							while( xmlReader.ReadValueChunk( valueBuffer, 0, valueBuffer.Length ) > 0 ) {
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

		private static bool ValidateHash( string filePath, byte[] expectedHash, out Exception error )
		{
			error = null;
			byte[] actualHash;
			try {
				using( SHA256 sha256 = SHA256.Create() )
				using( FileStream fileStream = new FileStream( filePath, FileMode.Open, FileAccess.Read, FileShare.Read ) ) {
					actualHash = sha256.ComputeHash( fileStream );
				}
			}
			catch( Exception ex ) {
				error = ex;
				return false;
			}
			return HashesEqual( expectedHash, actualHash );
		}

		private static bool UpdateProjectFile( string tempPath, string targetPath, out string backupPath,
			out Exception error )
		{
			backupPath = null;
			error = null;
			try {
				if( File.Exists( targetPath ) ) {
					string szBackupPath = CreateSiblingPath( targetPath, BACKUP_FILE_EXTENSION );
					backupPath = szBackupPath;
					File.Replace( tempPath, targetPath, szBackupPath );
				}
				else {
					File.Move( tempPath, targetPath );
				}
			}
			catch( Exception ex ) {
				error = ex;
				return false;
			}
			return true;
		}

		private static bool CleanupFile( string filePath )
		{
			try {
				File.Delete( filePath );
				return true;
			}
			catch( Exception ex ) {
				// just keep temp file if cannot delete it
				return false;
			}
		}

		private static string CreateSiblingPath( string targetPath, string szExtension )
		{
			string szFullPath = Path.GetFullPath( targetPath );
			string szDirectory = Path.GetDirectoryName( szFullPath );
			string szFileName = Path.GetFileName( szFullPath ) + "." + Guid.NewGuid().ToString( "N" ) + szExtension;
			if( szFileName.Length > MAX_FILE_NAME_LENGTH ) {
				throw new PathTooLongException( "The generated file name exceeds the supported component length." );
			}
			return Path.Combine( szDirectory, szFileName );
		}

		private static bool HashesEqual( byte[] left, byte[] right )
		{
			if( left == null || right == null || left.Length != right.Length ) {
				return false;
			}
			int difference = 0;
			for( int i = 0; i < left.Length; i++ ) {
				difference |= left[ i ] ^ right[ i ];
			}
			return difference == 0;
		}

		const string TEMP_FILE_EXTENSION = ".tmp";
		const string BACKUP_FILE_EXTENSION = ".bak";
		const int MAX_FILE_NAME_LENGTH = 255;
	}
}
