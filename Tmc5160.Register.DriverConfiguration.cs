using System;
using HomeLabsOne.Reflection.Attributes;

namespace HomeLabsOne.Unified.Drivers.Motion
{
	public sealed partial class Tmc5160
	{
		public static partial class Register
		{
			#region GCONF (0x00)
			/// <summary>Global configuration of the motion controller and motor driver.</summary>
			/// <remarks>
			/// DIAG0 stall and DIAG1 stall select STEP and DIR output respectively in
			/// internal motion-controller mode. Enable StealthChop only at standstill
			/// with IHOLD equal to IRUN. Test mode is not intended for normal use.
			/// </remarks>
			[Register( 0x00, "GCONF" )]
			[Access( AccessMode.ReadWrite )]
			public sealed record GlobalConfiguration(
				[Bits( 0, 0 )] bool Recalibrate,
				[Bits( 1, 1 )] bool FastStandstill,
				[Bits( 2, 2 )] bool EnablePwmMode,
				[Bits( 3, 3 ), ResetDefault( true )] bool MultiStepFilter,
				[Bits( 4, 4 )] bool InvertDirection,
				[Bits( 5, 5 )] bool Diag0Error,
				[Bits( 6, 6 )] bool Diag0OvertemperatureWarning,
				[Bits( 7, 7 )] bool Diag0StallOrStep,
				[Bits( 8, 8 )] bool Diag1StallOrDirection,
				[Bits( 9, 9 )] bool Diag1Index,
				[Bits( 10, 10 )] bool Diag1OnState,
				[Bits( 11, 11 )] bool Diag1StepsSkipped,
				[Bits( 12, 12 )] bool Diag0PushPull,
				[Bits( 13, 13 )] bool Diag1PushPull,
				[Bits( 14, 14 )] bool SmallHysteresis,
				[Bits( 15, 15 )] bool StopEnable,
				[Bits( 16, 16 )] bool DirectMode,
				[Bits( 17, 17 )] bool TestMode )
			{
				public uint ToRegister() =>
					  ConfigurationBit( Recalibrate, 0 ) | ConfigurationBit( FastStandstill, 1 )
					| ConfigurationBit( EnablePwmMode, 2 ) | ConfigurationBit( MultiStepFilter, 3 )
					| ConfigurationBit( InvertDirection, 4 ) | ConfigurationBit( Diag0Error, 5 )
					| ConfigurationBit( Diag0OvertemperatureWarning, 6 ) | ConfigurationBit( Diag0StallOrStep, 7 )
					| ConfigurationBit( Diag1StallOrDirection, 8 ) | ConfigurationBit( Diag1Index, 9 )
					| ConfigurationBit( Diag1OnState, 10 ) | ConfigurationBit( Diag1StepsSkipped, 11 )
					| ConfigurationBit( Diag0PushPull, 12 ) | ConfigurationBit( Diag1PushPull, 13 )
					| ConfigurationBit( SmallHysteresis, 14 ) | ConfigurationBit( StopEnable, 15 )
					| ConfigurationBit( DirectMode, 16 ) | ConfigurationBit( TestMode, 17 );

				public static GlobalConfiguration FromRegister( uint value ) => new(
					ConfigurationIsSet( value, 0 ), ConfigurationIsSet( value, 1 ), ConfigurationIsSet( value, 2 ),
					ConfigurationIsSet( value, 3 ), ConfigurationIsSet( value, 4 ), ConfigurationIsSet( value, 5 ),
					ConfigurationIsSet( value, 6 ), ConfigurationIsSet( value, 7 ), ConfigurationIsSet( value, 8 ),
					ConfigurationIsSet( value, 9 ), ConfigurationIsSet( value, 10 ), ConfigurationIsSet( value, 11 ),
					ConfigurationIsSet( value, 12 ), ConfigurationIsSet( value, 13 ), ConfigurationIsSet( value, 14 ),
					ConfigurationIsSet( value, 15 ), ConfigurationIsSet( value, 16 ), ConfigurationIsSet( value, 17 ) );
			}
			#endregion

			#region GSTAT (0x01)
			/// <summary>Global status snapshot. Its three flags are cleared by writing ones.</summary>
			/// <remarks>A driver error can only be cleared when the temperature is below the limit.</remarks>
			[Register( 0x01, "GSTAT" )]
			[Access( AccessMode.ReadWrite )]
			public sealed record GlobalStatus(
				[Bits( 0, 0 )] bool Reset,
				[Bits( 1, 1 )] bool DriverError,
				[Bits( 2, 2 )] bool ChargePumpUndervoltage )
			{
				public static GlobalStatus FromRegister( uint value ) => new(
					ConfigurationIsSet( value, 0 ), ConfigurationIsSet( value, 1 ), ConfigurationIsSet( value, 2 ) );

				/// <summary>Builds a write-one-to-clear mask for explicitly selected flags.</summary>
				public static uint CreateClearMask( GlobalStatusFlags flags )
				{
					uint value = unchecked( ( uint )flags );
					if( ( value & ~7u ) != 0 ) throw new ArgumentOutOfRangeException( nameof( flags ) );
					return value;
				}
			}
			#endregion

			#region IFCNT (0x02)
			/// <summary>Successful UART write counter; wraps modulo 256 and is disabled in SPI mode.</summary>
			[Register( 0x02, "IFCNT" )]
			[Access( AccessMode.Read )]
			public sealed record InterfaceTransmissionCount( [Bits( 7, 0 )] byte Count )
			{
				public static InterfaceTransmissionCount FromRegister( uint value ) => new( ( byte )( value & 0xFF ) );
			}
			#endregion

			#region NODECONF (0x03)
			/// <summary>UART node address and reply delay setting.</summary>
			/// <remarks>
			/// NEXTADDR increments the node address. The documented address range is 0..253.
			/// Delay settings 0 and 1 are not allowed with multiple nodes.
			/// </remarks>
			[Register( 0x03, "NODECONF" )]
			[Access( AccessMode.Write )]
			public sealed record NodeConfiguration(
				[Bits( 7, 0 ), Range( 0, 253 ), ResetDefault( ( byte )0 )] byte Address,
				[Bits( 11, 8 ), Range( 0, 15 )] byte SendDelay )
			{
				/// <summary>UART reply delay expressed in bit times.</summary>
				public int SendDelayBitTimes => SendDelay <= 1 ? 8 : ( ( SendDelay / 2 ) * 2 + 1 ) * 8;

				public uint ToRegister()
				{
					if( Address > 253 ) throw new ArgumentOutOfRangeException( nameof( Address ) );
					if( SendDelay > 15 ) throw new ArgumentOutOfRangeException( nameof( SendDelay ) );
					return Address | ( ( uint )SendDelay << 8 );
				}

				public static NodeConfiguration FromRegister( uint value ) => new(
					( byte )( value & 0xFF ), ( byte )( ( value >> 8 ) & 0x0F ) );
			}
			#endregion

			#region IOIN / OUTPUT (0x04)
			/// <summary>Physical input pin levels and digital version; DRV_ENN is active low.</summary>
			[Register( 0x04, "IOIN" )]
			[Access( AccessMode.Read )]
			public sealed record InputState(
				[Bits( 0, 0 )] bool ReferenceLeftOrStep,
				[Bits( 1, 1 )] bool ReferenceRightOrDirection,
				[Bits( 2, 2 )] bool EncoderBOrDcEnable,
				[Bits( 3, 3 )] bool EncoderAOrDcInput,
				[Bits( 4, 4 )] bool DriverEnablePinHigh,
				[Bits( 5, 5 )] bool EncoderNOrDcOutput,
				[Bits( 6, 6 )] bool StepDirectionMode,
				[Bits( 7, 7 )] bool SwitchComparator,
				[Bits( 31, 24 )] byte Version )
			{
				public static InputState FromRegister( uint value ) => new(
					ConfigurationIsSet( value, 0 ), ConfigurationIsSet( value, 1 ), ConfigurationIsSet( value, 2 ),
					ConfigurationIsSet( value, 3 ), ConfigurationIsSet( value, 4 ), ConfigurationIsSet( value, 5 ),
					ConfigurationIsSet( value, 6 ), ConfigurationIsSet( value, 7 ), ( byte )( value >> 24 ) );
			}

			/// <summary>UART-mode polarity of the SDO_CFG0 next-address output.</summary>
			[Register( 0x04, "OUTPUT" )]
			[Access( AccessMode.Write )]
			public sealed record OutputConfiguration( [Bits( 0, 0 ), ResetDefault( true )] bool High )
			{
				public uint ToRegister() => ConfigurationBit( High, 0 );
				public static OutputConfiguration FromRegister( uint value ) => new( ConfigurationIsSet( value, 0 ) );
			}
			#endregion

			#region X_COMPARE (0x05)
			/// <summary>Position comparison value for the SWP_DIAG1 position strobe.</summary>
			[Register( 0x05, "X_COMPARE" )]
			[Access( AccessMode.Write )]
			public sealed record PositionComparison( [Bits( 31, 0 )] int Position )
			{
				public uint ToRegister() => unchecked( ( uint )Position );
				public static PositionComparison FromRegister( uint value ) => new( unchecked( ( int )value ) );
			}
			#endregion

			#region OTP_PROG (0x06)
			/// <summary>Raw OTP programming command. Setting the magic byte to 0xBD enables programming.</summary>
			/// <remarks>
			/// Programming permanently sets one bit; it cannot clear bits. Byte selection must
			/// be zero. Bits 0..4 contain factory clock calibration and should not be altered.
			/// Allow at least 10 ms per bit and verify with OTP_READ. Reading OTP_PROG refreshes
			/// the OTP read data after programming. No programming sequence is performed here.
			/// </remarks>
			[Register( 0x06, "OTP_PROG" )]
			[Access( AccessMode.Write )]
			public sealed record OtpProgramming(
				[Bits( 2, 0 ), Range( 0, 7 )] byte BitIndex,
				[Bits( 5, 4 ), Range( 0, 0 )] byte ByteIndex,
				[Bits( 15, 8 )] byte Magic )
			{
				public bool ProgrammingEnabled => Magic == 0xBD;

				public uint ToRegister()
				{
					if( BitIndex > 7 ) throw new ArgumentOutOfRangeException( nameof( BitIndex ) );
					if( ByteIndex != 0 ) throw new ArgumentOutOfRangeException( nameof( ByteIndex ) );
					return BitIndex | ( ( uint )Magic << 8 );
				}

				public static OtpProgramming FromRegister( uint value ) => new(
					( byte )( value & 7 ), ( byte )( ( value >> 4 ) & 3 ), ( byte )( ( value >> 8 ) & 0xFF ) );
			}
			#endregion

			#region OTP_READ (0x07)
			/// <summary>OTP memory contents and the programmed startup defaults.</summary>
			/// <remarks>ClockTrim is factory programmed and varies by device.</remarks>
			[Register( 0x07, "OTP_READ" )]
			[Access( AccessMode.Read )]
			public sealed record OtpRead(
				[Bits( 4, 0 ), Range( 0, 31 )] byte ClockTrim,
				[Bits( 5, 5 )] bool HighShortDetectionLevel,
				[Bits( 6, 6 )] bool ShortBrakeBeforeMake,
				[Bits( 7, 7 )] bool ShortBlankTime )
			{
				public int DefaultShortDetectionLevel => HighShortDetectionLevel ? 12 : 6;
				public int DefaultBrakeBeforeMakeClocks => ShortBrakeBeforeMake ? 2 : 4;
				public int DefaultBlankTimeClocks => ShortBlankTime ? 24 : 36;

				public static OtpRead FromRegister( uint value ) => new(
					( byte )( value & 31 ), ConfigurationIsSet( value, 5 ),
					ConfigurationIsSet( value, 6 ), ConfigurationIsSet( value, 7 ) );
			}
			#endregion

			#region FACTORY_CONF (0x08)
			/// <summary>Internal clock trim; the reset value is factory programmed in OTP.</summary>
			[Register( 0x08, "FACTORY_CONF" )]
			[Access( AccessMode.ReadWrite )]
			public sealed record FactoryConfiguration( [Bits( 4, 0 ), Range( 0, 31 )] byte ClockTrim )
			{
				public uint ToRegister()
				{
					if( ClockTrim > 31 ) throw new ArgumentOutOfRangeException( nameof( ClockTrim ) );
					return ClockTrim;
				}

				public static FactoryConfiguration FromRegister( uint value ) => new( ( byte )( value & 31 ) );
			}
			#endregion

			#region SHORT_CONF (0x09)
			/// <summary>
			/// Short-circuit detection configuration.
			///
			/// Register:
			/// SHORT_CONF (0x09)
			/// </summary>
			[Register( 0x09, "SHORT_CONF" )]
			[Access( AccessMode.Write )]
			public sealed record ShortConfiguration(
				[Bits(3, 0)]
				ShortToVsDetectorLevel ShortToVsDetectorLevel,

				[Bits(11, 8)]
				ShortToGndDetectorLevel ShortToGndDetectorLevel,

				[Bits(17, 16)]
				ShortFilter ShortFilter,

				[Bits(18, 18)]
				ShortDetectionDelay ShortDelay )
			{
				public uint ToRegister() =>
					  ( ( uint )ShortToVsDetectorLevel << 0 )
					| ( ( uint )ShortToGndDetectorLevel << 8 )
					| ( ( uint )ShortFilter << 16 )
					| ( ( uint )ShortDelay << 18 );

				public static ShortConfiguration FromRegister( uint value ) => new(
					new ShortToVsDetectorLevel(  ( byte )( ( value >> 0 ) & 0x0F ) ),
					new ShortToGndDetectorLevel( ( byte )( ( value >> 8 ) & 0x0F ) ),
					  ( ShortFilter )( ( value >> 16 ) & 0x03 ),
					  ( ShortDetectionDelay )( ( value >> 18 ) & 0x01 )
					);
			}

			/// <summary>
			/// Short-to-VS detection threshold for low-side MOSFETs.
			///
			/// Lower values increase sensitivity.
			/// Higher values reduce sensitivity.
			///
			/// Note:
			/// Values 1..3 are not recommended because the voltage drop
			/// across the sense resistor may trigger false detection during
			/// normal operation.
			/// </summary>
			public readonly record struct ShortToVsDetectorLevel
			{
				public byte Value { get; }

				public ShortToVsDetectorLevel( byte value )
				{
					if( value > 15 )
					{
						throw new ArgumentOutOfRangeException( nameof( value ) );
					}

					Value = value;
				}

				public bool IsRecommended => Value >= 4;

				public static ShortToVsDetectorLevel Default => new( 6 );

				public static implicit operator byte( ShortToVsDetectorLevel value ) => value.Value;
			}

			/// <summary>
			/// Short-to-GND detection threshold for high-side MOSFETs.
			///
			/// Lower values increase sensitivity.
			/// Higher values reduce sensitivity.
			///
			/// Attention:
			/// Values below 6 are not recommended for operation above 52V,
			/// because false detections may occur.
			/// </summary>
			public readonly record struct ShortToGndDetectorLevel
			{
				public byte Value { get; }

				public ShortToGndDetectorLevel( byte value )
				{
					if( value > 15 )
					{
						throw new ArgumentOutOfRangeException( nameof( value ) );
					}

					Value = value;
				}

				public bool IsRecommendedForHighVoltage =>	Value >= 6;

				public static ShortToGndDetectorLevel Default => new( 6 );

				public static implicit operator byte( ShortToGndDetectorLevel value ) => value.Value;
			}

			/// <summary>
			/// <i>SHORTFILTER</i>
			/// Spike filtering bandwidth for short detection 0 (lowest, 100ns), 1 (1µs), 2 (2µs) 3 (3µs)
			/// </summary>
			/// <remarks>
			/// Hint: A good PCB layout will allow using setting 0.
			/// Increase value, if erroneous short detection occurs.
			/// (Reset Default = %01)
			/// </remarks>
			public enum ShortFilter
			{
				Low100ns = 0,
				Medium1us = 1,
				High2us = 2,
				Maximum3us = 3
			}

			/// <summary>
			/// <i>SHORTDELAY</i>
			/// Short-circuit detection delay.
			/// </summary>
			/// <remarks>
			/// 0=750ns: normal, 1=1500ns: high
			/// The short detection delay shall cover the bridge switching time. 
			/// 0 will work for most applications. ( Reset Default = 0 )
			/// </remarks>
			public enum ShortDetectionDelay
			{
				Normal750ns = 0,
				High1500ns = 1
			}
			#endregion

			#region DRV_CONF (0x0A)
			/// <summary>
			/// External MOSFET bridge driver configuration.
			///
			/// Controls:
			/// - Brake-before-make dead time
			/// - Overtemperature shutdown threshold
			/// - Gate driver current strength
			/// - Sense amplifier input filtering
			///
			/// These settings should be adapted to:
			/// - MOSFET gate charge
			/// - PCB layout quality
			/// - Supply voltage
			/// - Required EMC behavior
			///
			/// Register:
			/// DRV_CONF (0x0A)
			/// </summary>
			[Register( 0x0A, "DRV_CONF" )]
			[Access( AccessMode.Write )]
			public sealed record DriverConfiguration(
				[Bits(4, 0)]
				BreakBeforeMakeDelay BreakBeforeMakeDelay,

				[Bits(11, 8)]
				BrakeBeforeMakeTime BrakeBeforeMakeTime,

				[Bits(17, 16)]
				OverTemperatureThreshold OverTemperatureThreshold,

				[Bits(19, 18)]
				DriverStrength DriverStrength,

				[Bits(21, 20)]
				SenseAmplifierFilter SenseAmplifierFilter )
			{
				public uint ToRegister() =>
					  ( ( uint )BreakBeforeMakeDelay.Value << 0 )
					| ( ( uint )BrakeBeforeMakeTime << 8 )
					| ( ( uint )OverTemperatureThreshold << 16 )
					| ( ( uint )DriverStrength << 18 )
					| ( ( uint )SenseAmplifierFilter << 20 );

				public static DriverConfiguration FromRegister( uint value ) => new(
					new BreakBeforeMakeDelay( ( byte )( ( value >> 0 ) & 0x1F ) ),
					  ( BrakeBeforeMakeTime )( ( value >> 8 ) & 0x0F ),
					  ( OverTemperatureThreshold )( ( value >> 16 ) & 0x03 ),
					  ( DriverStrength )( ( value >> 18 ) & 0x03 ),
					  ( SenseAmplifierFilter )( ( value >> 20 ) & 0x03 )
					);
			}


			/// <summary>
			/// Brake-before-make delay.
			///
			/// Defines the analog dead time inserted between disabling
			/// one MOSFET and enabling its complementary MOSFET.
			///
			/// Valid register range:
			/// 0..31
			///
			/// Datasheet reference:
			/// 0  = shortest delay (~100ns)
			/// 16 = medium delay   (~200ns)
			/// 24 = longest recommended delay (~375ns)
			///
			/// Values above 24 are technically representable but not
			/// documented by the manufacturer.
			///
			/// Note:
			/// BBMTIME and BBMCLKS interact.
			/// The longer delay becomes effective.
			///
			/// Recommendation:
			/// Choose the lowest setting safely covering the switching
			/// event and add approximately 30% timing margin.
			///
			/// Values >= 24 are generally not recommended.
			/// Prefer BBMCLKS for longer dead times.
			/// </summary>
			public readonly record struct BreakBeforeMakeDelay
			{
				public byte Value { get; }

				public BreakBeforeMakeDelay( byte value )
				{
					if( value > 31 )
					{
						throw new ArgumentOutOfRangeException( nameof( value ) );
					}

					Value = value;
				}

				public bool IsRecommended => Value < 24;

				public static BreakBeforeMakeDelay Default => new( 0 );

				public static implicit operator byte( BreakBeforeMakeDelay value ) => value.Value;

				public override string ToString() => Value.ToString();
			}

			/// <summary>
			/// Brake-before-make time.
			///
			/// Defines the minimum dead time inserted between disabling
			/// one MOSFET and enabling its complementary MOSFET.
			///
			/// Prevents shoot-through currents inside the external bridge.
			///
			/// Note:
			/// BBMTIME and BBMCLKS interact.
			/// The longer dead time becomes effective.
			///
			/// Recommendation:
			/// Use the smallest value providing reliable switching.
			/// Excessive dead time increases body diode conduction losses.
			/// </summary>
			public enum BrakeBeforeMakeTime
			{
				Clock0 = 0,
				Clock1 = 1,
				Clock2 = 2,
				Clock3 = 3,
				Clock4 = 4,
				Clock5 = 5,
				Clock6 = 6,
				Clock7 = 7,
				Clock8 = 8,
				Clock9 = 9,
				Clock10 = 10,
				Clock11 = 11,
				Clock12 = 12,
				Clock13 = 13,
				Clock14 = 14,
				Clock15 = 15
			}

			/// <summary>
			/// Overtemperature threshold for automatic bridge shutdown.
			///
			/// When the selected threshold is reached, the driver stage
			/// disables the external MOSFET bridge.
			///
			/// Automatic recovery becomes possible after cooling down
			/// to approximately 120°C or the OTPW threshold.
			///
			/// Lower thresholds improve MOSFET protection but reduce
			/// the usable thermal operating range.
			/// </summary>
			public enum OverTemperatureThreshold
			{
				Celsius150 = 0,
				Celsius143 = 1,
				Celsius136 = 2,
				Celsius120 = 3
			}

			/// <summary>
			/// Gate driver current strength.
			///
			/// Determines how aggressively the TMC5160 charges and
			/// discharges MOSFET gates.
			///
			/// Higher settings:
			/// - Faster switching
			/// - Higher EMI
			/// - More ringing
			/// - Greater risk of overshoot
			///
			/// Lower settings:
			/// - Lower EMI
			/// - Cleaner switching
			/// - Potentially insufficient for large MOSFETs
			///
			/// Recommendation:
			/// Select the lowest setting still achieving
			/// switching slopes below approximately 100ns.
			/// </summary>
			public enum DriverStrength
			{
				Weak = 0,

				/// <summary>
				/// Weak drive with temperature compensation.
				/// Increased strength above OTPW level.
				/// </summary>
				WeakWithTemperatureCompensation = 1,

				Medium = 2,

				Strong = 3
			}

			/// <summary>
			/// Sense amplifier input filter.
			///
			/// Suppresses ringing and coupling between both motor phases.
			///
			/// Higher values improve robustness against switching noise
			/// generated by the opposite bridge.
			///
			/// Trade-off:
			/// Increased filtering also increases measurement latency.
			///
			/// Recommendation:
			/// Increase only when chopper noise or phase cross-coupling
			/// becomes visible in the current sensing path.
			/// </summary>
			public enum SenseAmplifierFilter
			{
				/// <summary>
				/// 100ns filter constant.
				/// Best bandwidth.
				/// </summary>
				Low100ns = 0,

				/// <summary>
				/// 200ns filter constant.
				/// Good default choice.
				/// </summary>
				Medium200ns = 1,

				/// <summary>
				/// 300ns filter constant.
				/// Increased noise suppression.
				/// </summary>
				High300ns = 2,

				/// <summary>
				/// 400ns filter constant.
				/// Maximum noise suppression.
				/// </summary>
				Maximum400ns = 3
			}
			#endregion

			#region GLOBAL_SCALER (0x0B)
			/// <summary>Global motor-current scale; zero selects full scale.</summary>
			/// <remarks>Values 1..31 are not allowed for operation; values above 128 are recommended.</remarks>
			[Register( 0x0B, "GLOBAL_SCALER" )]
			[Access( AccessMode.Write )]
			public sealed record GlobalCurrentScaler( [Bits( 7, 0 ), ResetDefault( ( byte )0 )] byte Value )
			{
				/// <summary>The effective numerator of the current scale with denominator 256.</summary>
				public int ScaleNumerator => Value == 0 ? 256 : Value;
				public bool IsAllowed => Value == 0 || Value >= 32;
				public bool IsRecommended => Value == 0 || Value > 128;

				public uint ToRegister()
				{
					if( !IsAllowed ) throw new ArgumentOutOfRangeException( nameof( Value ) );
					return Value;
				}

				public static GlobalCurrentScaler FromRegister( uint value ) => new( ( byte )( value & 0xFF ) );
			}
			#endregion

			#region OFFSET_READ (0x0C)
			/// <summary>Signed current-sense offset calibration results for motor phases A and B.</summary>
			[Register( 0x0C, "OFFSET_READ" )]
			[Access( AccessMode.Read )]
			public sealed record CurrentSenseOffsets( [Bits( 7, 0 )] sbyte PhaseB, [Bits( 15, 8 )] sbyte PhaseA )
			{
				public static CurrentSenseOffsets FromRegister( uint value ) => new(
					unchecked( ( sbyte )( byte )value ), unchecked( ( sbyte )( byte )( value >> 8 ) ) );
			}
			#endregion

			private static uint ConfigurationBit( bool value, int bit ) => value ? 1u << bit : 0;
			private static bool ConfigurationIsSet( uint value, int bit ) => ( value & ( 1u << bit ) ) != 0;
		}
	}
}
