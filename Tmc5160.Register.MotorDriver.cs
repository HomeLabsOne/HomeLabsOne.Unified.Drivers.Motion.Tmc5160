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
						throw new ArgumentNullException( nameof( words ) );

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

			/// <summary>Base increment selected by an MSLUTSEL width field for a zero table bit.</summary>
			public enum MicrostepWidth : byte
			{
				MinusOne = 0,
				Zero = 1,
				One = 2,
				Two = 3
			}

			#region MSLUTSEL (0x68)
			/// <summary>Defines the four differential-width segments of the quarter-wave table.</summary>
			/// <remarks>
			/// The datasheet recommends 0 &lt; X1 &lt; X2 &lt; X3 for a defined response;
			/// its reset sine table uses X2 = X3 = 255. Inspect <see cref="HasRecommendedBoundaries"/>
			/// before using custom boundaries. Move MSCNT to zero before reprogramming.
			/// </remarks>
			[Register( 0x68, "MSLUTSEL" )]
			[Access( AccessMode.Write )]
			public sealed record MicrostepLookupSelection(
				[Bits( 1, 0 ), ResetDefault( MicrostepWidth.One )] MicrostepWidth Width0,
				[Bits( 3, 2 ), ResetDefault( MicrostepWidth.Zero )] MicrostepWidth Width1,
				[Bits( 5, 4 ), ResetDefault( MicrostepWidth.Zero )] MicrostepWidth Width2,
				[Bits( 7, 6 ), ResetDefault( MicrostepWidth.Zero )] MicrostepWidth Width3,
				[Bits( 15, 8 ), ResetDefault( ( byte )128 )] byte X1,
				[Bits( 23, 16 ), ResetDefault( ( byte )255 )] byte X2,
				[Bits( 31, 24 ), ResetDefault( ( byte )255 )] byte X3 )
			{
				public static MicrostepLookupSelection Default => FromRegister( 0xFFFF8056u );
				public bool HasRecommendedBoundaries => X1 > 0 && X1 < X2 && X2 < X3;

				public uint ToRegister() =>
					  Pack( ( int )Width0, 3, 0, nameof( Width0 ) )
					| Pack( ( int )Width1, 3, 2, nameof( Width1 ) )
					| Pack( ( int )Width2, 3, 4, nameof( Width2 ) )
					| Pack( ( int )Width3, 3, 6, nameof( Width3 ) )
					| ( ( uint )X1 << 8 ) | ( ( uint )X2 << 16 ) | ( ( uint )X3 << 24 );

				public static MicrostepLookupSelection FromRegister( uint value ) => new(
					( MicrostepWidth )( value & 3 ), 
					( MicrostepWidth )( ( value >> 2 ) & 3 ),
					( MicrostepWidth )( ( value >> 4 ) & 3 ), 
					( MicrostepWidth )( ( value >> 6 ) & 3 ),
					( byte )( value >> 8 ), ( byte )( value >> 16 ), ( byte )( value >> 24 ) );

				/// <summary>
				/// Gets the differential increment for a table entry using the selected segment.
				/// </summary>
				/// <remarks>
				/// Equal or unordered boundaries other than the documented reset values 
				/// have undefined hardware behavior.
				/// </remarks>
				public int GetIncrement( MicrostepLookupTable table, int entryIndex )
				{
					if( table == null ) 
						throw new ArgumentNullException( nameof( table ) );

					if( !HasRecommendedBoundaries && !( X1 == 128 && X2 == 255 && X3 == 255 ) )
						throw new InvalidOperationException( "The segment boundaries do not have a defined response." );

					MicrostepWidth width = 
						entryIndex < X1 ? Width0 : entryIndex < X2 ? Width1 : entryIndex < X3 ? Width2 : Width3;

					if( ( int )width < 0 || ( int )width > 3 ) 
						throw new ArgumentOutOfRangeException( nameof( width ) );

					return table.GetIncrement( entryIndex, ( int )width - 1 );
				}
			}
			#endregion

			#region MSLUTSTART (0x69)
			/// <summary>
			/// Starting values for the quarter-wave microstep lookup table, transferred when MSCNT passes zero.
			/// </summary>
			/// <param name="StartSin">The starting sine value for the first quadrant.</param>
			/// <param name="StartSin90">The starting sine value at 90 degrees.</param>
			[Register( 0x69, "MSLUTSTART" )]
			[Access( AccessMode.Write )]
			public sealed record MicrostepLookupStart(
				[Bits( 7, 0 ), ResetDefault( ( byte )0 )] byte StartSin,
				[Bits( 23, 16 ), ResetDefault( ( byte )247 )] byte StartSin90 )
			{
				public static MicrostepLookupStart Default => new( 0, 247 );
				public uint ToRegister() => StartSin | ( ( uint )StartSin90 << 16 );
				public static MicrostepLookupStart FromRegister( uint value ) => new( ( byte )value, ( byte )( value >> 16 ) );
			}
			#endregion

			#region MSCNT (0x6A)
			/// <summary>
			/// Represents the current 10-bit microstep counter.
			/// </summary>
			/// <remarks>Move the counter to zero before changing the lookup table.</remarks>
			/// <param name="Position">The current microstep position, from 0 to 1023.</param>
			[Register( 0x6A, "MSCNT" )]
			[Access( AccessMode.Read )]
			public sealed record MicrostepCounter( [Bits( 9, 0 ), Range( 0, 1023 )] ushort Position )
			{
				public static MicrostepCounter FromRegister( uint value ) => new( ( ushort )( value & 0x3FF ) );
			}
			#endregion

			#region MSCURACT (0x6B)
			/// <summary>
			/// Signed, unscaled lookup-table currents for phases A and B.
			/// </summary>
			/// <param name="PhaseB">The signed lookup-table current for phase B, from -256 to 255.</param>
			/// <param name="PhaseA">The signed lookup-table current for phase A, from -256 to 255.</param>
			[Register( 0x6B, "MSCURACT" )]
			[Access( AccessMode.Read )]
			public sealed record MicrostepCurrent(
				[Bits( 8, 0 ), Range( -256, 255 )] short PhaseB,
				[Bits( 24, 16 ), Range( -256, 255 )] short PhaseA )
			{
				public static MicrostepCurrent FromRegister( uint value ) => new( SignExtend( value, 9 ), SignExtend( value >> 16, 9 ) );
			}
			#endregion

			/// <summary>
			/// Comparator blanking time, specified in clock cycles.
			/// </summary>
			public enum ChopperBlankTime : byte { Clocks16 = 0, Clocks24 = 1, Clocks36 = 2, Clocks54 = 3 }

			/// <summary>Native or reduced microstep resolution per full step.</summary>
			public enum MicrostepResolution : byte
			{
				Microsteps256 = 0, Microsteps128 = 1, Microsteps64 = 2, Microsteps32 = 3,
				Microsteps16 = 4, Microsteps8 = 5, Microsteps4 = 6, Microsteps2 = 7, FullStep = 8
			}

			#region CHOPCONF (0x6C)
			/// <summary>Chopper, microstepping, and short-protection configuration.</summary>
			/// <remarks>
			/// HysteresisStartOrFastDecayLow, HysteresisEndOrOffset and FastDecayHigh have
			/// different meanings according to ConstantOffTimeMode. OffTime=0 disables the
			/// driver; use OffTime=1 only with blank time of at least 36 clocks. Disabling
			/// short protection or changing chopper timing can damage the power stage.
			/// Reserved bits are written as zero. MRES encodings 9..15 are reserved.
			/// </remarks>
			[Register( 0x6C, "CHOPCONF" )]
			[Access( AccessMode.ReadWrite )]
			public sealed record ChopperConfiguration(
				[Bits( 3, 0 ), Range( 0, 15 )] byte OffTime,
				[Bits( 6, 4 ), Range( 0, 7 )] byte HysteresisStartOrFastDecayLow,
				[Bits( 10, 7 ), Range( 0, 15 )] byte HysteresisEndOrOffset,
				[Bits( 11, 11 )] bool FastDecayHigh,
				[Bits( 12, 12 )] bool DisableFastDecayComparator,
				[Bits( 14, 14 )] bool ConstantOffTimeMode,
				[Bits( 16, 15 )] ChopperBlankTime BlankTime,
				[Bits( 18, 18 )] bool HighVelocityFullStep,
				[Bits( 19, 19 )] bool HighVelocityChopperMode,
				[Bits( 23, 20 ), Range( 0, 15 )] byte PassiveFastDecayTime,
				[Bits( 27, 24 ), Range( 0, 8 )] MicrostepResolution Resolution,
				[Bits( 28, 28 )] bool Interpolate,
				[Bits( 29, 29 )] bool DoubleEdge,
				[Bits( 30, 30 )] bool DisableShortToGroundProtection,
				[Bits( 31, 31 )] bool DisableShortToSupplyProtection )
			{
				/// <summary>Nominal datasheet reset; blank time can be modified by OTP.</summary>
				public static ChopperConfiguration Default => FromRegister( 0x10410150u );
				public int FastDecayTime => HysteresisStartOrFastDecayLow | ( FastDecayHigh ? 8 : 0 );
				public int HysteresisEnd => HysteresisEndOrOffset - 3;
				public int HysteresisStart => HysteresisStartOrFastDecayLow + 1;

				public uint ToRegister() =>
					  Pack( OffTime, 15, 0, nameof( OffTime ) )
					| Pack( HysteresisStartOrFastDecayLow, 7, 4, nameof( HysteresisStartOrFastDecayLow ) )
					| Pack( HysteresisEndOrOffset, 15, 7, nameof( HysteresisEndOrOffset ) )
					| Bit( FastDecayHigh, 11 ) | Bit( DisableFastDecayComparator, 12 ) | Bit( ConstantOffTimeMode, 14 )
					| Pack( ( int )BlankTime, 3, 15, nameof( BlankTime ) ) | Bit( HighVelocityFullStep, 18 )
					| Bit( HighVelocityChopperMode, 19 ) | Pack( PassiveFastDecayTime, 15, 20, nameof( PassiveFastDecayTime ) )
					| Pack( ( int )Resolution, 8, 24, nameof( Resolution ) ) | Bit( Interpolate, 28 ) | Bit( DoubleEdge, 29 )
					| Bit( DisableShortToGroundProtection, 30 ) | Bit( DisableShortToSupplyProtection, 31 );

				public static ChopperConfiguration FromRegister( uint value ) => new(
					( byte )( value & 15 ), ( byte )( ( value >> 4 ) & 7 ), ( byte )( ( value >> 7 ) & 15 ),
					IsSet( value, 11 ), 
					IsSet( value, 12 ), 
					IsSet( value, 14 ), 
					( ChopperBlankTime )( ( value >> 15 ) & 3 ),
					IsSet( value, 18 ), 
					IsSet( value, 19 ), ( byte )( ( value >> 20 ) & 15 ),
					( MicrostepResolution )( ( value >> 24 ) & 15 ), 
					IsSet( value, 28 ), 
					IsSet( value, 29 ),
					IsSet( value, 30 ), 
					IsSet( value, 31 ) );
			}
			#endregion

			#region COOLCONF (0x6D)
			/// <summary>
			/// CoolStep current regulation and StallGuard2 configuration.
			/// </summary>
			/// <remarks>
			/// MinimumStallGuard=0 disables CoolStep. StallGuardThreshold is a signed 7-bit value.
			/// </remarks>
			[Register( 0x6D, "COOLCONF" )]
			[Access( AccessMode.Write )]
			public sealed record CoolStepConfiguration(
				[Bits( 3, 0 ), Range( 0, 15 )] byte MinimumStallGuard,
				[Bits( 6, 5 ), Range( 0, 3 )] byte CurrentUpStep,
				[Bits( 11, 8 ), Range( 0, 15 )] byte StallGuardHysteresis,
				[Bits( 14, 13 ), Range( 0, 3 )] byte CurrentDownStep,
				[Bits( 15, 15 )] bool QuarterMinimumCurrent,
				[Bits( 22, 16 ), Range( -64, 63 )] sbyte StallGuardThreshold,
				[Bits( 24, 24 )] bool StallGuardFilter )
			{
				public uint ToRegister() =>
					  Pack( MinimumStallGuard, 15, 0, nameof( MinimumStallGuard ) )
					| Pack( CurrentUpStep, 3, 5, nameof( CurrentUpStep ) )
					| Pack( StallGuardHysteresis, 15, 8, nameof( StallGuardHysteresis ) )
					| Pack( CurrentDownStep, 3, 13, nameof( CurrentDownStep ) ) | Bit( QuarterMinimumCurrent, 15 )
					| PackSigned( StallGuardThreshold, 7, 16, nameof( StallGuardThreshold ) ) | Bit( StallGuardFilter, 24 );

				public static CoolStepConfiguration FromRegister( uint value ) => new(
					( byte )( value & 15 ), ( byte )( ( value >> 5 ) & 3 ), ( byte )( ( value >> 8 ) & 15 ),
					( byte )( ( value >> 13 ) & 3 ), IsSet( value, 15 ), ( sbyte )SignExtend( value >> 16, 7 ), IsSet( value, 24 ) );
			}
			#endregion

			#region DCCTRL (0x6E)
			/// <summary>
			/// DcStep commutation timing and step-loss detection thresholds.
			/// </summary>
			/// <remarks>
			/// Time is in clocks; StallGuardTime is in units of 16 clocks and zero disables detection.
			/// </remarks>
			[Register( 0x6E, "DCCTRL" )]
			[Access( AccessMode.Write )]
			public sealed record DcStepConfiguration(
				[Bits( 9, 0 ), Range( 0, 1023 )] ushort Time,
				[Bits( 23, 16 )] byte StallGuardTime )
			{
				public uint ToRegister() => Pack( Time, 1023, 0, nameof( Time ) ) | ( ( uint )StallGuardTime << 16 );
				public static DcStepConfiguration FromRegister( uint value ) => new( ( ushort )( value & 1023 ), ( byte )( value >> 16 ) );
			}
			#endregion

			#region DRV_STATUS (0x6F)
			/// <summary>
			/// Driver status snapshot. Open-load indications may be unreliable in standstill or fast motion.
			/// </summary>
			/// <remarks>
			/// StallGuardResult is chopper on-time in standstill and is not applicable in StealthChop.
			/// </remarks>
			[Register( 0x6F, "DRV_STATUS" )]
			[Access( AccessMode.Read )]
			public sealed record MotorDriverStatus(
				[Bits( 9, 0 ), Range( 0, 1023 )] ushort StallGuardResult,
				[Bits( 12, 12 )] bool ShortToSupplyA,
				[Bits( 13, 13 )] bool ShortToSupplyB,
				[Bits( 14, 14 )] bool StealthChopActive,
				[Bits( 15, 15 )] bool FullStepActive,
				[Bits( 20, 16 ), Range( 0, 31 )] byte ActualCurrentScale,
				[Bits( 24, 24 )] bool StallGuard,
				[Bits( 25, 25 )] bool OverTemperature,
				[Bits( 26, 26 )] bool OverTemperatureWarning,
				[Bits( 27, 27 )] bool ShortToGroundA,
				[Bits( 28, 28 )] bool ShortToGroundB,
				[Bits( 29, 29 )] bool OpenLoadA,
				[Bits( 30, 30 )] bool OpenLoadB,
				[Bits( 31, 31 )] bool Standstill )
			{
				public static MotorDriverStatus FromRegister( uint value ) => new(
					( ushort )( value & 1023 ), IsSet( value, 12 ), IsSet( value, 13 ), IsSet( value, 14 ), IsSet( value, 15 ),
					( byte )( ( value >> 16 ) & 31 ), IsSet( value, 24 ), IsSet( value, 25 ), IsSet( value, 26 ),
					IsSet( value, 27 ), IsSet( value, 28 ), IsSet( value, 29 ), IsSet( value, 30 ), IsSet( value, 31 ) );
			}
			#endregion

			/// <summary>
			/// StealthChop PWM frequency relative to the device clock.
			/// </summary>
			public enum PwmFrequency : byte { Clock2Over1024 = 0, Clock2Over683 = 1, Clock2Over512 = 2, Clock2Over410 = 3 }

			/// <summary>
			/// Standstill behavior when IHOLD is zero.
			/// </summary>
			public enum PwmStandstillMode : byte { Normal = 0, Freewheel = 1, LowSideShort = 2, HighSideShort = 3 }

			#region PWMCONF (0x70)
			/// <summary>
			/// StealthChop voltage PWM configuration.
			/// </summary>
			/// <remarks>
			/// Automatic gradient tuning requires automatic scaling. 
			/// RegulationGradient 1..15 is specified by the datasheet.
			/// </remarks>
			[Register( 0x70, "PWMCONF" )]
			[Access( AccessMode.Write )]
			public sealed record PwmConfiguration(
				[Bits( 7, 0 ), ResetDefault( ( byte )30 )] byte Offset,
				[Bits( 15, 8 ), ResetDefault( ( byte )0 )] byte Gradient,
				[Bits( 17, 16 ), ResetDefault( PwmFrequency.Clock2Over1024 )] PwmFrequency Frequency,
				[Bits( 18, 18 ), ResetDefault( true )] bool AutomaticScale,
				[Bits( 19, 19 ), ResetDefault( true )] bool AutomaticGradient,
				[Bits( 21, 20 ), ResetDefault( PwmStandstillMode.Normal )] PwmStandstillMode StandstillMode,
				[Bits( 27, 24 ), Range( 0, 15 ), RecommendedRange( 1, 15 ), ResetDefault( ( byte )4 )] byte RegulationGradient,
				[Bits( 31, 28 ), Range( 0, 15 ), ResetDefault( ( byte )12 )] byte ScaleLimit )
			{
				public static PwmConfiguration Default => FromRegister( 0xC40C001Eu );
				public uint ToRegister() => Offset | ( ( uint )Gradient << 8 )
					| Pack( ( int )Frequency, 3, 16, nameof( Frequency ) ) | Bit( AutomaticScale, 18 ) | Bit( AutomaticGradient, 19 )
					| Pack( ( int )StandstillMode, 3, 20, nameof( StandstillMode ) )
					| Pack( RegulationGradient, 15, 24, nameof( RegulationGradient ) ) | Pack( ScaleLimit, 15, 28, nameof( ScaleLimit ) );
				public static PwmConfiguration FromRegister( uint value ) => new(
					( byte )value, ( byte )( value >> 8 ), ( PwmFrequency )( ( value >> 16 ) & 3 ),
					IsSet( value, 18 ), IsSet( value, 19 ), ( PwmStandstillMode )( ( value >> 20 ) & 3 ),
					( byte )( ( value >> 24 ) & 15 ), ( byte )( value >> 28 ) );
			}
			#endregion

			#region PWM_SCALE (0x71)
			/// <summary>
			/// StealthChop duty cycle and signed automatic amplitude correction.
			/// </summary>
			[Register( 0x71, "PWM_SCALE" )]
			[Access( AccessMode.Read )]
			public sealed record PwmScale(
				[Bits( 7, 0 )] byte Sum,
				[Bits( 24, 16 ), Range( -256, 255 )] short AutomaticOffset )
			{
				public static PwmScale FromRegister( uint value ) => new( ( byte )value, SignExtend( value >> 16, 9 ) );
			}
			#endregion

			#region PWM_AUTO (0x72)
			/// <summary>
			/// Automatically determined PWM offset and velocity gradient.
			/// </summary>
			[Register( 0x72, "PWM_AUTO" )]
			[Access( AccessMode.Read )]
			public sealed record PwmAutomaticValues( [Bits( 7, 0 )] byte Offset, [Bits( 23, 16 )] byte Gradient )
			{
				public static PwmAutomaticValues FromRegister( uint value ) => new( ( byte )value, ( byte )( value >> 16 ) );
			}
			#endregion

			#region LOST_STEPS (0x73)
			/// <summary>
			/// 20-bit skipped-step counter in DcStep operation with SD_MODE=1.
			/// </summary>
			/// <remarks>The counter counts up or down with direction and wraps modulo 2^20.</remarks>
			[Register( 0x73, "LOST_STEPS" )]
			[Access( AccessMode.Read )]
			public sealed record LostSteps( [Bits( 19, 0 ), Range( 0, 1048575 )] uint Count )
			{
				public static LostSteps FromRegister( uint value ) => new( value & 0xFFFFF );
			}
			#endregion

			/// <summary>
			/// Determines whether the specified bit is set in the value.
			/// </summary>
			/// <param name="value">The value to inspect.</param>
			/// <param name="bit">The zero-based index of the bit to inspect.</param>
			/// <returns><see langword="true"/> if the specified bit is set; otherwise, <see langword="false"/>.</returns>
			private static bool IsSet( uint value, int bit ) => ( value & ( 1u << bit ) ) != 0;

			/// <summary>
			/// Gets the value of a bit at the specified position.
			/// </summary>
			/// <param name="value">The value to convert to a bit mask.</param>
			/// <param name="bit">The zero-based position of the bit.</param>
			/// <returns>One shifted to the specified bit position when value is true; otherwise zero.</returns>
			private static uint Bit( bool value, int bit ) => value ? 1u << bit : 0;

			/// <summary>
			/// Packs a value into a 32-bit unsigned integer by shifting it left.
			/// </summary>
			/// <param name="value">The value to pack; must be between zero and <paramref name="maximum"/>, inclusive.</param>
			/// <param name="maximum">The inclusive upper bound for <paramref name="value"/>.</param>
			/// <param name="shift">The number of bit positions to shift <paramref name="value"/> to the left.</param>
			/// <param name="name">The name of the parameter to associate with an out-of-range exception.</param>
			/// <returns>The value shifted left by <paramref name="shift"/> bit positions as a 32-bit unsigned integer.</returns>
			/// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="value"/> is less than zero or greater than <paramref name="maximum"/>.</exception>
			private static uint Pack( int value, int maximum, int shift, string name )
			{
				if( value < 0 || value > maximum ) 
					throw new ArgumentOutOfRangeException( name );

				return ( uint )value << shift;
			}

			/// <summary>
			/// Packs a signed integer into a bit field and shifts it to the specified position.
			/// </summary>
			/// <param name="value">The signed integer to pack.</param>
			/// <param name="width">The number of bits in the field.</param>
			/// <param name="shift">The number of bit positions to shift the packed value.</param>
			/// <param name="name">The parameter name to include if the value is out of range.</param>
			/// <returns>The packed value as an unsigned integer, shifted to the specified position.</returns>
			/// <exception cref="ArgumentOutOfRangeException">The value is outside the range representable by the specified field width.</exception>
			private static uint PackSigned( int value, int width, int shift, string name )
			{
				int limit = 1 << ( width - 1 );

				if( value < -limit || value >= limit ) 
					throw new ArgumentOutOfRangeException( name );

				return ( ( uint )value & ( ( 1u << width ) - 1 ) ) << shift;
			}

			/// <summary>
			/// Sign-extends a value represented with the specified bit width to a 16-bit signed integer.
			/// </summary>
			/// <param name="value">The unsigned value to sign-extend.</param>
			/// <param name="width">The number of significant bits in value.</param>
			/// <returns>The sign-extended 16-bit signed value.</returns>
			private static short SignExtend( uint value, int width )
			{
				int sign = 1 << ( width - 1 );

				return ( short )( ( ( int )value & ( ( 1 << width ) - 1 ) ^ sign ) - sign );
			}
		}
	}
}
