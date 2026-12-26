# AGA Plus for Assetto Corsa EVO / v1.3.0-beta.1

This first public beta brings telemetry-assisted steering to XInput gamepads on Windows x64. Start in Default for grip driving or switch on Drift to capture a settled slide angle.

Download **AGA-Plus-v1.3.0-beta.1-Portable.zip** from Assets. Exit older copies from the tray and extract the ZIP into a writable folder.

## 1st Setup Guide

1. **Install [vJoy x64](https://github.com/BrunnerInnovation/vJoy/releases) and start AGA Plus.** vJoy creates a virtual controller. AGA Plus sends steering through its X axis, which you’ll assign under **Wheel** in EVO. Enable X in **Configure vJoy**, connect your gamepad and run **AGAPlus.exe** from the extracted folder. Keep it running.

2. **Gamepad → Steering → X**  
   Open EVO’s control settings from the main menu. Under **Gamepad**, click the **X** next to **L Stick** to remove its steering binding. Leave throttle, brake and buttons on the gamepad.

3. **Wheel → Steering → Move the left stick**  
   Open **Wheel**, click the steering binding and move the left stick left or right. Check that EVO selected **vJoy X**. Centre the stick and check both directions while parked.

4. **Enable Auto Calibration → Drive**  
   Each car has its own steering lock. In AGA Plus, enable **Settings → Auto Calibration** once. Select a car and press **Drive**. When you spawn, stay parked with EVO in focus and **leave the controls untouched for about 5 seconds**. Wait for the wheel to turn fully right and return to centre. AGA Plus saves the result for that car.

**If EVO picks L Stick again**, clear that binding. With EVO’s control settings open, choose **AGA Plus → EVO → Bind steering axis**. Confirm, then click **Wheel → Steering** within eight seconds without touching the stick. AGA Plus sends a one-second pulse for EVO to detect.

**To cancel calibration, press the brake.**

## What to try

Compare Default and Drift on the same car. Use the Drift switch to enable angle support, even with the Drift preset selected.

Save a car-specific setup or try the six bundled presets. Switch between Teal and Motorsport using the palette.

Test the continuous calibration sweep on a stationary car. The virtual wheel turns fully right and returns to centre. **Press the brake to cancel.** EVO still receives throttle directly.

## Known limits

The EXE is unsigned. DirectInput requires mapping to XInput. Changes to EVO telemetry and delayed game logs can prevent or delay calibration. A clean Windows installation and a real driver stall remain unverified. If an axis sticks, stop driving and check the device before continuing.

Please report issues with controller model, vJoy version, car, mode and steps to reproduce. Review reports for personal details before sharing. No full game logs are needed.

Based on Advanced Gamepad Assist 1.5.5 by Adam D. Released under MIT.
