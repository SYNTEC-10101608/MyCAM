using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

namespace EditorActionCheck
{
	// Lists the members a type's own method bodies refer to, by reading their IL.
	internal static class ILReferenceScanner
	{
		/// <summary>
		/// Members referred to by the constructors and methods declared on the type, including its nested types
		/// (lambdas and iterators are compiled into nested types).
		/// </summary>
		public static List<MemberInfo> GetReferencedMembers( Type type )
		{
			List<MemberInfo> memberList = new List<MemberInfo>();
			foreach( Type scannedType in GetTypeAndNested( type ) ) {
				foreach( MethodBase method in GetDeclaredMethods( scannedType ) ) {
					AddReferences( method, memberList );
				}
			}
			return memberList;
		}

		private static IEnumerable<Type> GetTypeAndNested( Type type )
		{
			yield return type;
			foreach( Type nested in type.GetNestedTypes( DECLARED ) ) {
				foreach( Type inner in GetTypeAndNested( nested ) ) {
					yield return inner;
				}
			}
		}

		private static IEnumerable<MethodBase> GetDeclaredMethods( Type type )
		{
			foreach( ConstructorInfo constructor in type.GetConstructors( DECLARED ) ) {
				yield return constructor;
			}
			foreach( MethodInfo method in type.GetMethods( DECLARED ) ) {
				yield return method;
			}
		}

		private static void AddReferences( MethodBase method, List<MemberInfo> memberList )
		{
			MethodBody body = method.GetMethodBody();

			// abstract and extern methods have no body
			if( body == null ) {
				return;
			}
			byte[] ilArray = body.GetILAsByteArray();
			Type[] typeArgArray = method.DeclaringType.IsGenericType
				? method.DeclaringType.GetGenericArguments() : null;
			Type[] methodArgArray = method.IsGenericMethod ? method.GetGenericArguments() : null;
			int nOffset = 0;
			while( nOffset < ilArray.Length ) {
				OpCode opCode = ReadOpCode( ilArray, ref nOffset );
				if( opCode.OperandType == OperandType.InlineMethod || opCode.OperandType == OperandType.InlineField
					|| opCode.OperandType == OperandType.InlineTok || opCode.OperandType == OperandType.InlineType ) {
					int nToken = BitConverter.ToInt32( ilArray, nOffset );
					MemberInfo member = method.Module.ResolveMember( nToken, typeArgArray, methodArgArray );
					memberList.Add( member );
				}
				nOffset += GetOperandSize( opCode, ilArray, nOffset );
			}
		}

		private static OpCode ReadOpCode( byte[] ilArray, ref int nOffset )
		{
			byte firstByte = ilArray[ nOffset++ ];
			if( firstByte != TWO_BYTE_PREFIX ) {
				return m_OneByteOpCodeArray[ firstByte ];
			}
			return m_TwoByteOpCodeArray[ ilArray[ nOffset++ ] ];
		}

		private static int GetOperandSize( OpCode opCode, byte[] ilArray, int nOffset )
		{
			switch( opCode.OperandType ) {
				case OperandType.InlineNone:
					return 0;
				case OperandType.ShortInlineBrTarget:
				case OperandType.ShortInlineI:
				case OperandType.ShortInlineVar:
					return 1;
				case OperandType.InlineVar:
					return 2;
				case OperandType.InlineI8:
				case OperandType.InlineR:
					return 8;
				case OperandType.InlineSwitch:
					// a count followed by that many 4-byte targets
					return 4 + 4 * BitConverter.ToInt32( ilArray, nOffset );
				case OperandType.InlineBrTarget:
				case OperandType.InlineField:
				case OperandType.InlineI:
				case OperandType.InlineMethod:
				case OperandType.InlineSig:
				case OperandType.InlineString:
				case OperandType.InlineTok:
				case OperandType.InlineType:
				case OperandType.ShortInlineR:
					return 4;
				default:
					throw new NotSupportedException( "Unknown IL operand type " + opCode.OperandType );
			}
		}

		private static OpCode[] BuildOpCodeTable( bool isTwoByte )
		{
			OpCode[] table = new OpCode[ 256 ];
			foreach( FieldInfo field in typeof( OpCodes ).GetFields( BindingFlags.Public | BindingFlags.Static ) ) {
				OpCode opCode = (OpCode)field.GetValue( null );
				ushort nValue = (ushort)opCode.Value;
				bool isOpCodeTwoByte = opCode.Size == 2;
				if( isOpCodeTwoByte == isTwoByte ) {
					table[ nValue & 0xFF ] = opCode;
				}
			}
			return table;
		}

		private const BindingFlags DECLARED = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public
			| BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

		private const byte TWO_BYTE_PREFIX = 0xFE;

		private static readonly OpCode[] m_OneByteOpCodeArray = BuildOpCodeTable( false );
		private static readonly OpCode[] m_TwoByteOpCodeArray = BuildOpCodeTable( true );
	}
}
