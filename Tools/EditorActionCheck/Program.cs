using System;
using System.IO;

namespace EditorActionCheck
{
	// Entry point. The checks run in a separate application domain whose application folder is MyCAM\bin\<Configuration>,
	// so MyCAM finds its Custom folder, settings and assemblies as if it were started there.
	// This method must not touch MyCAM types: they are only resolvable inside that domain.
	//
	// Usage: EditorActionCheck.exe [-Configuration Debug|Release] [-Visible]
	internal static class Program
	{
		[STAThread]
		private static int Main( string[] args )
		{
			string szConfiguration = DEFAULT_CONFIGURATION;
			bool isVisible = false;
			for( int i = 0; i < args.Length; i++ ) {
				if( string.Equals( args[ i ], "-Visible", StringComparison.OrdinalIgnoreCase ) ) {
					isVisible = true;
				}
				else if( string.Equals( args[ i ], "-Configuration", StringComparison.OrdinalIgnoreCase )
					&& i + 1 < args.Length ) {
					szConfiguration = args[ ++i ];
				}
				else {
					Console.Error.WriteLine( "usage: EditorActionCheck.exe [-Configuration Debug|Release] [-Visible]" );
					return 2;
				}
			}

			// the tool is built to Tools\EditorActionCheck\bin\<Configuration>
			string szRoot = Path.GetFullPath( Path.Combine( AppDomain.CurrentDomain.BaseDirectory, @"..\..\..\.." ) );
			string szBinDir = Path.Combine( szRoot, "MyCAM", "bin", szConfiguration );
			if( File.Exists( Path.Combine( szBinDir, "MyCAM.exe" ) ) == false ) {
				Console.Error.WriteLine( "MyCAM.exe not found in " + szBinDir + ", build MyCAM first." );
				return 2;
			}
			AddNativeSearchPath( szRoot, szBinDir );

			AppDomainSetup setup = new AppDomainSetup
			{
				ApplicationBase = szBinDir,
				ConfigurationFile = Path.Combine( szBinDir, "MyCAM.exe.config" )
			};
			AppDomain domain = AppDomain.CreateDomain( "EditorActionCheck", null, setup );
			CheckRunner runner = (CheckRunner)domain.CreateInstanceFromAndUnwrap(
				typeof( CheckRunner ).Assembly.Location, typeof( CheckRunner ).FullName );
			int nResult = runner.Run( isVisible );

			// background threads started by the program (e.g. CNC connection) must not keep the process alive
			Environment.Exit( nResult );
			return nResult;
		}

		// OCCT and the C++ tools are native DLLs found through PATH, as the program's installer arranges
		private static void AddNativeSearchPath( string szRoot, string szBinDir )
		{
			string szReference = Path.Combine( szRoot, "reference" );
			string[] dirArray = {
				szBinDir,
				szReference,
				Path.Combine( szReference, "OCC7.6.0-vc14-64CompilationResults" ),
				Path.Combine( szReference, "OCCT_3rdparty" ),

				// FCLTool.dll, loaded by the simulation editor the main window creates
				Path.Combine( szReference, "libccd", "bin" )
			};
			string szPath = string.Join( ";", dirArray ) + ";" + Environment.GetEnvironmentVariable( "PATH" );
			Environment.SetEnvironmentVariable( "PATH", szPath );
		}

#if DEBUG
		private const string DEFAULT_CONFIGURATION = "Debug";
#else
		private const string DEFAULT_CONFIGURATION = "Release";
#endif
	}
}
