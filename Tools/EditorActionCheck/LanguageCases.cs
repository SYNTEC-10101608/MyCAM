using System.IO;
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

		// the files are put in the custom directory the language manager reads and removed afterwards
		private static void CheckCustomFileName( TestSession session )
		{
			MainWindowDriver driver = session.Driver;
			object languageManager = Reflect.GetField<object>( CreateWireComponent( driver ), "m_LanguageManager" );
			string szLanguage = (string)languageManager.GetType().GetProperty( "CurrentUILanguage" ).GetValue( null );
			string szCustomDir = (string)languageManager.GetType()
				.GetField( "CUSTOM_XML_DIR", BindingFlags.Static | BindingFlags.NonPublic ).GetValue( null );
			string szOldFilePath = Path.Combine( szCustomDir, "SelectWireAction_" + szLanguage + ".xml" );
			string szNewFilePath = Path.Combine( szCustomDir, "SelectWireComponent_" + szLanguage + ".xml" );
			CaseList.Check( File.Exists( szOldFilePath ) == false && File.Exists( szNewFilePath ) == false,
				"a customized file is already there, left as it is" );
			bool isDirCreated = Directory.Exists( szCustomDir ) == false;
			Directory.CreateDirectory( szCustomDir );
			try {
				WriteCustomFile( szOldFilePath, OLD_NAME_TEXT );
				CaseList.Check( ReadNoPathSelected( driver ) != OLD_NAME_TEXT, "the old file name is still read" );
				WriteCustomFile( szNewFilePath, NEW_NAME_TEXT );
				string szRead = ReadNoPathSelected( driver );
				CaseList.Check( szRead == NEW_NAME_TEXT, "the new file name is not read, the string is " + szRead );
			}
			finally {
				File.Delete( szOldFilePath );
				File.Delete( szNewFilePath );
				if( isDirCreated ) {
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

		private static string ReadNoPathSelected( MainWindowDriver driver )
		{
			object languageManager = Reflect.GetField<object>( CreateWireComponent( driver ), "m_LanguageManager" );
			return Reflect.Invoke<string>( languageManager, "GetString", "NoPathSelected" );
		}

		private static void WriteCustomFile( string szFilePath, string szText )
		{
			string szContent = "<?xml version=\"1.0\" encoding=\"utf-8\"?>\r\n<ResMap>\r\n"
				+ "\t<Message ID=\"NoPathSelected\" Content=\"" + szText + "\" />\r\n</ResMap>\r\n";
			File.WriteAllText( szFilePath, szContent, new UTF8Encoding( true ) );
		}

		private const string OLD_NAME_TEXT = "EditorActionCheck custom text under the old file name";
		private const string NEW_NAME_TEXT = "EditorActionCheck custom text under the new file name";
	}
}
