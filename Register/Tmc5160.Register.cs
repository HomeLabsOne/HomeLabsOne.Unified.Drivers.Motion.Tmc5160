namespace HomeLabsOne.Unified.Drivers.Motion
{
	public sealed partial class Tmc5160
	{
		public static partial class Register
		{
			/// <summary>Typed read access to a register; raw access remains available through ITransport.</summary>
			public class Readable<T>
			{
				private readonly System.Func<uint, T> decode;
				internal Readable( byte address, System.Func<uint, T> decode ) { Address = address; this.decode = decode; }
				public byte Address { get; }
				public T Read( ITransport transport )
				{
					if( transport == null ) throw new System.ArgumentNullException( nameof( transport ) );
					return decode( transport.ReadRegister( Address ) );
				}
			}

			/// <summary>Typed write access; the caller selects native or verified write semantics.</summary>
			public class Writable<T>
			{
				private readonly System.Func<T, uint> encode;
				internal Writable( byte address, System.Func<T, uint> encode ) { Address = address; this.encode = encode; }
				public byte Address { get; }
				public void Write( System.Action<byte, uint> write, T value )
				{
					if( write == null ) throw new System.ArgumentNullException( nameof( write ) );
					if( value is null ) throw new System.ArgumentNullException( nameof( value ) );
					write( Address, encode( value ) );
				}
			}

			public sealed class ReadWritable<T> : Readable<T>
			{
				private readonly Writable<T> writer;
				internal ReadWritable( byte address, System.Func<uint, T> decode, System.Func<T, uint> encode ) : base( address, decode )
				{
					writer = new Writable<T>( address, encode );
				}
				public void Write( System.Action<byte, uint> write, T value ) => writer.Write( write, value );
			}

			/// <summary>Descriptors for the configuration, motion and diagnostic registers.</summary>
			public static class Typed
			{
				public static readonly ReadWritable<GlobalConfiguration> GlobalConfiguration = new( 0x00, Register.GlobalConfiguration.FromRegister, x => x.ToRegister() );
				public static readonly Readable<GlobalStatus> GlobalStatus = new( 0x01, Register.GlobalStatus.FromRegister );
				public static readonly Readable<InputState> Input = new( 0x04, InputState.FromRegister );
				public static readonly Writable<GlobalCurrentScaler> GlobalScaler = new( 0x0b, x => x.ToRegister() );
				public static readonly Writable<MotorCurrentConfiguration> MotorCurrent = new( 0x10, x => x.ToRegister() );
				public static readonly Writable<PowerDownDelay> PowerDown = new( 0x11, x => x.ToRegister() );
				public static readonly ReadWritable<RampMode> RampMode = new( 0x20, Register.RampMode.FromRegister, x => x.ToRegister() );
				public static readonly ReadWritable<RampActualPosition> ActualPosition = new( 0x21, RampActualPosition.FromRegister, x => x.ToRegister() );
				public static readonly Readable<RampActualVelocity> ActualVelocity = new( 0x22, RampActualVelocity.FromRegister );
				public static readonly Writable<RampStartVelocity> StartVelocity = new( 0x23, x => x.ToRegister() );
				public static readonly Writable<RampFirstAcceleration> FirstAcceleration = new( 0x24, x => x.ToRegister() );
				public static readonly Writable<RampTransitionVelocity> TransitionVelocity = new( 0x25, x => x.ToRegister() );
				public static readonly Writable<RampMaximumAcceleration> MaximumAcceleration = new( 0x26, x => x.ToRegister() );
				public static readonly Writable<RampMaximumVelocity> MaximumVelocity = new( 0x27, x => x.ToRegister() );
				public static readonly Writable<RampMaximumDeceleration> MaximumDeceleration = new( 0x28, x => x.ToRegister() );
				public static readonly Writable<RampFirstDeceleration> FirstDeceleration = new( 0x2a, x => x.ToRegister() );
				public static readonly Writable<RampStopVelocity> StopVelocity = new( 0x2b, x => x.ToRegister() );
				public static readonly Writable<RampZeroWait> ZeroWait = new( 0x2c, x => x.ToRegister() );
				public static readonly ReadWritable<RampTargetPosition> TargetPosition = new( 0x2d, RampTargetPosition.FromRegister, x => x.ToRegister() );
				public static readonly ReadWritable<RampSwitchMode> SwitchMode = new( 0x34, RampSwitchMode.FromRegister, x => x.ToRegister() );
				public static readonly Readable<RampStatus> RampStatus = new( 0x35, Register.RampStatus.FromRegister );
				public static readonly ReadWritable<ChopperConfiguration> Chopper = new( 0x6c, ChopperConfiguration.FromRegister, x => x.ToRegister() );
				public static readonly Writable<CoolStepConfiguration> CoolStep = new( 0x6d, x => x.ToRegister() );
				public static readonly Readable<MotorDriverStatus> DriverStatus = new( 0x6f, MotorDriverStatus.FromRegister );
				public static readonly Writable<PwmConfiguration> Pwm = new( 0x70, x => x.ToRegister() );
			}

			public enum GlobalConfigurationFlags
			{
				/// <summary>
				/// 0 = <i>recalibrate</i>
				/// </summary>
				/// <remarks>
				/// 1: Zero crossing recalibration during driver disable (via DRV_ENN or via TOFF setting)
				/// </remarks>
				Recalibrate = 0x00000001,

				/// <summary>
				/// 1 = <i>faststandstill</i>
				/// </summary>
				/// <remarks>
				/// Timeout for step execution until standstill detection.<br/>
				/// 1: Short time: 2^18 clocks<br/>
				/// 0: Normal time: 2^20 clocks
				/// </remarks>
				FastStandstill = 0x00000002,

				/// <summary>
				/// 2 = <i>en_pwm_mode</i>
				/// </summary>
				/// <remarks>
				/// 1: StealthChop voltage PWM mode enabled	(depending on velocity thresholds). 
				/// Switch from off to on state while in stand-still and at IHOLD =nominal IRUN current, only.
				/// </remarks>
				EnablePwmMode = 0x00000004,

				/// <summary>
				/// 3 = <i>multistep_filt</i>
				/// </summary>
				/// <remarks>
				/// 1: Enable step input filtering for StealthChop optimization with external step source(default = 1).
				/// </remarks>
				MultipleStepMode = 0x00000008,

				/// <summary>
				/// 4 = <i>shaft</i>
				/// </summary>
				/// <remarks>
				/// 1: Inverse motor direction
				/// </remarks>
				ShaftDirection = 0x00000010,

				/// <summary>
				/// 5 = <i>diag0_error</i> (only with SD_MODE=1)
				/// </summary>
				/// <remarks>
				/// 1: Enable DIAG0 active on driver errors:<br/>
				/// Over temperature (ot), short to GND( s2g )<br/>
				/// DIAG0 always shows the reset - status, i.e., is active low during reset condition.
				/// </remarks>
				Diag0PushPull = 0x00000020,

				/// <summary>
				/// 6 = <i>diag0_otpw</i> (only with SD_MODE=1)
				/// </summary>
				/// <remarks>
				/// 1: Enable DIAG0 active on driver over temperature prewarning (otpw)
				/// </remarks>
				Diag0Otpw = 0x00000040,

				/// <summary>
				/// 7 = <i>diag0_stall</i> (with SD_MODE=1)
				/// </summary>
				/// <remarks>
				/// 1: Enable DIAG0 active on motor stall (set TCOOLTHRS before using this feature)<br/><br/>
				/// <i>diag0_step</i> (with SD_MODE=0)<br/>
				/// 0: DIAG0 outputs interrupt signal<br/>
				/// 1: Enable DIAG0 as STEP output (half frequency, dual edge triggered) for external STEP/DIR driver
				/// </remarks>
				Diag0Stall = 0x00000080,

				/// <summary>
				/// 8 = <i>diag1_stall</i> (with SD_MODE=1)
				/// </summary>
				/// <remarks>
				/// 1: Enable DIAG1 active on motor stall (set TCOOLTHRS before using this feature)<br/><br/>
				/// <i>diag1_dir</i> (with SD_MODE=0)<br/>
				/// 0: DIAG1 outputs position compare signal<br/>
				/// 1: Enable DIAG1 as DIR output for external STEP/DIR driver
				/// </remarks>
				Diag1Stall = 0x00000100,

				/// <summary>
				/// 9 = <i>diag1_index</i> (only with SD_MODE=1)
				/// </summary>
				/// <remarks>
				/// 1: Enable DIAG1 active on index position (microstep look up table position 0)
				/// </remarks>
				Diag1Index = 0x00000200,

				/// <summary>
				/// 10 = <i>diag1_onstate</i> (only with SD_MODE=1)
				/// </summary>
				/// <remarks>
				/// 1: Enable DIAG1 active when chopper is on (for the coil which is in the second half of the fullstep)
				/// </remarks>
				Diag1OnState = 0x00000400,

				/// <summary>
				/// 11 = <i>diag1_steps_skipped</i> (only with SD_MODE=1)
				/// </summary>
				/// <remarks>
				/// 1: Enable output toggle when steps are skipped in DcStep mode (increment of LOST_STEPS). Do not enable in conjunction with other DIAG1 options.
				/// </remarks>
				Diag1StepsSkipped = 0x00000800,

				/// <summary>
				/// 12 = <i>diag0_int_pushpull</i>
				/// </summary>
				/// <remarks>
				/// 0: SWN_DIAG0 is open collector output( active low )<br/>
				/// 1: Enable SWN_DIAG0 push pull output( active high )
				/// </remarks>
				Diag0IntPushPull = 0x00001000,

				/// <summary>
				/// 13 = <i>diag1_poscomp_pushpull</i>
				/// </summary>
				/// <remarks>
				/// 0: SWP_DIAG1 is open collector output( active low )<br/>
				/// 1: Enable SWP_DIAG1 push pull output( active high )
				/// </remarks>
				Diag1PoscompPushPull = 0x00002000,

				/// <summary>
				/// 14 = <i>small_hysteresis</i>
				/// </summary>
				/// <remarks>
				/// 0: Hysteresis for step frequency comparison is 1 / 16<br/>
				/// 1: Hysteresis for step frequency comparison is 1/32
				/// </remarks>
				SmallHysteresis = 0x00004000,

				/// <summary>
				/// 15 = <i>stop_enable</i>
				/// </summary>
				/// <remarks>
				/// 0: Normal operation<br/>
				/// 1: Emergency stop: ENCA_DCIN stops the sequencer when tied high 
				/// (no steps become executed by the sequencer, motor goes to standstill state)
				/// </remarks>
				StopEnable = 0x00008000,

				/// <summary>
				/// 16 = <i>direct_mode</i>
				/// </summary>
				/// <remarks>
				/// 0: Normal operation<br/>
				/// 1: Motor coil currents and polarity directly programmed via serial interface: 
				/// Register XTARGET (0x2D) specifies signed coil A current( bits 8..0) 
				/// and coil B current( bits 24..16). In this mode, the current is scaled by IHOLD setting. 
				/// Velocity based current regulation of StealthChop is not available in this mode. 
				/// The automatic StealthChop current regulation will work only for low stepper motor velocities.
				/// </remarks>
				DirectMode = 0x00010000,

				/// <summary>
				/// 17 = <i>test_mode</i>
				/// </summary>
				/// <remarks>
				/// 0: Normal operation<br/>
				/// 1: Enable analog test output on pin ENCN_DCO.<br/>
				/// IHOLD[ 1..0 ] selects the function of ENCN_DCO: 0…2: T120, DAC, VDDH<br/><br/>
				/// <i>Hint: Not for user, set to 0 for normal operation!</i>
				/// </remarks>
				TestMode = 0x00020000
			}

			public enum GlobalStatusFlags
			{
				/// <summary>
				/// 1: Indicates that the IC has been reset. All registers have been cleared to reset values.
				/// </summary>
				Reset = 0x00000001,
				/// <summary>
				/// 1: Indicates, that the driver has been shut down due to overtemperature 
				/// or short circuit detection. Read DRV_STATUS for details.
				/// The flag can only be cleared when the temperature is below the limit again.
				/// </summary>
				DriverError = 0x00000002,
				/// <summary>
				/// 1: Indicates an undervoltage on the charge pump. 
				/// The driver is disabled during undervoltage. This flag is latched for information.
				/// </summary>
				UndervoltageChargePump = 0x00000004
			}

			public enum IoInputFlags : byte
			{
				/// <summary>
				/// REFL_STEP - State of the left reference switch input / STEP input.
				/// </summary>
				RefleftStep = 0x01,

				/// <summary>
				/// REFR_DIR - State of the right reference switch input / DIR input.
				/// </summary>
				RefRightStep = 0x02,

				/// <summary>
				/// Indicates that encoder B/DC step input enabling is active.
				/// </summary>
				/// <remarks>
				/// DCEN – Forces the driver to DcStep operation if high. 
				/// A velocity-based activation of DcStep is controlled by TPWMTHRS 
				/// when using StealthChop operation for low velocity settings.
				/// In this case, DcStep is disabled while in StealthChop mode, 
				/// i.e., at velocities below the StealthChop switching velocity.
				/// </remarks>
				EncoderBDcStepEnable = 0x04,

				/// <summary>
				/// Specifies that encoder ADC samples are driven by step input.
				/// </summary>
				/// <remarks>DCIN – Commands the driver to wait with step execution and to disable DCO. 
				/// This input can be used for synchronization of multiple drivers operating with DcStep.
				/// </remarks>
				EncoderADcStepInput = 0x08,

				/// <summary>
				/// Enables the driver.
				/// </summary>
				/// <remarks>
				/// The driver provides a negative active enable pin DRV_ENN to safely switch off all power MOSFETs. 
				/// This allows putting the motor into freewheeling. Further, it is a safe hardware function 
				/// whenever an emergency-stop not coupled to software is required. 
				/// Some applications may require the driver to be put into a state with active holding current 
				/// or with a passive braking mode. This is possible by programming the pin ENCA_DCIN 
				/// to act as a step disable function. Set GCONF flag stop_enable to activate this option. 
				/// Whenever ENCA_DCIN becomes pulled up, the motor will stop abruptly and go to the power down 
				/// state, as configured via IHOLD, IHOLDDELAY and StealthChop standstill options.
				/// Disabling the driver via DRV_ENN will require three clock cycles to safely switch off the driver.
				/// </remarks>
				DriverEnable = 0x10,

				/// <summary>
				/// Indicates the state of the DCO output (ENCN_DCO pin).
				///	</summary>
				/// <remarks>
				/// DCO – Informs the motion controller when motor is not ready to take a new step (low level).
				/// The motion controller shall react by delaying the next step until DCO becomes high. 
				/// The sequencer can buffer up to the effective number of microsteps per fullstep to allow 
				/// the motion controller to react to assertion of DCO. In case the motor is blocked 
				/// this wait situation can be terminated after a timeout by providing a long > 1024 clock 
				/// STEP input, or via the internal VDCMIN setting.
				/// </remarks>
				EncoderNDcOutput = 0x20,

				/// <summary>
				/// Selects SD mode.
				/// </summary>
				/// <remarks>
				/// 1: External step and dir source
				/// </remarks>
				SdMode = 0x40,

				/// <summary>
				/// Specifies switch comparator input.
				/// </summary>
				/// <remarks>
				/// Shows voltage difference of SWN and SWP. 
				/// Bring DIAG outputs to high level with pushpull disabled to test the comparator.
				/// </remarks>
				SwCompInput = 0x80
			}

			public static class General
			{
				/// <summary>
				/// GCONF - Global configuration flags for the TMC5160 driver.
				/// </summary>
				public const byte GlobalConfiguration = 0x00;

				/// <summary>
				/// GSTAT - Gets the address of the global status register.
				/// </summary>
				/// <remarks>
				/// (Re-Write with ‘1’ bit to clear respective flags)
				/// </remarks>
				public const byte GlobalStatus = 0x01;

				/// <summary>
				/// IFCNT - Interface transmission counter.
				/// </summary>
				/// <remarks>
				/// This register becomes incremented with each successful UART interface write access. 
				/// It can be read out to check the serial transmission for lost data. 
				/// Read accesses do not change the content. Disabled in SPI operation. 
				/// The counter wraps around from 255 to 0.
				/// </remarks>
				public const byte InterfaceTransmissionCounter = 0x02;

				/// <summary>
				/// NODECONF - Node address and UART send delay configuration.
				/// </summary>
				public const byte NodeConfiguration = 0x03;

				/// <summary>
				/// IOIN - Reads the state of the input pins and the IC version.
				/// </summary>
				public const byte Input = 0x04;

				/// <summary>
				/// OUTPUT - Sets the output polarity in UART mode.
				/// </summary>
				/// <remarks>
				/// Shares address 0x04 with the read-only IOIN register.
				/// </remarks>
				public const byte Output = 0x04;

				/// <summary>
				/// X_COMPARE - Position comparison value for the motion controller position strobe.
				/// </summary>
				public const byte PositionCompare = 0x05;

				/// <summary>
				/// OTP_PROG - Programs a selected bit in the OTP memory.
				/// </summary>
				public const byte OtpProgram = 0x06;

				/// <summary>
				/// OTP_READ - Reads the OTP memory contents.
				/// </summary>
				public const byte OtpRead = 0x07;

				/// <summary>
				/// FACTORY_CONF - Factory configuration, including internal clock trimming.
				/// </summary>
				public const byte FactoryConfiguration = 0x08;

				/// <summary>
				/// SHORT_CONF - Short-circuit detection configuration.
				/// </summary>
				public const byte ShortConfiguration = 0x09;

				/// <summary>
				/// DRV_CONF - Gate driver, overtemperature, and sense amplifier configuration.
				/// </summary>
				public const byte DriverConfiguration = 0x0A;

				/// <summary>
				/// GLOBAL_SCALER - Global motor current scaling value.
				/// </summary>
				public const byte GlobalScaler = 0x0B;

				/// <summary>
				/// OFFSET_READ - Reads the phase A and phase B current-sense offset calibration results.
				/// </summary>
				public const byte OffsetRead = 0x0C;
			}
		}
	}
}
