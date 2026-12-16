#nullable enable
using System;

namespace HomeLabsOne.Unified.Drivers.Motion
{
	public sealed partial class Tmc5160
	{
		/// <summary>
		/// Validated configuration intent for motor current, chopper mode and a positioning ramp.
		/// Creating a configuration never communicates with the device.
		/// </summary>
		/// <remarks>
		/// This is not necessarily a complete hardware configuration: the caller must select and verify
		/// chopper timing, motor current and all remaining settings for the hardware.
		/// </remarks>
		public sealed class Configuration
		{
			/// <summary>
			/// Initializes a new instance of the <see cref="Tmc5160Configuration"/> class.
			/// </summary>
			/// <param name="motor">The motor settings.</param>
			/// <param name="driver">The driver settings.</param>
			/// <param name="motion">The positioning settings.</param>
			private Configuration( MotorSettings motor, DriverSettings driver, PositioningSettings motion )
			{
				Motor = motor;
				Driver = driver;
				Motion = motion;
			}

			public MotorSettings Motor { get; }
			public DriverSettings Driver { get; }
			public PositioningSettings Motion { get; }

			/// <summary>Applies current, SpreadCycle mode and ramp settings without enabling the driver.</summary>
			/// <remarks>The caller must hold DRV_ENN high, provide exclusive access and a verified write callback.
			/// Chopper timing and other board-specific settings must be supplied or configured separately. On failure the device
			/// may be partially configured; leave it disabled and reinitialize. StealthChop requires a separately
			/// verified standstill transition and tuning and is not applied by this method.</remarks>
			public void Apply( ITransport transport, Action<byte, uint> writeVerified )
			{
				if( transport == null ) throw new ArgumentNullException( nameof( transport ) );
				if( writeVerified == null ) throw new ArgumentNullException( nameof( writeVerified ) );
				if( Driver.Mode != ChopperMode.SpreadCycle )
					throw new NotSupportedException( "StealthChop requires a separately configured and verified mode transition and tuning." );

				var input = Register.Typed.Input.Read( transport );
				var status = Register.Typed.GlobalStatus.Read( transport );
				var mode = Register.Typed.RampMode.Read( transport );
				var position = Register.Typed.ActualPosition.Read( transport );
				var target = Register.Typed.TargetPosition.Read( transport );
				var global = Driver.Global ?? Register.Typed.GlobalConfiguration.Read( transport );
				var chopper = Driver.Chopper ?? Register.Typed.Chopper.Read( transport );
				if( ( Driver.Global != null && global.EnablePwmMode ) || global.DirectMode || global.TestMode || chopper.ConstantOffTimeMode )
					throw new InvalidOperationException( "The selected GCONF and CHOPCONF are incompatible with SpreadCycle positioning." );
				if( Driver.Chopper != null ) Driver.Chopper.ToRegister();
				if( Driver.CoolStep != null ) Driver.CoolStep.ToRegister();
				if( Driver.Switches != null ) Driver.Switches.ToRegister();
				if( input.Version != 0x30 || !input.DriverEnablePinHigh || input.StepDirectionMode ||
					status.Reset || status.DriverError || status.ChargePumpUndervoltage ||
					mode.Mode != Register.RampOperatingMode.Positioning ||
					Register.Typed.ActualVelocity.Read( transport ).Velocity != 0 || position.Position != target.Position )
					throw new InvalidOperationException( "Configuration requires a disabled driver, clear status and a stationary positioning ramp." );

				Register.Typed.GlobalScaler.Write( writeVerified, new Register.GlobalCurrentScaler( Motor.GlobalScaler ) );
				Register.Typed.MotorCurrent.Write( writeVerified, new Register.MotorCurrentConfiguration( Motor.HoldCurrentScale, Motor.RunCurrentScale, Motor.HoldDelay ) );
				if( Driver.PowerDown != null ) Register.Typed.PowerDown.Write( writeVerified, Driver.PowerDown );
				if( Driver.CoolStep != null ) Register.Typed.CoolStep.Write( writeVerified, Driver.CoolStep );
				if( Driver.Switches != null ) Register.Typed.SwitchMode.Write( writeVerified, Driver.Switches );
				if( Driver.Chopper != null ) Register.Typed.Chopper.Write( writeVerified, Driver.Chopper );
				var updatedGlobal = global with { EnablePwmMode = false };
				Register.Typed.GlobalConfiguration.Write( writeVerified, updatedGlobal );
				WriteRamp( Motion, writeVerified );
				if( Register.Typed.GlobalConfiguration.Read( transport ) != updatedGlobal ||
					( Driver.Chopper != null && Register.Typed.Chopper.Read( transport ) != Driver.Chopper ) ||
					( Driver.Switches != null && Register.Typed.SwitchMode.Read( transport ) != Driver.Switches ) )
					throw new InvalidOperationException( "Readable configuration registers did not match the requested settings." );
				input = Register.Typed.Input.Read( transport );
				status = Register.Typed.GlobalStatus.Read( transport );
				if( input.Version != 0x30 || !input.DriverEnablePinHigh || input.StepDirectionMode ||
					status.Reset || status.DriverError || status.ChargePumpUndervoltage ||
					Register.Typed.RampMode.Read( transport ).Mode != Register.RampOperatingMode.Positioning ||
					Register.Typed.ActualVelocity.Read( transport ).Velocity != 0 ||
					Register.Typed.ActualPosition.Read( transport ).Position != position.Position ||
					Register.Typed.TargetPosition.Read( transport ).Position != position.Position )
					throw new InvalidOperationException( "Device state changed while applying the configuration." );
			}

			internal static void WriteRamp( PositioningSettings r, Action<byte, uint> write )
			{
				Register.Typed.StartVelocity.Write( write, new Register.RampStartVelocity( r.StartVelocity ) );
				Register.Typed.FirstAcceleration.Write( write, new Register.RampFirstAcceleration( r.FirstAcceleration ) );
				Register.Typed.TransitionVelocity.Write( write, new Register.RampTransitionVelocity( r.TransitionVelocity ) );
				Register.Typed.MaximumAcceleration.Write( write, new Register.RampMaximumAcceleration( r.MaximumAcceleration ) );
				Register.Typed.MaximumVelocity.Write( write, new Register.RampMaximumVelocity( r.MaximumVelocity ) );
				Register.Typed.MaximumDeceleration.Write( write, new Register.RampMaximumDeceleration( r.MaximumDeceleration ) );
				Register.Typed.FirstDeceleration.Write( write, new Register.RampFirstDeceleration( r.FirstDeceleration ) );
				Register.Typed.StopVelocity.Write( write, new Register.RampStopVelocity( r.StopVelocity ) );
				Register.Typed.ZeroWait.Write( write, new Register.RampZeroWait( r.ZeroWait ) );
			}

			public static Builder Create() => new Builder();

			public enum ChopperMode
			{
				SpreadCycle,
				StealthChop
			}

			/// <summary>
			/// Contains the raw current-scale settings for a motor.
			/// </summary>
			/// <remarks>The scale values are not currents in amperes. A GlobalScaler value of zero denotes full scale
			/// (256/256). HoldDelay is measured in multiples of 2^18 clock cycles per current-reduction step.</remarks>
			public sealed class MotorSettings
			{
				/// <summary>
				/// Initializes a <see cref="MotorSettings"/> instance with current and scaling settings.
				/// </summary>
				/// <param name="runCurrentScale">The run-current scale.</param>
				/// <param name="holdCurrentScale">The hold-current scale.</param>
				/// <param name="holdDelay">The delay before applying the hold current.</param>
				/// <param name="globalScaler">The global current scaler.</param>
				internal MotorSettings( byte runCurrentScale, byte holdCurrentScale, byte holdDelay, byte globalScaler )
				{
					RunCurrentScale = runCurrentScale;
					HoldCurrentScale = holdCurrentScale;
					HoldDelay = holdDelay;
					GlobalScaler = globalScaler;
				}

				public byte RunCurrentScale { get; }
				public byte HoldCurrentScale { get; }
				/// <summary>IHOLDDELAY, in multiples of 2^18 clock cycles per current reduction step.</summary>
				public byte HoldDelay { get; }
				/// <summary>GLOBAL_SCALER; zero denotes full scale (256/256).</summary>
				public byte GlobalScaler { get; }
			}

			/// <summary>
			/// Provides the desired chopper mode for the driver.
			/// </summary>
			/// <remarks>Selecting a mode does not tune or enable the driver.</remarks>
			public sealed class DriverSettings
			{
				internal DriverSettings( ChopperMode mode, Register.GlobalConfiguration? global, Register.ChopperConfiguration? chopper,
					Register.PowerDownDelay? powerDown, Register.CoolStepConfiguration? coolStep, Register.RampSwitchMode? switches )
				{
					Mode = mode; Global = global; Chopper = chopper; PowerDown = powerDown; CoolStep = coolStep; Switches = switches;
				}
				public ChopperMode Mode { get; }
				public Register.GlobalConfiguration? Global { get; }
				public Register.ChopperConfiguration? Chopper { get; }
				public Register.PowerDownDelay? PowerDown { get; }
				public Register.CoolStepConfiguration? CoolStep { get; }
				public Register.RampSwitchMode? Switches { get; }
			}

			/// <summary>
			/// Raw positioning ramp fields. Velocity units are microsteps per 2^24 clock periods;
			/// acceleration units are microsteps per (2^41 / fCLK squared).
			/// </summary>
			public sealed class PositioningSettings
			{
				/// <summary>
				/// Initializes positioning settings for velocity, acceleration, deceleration, and zero-wait behavior.
				/// </summary>
				/// <param name="startVelocity">The velocity at the start of positioning.</param>
				/// <param name="stopVelocity">The velocity at which positioning stops.</param>
				/// <param name="transitionVelocity">The velocity used when transitioning between positioning phases.</param>
				/// <param name="firstAcceleration">The acceleration used during the initial acceleration phase.</param>
				/// <param name="maximumAcceleration">The maximum acceleration.</param>
				/// <param name="maximumDeceleration">The maximum deceleration.</param>
				/// <param name="firstDeceleration">The deceleration used during the initial deceleration phase.</param>
				/// <param name="maximumVelocity">The maximum velocity.</param>
				/// <param name="zeroWait">The wait duration at zero velocity.</param>
				internal PositioningSettings(
					uint startVelocity,
					uint stopVelocity,
					uint transitionVelocity,
					ushort firstAcceleration,
					ushort maximumAcceleration,
					ushort maximumDeceleration,
					ushort firstDeceleration,
					uint maximumVelocity,
					ushort zeroWait )
				{
					StartVelocity = startVelocity;
					StopVelocity = stopVelocity;
					TransitionVelocity = transitionVelocity;
					FirstAcceleration = firstAcceleration;
					MaximumAcceleration = maximumAcceleration;
					MaximumDeceleration = maximumDeceleration;
					FirstDeceleration = firstDeceleration;
					MaximumVelocity = maximumVelocity;
					ZeroWait = zeroWait;
				}

				public uint StartVelocity { get; }
				public uint StopVelocity { get; }
				public uint TransitionVelocity { get; }
				public ushort FirstAcceleration { get; }
				public ushort MaximumAcceleration { get; }
				public ushort MaximumDeceleration { get; }
				public ushort FirstDeceleration { get; }
				public uint MaximumVelocity { get; }
				/// <summary>TZEROWAIT in units of 512 clock periods.</summary>
				public ushort ZeroWait { get; }
			}

			/// <summary>
			/// Builds a TMC5160 configuration from motor, driver, and motion settings.
			/// </summary>
			/// <remarks>Configure all three settings before calling <see cref="Build"/>.</remarks>
			public sealed class Builder
			{
				private MotorBuilder motor = null!;
				private DriverBuilder driver = null!;
				private PositioningBuilder motion = null!;

				/// <summary>
				/// Configures the motor using the specified builder.
				/// </summary>
				/// <param name="configure">The action that configures the motor builder.</param>
				/// <returns>The current builder.</returns>
				/// <exception cref="ArgumentNullException">Thrown when <paramref name="configure"/> is <see langword="null"/>.</exception>
				public Builder WithMotor( Action<MotorBuilder> configure )
				{
					if( configure == null )
					{
						throw new ArgumentNullException( nameof( configure ) );
					}

					var value = new MotorBuilder();

					configure( value );

					motor = value;

					return this;
				}

				/// <summary>
				/// Configures the driver.
				/// </summary>
				/// <param name="configure">The action that configures the driver.</param>
				/// <returns>The builder instance.</returns>
				/// <exception cref="ArgumentNullException">The action is null.</exception>
				public Builder WithDriver( Action<DriverBuilder> configure )
				{
					if( configure == null )
						throw new ArgumentNullException( nameof( configure ) );

					var value = new DriverBuilder();

					configure( value );

					driver = value;

					return this;
				}

				/// <summary>
				/// Configures motion positioning settings.
				/// </summary>
				/// <param name="configure">An action that configures the motion positioning settings.</param>
				/// <returns>The current builder instance.</returns>
				/// <exception cref="ArgumentNullException">Thrown when <paramref name="configure"/> is <see langword="null"/>.</exception>
				public Builder WithMotion( Action<PositioningBuilder> configure )
				{
					if( configure == null )
						throw new ArgumentNullException( nameof( configure ) );

					var value = new PositioningBuilder();

					configure( value );

					motion = value;

					return this;
				}

				/// <summary>
				/// Validates the configuration and returns an immutable snapshot.
				/// </summary>
				/// <exception cref="InvalidOperationException">A required setting or a valid positioning combination is missing.</exception>
				public Configuration Build()
				{
					if( motor == null || driver == null || motion == null )
						throw new InvalidOperationException( "Motor, driver and motion settings are required." );

					return new Configuration(
						motor.Build(),
						driver.Build(),
						motion.Build() );
				}
			}

			/// <summary>
			/// Builds motor settings by configuring the current scales, hold delay, and global scaler.
			/// </summary>
			/// <remarks>All four settings are required. Run and hold current scales must be between 0 and 31, hold delay
			/// between 0 and 15, and global scaler must be 0 or between 32 and 255.</remarks>
			public sealed class MotorBuilder
			{
				private byte runCurrentScale;
				private byte holdCurrentScale;
				private byte holdDelay;
				private byte globalScaler;
				private bool hasRunCurrentScale, hasHoldCurrentScale, hasHoldDelay, hasGlobalScaler;

				/// <summary>
				/// Sets the motor's run current scale.
				/// </summary>
				/// <param name="value">The run current scale, from 0 to 31.</param>
				/// <returns>The current MotorBuilder instance.</returns>
				public MotorBuilder RunCurrentScale( byte value ) { CheckMaximum( value, 31, nameof( value ) ); runCurrentScale = value; hasRunCurrentScale = true; return this; }

				/// <summary>
				/// Sets the motor's hold current scale.
				/// </summary>
				/// <param name="value">The hold current scale, from 0 to 31.</param>
				/// <returns>The current MotorBuilder instance.</returns>
				public MotorBuilder HoldCurrentScale( byte value ) { CheckMaximum( value, 31, nameof( value ) ); holdCurrentScale = value; hasHoldCurrentScale = true; return this; }

				/// <summary>
				/// Sets the motor's hold delay.
				/// </summary>
				/// <param name="value">The hold delay, from 0 to 15.</param>
				/// <returns>The current MotorBuilder instance.</returns> 
				public MotorBuilder HoldDelay( byte value ) { CheckMaximum( value, 15, nameof( value ) ); holdDelay = value; hasHoldDelay = true; return this; }

				/// <summary>
				/// Sets the motor's global scaler.
				/// </summary>
				/// <param name="value">The global scaler, must be 0 or between 32 and 255.</param>
				/// <returns>The current MotorBuilder instance.</returns>
				public MotorBuilder GlobalScaler( byte value )
				{
					if( value != 0 && value < 32 )
						throw new ArgumentOutOfRangeException( nameof( value ), "GLOBAL_SCALER must be zero or between 32 and 255." );

					globalScaler = value;
					hasGlobalScaler = true;

					return this;
				}

				/// <summary>
				/// Creates motor settings from the configured current scales, hold delay, and global scaler.
				/// </summary>
				/// <returns>The configured motor settings.</returns>
				/// <exception cref="InvalidOperationException">Required settings are missing: run current scale, hold current scale, hold delay, or global scaler.</exception>
				internal MotorSettings Build()
				{
					if( !hasRunCurrentScale || !hasHoldCurrentScale || !hasHoldDelay || !hasGlobalScaler )
						throw new InvalidOperationException( "Run current, hold current, hold delay and global scaler are required." );

					return new MotorSettings( runCurrentScale, holdCurrentScale, holdDelay, globalScaler );
				}
			}

			/// <summary>
			/// Configures the chopper mode for a driver.
			/// </summary>
			/// <remarks>Call <see cref="UseSpreadCycle"/> or <see cref="UseStealthChop"/> to select a mode before
			/// building the driver settings.</remarks>
			public sealed class DriverBuilder
			{
				/// <summary>
				/// Stores whether a chopper mode has been configured.
				/// </summary>
				private bool modeConfigured;

				/// <summary>
				/// Stores the configured chopper mode.
				/// </summary>
				private ChopperMode mode;
				private Register.GlobalConfiguration? global;
				private Register.ChopperConfiguration? chopper;
				private Register.PowerDownDelay? powerDown;
				private Register.CoolStepConfiguration? coolStep;
				private Register.RampSwitchMode? switches;

				public DriverBuilder WithGlobalConfiguration( Register.GlobalConfiguration value ) { global = value ?? throw new ArgumentNullException( nameof( value ) ); return this; }
				public DriverBuilder WithChopper( Register.ChopperConfiguration value ) { chopper = value ?? throw new ArgumentNullException( nameof( value ) ); return this; }
				public DriverBuilder WithPowerDown( Register.PowerDownDelay value ) { powerDown = value ?? throw new ArgumentNullException( nameof( value ) ); return this; }
				public DriverBuilder WithCoolStep( Register.CoolStepConfiguration value ) { coolStep = value ?? throw new ArgumentNullException( nameof( value ) ); return this; }
				public DriverBuilder WithSwitchMode( Register.RampSwitchMode value ) { switches = value ?? throw new ArgumentNullException( nameof( value ) ); return this; }

				/// <summary>
				/// Configures the driver to use the spread-cycle chopper mode.
				/// </summary>
				/// <returns>The current <see cref="DriverBuilder"/> instance.</returns>
				public DriverBuilder UseSpreadCycle()
				{
					mode = ChopperMode.SpreadCycle;

					modeConfigured = true;

					return this;
				}

				/// <summary>
				/// Configures the driver to use StealthChop mode.
				/// </summary>
				/// <returns>The current builder instance.</returns>
				public DriverBuilder UseStealthChop()
				{
					mode = ChopperMode.StealthChop;

					modeConfigured = true;

					return this;
				}

				/// <summary>
				/// Builds driver settings from the configured chopper mode.
				/// </summary>
				/// <returns>The configured <see cref="DriverSettings"/>.</returns>
				/// <exception cref="InvalidOperationException">Thrown when no chopper mode is configured.</exception>
				internal DriverSettings Build()
				{
					if( !modeConfigured )
						throw new InvalidOperationException( "A chopper mode is required." );

					return new DriverSettings( mode, global, chopper, powerDown, coolStep, switches );
				}
			}

			/// <summary>
			/// Builds positioning settings from velocity, acceleration, deceleration, and zero-wait parameters.
			/// </summary>
			/// <remarks>Maximum velocity, maximum acceleration, maximum deceleration, and first deceleration must be set
			/// to nonzero values before the settings can be built.</remarks>
			public sealed class PositioningBuilder
			{
				private uint startVelocity;
				private uint stopVelocity = 10;
				private uint transitionVelocity;
				private ushort firstAcceleration;
				private ushort maximumAcceleration;
				private ushort maximumDeceleration;
				private ushort firstDeceleration;
				private uint maximumVelocity;
				private ushort zeroWait;

				/// <summary>
				/// Sets the starting velocity.
				/// </summary>
				/// <param name="value">The starting velocity, from 0 through 262143.</param>
				/// <returns>The current builder.</returns>
				public PositioningBuilder StartVelocity( uint value )
				{
					CheckMaximum( value, 262143, nameof( value ) );

					startVelocity = value;

					return this;
				}

				/// <summary>
				/// Sets the velocity threshold used to stop motion.
				/// </summary>
				/// <param name="value">The stop velocity, from 0 through 262143.</param>
				/// <returns>The current builder instance.</returns>
				public PositioningBuilder StopVelocity( uint value ) { CheckMaximum( value, 262143, nameof( value ) ); stopVelocity = value; return this; }

				/// <summary>
				/// Sets the transition velocity.
				/// </summary>
				/// <param name="value">The transition velocity, up to 1,048,575.</param>
				/// <returns>The current <see cref="PositioningBuilder"/> instance.</returns>
				public PositioningBuilder TransitionVelocity( uint value )
				{
					CheckMaximum( value, 1048575, nameof( value ) );
					transitionVelocity = value;
					return this;
				}

				/// <summary>
				/// Sets the first acceleration value.
				/// </summary>
				/// <param name="value">The first acceleration value.</param>
				/// <returns>The current builder.</returns>
				public PositioningBuilder FirstAcceleration( ushort value )
				{
					firstAcceleration = value;
					return this;
				}

				/// <summary>
				/// 
				/// </summary>
				/// <param name="value"></param>
				/// <returns></returns>
				public PositioningBuilder MaximumAcceleration( ushort value )
				{
					maximumAcceleration = value;
					return this;
				}

				/// <summary>
				/// Sets the maximum deceleration for positioning.
				/// </summary>
				/// <param name="value">The maximum deceleration.</param>
				/// <returns>The current positioning builder.</returns>
				public PositioningBuilder MaximumDeceleration( ushort value )
				{
					maximumDeceleration = value;
					return this;
				}

				/// <summary>
				/// Sets the first deceleration value.
				/// </summary>
				/// <param name="value">The first deceleration value.</param>
				/// <returns>The current positioning builder.</returns>
				public PositioningBuilder FirstDeceleration( ushort value )
				{
					firstDeceleration = value;
					return this;
				}

				/// <summary>
				/// Sets the maximum velocity.
				/// </summary>
				/// <param name="value">The maximum velocity, from 0 through 8388096.</param>
				/// <returns>The current positioning builder.</returns>
				public PositioningBuilder MaximumVelocity( uint value )
				{
					CheckMaximum( value, 8388096, nameof( value ) );
					maximumVelocity = value;
					return this;
				}

				/// <summary>
				/// Sets the zero wait duration.
				/// </summary>
				/// <param name="value">The zero wait duration.</param>
				/// <returns>The current positioning builder.</returns>
				public PositioningBuilder ZeroWait( ushort value )
				{
					zeroWait = value;
					return this;
				}

				/// <summary>
				/// Builds the positioning settings from the configured velocity, acceleration, deceleration, and wait values.
				/// </summary>
				/// <returns>The configured positioning settings.</returns>
				/// <exception cref="InvalidOperationException">Required positioning values are missing or a positioning constraint is violated.</exception>
				internal PositioningSettings Build()
				{
					if( maximumVelocity == 0 || maximumAcceleration == 0 || maximumDeceleration == 0 || firstDeceleration == 0 )
						throw new InvalidOperationException( "Maximum velocity, maximum acceleration, maximum deceleration and first deceleration are required." );

					if( stopVelocity == 0 )
						throw new InvalidOperationException( "Positioning requires nonzero maximum velocity, acceleration, decelerations and stop velocity." );

					if( stopVelocity < startVelocity || maximumVelocity < startVelocity )
						throw new InvalidOperationException( "Stop velocity and maximum velocity must be at least the start velocity." );

					if( transitionVelocity != 0 && firstAcceleration == 0 )
						throw new InvalidOperationException( "A nonzero transition velocity requires a nonzero first acceleration." );

					return new PositioningSettings( startVelocity, stopVelocity, transitionVelocity, firstAcceleration,
						maximumAcceleration, maximumDeceleration, firstDeceleration, maximumVelocity, zeroWait );
				}
			}

			/// <summary>
			/// Checks that a value does not exceed a maximum.
			/// </summary>
			/// <param name="value">The value to check.</param>
			/// <param name="maximum">The maximum allowed value.</param>
			/// <param name="name">The name of the parameter.</param>
			/// <exception cref="ArgumentOutOfRangeException">Thrown if the value exceeds the maximum.</exception>
			private static void CheckMaximum( uint value, uint maximum, string name )
			{
				if( value > maximum ) throw new ArgumentOutOfRangeException( name );
			}
		}

		/// <summary>A reusable sequence of finite positioning moves. Building a scene performs no I/O.</summary>
		public sealed class Scene
		{
			private const int MaximumMoves = 1024;
			private readonly Move[] moves;

			private Scene( Move[] moves ) { this.moves = moves; }

			public static Builder Create() => new Builder();
			public int MoveCount => moves.Length;

			private sealed class Move
			{
				public Move( Configuration.PositioningSettings ramp, int position, bool relative )
				{
					Ramp = ramp;
					Position = position;
					Relative = relative;
				}

				public Configuration.PositioningSettings Ramp { get; }
				public int Position { get; }
				public bool Relative { get; }
			}

			/// <summary>Collects moves and ramp settings without communicating with the device.</summary>
			public sealed class Builder
			{
				private readonly System.Collections.Generic.List<Move> moves = new System.Collections.Generic.List<Move>();
				private Configuration.PositioningSettings? ramp;

				/// <summary>Uses the ramp for subsequent moves; the settings are in TMC5160 register units.</summary>
				public Builder WithRamp( Configuration.PositioningSettings settings )
				{
					ramp = settings ?? throw new ArgumentNullException( nameof( settings ) );
					return this;
				}

				/// <summary>Specifies a one-phase positioning ramp in raw TMC5160 register units.</summary>
				public Builder WithRamp( uint maximumVelocity, ushort acceleration, ushort deceleration )
				{
					if( maximumVelocity == 0 || maximumVelocity > 8388096 ) throw new ArgumentOutOfRangeException( nameof( maximumVelocity ) );
					if( acceleration == 0 ) throw new ArgumentOutOfRangeException( nameof( acceleration ) );
					if( deceleration == 0 ) throw new ArgumentOutOfRangeException( nameof( deceleration ) );
					ramp = new Configuration.PositioningSettings( 0, 10, 0, 0, acceleration, deceleration, deceleration, maximumVelocity, 0 );
					return this;
				}

				/// <summary>Calculates a one-phase ramp from nominal speed, ramp times, clock and motor resolution.</summary>
				/// <remarks>The clock and microstep resolution must match the hardware configuration. Timing is approximate.</remarks>
				public Builder WithRampTimes( double rpm, double accelerationSeconds, double decelerationSeconds,
					uint clockHz, uint fullStepsPerRevolution, ushort microstepsPerFullStep )
				{
					if( double.IsNaN( rpm ) || double.IsInfinity( rpm ) || rpm <= 0 ) throw new ArgumentOutOfRangeException( nameof( rpm ) );
					if( double.IsNaN( accelerationSeconds ) || double.IsInfinity( accelerationSeconds ) || accelerationSeconds <= 0 ) throw new ArgumentOutOfRangeException( nameof( accelerationSeconds ) );
					if( double.IsNaN( decelerationSeconds ) || double.IsInfinity( decelerationSeconds ) || decelerationSeconds <= 0 ) throw new ArgumentOutOfRangeException( nameof( decelerationSeconds ) );
					if( clockHz == 0 ) throw new ArgumentOutOfRangeException( nameof( clockHz ) );
					if( fullStepsPerRevolution == 0 ) throw new ArgumentOutOfRangeException( nameof( fullStepsPerRevolution ) );
					if( microstepsPerFullStep == 0 || microstepsPerFullStep > 256 || ( microstepsPerFullStep & ( microstepsPerFullStep - 1 ) ) != 0 )
						throw new ArgumentOutOfRangeException( nameof( microstepsPerFullStep ) );

					double speed = rpm * fullStepsPerRevolution * microstepsPerFullStep / 60.0;
					double velocity = Math.Round( speed * 16777216.0 / clockHz );
					double scale = 2199023255552.0 / ( (double)clockHz * clockHz );
					double accel = Math.Round( speed / accelerationSeconds * scale );
					double decel = Math.Round( speed / decelerationSeconds * scale );
					if( double.IsNaN( velocity ) || velocity < 1 || velocity > 8388096 ) throw new ArgumentOutOfRangeException( nameof( rpm ), "Velocity cannot be represented." );
					if( double.IsNaN( accel ) || accel < 1 || accel > 65535 ) throw new ArgumentOutOfRangeException( nameof( accelerationSeconds ), "Acceleration cannot be represented." );
					if( double.IsNaN( decel ) || decel < 1 || decel > 65535 ) throw new ArgumentOutOfRangeException( nameof( decelerationSeconds ), "Deceleration cannot be represented." );
					return WithRamp( (uint)velocity, (ushort)accel, (ushort)decel );
				}

				/// <summary>Moves to an absolute signed X coordinate, in configured microsteps.</summary>
				public Builder MoveTo( int position ) => Add( position, false );

				/// <summary>Moves by a signed number of configured microsteps relative to the actual position.</summary>
				public Builder MoveBy( int distance )
				{
					if( distance == 0 || distance == int.MinValue ) throw new ArgumentOutOfRangeException( nameof( distance ) );
					return Add( distance, true );
				}

				public Builder Forward( int microsteps )
				{
					if( microsteps <= 0 ) throw new ArgumentOutOfRangeException( nameof( microsteps ) );
					return MoveBy( microsteps );
				}

				public Builder Backward( int microsteps )
				{
					if( microsteps <= 0 ) throw new ArgumentOutOfRangeException( nameof( microsteps ) );
					return MoveBy( -microsteps );
				}

				/// <summary>Appends a finite group of moves the specified number of times.</summary>
				public Builder Repeat( int count, Action<Builder> configure )
				{
					if( count <= 0 || count > MaximumMoves ) throw new ArgumentOutOfRangeException( nameof( count ) );
					if( configure == null ) throw new ArgumentNullException( nameof( configure ) );
					var group = new Builder { ramp = ramp };
					configure( group );
					if( group.moves.Count == 0 ) throw new InvalidOperationException( "A repeated group must contain a move." );
					if( group.moves.Count > ( MaximumMoves - moves.Count ) / count ) throw new InvalidOperationException( "Scene contains too many moves." );
					for( int i = 0; i < count; i++ ) moves.AddRange( group.moves );
					ramp = group.ramp;
					return this;
				}

				public Scene Build()
				{
					if( moves.Count == 0 ) throw new InvalidOperationException( "A scene must contain at least one move." );
					return new Scene( moves.ToArray() );
				}

				private Builder Add( int value, bool relative )
				{
					if( ramp == null ) throw new InvalidOperationException( "Configure a ramp before adding a move." );
					if( moves.Count == MaximumMoves ) throw new InvalidOperationException( "Scene contains too many moves." );
					moves.Add( new Move( ramp, value, relative ) );
					return this;
				}
			}

			/// <summary>Information reported when the ramp generator reaches one scene target.</summary>
			public sealed class MoveResult
			{
				internal MoveResult( int index, int position, uint rampStatus ) { Index = index; Position = position; RampStatus = rampStatus; }
				public int Index { get; }
				public int Position { get; }
				public uint RampStatus { get; }
			}

			/// <summary>Executes each move synchronously using a preconfigured and enabled driver.</summary>
			/// <remarks>
			/// The caller owns initialization, exclusive access, verified writes, safety monitoring and disabling on failure.
			/// Position is ramp-generator position, not encoder feedback. A timeout does not stop the ramp generator.
			/// The deadline uses UTC time; a backward clock adjustment is also bounded by the polling limit.
			/// </remarks>
			public void Execute( ITransport transport, Action<byte, uint> writeVerified, Action checkSafety,
				int timeoutMilliseconds, Action<MoveResult>? onMoveCompleted = null )
			{
				if( transport == null ) throw new ArgumentNullException( nameof( transport ) );
				if( writeVerified == null ) throw new ArgumentNullException( nameof( writeVerified ) );
				if( checkSafety == null ) throw new ArgumentNullException( nameof( checkSafety ) );
				if( timeoutMilliseconds < 100 || timeoutMilliseconds > 600000 ) throw new ArgumentOutOfRangeException( nameof( timeoutMilliseconds ) );

				for( int i = 0; i < moves.Length; i++ )
				{
					checkSafety();
					uint actual = unchecked( (uint)Register.Typed.ActualPosition.Read( transport ).Position );
					if( Register.Typed.RampMode.Read( transport ).Mode != Register.RampOperatingMode.Positioning ||
						Register.Typed.ActualVelocity.Read( transport ).Velocity != 0 ||
						unchecked( (uint)Register.Typed.TargetPosition.Read( transport ).Position ) != actual )
						throw new InvalidOperationException( "Scene requires a stationary positioning ramp with target equal to actual position." );

					Move move = moves[i];
					uint target = move.Relative ? unchecked( actual + (uint)move.Position ) : unchecked( (uint)move.Position );
					if( unchecked( target - actual ) == 0x80000000u ) throw new InvalidOperationException( "The requested position is ambiguous across the 32-bit position wrap." );
					Configuration.WriteRamp( move.Ramp, writeVerified );
					checkSafety();
					Register.Typed.TargetPosition.Write( writeVerified, new Register.RampTargetPosition( unchecked( (int)target ) ) );
					DateTime deadline = DateTime.UtcNow.AddMilliseconds( timeoutMilliseconds );
					bool reached = false;
					for( int poll = 0; poll < timeoutMilliseconds / 20 + 1 && DateTime.UtcNow < deadline; poll++ )
					{
						System.Threading.Thread.Sleep( 20 );
						checkSafety();
						uint status = transport.ReadRegister( Register.Typed.RampStatus.Address );
						var rampStatus = Register.RampStatus.FromRegister( status );
						uint position = unchecked( (uint)Register.Typed.ActualPosition.Read( transport ).Position );
						if( rampStatus.PositionReached && rampStatus.VelocityZero && position == target )
						{
							onMoveCompleted?.Invoke( new MoveResult( i, unchecked( (int)position ), status ) );
							reached = true;
							break;
						}
					}
					if( !reached ) throw new TimeoutException( "Scene move " + i + " timed out before reaching its target." );
				}
			}
		}
	}
}
