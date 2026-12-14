# HomeLabsOne.Endpoint.Drivers.Motion.Tmc5160

Endpoint driver for the Trinamic TMC5160 stepper motor driver over SPI.

## Requirements

## Usage

```csharp
using System.Diagnostics;
using GHIElectronics.Endpoint.Core;
using GHIElectronics.Endpoint.Pins;
using HomeLabsOne.Endpoint.Drivers.Motion;

I2cController.Initialize( EPDomino24.I2c.I2c6 );

var tmc5160 = new Tmc5160();


```


## Endpoint

Designed for embedded development using .NET and Endpoint 0.5.7.