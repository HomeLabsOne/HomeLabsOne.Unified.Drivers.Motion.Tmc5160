# HomeLabsOne.Unified.Drivers.Motion.Tmc5160

Unified driver for the Trinamic TMC5160 stepper motor driver over SPI to use it under full .NET for Endpoint and with TinyCLR.

## Hardware-independent configuration

The fluent API builds an immutable, validated configuration for motor current, a desired
chopper mode and a positioning ramp. It performs no device I/O, and does not apply the
configuration or start the motor. The numbers below demonstrate the API only: they are
not safe settings for an arbitrary motor or power stage.

```csharp
var configuration = Tmc5160Configuration.Create()
    .WithMotor(motor => motor
        .RunCurrentScale(24)
        .HoldCurrentScale(12)
        .HoldDelay(6)
        .GlobalScaler(128))
    .WithDriver(driver => driver.UseStealthChop())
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
VSTOP or VMAX below VSTART, and a nonzero V1 with zero A1. Out-of-range fields throw
`ArgumentOutOfRangeException` when set; incomplete or inconsistent configurations throw
`InvalidOperationException` at `Build()`. Each build produces a separate immutable snapshot.

Validation cannot prove motor, power-stage, timing or thermal safety. Choosing StealthChop
or SpreadCycle expresses intent only: chopper timing, PWM settings, tuning, and safe mode
transitions still need to be configured and verified for the actual hardware. In particular,
StealthChop has standstill/current requirements and requires an automatic tuning procedure.
No register-write sequence or `ApplyConfiguration` API is implemented yet.


## Unified

Designed for embedded development using .NET and Endpoint and TinyCLR.