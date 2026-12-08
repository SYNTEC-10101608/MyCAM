using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

// General Information about an assembly is controlled through the following
// set of attributes. Change these attribute values to modify the information
// associated with an assembly.
[assembly: AssemblyTitle( "MyCAM" )]
[assembly: AssemblyDescription( "" )]
[assembly: AssemblyConfiguration( "" )]
[assembly: AssemblyCompany( "" )]
[assembly: AssemblyProduct( "MyCAM" )]
[assembly: AssemblyCopyright( "Copyright ©  2024" )]
[assembly: AssemblyTrademark( "" )]
[assembly: AssemblyCulture( "" )]

// Setting ComVisible to false makes the types in this assembly not visible
// to COM components.  If you need to access a type in this assembly from
// COM, set the ComVisible attribute to true on that type.
[assembly: ComVisible( false )]

// the test tools drive the editor and data layers directly, so a renamed member breaks their build instead of a run
[assembly: InternalsVisibleTo( "EditorActionCheck" )]
[assembly: InternalsVisibleTo( "ContourCompensationCheck" )]
[assembly: InternalsVisibleTo( "SaveProjectFileCheck" )]

// The following GUID is for the ID of the typelib if this project is exposed to COM
[assembly: Guid( "4cb64d75-a76d-4b75-8d20-6668700c4208" )]

// Version information for an assembly consists of the following four values:
//
//      Major Version
//      Minor Version
//      Build Number
//      Revision
//
[assembly: AssemblyVersion( "0.50.0.0" )]
[assembly: AssemblyFileVersion( "0.50.0.0" )]
