> **Original mod by adam10603**
>
> AGA Plus is based on [Advanced Gamepad Assist for Assetto Corsa](https://www.overtake.gg/downloads/advanced-gamepad-assist.62485/). **adam10603** did the bulk of the work on the steering assist. I ported the mod to **Assetto Corsa EVO** and built on it with help from **Codex**.
>
> **This port is completely free. I don’t accept payments or donations.** If you’d like to thank the original author, [support adam10603 on PayPal](https://www.paypal.com/paypalme/adam10603).

![AGA Plus — Advanced Gamepad Assist for Assetto Corsa EVO](docs/banner.png)

<p align="center"><a href="https://www.youtube.com/watch?v=9uv4o8JHpyQ"><strong>Watch AGA Plus in action on YouTube</strong></a></p>

<p align="center"><strong>v1.4.0</strong> &nbsp; / &nbsp; Windows x64 &nbsp; / &nbsp; XInput + vJoy &nbsp; / &nbsp; <a href="README-RU.md">Русский</a></p>

AGA Plus turns the left stick into a virtual steering axis for **Assetto Corsa EVO**. It uses live car data to limit steering at speed and help you countersteer. When you want to hold a slide, switch on Drift and ease off the stick. You still control the pedals and gears.

**[Download AGA Plus v1.4.0 for Windows x64](https://github.com/dreamourne/AGA-Plus-EVO/releases/download/v1.4.0/AGA-Plus-v1.4.0-Portable.zip)** / [Release notes](https://github.com/dreamourne/AGA-Plus-EVO/releases/tag/v1.4.0). The two *Source code* archives require a build.

[Setup guide](docs/INSTALL.md) / [Driving modes](#default-vs-drift) / [Calibration](#automatic-calibration) / [Troubleshooting](docs/TROUBLESHOOTING.md) / [Changes](CHANGELOG.md)

## Upgrading from v1.3.0

1. Exit AGA Plus from the system tray and make a copy of your current folder.
2. Extract the new ZIP into a **separate folder**.
3. Copy **only AGAPlus.exe** into your original folder, replacing the old EXE. Launch it from there. This keeps your settings, custom presets, car links and calibration files in place.

If you already set up steering in EVO, keep your bindings. To restore your previous version, close AGA Plus and restore the folder you backed up.

If you already have v1.4.0, the updater will not offer the same version again. To get automatic restarts, follow the manual steps above once.

## What changed in v1.4.0

**Steering input.** With a connected pad, vJoy and live telemetry, the input loop now waits 1 ms between passes instead of the previous 5 ms target. This reduces the wait for the next stick reading. Actual timing depends on Windows and your hardware. Default, Drift and the calibration algorithms are unchanged.

**Vibration.** Use the sliders icon beside Vibration to adjust six effects and two trigger levels. Short bumps replace the continuous road buzz. New profiles start at 100% master strength. Upgrading keeps your saved level.

| What you feel | What it tells you |
| --- | --- |
| Left grip | Wheelspin or a sliding rear axle |
| Right grip | Front tyres losing grip, braking slip or ABS |
| LT, 80% by default | Brake lock and ABS pulses |
| RT, 60% by default | Wheelspin and traction control when EVO reports it |

> **Experimental trigger vibration**  
> LT and RT may work in **EVO → Diagnostics → Test LT / RT** but stay silent while driving, even on an Xbox Series X|S controller. Test while parked with one controller connected. The test runs at 80% even when muted. Set both trigger sliders to 0% to keep only the normal grip motors.

![Vibration settings in v1.4.0](docs/screenshots/effects.png)

**Updates are optional.** Choose **Update** to download, **Later** to defer or **Skip this version**. You can check again in Settings.

After you approve an update, AGA Plus verifies the download against the GitHub SHA-256 digest. Bring AGA Plus to the foreground after driving, loading or calibration ends. “Done! Restarting now...” appears for two seconds. AGA Plus then closes, backs up your profile in `Backup-update-*.zip`, installs the new EXE and reopens automatically. Keep this archive private. To roll back a later update, disable update checks, exit and restore `AGAPlus.previous.exe` as `AGAPlus.exe`.

**PlayStation controllers.** DualShock 4 and DualSense still require a mapper that exposes one XInput controller to AGA Plus. See **EVO → Diagnostics → Pad help**. Native PlayStation input and adaptive triggers are unsupported.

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

![Default in Motorsport with the virtual wheel and steering traces](docs/screenshots/race.png)

*Motorsport theme / Sample telemetry. White shows the stick, yellow shows the output sent to EVO.*

## Default vs Drift

> **Drift is a heavily experimental mode.** I built it to explore what drifting with a thumbstick feels like in a simulator. Handling can be unpredictable. It’s no substitute for drifting with a steering wheel.

| | Default | Drift |
| --- | --- | --- |
| Best for | Grip laps and everyday driving | Sustained slides and transitions |
| Stick released | Speed and tyre slip guide countersteer | A settled slide can become the target angle |
| Your input | Steer through the corner as usual | Initiate the slide, ease off the stick and balance it with throttle |
| Activation | Active at launch | Turn on **Assist → Drift** |

![Drift in Teal with matching current and held slide angles](docs/screenshots/drift.png)

*Teal theme / Simulated slide. Both angles read 27° with the stick centred. A deliberate steering override releases the target.*

Tune **Angle hold** for support, **Transition speed** for direction changes and **Spin protection** for large slides. The **Drift preset** only changes steering values. The **Drift switch** enables the mode.

## Automatic calibration

![Simulated steering sweep, measured road wheel angle and saved range](docs/calibration.gif)

*Simulation using the calibration code. The car reaches 32° before the virtual axis reaches 100%. AGA Plus saves a 72.3% range for this example car.*

After checking the binding, enable **Settings → Auto Calibration**. Enter **Drive** with EVO focused. Stay parked, centre the stick and release the pedals for about five seconds. **The virtual wheel turns fully right, then returns to centre. Press the brake to cancel.** EVO still receives throttle and buttons. Movement or losing the live session interrupts measurement.

A new automatic measurement can start in the first 20 seconds after a supported Drive entry. Changing cars in the garage or resuming from pause does not start one. If needed, park and use **EVO → Recheck range** or **Retry auto calibration**, then refocus EVO. [How lock and range work](docs/CALIBRATION.md)

<details>
<summary><strong>Presets, themes and diagnostics</strong></summary>

Choose AC Test, EVO Original, Stable, Loose, Drift or Author’s Preference. Link a preset to the current car from **Presets**. Hold Shift for fine adjustments or Ctrl-click a slider to type a value.

![Per-car presets](docs/screenshots/presets.png)

Use the palette for Motorsport or Teal, and the gear for language, calibration and startup. English is the default. Open **EVO → Diagnostics** to check devices and preview a report.

![Calibration action on the EVO page](docs/screenshots/EVO-range.png)

</details>

## Known limitations

The EXE is unsigned. DirectInput-only controllers need an XInput mapping. EVO updates or delayed log writes can affect detection. If the game screen cannot be confirmed, automatic measurement and the binding pulse are blocked. See [test coverage and open checks](docs/TESTING.md).

Settings and per-car measurements stay beside the EXE. AGA Plus reads EVO shared memory and local logs. For a bug report, include the car, controller, driver version and reproduction steps. Review diagnostics or CSV files before sharing. Please omit full game logs.

## Build from source

On an interactive Windows x64 desktop with PowerShell and the .NET Framework 4.x x64 compiler, run

```powershell
.\Build.ps1 -Test -Package
```

Find the portable ZIP and `SHA256SUMS.txt` in `dist`. The tests use simulated devices. [Contributing](CONTRIBUTING.md)

Independent community project based on **Advanced Gamepad Assist 1.5.5** by Adam D. / [MIT](LICENSE.txt) / [Credits](docs/NOTICES.md)
