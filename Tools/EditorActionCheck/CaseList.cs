using System;
using System.Collections.Generic;
using System.Reflection;

namespace EditorActionCheck
{
	// Named cases run in order; a failing case is reported and the next one still runs.
	internal sealed class CaseList
	{
		/// <summary>
		/// Fail the running case when the condition does not hold.
		/// </summary>
		public static void Check( bool isHolding, string szMessage )
		{
			if( isHolding == false ) {
				throw new CheckFailedException( szMessage );
			}
		}

		/// <summary>
		/// Add a case; later cases may depend on the state earlier ones leave.
		/// </summary>
		public void Add( string szName, Action runCase )
		{
			m_CaseList.Add( new KeyValuePair<string, Action>( szName, runCase ) );
		}

		/// <summary>
		/// Run all cases and print one line per case.
		/// </summary>
		/// <returns>0 when all pass, otherwise 1.</returns>
		public int RunAll()
		{
			int nFailCount = 0;
			foreach( KeyValuePair<string, Action> namedCase in m_CaseList ) {
				// on the error stream, so a case that hangs can be found without cluttering the results
				Console.Error.WriteLine( "RUN   " + namedCase.Key );
				try {
					namedCase.Value();
					Console.WriteLine( "PASS  " + namedCase.Key );
				}
				catch( Exception exception ) {
					nFailCount++;
					Console.WriteLine( "FAIL  " + namedCase.Key );
					PrintException( exception );
				}
			}
			Console.WriteLine( "{0} cases, {1} failed", m_CaseList.Count, nFailCount );
			return nFailCount == 0 ? 0 : 1;
		}

		private static void PrintException( Exception exception )
		{
			for( Exception error = exception; error != null; error = error.InnerException ) {
				// reflection wraps the real error
				if( error is TargetInvocationException ) {
					continue;
				}
				Console.WriteLine( "      " + error.Message );

				// an unmet expectation needs no stack
				if( error is CheckFailedException ) {
					continue;
				}
				Console.WriteLine( "      " + error.GetType().FullName );
				Console.WriteLine( error.StackTrace );
			}
		}

		private readonly List<KeyValuePair<string, Action>> m_CaseList = new List<KeyValuePair<string, Action>>();

		private sealed class CheckFailedException : Exception
		{
			public CheckFailedException( string szMessage )
				: base( szMessage )
			{
			}
		}
	}
}
