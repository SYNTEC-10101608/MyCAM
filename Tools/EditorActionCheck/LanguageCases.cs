using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using MyCAM.Editor;

namespace EditorActionCheck
{
	// TEST-17: a customized language file overrides the product strings only under the class's file name; the
	// renamed selection components no longer read their old file names (Action instead of Component).
	internal static class LanguageCases
	{
		public static void Add( CaseList caseList, TestSession session )
		{
			caseList.Add( "a customized language file is read by the new name, not by the old one",
				() => CheckCustomFileName( session ) );
		}

		// the files are put in the custom directory the language manager reads; another run may share it, so only
		// the files this run created are removed
		private static void CheckCustomFileName( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			object languageManager = Reflect.GetField<object>( CreateWireComponent( driver ), "m_LanguageManager" );
			Type managerType = languageManager.GetType();
			string szLanguage = (string)managerType.GetProperty( "CurrentUILanguage" ).GetValue( null );
			string szCustomDir = GetStaticDirectory( managerType, "CUSTOM_XML_DIR" );
			string szProductDir = GetStaticDirectory( managerType, "XML_DIR" );
			string szProductText = ReadProductNoPathSelected( languageManager, szProductDir, szLanguage );
			CaseList.Check( string.IsNullOrEmpty( szProductText ) == false,
				"the product language file has no NoPathSelected in " + szLanguage );
			string szOldFilePath = Path.Combine( szCustomDir, OLD_FILE_NAME + "_" + szLanguage + ".xml" );
			string szNewFilePath = Path.Combine( szCustomDir, NEW_FILE_NAME + "_" + szLanguage + ".xml" );
			CaseList.Check( File.Exists( szNewFilePath ) == false,
				"a customized file is already there, left as it is: " + szNewFilePath );
			bool isDirCreated = Directory.Exists( szCustomDir ) == false;
			Directory.CreateDirectory( szCustomDir );
			List<string> createdFileList = new List<string>();
			try {
				CreateCustomFile( szOldFilePath, OLD_NAME_TEXT, createdFileList );
				string szOldNameRead = ReadNoPathSelected( driver );
				CaseList.Check( szOldNameRead == szProductText,
					"under the old file name the product string is not read, the string is " + szOldNameRead );
				CreateCustomFile( szNewFilePath, NEW_NAME_TEXT, createdFileList );
				string szNewNameRead = ReadNoPathSelected( driver );
				CaseList.Check( szNewNameRead == NEW_NAME_TEXT,
					"the new file name is not read, the string is " + szNewNameRead );
			}
			finally {
				foreach( string szFilePath in createdFileList ) {
					File.Delete( szFilePath );
				}

				// another run may have put its files in the directory meanwhile
				bool isDirEmpty = Directory.EnumerateFileSystemEntries( szCustomDir ).Any() == false;
				if( isDirCreated && isDirEmpty ) {
					Directory.Delete( szCustomDir );
				}
			}
		}

		// the component reads its language file when created; it is never started, so it takes no input
		private static SelectWireComponent CreateWireComponent( MainWindowDriver driver )
		{
			return new SelectWireComponent( driver.DataManager, driver.Viewer, driver.TreeView, driver.ViewManager,
				null );
		}

		private static string GetStaticDirectory( Type managerType, string szFieldName )
		{
			return (string)managerType.GetField( szFieldName, BindingFlags.Static | BindingFlags.NonPublic )
				.GetValue( null );
		}

		// parsed by the language manager itself, so the expected string is what it reads from the product file
		private static string ReadProductNoPathSelected( object languageManager, string szProductDir,
			string szLanguage )
		{
			string szFilePath = Path.Combine( szProductDir, NEW_FILE_NAME + "_" + szLanguage + ".xml" );
			Dictionary<string, string> resourceMap = new Dictionary<string, string>();
			Reflect.Invoke<bool>( languageManager, "LoadXmlIntoMap", szFilePath, NEW_FILE_NAME, szLanguage,
				resourceMap );
			string szText;
			return resourceMap.TryGetValue( "NoPathSelected", out szText ) ? szText : null;
		}

		private static string ReadNoPathSelected( MainWindowDriver driver )
		{
			object languageManager = Reflect.GetField<object>( CreateWireComponent( driver ), "m_LanguageManager" );
			return Reflect.Invoke<string>( languageManager, "GetString", "NoPathSelected" );
		}

		// CreateNew takes the file only when nobody has it, so a file already there is never overwritten
		private static void CreateCustomFile( string szFilePath, string szText, List<string> createdFileList )
		{
			FileStream stream;
			try {
				stream = new FileStream( szFilePath, FileMode.CreateNew, FileAccess.Write );
			}
			catch( IOException ) when( File.Exists( szFilePath ) ) {
				CaseList.Check( false, "a customized file is already there, left as it is: " + szFilePath );
				return;
			}

			// owned from here on, so it is removed even when writing fails
			createdFileList.Add( szFilePath );
			string szContent = "<?xml version=\"1.0\" encoding=\"utf-8\"?>\r\n<ResMap>\r\n"
				+ "\t<Message ID=\"NoPathSelected\" Content=\"" + szText + "\" />\r\n</ResMap>\r\n";
			using( StreamWriter writer = new StreamWriter( stream, new UTF8Encoding( true ) ) ) {
				writer.Write( szContent );
			}
		}

		private const string OLD_FILE_NAME = "SelectWireAction";
		private const string NEW_FILE_NAME = "SelectWireComponent";
		private const string OLD_NAME_TEXT = "EditorActionCheck custom text under the old file name";
		private const string NEW_NAME_TEXT = "EditorActionCheck custom text under the new file name";
	}
}
