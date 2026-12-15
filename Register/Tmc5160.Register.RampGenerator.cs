using System;
using HomeLabsOne.Reflection.Attributes;

namespace HomeLabsOne.Unified.Drivers.Motion
{
	public sealed partial class Tmc5160
	{
		public static partial class Register
		{
			/// <summary>Ramp generator operating mode.</summary>
			public enum RampOperatingMode : byte
			{
				Positioning = 0,
				PositiveVelocity = 1,
				NegativeVelocity = 2,
				Hold = 3
			}

			#region RAMPMODE (0x20)
			/// <summary>
			/// <i>RAMPMODE</i> Selects the ramping mode for the motor driver.
			/// </summary>
			/// <remarks>
			/// 0: Positioning mode(using all A, D and V parameters)
			/// 1: Velocity mode to positive VMAX(using AMAX acceleration)
			/// 2: Velocity mode to negative VMAX(using AMAX acceleration)
			/// 3: Hold mode( velocity remains unchanged, unless stop event occurs)
			/// </remarks>
			/// 
			[Register( 0x20, "RAMPMODE" )]
			[Access( AccessMode.ReadWrite )]
			public sealed record RampMode( [Bits( 1, 0 )] RampOperatingMode Mode )
			{
				public uint ToRegister() => Pack( ( int )Mode, 3, 0, nameof( Mode ) );
				public static RampMode FromRegister( uint value ) => new( ( RampOperatingMode )( value & 3 ) );
			}
			#endregion

			/// <summary>
			/// Signed actual position in microsteps.
			/// </summary>
			/// <remarks>Normally changed only during homing; changing it in positioning mode starts motion.</remarks>
			/// <param name="Position">The signed actual position in microsteps.</param>
			[Register( 0x21, "XACTUAL" )]
			[Access( AccessMode.ReadWrite )]
			public sealed record RampActualPosition( [Bits( 31, 0 )] int Position )
			{
				public uint ToRegister() => unchecked( ( uint )Position );
				public static RampActualPosition FromRegister( uint value ) => new( unchecked( ( int )value ) );
			}

			/// <summary>VACTUAL: signed 24-bit ramp-generator velocity, not measured motor velocity.</summary>
			/// <remarks>Velocity units are microsteps per 2^24 clock periods.</remarks>
			[Register( 0x22, "VACTUAL" )]
			[Access( AccessMode.Read )]
			public sealed record RampActualVelocity( [Bits( 23, 0 ), Range( -8388608, 8388607 )] int Velocity )
			{
				public static RampActualVelocity FromRegister( uint value ) => new( ( int )( value & 0x7FFFFF ) - ( int )( value & 0x800000 ) );
			}

			/// <summary>VSTART: start velocity in microsteps per 2^24 clock periods.</summary>
			/// <remarks>For short positioning moves, configure VSTOP greater than or equal to VSTART.</remarks>
			[Register( 0x23, "VSTART" )]
			[Access( AccessMode.Write )]
			public sealed record RampStartVelocity( [Bits( 17, 0 ), Range( 0, 262143 )] uint Value )
			{
				public uint ToRegister() => PackRampValue( Value, 0x3FFFF, nameof( Value ) );
				public static RampStartVelocity FromRegister( uint value ) => new( value & 0x3FFFF );
			}

			/// <summary>A1: acceleration between VSTART and V1, in microsteps per acceleration time unit.</summary>
			/// <remarks>The acceleration time unit is 2^41 / fCLK squared.</remarks>
			[Register( 0x24, "A1" )]
			[Access( AccessMode.Write )]
			public sealed record RampFirstAcceleration( [Bits( 15, 0 )] ushort Value )
			{
				public uint ToRegister() => Value;
				public static RampFirstAcceleration FromRegister( uint value ) => new( ( ushort )( value & 0xFFFF ) );
			}

			/// <summary>V1: acceleration and deceleration phase transition velocity.</summary>
			/// <remarks>Zero disables the A1 and D1 phases. Velocity units are microsteps per 2^24 clock periods.</remarks>
			[Register( 0x25, "V1" )]
			[Access( AccessMode.Write )]
			public sealed record RampTransitionVelocity( [Bits( 19, 0 ), Range( 0, 1048575 )] uint Value )
			{
				public uint ToRegister() => PackRampValue( Value, 0xFFFFF, nameof( Value ) );
				public static RampTransitionVelocity FromRegister( uint value ) => new( value & 0xFFFFF );
			}

			/// <summary>AMAX: acceleration from V1 to VMAX; also used for both ramps in velocity mode.</summary>
			/// <remarks>Acceleration units are microsteps per 2^41 / fCLK squared.</remarks>
			[Register( 0x26, "AMAX" )]
			[Access( AccessMode.Write )]
			public sealed record RampMaximumAcceleration( [Bits( 15, 0 )] ushort Value )
			{
				public uint ToRegister() => Value;
				public static RampMaximumAcceleration FromRegister( uint value ) => new( ( ushort )( value & 0xFFFF ) );
			}

			/// <summary>VMAX: target velocity magnitude in microsteps per 2^24 clock periods.</summary>
			/// <remarks>Maximum documented value is 2^23 - 512. In positioning mode use VMAX at least VSTART.</remarks>
			[Register( 0x27, "VMAX" )]
			[Access( AccessMode.Write )]
			public sealed record RampMaximumVelocity( [Bits( 22, 0 ), Range( 0, 8388096 )] uint Value )
			{
				public uint ToRegister() => PackRampValue( Value, 8388096, nameof( Value ) );
				public static RampMaximumVelocity FromRegister( uint value ) => new( value & 0x7FFFFF );
			}

			/// <summary>DMAX: deceleration from VMAX to V1, in microsteps per 2^41 / fCLK squared.</summary>
			[Register( 0x28, "DMAX" )]
			[Access( AccessMode.Write )]
			public sealed record RampMaximumDeceleration( [Bits( 15, 0 )] ushort Value )
			{
				public uint ToRegister() => Value;
				public static RampMaximumDeceleration FromRegister( uint value ) => new( ( ushort )( value & 0xFFFF ) );
			}

			/// <summary>
			/// D1 deceleration from V1 to VSTOP, in microsteps per 2^41 / fCLK squared.
			/// </summary>
			/// <remarks>Do not use zero in positioning mode, even when V1 is zero.</remarks>
			/// <param name="Value">The deceleration value; recommended range is 1 to 65535.</param>
			[Register( 0x2A, "D1" )]
			[Access( AccessMode.Write )]
			public sealed record RampFirstDeceleration( [Bits( 15, 0 ), RecommendedRange( 1, 65535 )] ushort Value )
			{
				public uint ToRegister() => Value;
				public static RampFirstDeceleration FromRegister( uint value ) => new( ( ushort )( value & 0xFFFF ) );
			}

			/// <summary>
			/// Represents the stop velocity in microsteps per 2^24 clock periods.
			/// </summary>
			/// <remarks>The valid range is 0 to 262143. Do not use zero in positioning mode; a value of at least 10 is
			/// recommended, and values over 100 provide faster termination.</remarks>
			/// <param name="Value">The stop velocity.</param>
			[Register( 0x2B, "VSTOP" )]
			[Access( AccessMode.Write )]
			public sealed record RampStopVelocity( [Bits( 17, 0 ), Range( 0, 262143 ), RecommendedRange( 10, 262143 ), ResetDefault( 1u )] uint Value )
			{
				public uint ToRegister() => PackRampValue( Value, 0x3FFFF, nameof( Value ) );
				public static RampStopVelocity FromRegister( uint value ) => new( value & 0x3FFFF );
			}

			/// <summary>
			/// Specifies the delay after stopping before movement or reversal, in units of 512 clock periods.
			/// </summary>
			/// <param name="Value">The delay value, in units of 512 clock periods.</param>
			[Register( 0x2C, "TZEROWAIT" )]
			[Access( AccessMode.Write )]
			public sealed record RampZeroWait( [Bits( 15, 0 )] ushort Value )
			{
				public uint ToRegister() => Value;
				public static RampZeroWait FromRegister( uint value ) => new( ( ushort )( value & 0xFFFF ) );
			}

			/// <summary>
			/// Signed target position in microsteps, with position wraparound.
			/// </summary>
			/// <remarks>Initialize motion parameters before writing a target. The maximum displacement is ±(2³¹ −
			/// 1).</remarks>
			/// <param name="Position">The target position in microsteps.</param>
			[Register( 0x2D, "XTARGET" )]
			[Access( AccessMode.ReadWrite )]
			public sealed record RampTargetPosition( [Bits( 31, 0 )] int Position )
			{
				public uint ToRegister() => unchecked( ( uint )Position );
				public static RampTargetPosition FromRegister( uint value ) => new( unchecked( ( int )value ) );
			}

			/// <summary>
			/// Sets the DcStep minimum velocity threshold in multiples of 256 velocity units.
			/// </summary>
			/// <remarks>Configure DCCTRL and stall detection separately.</remarks>
			/// <param name="Threshold">The threshold in multiples of 256 velocity units. Only bits 22 through 8 are effective; zero disables
			/// velocity-controlled DcStep.</param>
			[Register( 0x33, "VDCMIN" )]
			[Access( AccessMode.Write )]
			public sealed record RampDcStepMinimumVelocity( [Bits( 22, 8 ), Range( 0, 32767 )] ushort Threshold )
			{
				public uint EffectiveVelocity => ( uint )Threshold << 8;
				public uint ToRegister() => Pack( Threshold, 32767, 8, nameof( Threshold ) );
				public static RampDcStepMinimumVelocity FromRegister( uint value ) => new( ( ushort )( ( value >> 8 ) & 0x7FFF ) );
			}

			/// <summary>
			/// Configuration for reference switches, position latching, and stop behavior.
			/// </summary>
			/// <remarks>Do not combine soft stop with StallGuard stop. Enabling or clearing a stop can cause
			/// motion.</remarks>
			/// <param name="StopLeftEnabled">Enables the left reference switch as a stop input.</param>
			/// <param name="StopRightEnabled">Enables the right reference switch as a stop input.</param>
			/// <param name="LeftActiveLow">Sets the left reference switch input to be active low.</param>
			/// <param name="RightActiveLow">Sets the right reference switch input to be active low.</param>
			/// <param name="SwapLeftRight">Swaps the left and right reference switch functions.</param>
			/// <param name="LatchLeftActive">Enables position latching when the left reference switch becomes active.</param>
			/// <param name="LatchLeftInactive">Enables position latching when the left reference switch becomes inactive.</param>
			/// <param name="LatchRightActive">Enables position latching when the right reference switch becomes active.</param>
			/// <param name="LatchRightInactive">Enables position latching when the right reference switch becomes inactive.</param>
			/// <param name="LatchEncoder">Selects the encoder position for latching.</param>
			/// <param name="StallGuardStop">Enables stopping based on a StallGuard event.</param>
			/// <param name="SoftStop">Enables a controlled stop when a stop condition is triggered.</param>
			[Register( 0x34, "SW_MODE" )]
			[Access( AccessMode.ReadWrite )]
			public sealed record RampSwitchMode(
				[Bits( 0, 0 )] bool StopLeftEnabled,
				[Bits( 1, 1 )] bool StopRightEnabled,
				[Bits( 2, 2 )] bool LeftActiveLow,
				[Bits( 3, 3 )] bool RightActiveLow,
				[Bits( 4, 4 )] bool SwapLeftRight,
				[Bits( 5, 5 )] bool LatchLeftActive,
				[Bits( 6, 6 )] bool LatchLeftInactive,
				[Bits( 7, 7 )] bool LatchRightActive,
				[Bits( 8, 8 )] bool LatchRightInactive,
				[Bits( 9, 9 )] bool LatchEncoder,
				[Bits( 10, 10 )] bool StallGuardStop,
				[Bits( 11, 11 )] bool SoftStop )
			{
				public uint ToRegister() =>
					  Bit( StopLeftEnabled, 0 ) | 
					  Bit( StopRightEnabled, 1 ) | 
					  Bit( LeftActiveLow, 2 ) | 
					  Bit( RightActiveLow, 3 ) | 
					  Bit( SwapLeftRight, 4 ) | 
					  Bit( LatchLeftActive, 5 ) | 
					  Bit( LatchLeftInactive, 6 ) | 
					  Bit( LatchRightActive, 7 ) | 
					  Bit( LatchRightInactive, 8 ) | 
					  Bit( LatchEncoder, 9 ) | 
					  Bit( StallGuardStop, 10 ) | 
					  Bit( SoftStop, 11 );
				public static RampSwitchMode FromRegister( uint value ) => new(
					IsSet( value, 0 ), 
					IsSet( value, 1 ), 
					IsSet( value, 2 ), 
					IsSet( value, 3 ), 
					IsSet( value, 4 ), 
					IsSet( value, 5 ),
					IsSet( value, 6 ), 
					IsSet( value, 7 ), 
					IsSet( value, 8 ), 
					IsSet( value, 9 ), 
					IsSet( value, 10 ), 
					IsSet( value, 11 ) );
			}

			/// <summary>
			/// Events in RAMP_STAT that are cleared by writing 1 to the corresponding bit.
			/// </summary>
			/// <remarks>Combine values to clear multiple events.</remarks>
			[Flags]
			public enum RampClearEvents : uint
			{
				None = 0,
				LeftLatch = 1u << 2,
				RightLatch = 1u << 3,
				StallGuardStop = 1u << 6,
				PositionReached = 1u << 7,
				SecondMove = 1u << 12
			}

			/// <summary>
			/// Represents a snapshot of ramp, switch, and event status from RAMP_STAT.
			/// </summary>
			/// <remarks>Bits 2, 3, 6, 7, and 12 are write-one-to-clear; switch stop events at bits 4 and 5 are
			/// read-only. Clearing StallGuardStop may restart the motor. Polling StallGuardActive can miss short
			/// events.</remarks>
			/// <param name="LeftSwitchActive">Indicates whether the left switch is active.</param>
			/// <param name="RightSwitchActive">Indicates whether the right switch is active.</param>
			/// <param name="LeftLatch">Indicates whether a left-switch event is latched.</param>
			/// <param name="RightLatch">Indicates whether a right-switch event is latched.</param>
			/// <param name="LeftStop">Indicates whether a left-switch stop event occurred.</param>
			/// <param name="RightStop">Indicates whether a right-switch stop event occurred.</param>
			/// <param name="StallGuardStop">Indicates whether StallGuard stopped the motor.</param>
			/// <param name="PositionReachedEvent">Indicates whether the position-reached event occurred.</param>
			/// <param name="VelocityReached">Indicates whether the target velocity was reached.</param>
			/// <param name="PositionReached">Indicates whether the target position was reached.</param>
			/// <param name="VelocityZero">Indicates whether the motor velocity is zero.</param>
			/// <param name="ZeroWaitActive">Indicates whether the zero-velocity wait period is active.</param>
			/// <param name="SecondMove">Indicates whether a second move is in progress.</param>
			/// <param name="StallGuardActive">Indicates whether StallGuard is currently active.</param>
			[Register( 0x35, "RAMP_STAT" )]
			[Access( AccessMode.ReadWrite )]
			public sealed record RampStatus(
				[Bits( 0, 0 )] bool LeftSwitchActive,
				[Bits( 1, 1 )] bool RightSwitchActive,
				[Bits( 2, 2 )] bool LeftLatch,
				[Bits( 3, 3 )] bool RightLatch,
				[Bits( 4, 4 )] bool LeftStop,
				[Bits( 5, 5 )] bool RightStop,
				[Bits( 6, 6 )] bool StallGuardStop,
				[Bits( 7, 7 )] bool PositionReachedEvent,
				[Bits( 8, 8 )] bool VelocityReached,
				[Bits( 9, 9 )] bool PositionReached,
				[Bits( 10, 10 )] bool VelocityZero,
				[Bits( 11, 11 )] bool ZeroWaitActive,
				[Bits( 12, 12 )] bool SecondMove,
				[Bits( 13, 13 )] bool StallGuardActive )
			{
				public static RampStatus FromRegister( uint value ) => new(
					IsSet( value, 0 ), IsSet( value, 1 ), IsSet( value, 2 ), IsSet( value, 3 ), IsSet( value, 4 ), IsSet( value, 5 ),
					IsSet( value, 6 ), IsSet( value, 7 ), IsSet( value, 8 ), IsSet( value, 9 ), IsSet( value, 10 ), IsSet( value, 11 ),
					IsSet( value, 12 ), IsSet( value, 13 ) );

				/// <summary>
				/// Creates a write-one-to-clear mask for the selected events.
				/// </summary>
				/// <remarks>Clearing StallGuardStop may release the motor and resume motion.</remarks>
				/// <param name="events">The events to include in the clear mask.</param>
				/// <returns>A write-one-to-clear mask containing the selected events.</returns>
				/// <exception cref="ArgumentOutOfRangeException">Thrown when events contains unsupported flags.</exception>
				public static uint CreateClearMask( RampClearEvents events )
				{
					const uint valid = 0x10CC;
					uint value = ( uint )events;
					if( ( value & ~valid ) != 0 ) throw new ArgumentOutOfRangeException( nameof( events ) );
					return value;
				}
			}

			/// <summary>
			/// Represents the signed X actual position latched on an enabled reference-switch event.
			/// </summary>
			/// <param name="Position">The latched position.</param>
			[Register( 0x36, "XLATCH" )]
			[Access( AccessMode.Read )]
			public sealed record RampLatchedPosition( [Bits( 31, 0 )] int Position )
			{
				public static RampLatchedPosition FromRegister( uint value ) => new( unchecked( ( int )value ) );
			}

			/// <summary>
			/// Validates and returns a ramp value.
			/// </summary>
			/// <param name="value">The ramp value.</param>
			/// <param name="maximum">The maximum permitted ramp value.</param>
			/// <param name="name">The name of the parameter.</param>
			/// <returns>The validated ramp value.</returns>
			/// <exception cref="ArgumentOutOfRangeException">Thrown when the ramp value exceeds the maximum.</exception>
			private static uint PackRampValue( uint value, uint maximum, string name )
			{
				if( value > maximum ) throw new ArgumentOutOfRangeException( name );
				return value;
			}

		}
	}
}
