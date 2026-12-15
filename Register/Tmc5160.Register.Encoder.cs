using System;
using HomeLabsOne.Reflection.Attributes;

namespace HomeLabsOne.Unified.Drivers.Motion
{
	public sealed partial class Tmc5160
	{
		public static partial class Register
		{
			#region ENCMODE (0x38)
			/// <summary>Encoder input, N-channel event, and prescaler configuration.</summary>
			/// <remarks>
			/// The encoder interface is unavailable in STEP/DIR mode. An N event is gated
			/// by the selected A/B polarities unless IgnoreAB is set. Both edge flags
			/// clear selects the active N level; either or both can select edges.
			/// LatchOnce arms the next N event when this register is written; continuous
			/// latching should normally use an edge to obtain one event per revolution.
			/// ClearPosition additionally clears X_ENC when latching occurs.
			/// </remarks>
			[Register( 0x38, "ENCMODE" )]
			[Access( AccessMode.ReadWrite )]
			public sealed record EncoderMode(
				[Bits( 0, 0 )] bool RequiredAHigh,
				[Bits( 1, 1 )] bool RequiredBHigh,
				[Bits( 2, 2 )] bool NActiveHigh,
				[Bits( 3, 3 )] bool IgnoreAB,
				[Bits( 4, 4 )] bool LatchContinuously,
				[Bits( 5, 5 )] bool LatchOnce,
				[Bits( 6, 6 )] bool ActiveEdge,
				[Bits( 7, 7 )] bool InactiveEdge,
				[Bits( 8, 8 )] bool ClearPosition,
				[Bits( 9, 9 )] bool LatchRampPosition,
				[Bits( 10, 10 )] bool DecimalPrescaler )
			{
				public uint ToRegister() =>
					  EncoderBit( RequiredAHigh, 0 ) | 
					  EncoderBit( RequiredBHigh, 1 ) | 
					  EncoderBit( NActiveHigh, 2 ) | 
					  EncoderBit( IgnoreAB, 3 ) | 
					  EncoderBit( LatchContinuously, 4 ) | 
					  EncoderBit( LatchOnce, 5 ) | 
					  EncoderBit( ActiveEdge, 6 ) | 
					  EncoderBit( InactiveEdge, 7 ) | 
					  EncoderBit( ClearPosition, 8 ) | 
					  EncoderBit( LatchRampPosition, 9 ) |
					  EncoderBit( DecimalPrescaler, 10 );

				public static EncoderMode FromRegister( uint value ) => new(
					EncoderIsSet( value, 0 ), EncoderIsSet( value, 1 ), EncoderIsSet( value, 2 ),
					EncoderIsSet( value, 3 ), EncoderIsSet( value, 4 ), EncoderIsSet( value, 5 ),
					EncoderIsSet( value, 6 ), EncoderIsSet( value, 7 ), EncoderIsSet( value, 8 ),
					EncoderIsSet( value, 9 ), EncoderIsSet( value, 10 ) );
			}
			#endregion

			#region X_ENC (0x39)
			/// <summary>
			/// Signed accumulated encoder position in microsteps.
			/// </summary>
			/// <param name="Position">Accumulated encoder position in microsteps.</param>
			[Register( 0x39, "X_ENC" )]
			[Access( AccessMode.ReadWrite )]
			public sealed record EncoderPosition( [Bits( 31, 0 )] int Position )
			{
				public uint ToRegister() => unchecked( ( uint )Position );
				public static EncoderPosition FromRegister( uint value ) => new( unchecked( ( int )value ) );
			}
			#endregion

			#region ENC_CONST (0x3A)
			/// <summary>Raw signed encoder scaling constant; its format is selected by ENCMODE.</summary>
			/// <remarks>
			/// In binary mode RawValue is a signed 16.16 fixed-point integer. In decimal
			/// mode the signed upper half is the integer part and the lower half is a
			/// fraction from 0 to 9999; negative values use the complement to 10000.
			/// The sign reverses encoder counting direction. The register is write-only.
			/// </remarks>
			[Register( 0x3A, "ENC_CONST" )]
			[Access( AccessMode.Write )]
			public sealed record EncoderConstant( [Bits( 31, 0 ), ResetDefault( 65536 )] int RawValue )
			{
				/// <summary>Reset factor 1.0, valid in both prescaler modes.</summary>
				public static EncoderConstant Default => new( 65536 );

				public uint ToRegister() => unchecked( ( uint )RawValue );
				public static EncoderConstant FromRegister( uint value ) => new( unchecked( ( int )value ) );

				/// <summary>Creates a binary 16.16 factor from its exact signed 1/65536 units.</summary>
				public static EncoderConstant FromBinaryUnits( int units ) => new( units );

				/// <summary>Gets the binary 16.16 factor in exact signed 1/65536 units.</summary>
				public int ToBinaryUnits() => RawValue;

				/// <summary>Creates a decimal-mode factor from signed units of 1/10000.</summary>
				/// <exception cref="ArgumentOutOfRangeException">The factor is outside the decimal-mode range.</exception>
				public static EncoderConstant FromDecimalUnits( int units )
				{
					if( units < -327680000 || units > 327679999 )
						throw new ArgumentOutOfRangeException( nameof( units ) );

					int integer = units / 10000;
					int fraction = units % 10000;
					if( fraction < 0 )
					{
						integer--;
						fraction += 10000;
					}

					return new EncoderConstant( unchecked( ( integer << 16 ) | fraction ) );
				}

				/// <summary>
				/// Gets the decimal-mode factor in exact signed units of 1/10000.
				/// </summary>
				/// <returns>The decimal-mode factor represented in exact signed units of 1/10000.</returns>
				/// <exception cref="InvalidOperationException">The decimal fraction is outside 0..9999.</exception>
				public int ToDecimalUnits()
				{
					int fraction = RawValue & 0xFFFF;
					if( fraction > 9999 )
						throw new InvalidOperationException( "The encoder constant has an invalid decimal fraction." );

					return ( RawValue >> 16 ) * 10000 + fraction;
				}
			}
			#endregion

			/// <summary>
			/// Encoder events that can be cleared by writing the corresponding bits to ENC_STATUS.
			/// </summary>
			[Flags]
			public enum EncoderClearEvents : uint
			{
				None = 0,
				NEvent = 1,
				DeviationWarning = 2
			}

			#region ENC_STATUS (0x3B)
			/// <summary>
			/// Snapshot of encoder N-event and position-deviation status.
			/// </summary>
			/// <remarks>Both flags assert the interrupt. The deviation warning cannot be cleared while the deviation
			/// persists.</remarks>
			/// <param name="NEvent">Indicates that an encoder N-event occurred.</param>
			/// <param name="DeviationWarning">Indicates that the encoder position deviation exceeds the configured threshold.</param>
			[Register( 0x3B, "ENC_STATUS" )]
			[Access( AccessMode.ReadWrite )]
			public sealed record EncoderStatus(
				[Bits( 0, 0 )] bool NEvent,
				[Bits( 1, 1 )] bool DeviationWarning )
			{
				public static EncoderStatus FromRegister( uint value ) => new( EncoderIsSet( value, 0 ), EncoderIsSet( value, 1 ) );

				/// <summary>Creates a write-one-to-clear mask for explicitly selected events.</summary>
				public static uint CreateClearMask( EncoderClearEvents events )
				{
					uint value = ( uint )events;

					if( ( value & ~3u ) != 0 )
						throw new ArgumentOutOfRangeException( nameof( events ) );

					return value;
				}
			}
			#endregion

			#region ENC_LATCH (0x3C)
			/// <summary>
			/// Gets the signed encoder position latched by an N event or an enabled reference-switch event.
			/// </summary>
			/// <param name="Position">The signed encoder position.</param>
			[Register( 0x3C, "ENC_LATCH" )]
			[Access( AccessMode.Read )]
			public sealed record EncoderLatchedPosition( [Bits( 31, 0 )] int Position )
			{
				public static EncoderLatchedPosition FromRegister( uint value ) => new( unchecked( ( int )value ) );
			}
			#endregion

			#region ENC_DEVIATION (0x3D)
			/// <summary>
			/// Maximum allowed deviation between the encoder position and ramp position before a warning is issued, in
			/// microsteps.
			/// </summary>
			/// <remarks>A value of zero disables the deviation warning.</remarks>
			/// <param name="Maximum">The maximum deviation before a warning is issued, in microsteps. Set to zero to disable the warning.</param>
			[Register( 0x3D, "ENC_DEVIATION" )]
			[Access( AccessMode.Write )]
			public sealed record EncoderDeviation( [Bits( 19, 0 ), Range( 0, 1048575 )] uint Maximum )
			{
				public uint ToRegister()
				{
					if( Maximum > 0xFFFFF )
						throw new ArgumentOutOfRangeException( nameof( Maximum ) );

					return Maximum;
				}

				public static EncoderDeviation FromRegister( uint value ) => new( value & 0xFFFFF );
			}
			#endregion

			/// <summary>
			/// Creates a bit mask when enabled.
			/// </summary>
			/// <param name="value">A value indicating whether to set the bit.</param>
			/// <param name="bit">The zero-based bit position.</param>
			/// <returns>A mask with the specified bit set, or zero when <paramref name="value"/> is <see langword="false"/>.</returns>
			private static uint EncoderBit( bool value, int bit ) => value ? 1u << bit : 0;

			/// <summary>
			/// Determines whether an encoder bit is set.
			/// </summary>
			/// <param name="value">The value containing the encoder flags.</param>
			/// <param name="bit">The zero-based bit position to test.</param>
			/// <returns>true if the specified bit is set; otherwise, false.</returns>
			private static bool EncoderIsSet( uint value, int bit ) => ( value & ( 1u << bit ) ) != 0;
		}
	}
}
