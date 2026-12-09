using System;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace EditorActionCheck
{
	// Runs inside the application domain of MyCAM\bin\<Configuration>: starts the main window the way Program.Main does
	// and runs the cases once it is shown.
	internal sealed class CheckRunner : MarshalByRefObject
	{
		/// <summary>
		/// Run all cases on a new UI thread.
		/// </summary>
		/// <param name="isVisible">Show the windows on the user's desktop instead of a hidden one.</param>
		/// <returns>0 when all cases pass, 1 when a case fails, 2 when the check cannot run.</returns>
		public int Run( bool isVisible )
		{
			int nResult = RESULT_CANNOT_RUN;

			// a new thread owns no window yet, so it can be moved to the hidden desktop
			Thread thread = new Thread( () =>
			{
				// an error escaping the thread would end the process without a readable message
				try {
					nResult = RunOnDesktop( isVisible );
				}
				catch( Exception exception ) {
					Console.Error.WriteLine( exception.ToString() );
				}
			} );
			thread.SetApartmentState( ApartmentState.STA );
			thread.Start();
			thread.Join();
			return nResult;
		}

		private static int RunOnDesktop( bool isVisible )
		{
			if( isVisible ) {
				return RunMainWindow();
			}
			HiddenDesktop desktop = HiddenDesktop.Create( out string szError );
			if( desktop == null ) {
				Console.Error.WriteLine( szError );
				return RESULT_CANNOT_RUN;
			}
			using( desktop ) {
				return RunMainWindow();
			}
		}

		private static int RunMainWindow()
		{
			// same start-up as Program.Main
			Application.EnableVisualStyles();
			Application.SetCompatibleTextRenderingDefault( false );
			MyCAM.App.MyApp.Initialize();

			// the cases expect the texts of the acceptance language, whatever language the settings saved; it is set
			// in this process only, after the start-up read the saved one and before any screen reads a text, and the
			// fonts follow it as at the start-up
			PropertyInfo languageProperty = GetUILanguageProperty();
			object savedLanguage = languageProperty.GetValue( null );
			languageProperty.SetValue( null, TEST_LANGUAGE );
			string szLanguage = (string)languageProperty.GetValue( null );

			// the language is not among the supported ones
			if( szLanguage != TEST_LANGUAGE ) {
				Console.Error.WriteLine( "The UI language cannot be set to " + TEST_LANGUAGE + "." );
				return RESULT_CANNOT_RUN;
			}
			CommonUI.Theme.ThemeFonts.Initialize( TEST_LANGUAGE );

			int nResult = RESULT_CANNOT_RUN;
			MyCAM.StartupForm mainForm = new MyCAM.StartupForm();
			mainForm.Shown += ( sender, e ) => mainForm.BeginInvoke( new Action( () =>
			{
				nResult = RunCases( new MainWindowDriver( mainForm ) );
				languageProperty.SetValue( null, savedLanguage );

				// closing the main window asks whether to save the changed project, which nobody answers here
				Console.Out.Flush();
				Environment.Exit( nResult );
			} ) );
			Application.Run( mainForm );
			return nResult;
		}

		private static int RunCases( MainWindowDriver driver )
		{
			CaseList caseList = new CaseList();
			TestSession session = new TestSession( driver );
			ArchitectureCases.Add( caseList );
			SelectionRuleCases.Add( caseList );
			PathOrderListCases.Add( caseList );
			EntryEnableCases.AddBeforeData( caseList, session );
			FeasibilityCases.Add( caseList, session );
			ActionFlowCases.Add( caseList, session );
			SelectionStateCases.Add( caseList, session );
			SelectionRuleCases.AddMainTree( caseList, session );
			EntryEnableCases.Add( caseList, session );
			HandshakeCases.Add( caseList, session );
			PathListCases.Add( caseList, session );
			PathTargetCases.Add( caseList, session );
			PointEditCases.Add( caseList, session );
			FeaturePickCases.Add( caseList, session );
			DirectActionCases.Add( caseList, session );
			PathOrderActionCases.Add( caseList, session );
			LanguageCases.Add( caseList, session );
			return caseList.RunAll();
		}

		/// <summary>
		/// The UI language of the language manager, whose assembly this tool does not reference.
		/// </summary>
		internal static PropertyInfo GetUILanguageProperty()
		{
			Type managerType = Type.GetType( LANGUAGE_MANAGER_TYPE_NAME, true );
			return managerType.GetProperty( "CurrentUILanguage", BindingFlags.Public | BindingFlags.Static );
		}

		private const int RESULT_CANNOT_RUN = 2;

		// the acceptance language whose texts the cases compare with
		private const string TEST_LANGUAGE = "zh-TW";
		private const string LANGUAGE_MANAGER_TYPE_NAME = "LanguageManager.LanguageManager, LanguageManager";
	}
}
