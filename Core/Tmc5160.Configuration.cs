#nullable enable
using System;

namespace HomeLabsOne.Unified.Drivers.Motion
{
	/// <summary>
	/// Validated configuration intent for motor current, chopper mode and a positioning ramp.
	/// Creating a configuration never communicates with the device.
	/// </summary>
	/// <remarks>
	/// This is not a complete hardware configuration: chopper timing, PWM tuning, motor current
	/// calculation, hardware compatibility and the safe order of register writes require further work.
	/// </remarks>
	[Serializable]
	public sealed class Tmc5160Configuration
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="Tmc5160Configuration"/> class.
		/// </summary>
		/// <param name="motor">The motor settings.</param>
		/// <param name="driver">The driver settings.</param>
		/// <param name="motion">The positioning settings.</param>
		private Tmc5160Configuration( MotorSettings motor, DriverSettings driver, PositioningSettings motion )
		{
			Motor = motor;
			Driver = driver;
			Motion = motion;
		}

		public MotorSettings Motor { get; }
		public DriverSettings Driver { get; }
		public PositioningSettings Motion { get; }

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
			internal DriverSettings( ChopperMode mode ) { Mode = mode; }
			public ChopperMode Mode { get; }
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
			public Tmc5160Configuration Build()
			{
				if( motor == null || driver == null || motion == null )
					throw new InvalidOperationException( "Motor, driver and motion settings are required." );

				return new Tmc5160Configuration( 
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
			private byte runCurrentScale = 0;
			private byte holdCurrentScale = 0;
			private byte holdDelay = 0;
			private byte globalScaler = 0;

			/// <summary>
			/// Sets the motor's run current scale.
			/// </summary>
			/// <param name="value">The run current scale, from 0 to 31.</param>
			/// <returns>The current MotorBuilder instance.</returns>
			public MotorBuilder RunCurrentScale( byte value ) { CheckMaximum( value, 31, nameof( value ) ); runCurrentScale = value; return this; }

			/// <summary>
			/// Sets the motor's hold current scale.
			/// </summary>
			/// <param name="value">The hold current scale, from 0 to 31.</param>
			/// <returns>The current MotorBuilder instance.</returns>
			public MotorBuilder HoldCurrentScale( byte value ) { CheckMaximum( value, 31, nameof( value ) ); holdCurrentScale = value; return this; }

			/// <summary>
			/// Sets the motor's hold delay.
			/// </summary>
			/// <param name="value">The hold delay, from 0 to 15.</param>
			/// <returns>The current MotorBuilder instance.</returns> 
			public MotorBuilder HoldDelay( byte value ) { CheckMaximum( value, 15, nameof( value ) ); holdDelay = value; return this; }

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

				return this;
			}

			/// <summary>
			/// Creates motor settings from the configured current scales, hold delay, and global scaler.
			/// </summary>
			/// <returns>The configured motor settings.</returns>
			/// <exception cref="InvalidOperationException">Required settings are missing: run current scale, hold current scale, hold delay, or global scaler.</exception>
			internal MotorSettings Build()
			{
				if( runCurrentScale == 0 || 
					holdCurrentScale == 0 || 
					holdDelay == 0 || 
					globalScaler == 0 )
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

				return new DriverSettings( mode );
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
}
