using System;
using System.Linq;
using System.Reflection;

namespace EditorActionCheck
{
	// Access to MyCAM's internal types and private members; the editor layer is internal to MyCAM.exe.
	internal static class Reflect
	{
		/// <summary>
		/// Get a type of MyCAM.exe by its full name.
		/// </summary>
		public static Type MyCAMType( string szFullName )
		{
			return typeof( MyCAM.StartupForm ).Assembly.GetType( szFullName, true );
		}

		/// <summary>
		/// Read an instance field declared on the object's type or one of its base types.
		/// </summary>
		public static object GetField( object target, string szName )
		{
			return FindField( target.GetType(), szName ).GetValue( target );
		}

		/// <summary>
		/// Read a public or non-public instance property.
		/// </summary>
		public static object GetProperty( object target, string szName )
		{
			PropertyInfo property = target.GetType().GetProperty( szName, INSTANCE );
			if( property == null ) {
				throw new MissingMemberException( target.GetType().FullName, szName );
			}
			return property.GetValue( target );
		}

		/// <summary>
		/// Invoke an instance method declared on the object's type or one of its base types.
		/// </summary>
		public static object Invoke( object target, string szName, params object[] argArray )
		{
			return FindMethod( target.GetType(), szName, INSTANCE, argArray ).Invoke( target, argArray );
		}

		/// <summary>
		/// Invoke a static method of the type.
		/// </summary>
		public static object InvokeStatic( Type type, string szName, params object[] argArray )
		{
			return FindMethod( type, szName, STATIC, argArray ).Invoke( null, argArray );
		}

		/// <summary>
		/// Create an object with a public or non-public constructor.
		/// </summary>
		public static object Create( Type type, params object[] argArray )
		{
			return Activator.CreateInstance( type, INSTANCE, null, argArray, null );
		}

		private static FieldInfo FindField( Type type, string szName )
		{
			for( Type current = type; current != null; current = current.BaseType ) {
				FieldInfo field = current.GetField( szName, INSTANCE | BindingFlags.DeclaredOnly );
				if( field != null ) {
					return field;
				}
			}
			throw new MissingFieldException( type.FullName, szName );
		}

		private static MethodInfo FindMethod( Type type, string szName, BindingFlags flags, object[] argArray )
		{
			for( Type current = type; current != null; current = current.BaseType ) {
				MethodInfo method = current.GetMethods( flags | BindingFlags.DeclaredOnly )
					.FirstOrDefault( candidate => candidate.Name == szName && IsMatch( candidate, argArray ) );
				if( method != null ) {
					return method;
				}
			}
			throw new MissingMethodException( type.FullName, szName );
		}

		private static bool IsMatch( MethodInfo method, object[] argArray )
		{
			ParameterInfo[] parameterArray = method.GetParameters();
			if( parameterArray.Length != argArray.Length ) {
				return false;
			}
			for( int i = 0; i < parameterArray.Length; i++ ) {
				Type parameterType = parameterArray[ i ].ParameterType;

				// null fits any reference type
				if( argArray[ i ] == null ) {
					if( parameterType.IsValueType ) {
						return false;
					}
					continue;
				}
				if( parameterType.IsInstanceOfType( argArray[ i ] ) == false ) {
					return false;
				}
			}
			return true;
		}

		private const BindingFlags INSTANCE = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
		private const BindingFlags STATIC = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
	}
}
