using System;
using System.Linq;
using System.Reflection;

namespace EditorActionCheck
{
	// Access to private and protected members; internal ones are used directly (MyCAM grants InternalsVisibleTo).
	internal static class Reflect
	{
		/// <summary>
		/// Read an instance field declared on the object's type or one of its base types.
		/// </summary>
		public static T GetField<T>( object target, string szName )
		{
			return (T)FindField( target.GetType(), szName ).GetValue( target );
		}

		/// <summary>
		/// Write an instance field declared on the object's type or one of its base types.
		/// </summary>
		public static void SetField( object target, string szName, object value )
		{
			FindField( target.GetType(), szName ).SetValue( target, value );
		}

		/// <summary>
		/// Invoke an instance method declared on the object's type or one of its base types.
		/// </summary>
		public static T Invoke<T>( object target, string szName, params object[] argArray )
		{
			return (T)FindMethod( target.GetType(), szName, argArray ).Invoke( target, argArray );
		}

		/// <summary>
		/// Invoke an instance method that returns nothing.
		/// </summary>
		public static void Invoke( object target, string szName, params object[] argArray )
		{
			FindMethod( target.GetType(), szName, argArray ).Invoke( target, argArray );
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

		private static MethodInfo FindMethod( Type type, string szName, object[] argArray )
		{
			for( Type current = type; current != null; current = current.BaseType ) {
				MethodInfo method = current.GetMethods( INSTANCE | BindingFlags.DeclaredOnly )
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
	}
}
