using System;
using HomeLabsOne.Reflection.Attributes;

namespace HomeLabsOne.Unified.Drivers.Motion
{
	public sealed partial class Tmc5160
	{
		public static partial class Register
		{
			#region MicrostepLookupTable
			/// <summary>
			/// The 256 differential bits of the first quarter of the microstep wave.
			/// </summary>
			/// <remarks>
			/// MSLUT[0] contains entries 0..31, least significant bit first, through
			/// MSLUT[7] containing entries 224..255. Each bit adds zero or one to
			/// the base increment selected by MSLUTSEL for that position. The start
			/// currents are configured separately in MSLUTSTART. These registers are
			/// write-only; this object represents values to write, not a hardware readback.
			/// Before reprogramming the table, move MSCNT to zero as recommended by
			/// the datasheet, and configure MSLUTSEL and MSLUTSTART consistently.
			/// </remarks>
			public sealed class MicrostepLookupTable
			{
				public const int RegisterCount = 8;
				public const int EntryCount = 256;

				private readonly uint[] words;

				/// <summary>
				/// Creates a software table from eight register values in address order.
				/// </summary>
				/// <param name="words">The eight register values used to create the table.</param>
				/// <exception cref="ArgumentNullException">Thrown when words is null.</exception>
				/// <exception cref="ArgumentException">Thrown when words does not contain exactly eight register values.</exception>
				public MicrostepLookupTable( params uint[] words )
				{
					if( words == null )
					{
						throw new ArgumentNullException( nameof( words ) );
					}

					if( words.Length != RegisterCount )
					{
						throw new ArgumentException( "Exactly eight register values are required.", nameof( words ) );
					}

					this.words = ( uint[] )words.Clone();
				}

				/// <summary>
				/// Gets the datasheet's reset sine lookup table.
				/// </summary>
				/// <remarks>The MSLUTSEL and MSLUTSTART settings remain separate.</remarks>
				public static MicrostepLookupTable Default => new(
					0xAAAAB554u, 0x4A9554AAu, 0x24492929u, 0x10104222u,
					0xFBFFFFFFu, 0xB5BB777Du, 0x49295556u, 0x00404222u );

				/// <summary>
				/// Returns a copy of the eight register values in ascending register address order.
				/// </summary>
				/// <returns>A copy of the eight register values.</returns>
				public uint[] ToRegisters() => ( uint[] )words.Clone();

				/// <summary>
				/// Returns the value to write to MSLUT[<paramref name="registerIndex"/>].
				/// </summary>
				/// <param name="registerIndex">The zero-based index of the MSLUT register.</param>
				/// <returns>The value to write to the specified MSLUT register.</returns>
				/// <exception cref="ArgumentOutOfRangeException"><paramref name="registerIndex"/> is less than zero or greater than or equal to the register count.</exception>
				public uint ToRegister( int registerIndex )
				{
					if( registerIndex < 0 || registerIndex >= RegisterCount )
					{
						throw new ArgumentOutOfRangeException( nameof( registerIndex ) );
					}

					return words[registerIndex];
				}

				/// <summary>
				/// Gets the differential bit for the transition from entry <c>entryIndex</c> to the next entry.
				/// </summary>
				/// <param name="entryIndex">The index of the entry at the start of the transition.</param>
				/// <returns><see langword="true"/> if the differential bit is set; otherwise, <see langword="false"/>.</returns>
				public bool GetOffsetBit( int entryIndex )
				{
					ValidateEntryIndex( entryIndex );
					return ( words[entryIndex / 32] & ( 1u << ( entryIndex % 32 ) ) ) != 0;
				}

				/// <summary>
				/// Returns a new table with the differential bit at the specified index set to the specified value.
				/// </summary>
				/// <param name="entryIndex">The zero-based index of the differential bit to change.</param>
				/// <param name="value">The value to set the differential bit to.</param>
				/// <returns>A new table with the specified differential bit updated.</returns>
				public MicrostepLookupTable WithOffsetBit( int entryIndex, bool value )
				{
					ValidateEntryIndex( entryIndex );
					uint[] updated = ToRegisters();
					int wordIndex = entryIndex / 32;
					uint mask = 1u << ( entryIndex % 32 );
					updated[wordIndex] = value ? updated[wordIndex] | mask : updated[wordIndex] & ~mask;
					return new MicrostepLookupTable( updated );
				}

				/// <summary>
				/// Calculates the increment for an entry using its MSLUTSEL segment's base increment.
				/// </summary>
				/// <param name="entryIndex">Quarter-wave transition index, from 0 through 255.</param>
				/// <param name="baseIncrement">Segment increment for a zero bit, from -1 through 2.</param>
				public int GetIncrement( int entryIndex, int baseIncrement )
				{
					if( baseIncrement < -1 || baseIncrement > 2 )
					{
						throw new ArgumentOutOfRangeException( nameof( baseIncrement ) );
					}

					return baseIncrement + ( GetOffsetBit( entryIndex ) ? 1 : 0 );
				}

				/// <summary>
				/// Validates that the entry index is within the valid range.
				/// </summary>
				/// <param name="entryIndex">The entry index to validate.</param>
				/// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="entryIndex"/> is less than zero or greater than or equal to the entry count.</exception>
				private static void ValidateEntryIndex( int entryIndex )
				{
					if( entryIndex < 0 || entryIndex >= EntryCount )
					{
						throw new ArgumentOutOfRangeException( nameof( entryIndex ) );
					}
				}
			}
			#endregion

			#region MSLUT[0] (0x60)
			/// <summary>
			/// Represents the value of the MSLUT[0] register.
			/// </summary>
			/// <remarks>The reset default is 0xAAAAB554.</remarks>
			/// <param name="Value">The 32-bit value to write to the register.</param>
			[Register( 0x60, "MSLUT[0]" )]
			[Access( AccessMode.Write )]
			public sealed record MicrostepLookup0( [Bits( 31, 0 ), ResetDefault( 0xAAAAB554u )] uint Value )
			{
				public uint ToRegister() => Value;
				public static MicrostepLookup0 FromRegister( uint value ) => new( value );
			}
			#endregion

			#region MSLUT[1] (0x61)
			/// <summary>
			/// Represents the MSLUT[1] microstep lookup register.
			/// </summary>
			/// <remarks>This write-only register resets to 0x4A9554AA.</remarks>
			/// <param name="Value">The 32-bit register value.</param>
			[Register( 0x61, "MSLUT[1]" )]
			[Access( AccessMode.Write )]
			public sealed record MicrostepLookup1( [Bits( 31, 0 ), ResetDefault( 0x4A9554AAu )] uint Value )
			{
				public uint ToRegister() => Value;
				public static MicrostepLookup1 FromRegister( uint value ) => new( value );
			}
			#endregion

			#region MSLUT[2] (0x62)
			/// <summary>
			/// Represents the MSLUT[2] microstep lookup table register.
			/// </summary>
			/// <remarks>This register is write-only.</remarks>
			/// <param name="Value">The 32-bit register value. The reset default is 0x24492929.</param>
			[Register( 0x62, "MSLUT[2]" )]
			[Access( AccessMode.Write )]
			public sealed record MicrostepLookup2( [Bits( 31, 0 ), ResetDefault( 0x24492929u )] uint Value )
			{
				public uint ToRegister() => Value;
				public static MicrostepLookup2 FromRegister( uint value ) => new( value );
			}
			#endregion

			#region MSLUT[3] (0x63)
			/// <summary>
			/// Represents the MSLUT[3] microstep lookup-table register.
			/// </summary>
			/// <remarks>Register address: 0x63. Write-only. Reset value: 0x10104222.</remarks>
			/// <param name="Value">The 32-bit value written to the register.</param>
			[Register( 0x63, "MSLUT[3]" )]
			[Access( AccessMode.Write )]
			public sealed record MicrostepLookup3( [Bits( 31, 0 ), ResetDefault( 0x10104222u )] uint Value )
			{
				public uint ToRegister() => Value;
				public static MicrostepLookup3 FromRegister( uint value ) => new( value );
			}
			#endregion

			#region MSLUT[4] (0x64)
			/// <summary>
			/// Represents the MSLUT[4] microstep lookup-table register.
			/// </summary>
			/// <remarks>Register address: 0x64. Write-only. Reset value: 0xFBFFFFFF.</remarks>
			/// <param name="Value">The 32-bit value written to the register.</param>
			[Register( 0x64, "MSLUT[4]" )]
			[Access( AccessMode.Write )]
			public sealed record MicrostepLookup4( [Bits( 31, 0 ), ResetDefault( 0xFBFFFFFFu )] uint Value )
			{
				public uint ToRegister() => Value;
				public static MicrostepLookup4 FromRegister( uint value ) => new( value );
			}
			#endregion

			#region MSLUT[5] (0x65)
			/// <summary>
			/// Represents the MSLUT[5] microstep lookup-table register.
			/// </summary>
			/// <remarks>Register address: 0x65. Write-only. Reset value: 0xB5BB777D.</remarks>
			/// <param name="Value">The 32-bit value written to the register.</param>
			[Register( 0x65, "MSLUT[5]" )]
			[Access( AccessMode.Write )]
			public sealed record MicrostepLookup5( [Bits( 31, 0 ), ResetDefault( 0xB5BB777Du )] uint Value )
			{
				public uint ToRegister() => Value;
				public static MicrostepLookup5 FromRegister( uint value ) => new( value );
			}
			#endregion

			#region MSLUT[6] (0x66)
			/// <summary>
			/// Represents the MSLUT[6] microstep lookup-table register.
			/// </summary>
			/// <remarks>Register address: 0x66. Write-only. Reset value: 0x49295556.</remarks>
			/// <param name="Value">The 32-bit value written to the register.</param>
			[Register( 0x66, "MSLUT[6]" )]
			[Access( AccessMode.Write )]
			public sealed record MicrostepLookup6( [Bits( 31, 0 ), ResetDefault( 0x49295556u )] uint Value )
			{
				public uint ToRegister() => Value;
				public static MicrostepLookup6 FromRegister( uint value ) => new( value );
			}
			#endregion

			#region MSLUT[7] (0x67)
			/// <summary>
			/// Represents the MSLUT[7] microstep lookup-table register.
			/// </summary>
			/// <remarks>Register address: 0x67. Write-only. Reset value: 0x00404222.</remarks>
			/// <param name="Value">The 32-bit value written to the register.</param>
			[Register( 0x67, "MSLUT[7]" )]
			[Access( AccessMode.Write )]
			public sealed record MicrostepLookup7( [Bits( 31, 0 ), ResetDefault( 0x00404222u )] uint Value )
			{
				public uint ToRegister() => Value;
				public static MicrostepLookup7 FromRegister( uint value ) => new( value );
			}
			#endregion
		}
	}
}
