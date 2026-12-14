using System;
using HomeLabsOne.Reflection.Attributes;

namespace HomeLabsOne.Unified.Drivers.Motion
{
	public sealed partial class Tmc5160
	{
		public static partial class Register
		{
			#region SHORT_CONF (0x09)
			/// <summary>
			/// Short-circuit detection configuration.
			///
			/// Register:
			/// SHORT_CONF (0x09)
			/// </summary>
			[Register( 0x09, "SHORT_CONF" )]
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
		}
	}
}
