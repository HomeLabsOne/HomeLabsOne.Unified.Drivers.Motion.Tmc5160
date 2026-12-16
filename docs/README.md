# HomeLabsOne.Unified.Drivers.Motion.Tmc5160

Unified driver for the Trinamic TMC5160 stepper motor driver over SPI to use it under full .NET for Endpoint and with TinyCLR.

## Hardware-independent configuration

The fluent API builds an immutable configuration for motor current, chopper mode and a
positioning ramp. `Build()` performs no device I/O. The numbers below demonstrate the API
only: they are not safe settings for an arbitrary motor or power stage.

```csharp
var configuration = Tmc5160.Configuration.Create()
    .WithMotor(motor => motor
        .RunCurrentScale(24)
        .HoldCurrentScale(12)
        .HoldDelay(6)
        .GlobalScaler(128))
    .WithDriver(driver => driver.UseSpreadCycle())
    .WithMotion(motion => motion
        .MaximumVelocity(100000)
        .MaximumAcceleration(1000)
        .MaximumDeceleration(1000)
        .FirstDeceleration(1000))
    .Build();
```

Current scales are register values, not amperes; calculate safe settings from the motor,
sense resistors, supply, and hardware design. A global scaler of zero means full scale,
not zero current. Velocity is in microsteps per 2^24 clock periods; acceleration uses the
TMC5160 unit 2^41 / fCLK². `ZeroWait` is in units of 512 clock periods. Defaults are
VSTART=0, VSTOP=10, V1=0, A1=0, and TZEROWAIT=0. Set `TransitionVelocity` and
`FirstAcceleration` explicitly for a two-phase ramp.

`Build()` requires all three sections and the current and ramp fields shown above. It
rejects missing settings, zero motion parameters where positioning requires nonzero values,
VSTOP or VMAX below VSTART, and a nonzero V1 with zero A1. Out-of-range motor and motion
fields throw `ArgumentOutOfRangeException` when set; supplied register models are validated
when applied. Incomplete or inconsistent builder settings throw `InvalidOperationException`
at `Build()`. Each build produces a separate immutable snapshot.

Call `configuration.Apply(transport, writeVerified)` to write the current, SpreadCycle mode
and ramp. It requires exclusive access, DRV_ENN high, IOIN version 0x30, SD_MODE=0, clear
GSTAT, positioning mode, zero actual velocity and XTARGET equal to XACTUAL. Direct mode,
test mode and constant-off-time chopper mode are rejected. The device state is checked again
after the writes. It never enables the driver. The callback must perform the appropriate verified write; an SPI echo verifies
the transmitted datagram, not the contents of a write-only register. GCONF and any supplied
CHOPCONF and SW_MODE are also read back. Failure may leave a partially written configuration:
keep the driver disabled and reinitialize it before attempting another run. A disabled output
does not stop a previously active internal ramp.

`WithGlobalConfiguration`, `WithChopper`, `WithPowerDown`, `WithCoolStep` and `WithSwitchMode`
accept typed register models and optionally add those settings to the driver section. Omitted
settings are left unchanged; GCONF is read and modified only to select SpreadCycle if no global
configuration was supplied. The caller must determine and verify the complete configuration,
including chopper timing, current limits and protection settings, for the actual hardware.
Validation cannot prove electrical, motor, timing or thermal safety. `UseStealthChop()` may
still be represented by `Build()`, but `Apply()` rejects it before writing because the safe
mode transition and PWM tuning have not yet been implemented. Endpoint's register transport
is currently a stub.

## Typed register access

`Tmc5160.Register.Typed` supplies access-specific descriptors for configuration, ramp and
status registers. For example:

```csharp
var input = Tmc5160.Register.Typed.Input.Read(transport);
var chopper = Tmc5160.Register.Typed.Chopper.Read(transport);
Tmc5160.Register.Typed.Chopper.Write(writeVerified, chopper with { OffTime = 3 });
```

Register records encode and decode individual fields. Read-only and write-only descriptors
expose only their supported operation; GSTAT's write-one-to-clear flags still require an
explicit clear mask. Direct `ReadRegister` and `WriteRegister` remain available. Register
attributes describe the models; the descriptors do not require reflection. Using typed
access does not by itself establish that a setting or a write is safe.

## Fluent positioning scenes

`Tmc5160.Scene` builds a reusable, finite sequence without communicating with the device:

```csharp
var scene = Tmc5160.Scene.Create()
    .WithRampTimes(15, 2, 2, 12000000, 200, 256)
    .Repeat(3, cycle => cycle.Forward(102400).Backward(102400))
    .Build();
```

`WithRampTimes` takes RPM, acceleration and deceleration seconds, clock frequency in Hz,
full steps per revolution and configured microsteps per full step. It calculates the raw
velocity and acceleration fields. Clock tolerance and register quantization affect timing;
short moves may never reach the specified speed. `WithRamp(maximumVelocity, acceleration,
deceleration)` accepts raw register units, and `WithRamp(configuration.Motion)` reuses the
existing positioning settings, including a two-phase ramp. A new ramp applies to subsequent
moves. `Forward` and `Backward` take positive distances; `MoveBy` takes a signed distance,
and `MoveTo` takes an absolute signed X coordinate. All positions are in the configured
microsteps; absolute coordinates refer to XACTUAL, not a homed physical location. Position
wrap is supported except the ambiguous half-range displacement. `Repeat` accepts finite
nested groups; scenes contain at most 1024 moves. Each `Build` creates a separate snapshot.

Execution is explicit and synchronous: `scene.Execute(transport, writeVerified, checkSafety,
timeoutMilliseconds, onMoveCompleted)`. The caller must configure and enable the driver,
provide exclusive access, an SPI write-and-echo verification callback, and a safety callback
that throws on faults. The scene requires positioning mode, zero velocity and XTARGET equal
to XACTUAL at each move. It writes the ramp and finite target, polls until the internal ramp
reports position reached and zero velocity, and raises a timeout if the target is not reached.
The completion callback is optional and its zero-based index identifies the move. Exceptions
propagate; execution does not disable the driver or stop an active ramp. The caller must
handle failure and disable the hardware in a `finally` block and investigate any unfinished
motion before re-enabling it. Polling, callback overhead, UTC clock adjustments and the
actual motor clock affect timing. Ramp position is not encoder feedback and cannot confirm
physical movement or detect stalls. The scene does not implement continuous velocity mode,
homing, cancellation or emergency stopping. The existing Endpoint register transport is a
stub and cannot yet execute scenes on hardware.

## TinyCLR SPI diagnostic

The FEZ Feather example sets PA9 high to disable the active-low DRV_ENN input, builds
a configuration in memory, then reads IOIN, GSTAT and GCONF using SPI4 and
PB1 as active-low chip select. The application remains running to retain control of PA9.
It prints the raw values in the Visual Studio debug output, then writes `0x05` to GSTAT to
clear the latched reset and charge-pump undervoltage flags and immediately reads GSTAT
again. The driver-error flag is not cleared. This intentionally erases those two pieces
of status history on every diagnostic run; an immediate clear readback does not establish
that the condition cannot recur later. When `runMotorTest` is false, the diagnostic does not
apply the configuration, enable the driver, or start a motor.

IOIN bits 31..24 should report IC version `0x30`; another value warns that the response
is unexpected, not necessarily that the IC is absent. When the version matches, IOIN bit
4 should be high; a low value produces a wiring warning. In either case the GSTAT write
is skipped if the version or enable input is unexpected. SPI mode 3, 1 MHz and MSB-first
40-bit datagrams are used. Each read requires two separate datagrams.

PA9 cannot guarantee a disabled driver before GPIO initialization, during reset, loss of
power, or after the application stops. Use a hardware pull-up to the appropriate logic
supply at DRV_ENN, compatible with the module and FEZ Feather voltage levels, and verify
its state and the module's circuitry. A transient during the switch to output mode is
also hardware/provider dependent; verify it on the actual board.

### Opt-in motor test

The example contains a board-specific, opt-in test for a 17HE08-1004S (1 A/phase)
on a TMC5160-BOB with 0.075 ohm sense resistors, supplied at 24 V, with the motor
unloaded, SD_MODE=0 and the internal clock selected. Check `runMotorTest` before deploying:
when true it causes a move **on every application start**, including restarts. Set it to
false and redeploy after the test. Do not use these settings for other hardware without
recalculation and verification.

SpreadCycle uses GLOBAL_SCALER=64, IRUN=20 and IHOLD=12. Using the datasheet's
nominal 3.1 A RMS full-scale value for 0.075 ohm gives roughly 0.51 A RMS run and
0.31 A RMS hold per phase; tolerances, transients and actual coil current are not measured.
The scene performs three forward/reverse cycles, each leg using a finite target 102400
microsteps (two revolutions) away. The currently configured scene uses 30 rpm and nominal
2 s acceleration and deceleration with a 12 MHz clock and 256 microsteps per full step.
Short moves may not reach full speed; timing depends on the actual clock and quantization.
Status polling adds a short interval between legs. Each next leg waits for the ramp to
reach its target and report zero velocity. Register echoes, readable settings, DRV_ENN,
status, position and a 15-second per-leg timeout are checked. The driver is disabled in
a `finally` block on completion or failure, but software cannot guarantee this after a
crash or power loss.
The internal ramp position is not encoder feedback and cannot prove the motor moved or
prevent a stall. After a fault or interruption, turn off the supply and investigate;
the ramp generator may still contain an unfinished target. Never enable an unverified
configuration.

A disconnected motor supply does not by itself guarantee that the chip is powered:
the TMC5160 resets when VSA, 5VOUT or VCC_IO is below its reset threshold. Whether
register reads work with the motor supply disconnected depends on the actual module's
power circuit. Consult its schematic and the datasheet, provide all required supplies
within their specified limits, and share ground with the FEZ Feather. Ensure SPI_MODE is
high and wire SCK, SDI, SDO and CSN correctly. Keep the driver disabled through the
module's enable circuitry; do not connect motor power or enable the power stage based
on the example's placeholder settings.

## Unified

Designed for embedded development using .NET and Endpoint and TinyCLR.