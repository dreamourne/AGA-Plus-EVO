# AGA Plus for Assetto Corsa EVO · v1.3.0-beta.1

This first public beta brings telemetry-assisted steering to XInput gamepads on Windows x64. Start in Default for grip driving or switch on Drift to capture a settled slide angle.

## Get started

1. Download **AGA-Plus-v1.3.0-beta.1-Portable.zip** from Assets. The source code archives require a build.
2. Exit older copies from the tray. Extract the ZIP into a new writable folder. Install [vJoy x64](https://github.com/BrunnerInnovation/vJoy/releases) separately and enable a free X axis.
3. Run **AGAPlus.exe** and follow START-EN.txt or START-RU.txt. English is the default. Choose Русский on the welcome screen or in Settings.

Bind only vJoy X to steering. Leave pedals and buttons on the pad. Check direction and centre while parked before enabling automatic calibration.

## What to try

- Compare Default and Drift on the same car. Use the Drift switch to enable angle support, even with the Drift preset selected.
- Save a car-specific setup or try the six bundled presets. Switch between Teal and Motorsport using the palette.
- Test the continuous calibration sweep on a stationary car. The virtual wheel turns fully right and returns to centre. **Press the brake to cancel.** EVO still receives throttle directly.

## Known limits

The EXE is unsigned. DirectInput requires mapping to XInput. Changes to EVO telemetry and delayed game logs can prevent or delay calibration. A clean Windows installation and a real driver stall remain unverified. If an axis sticks, stop driving and check the device before continuing.

Please report issues with controller model, vJoy version, car, mode and steps to reproduce. Review reports for personal details before sharing. No full game logs are needed.

Based on Advanced Gamepad Assist 1.5.5 by Adam D. Released under MIT.
