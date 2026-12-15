using System;
using HomeLabsOne.Reflection.Attributes;

namespace HomeLabsOne.Unified.Drivers.Motion
{
	public sealed partial class Tmc5160
	{
		public static partial class Register
		{
			#region IHOLD_IRUN (0x10)
			/// <summary>Standstill and run current settings and current-reduction delay.</summary>
			/// <remarks>
			/// The current scale is (setting + 1) / 32 before global scaling. With
			/// StealthChop, IHOLD=0 also permits a configured freewheel or coil-short
			/// standstill mode. After standstill and TPOWERDOWN, HoldDelay selects
			/// 0 for an immediate reduction or 1..15 multiples of 2^18 clock cycles
			/// per current reduction step. IRUN 16..31 is recommended for best
			/// microstepping performance.
			/// </remarks>
			[Register( 0x10, "IHOLD_IRUN" )]
			[Access( AccessMode.Write )]
			public sealed record MotorCurrentConfiguration(
				[Bits( 4, 0 ), Range( 0, 31 )] byte HoldCurrent,
				[Bits( 12, 8 ), Range( 0, 31 ), RecommendedRange( 16, 31 )] byte RunCurrent,
				[Bits( 19, 16 ), Range( 0, 15 )] byte HoldDelay )
			{
				/// <summary>Programmed clock cycles per current-reduction step.</summary>
				public uint HoldDelayClockCycles => ( uint )HoldDelay * 262144u;

				public uint ToRegister() =>
					  VelocityField( HoldCurrent, 31, 0, nameof( HoldCurrent ) ) | 
					  VelocityField( RunCurrent, 31, 8, nameof( RunCurrent ) ) | 
					  VelocityField( HoldDelay, 15, 16, nameof( HoldDelay ) );

				public static MotorCurrentConfiguration FromRegister( uint value ) => new(
					( byte )( value & 31 ), 
					( byte )( ( value >> 8 ) & 31 ), 
					( byte )( ( value >> 16 ) & 15 ) );
			}
			#endregion

			#region TPOWERDOWN (0x11)
			/// <summary>
			/// Specifies the delay after standstill before current reduction begins, in units of 2^18 clock cycles.
			/// </summary>
			/// <remarks>A value of at least 2 is required for automatic tuning of PWM_OFS_AUTO.</remarks>
			/// <param name="Value">The delay value, from 0 to 255.</param>
			[Register( 0x11, "TPOWERDOWN" )]
			[Access( AccessMode.Write )]
			public sealed record PowerDownDelay( [Bits( 7, 0 ), ResetDefault( ( byte )10 )] byte Value )
			{
				public static PowerDownDelay Default => new( 10 );
				public uint ClockCycles => ( uint )Value * 262144u;
				public bool AllowsAutomaticOffsetTuning => Value >= 2;
				public uint ToRegister() => Value;
				public static PowerDownDelay FromRegister( uint value ) => new( ( byte )( value & 0xFF ) );
			}
			#endregion

			#region TSTEP (0x12)
			/// <summary>
			/// Measured interval in clock cycles between 1/256 microsteps.
			/// </summary>
			/// <remarks>
			/// The maximum value is reported at standstill or on measurement overflow;
			/// it does not distinguish between them. In DcStep mode this instantaneous
			/// measurement need not represent the motor's mean velocity. Threshold
			/// comparisons have hardware hysteresis controlled by GCONF.
			/// </remarks>
			[Register( 0x12, "TSTEP" )]
			[Access( AccessMode.Read )]
			public sealed record MeasuredStepTime( [Bits( 19, 0 ), Range( 0, 1048575 )] uint ClockCycles )
			{
				public bool IsSaturated => ClockCycles == 0xFFFFF;
				public static MeasuredStepTime FromRegister( uint value ) => new( value & 0xFFFFF );
			}
			#endregion

			#region TPWMTHRS (0x13)
			/// <summary>
			/// StealthChop upper-velocity threshold as a 1/256-microstep interval in clocks.
			/// </summary>
			/// <remarks>
			/// Nominally TSTEP &gt;= Value enables StealthChop if configured and disables
			/// DcStep. Zero allows StealthChop without an upper-velocity threshold.
			/// Actual switching also depends on hysteresis and other settings.
			/// </remarks>
			[Register( 0x13, "TPWMTHRS" )]
			[Access( AccessMode.Write )]
			public sealed record PwmVelocityThreshold( [Bits( 19, 0 ), Range( 0, 1048575 )] uint Value )
			{
				public uint ToRegister() => VelocityField( Value, 0xFFFFF, 0, nameof( Value ) );
				public static PwmVelocityThreshold FromRegister( uint value ) => new( value & 0xFFFFF );
			}
			#endregion

			#region TCOOLTHRS (0x14)
			/// <summary>
			/// CoolStep and StallGuard lower-velocity threshold, expressed as a step interval in clocks.
			/// </summary>
			/// <remarks>
			/// Nominally CoolStep is enabled when TCOOLTHRS &gt;= TSTEP &gt;= THIGH,
			/// if configured; the configured stall stop and output are enabled when
			/// TCOOLTHRS &gt;= TSTEP. Hysteresis and other settings affect switching.
			/// </remarks>
			[Register( 0x14, "TCOOLTHRS" )]
			[Access( AccessMode.Write )]
			public sealed record CoolStepVelocityThreshold( [Bits( 19, 0 ), Range( 0, 1048575 )] uint Value )
			{
				public uint ToRegister() => VelocityField( Value, 0xFFFFF, 0, nameof( Value ) );
				public static CoolStepVelocityThreshold FromRegister( uint value ) => new( value & 0xFFFFF );
			}
			#endregion

			#region THIGH (0x15)
			/// <summary>
			/// High-velocity threshold as a 1/256-microstep interval in clocks.
			/// </summary>
			/// <remarks>
			/// Nominally TSTEP &lt;= THIGH disables CoolStep and StealthChop and can
			/// enable the configured high-velocity chopper or fullstep modes. Stall
			/// detection is temporarily disabled during the transition. Hardware
			/// hysteresis and other settings affect actual switching.
			/// </remarks>
			[Register( 0x15, "THIGH" )]
			[Access( AccessMode.Write )]
			public sealed record HighVelocityThreshold( [Bits( 19, 0 ), Range( 0, 1048575 )] uint Value )
			{
				public uint ToRegister() => VelocityField( Value, 0xFFFFF, 0, nameof( Value ) );
				public static HighVelocityThreshold FromRegister( uint value ) => new( value & 0xFFFFF );
			}
			#endregion

			/// <summary>
			/// Validates a value and shifts it into a velocity field.
			/// </summary>
			/// <param name="value">The unsigned value to shift.</param>
			/// <param name="maximum">The maximum allowed value.</param>
			/// <param name="shift">The number of bit positions to shift.</param>
			/// <param name="name">The name of the parameter that failed validation.</param>
			/// <returns>The shifted unsigned value.</returns>
			/// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="value"/> exceeds <paramref name="maximum"/>.</exception>
			private static uint VelocityField( uint value, uint maximum, int shift, string name )
			{
				if( value > maximum ) 
					throw new ArgumentOutOfRangeException( name );

				return value << shift;
			}
		}
	}
}
