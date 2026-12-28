> **Original mod by adam10603**
>
> AGA Plus is based on [Advanced Gamepad Assist for Assetto Corsa](https://www.overtake.gg/downloads/advanced-gamepad-assist.62485/). **adam10603** did the bulk of the work on the steering assist. I ported the mod to **Assetto Corsa EVO** and built on it with help from **Codex**.
>
> **This port is completely free. I don’t accept payments or donations.** If you’d like to thank the original author, [support adam10603 on PayPal](https://www.paypal.com/paypalme/adam10603).

![AGA Plus — Advanced Gamepad Assist for Assetto Corsa EVO](docs/banner.png)

<p align="center"><a href="https://www.youtube.com/watch?v=9uv4o8JHpyQ"><strong>Watch AGA Plus in action on YouTube</strong></a></p>

<p align="center"><strong>v1.4.1</strong> &nbsp; / &nbsp; Windows x64 &nbsp; / &nbsp; XInput + vJoy &nbsp; / &nbsp; <a href="README-RU.md">Русский</a></p>

AGA Plus turns the left stick into a virtual steering axis for **Assetto Corsa EVO**. It uses live car data to limit steering at speed and help you countersteer. When you want to hold a slide, switch on Drift and ease off the stick. You still control the pedals and gears.

**[Download AGA Plus v1.4.1 for Windows x64](https://github.com/dreamourne/AGA-Plus-EVO/releases/download/v1.4.1/AGA-Plus-v1.4.1-Portable.zip)** / [Release notes](https://github.com/dreamourne/AGA-Plus-EVO/releases/tag/v1.4.1). The two *Source code* archives require a build.

[Setup guide](docs/INSTALL.md) / [Driving modes](#default-vs-drift) / [Calibration](#automatic-calibration) / [Troubleshooting](docs/TROUBLESHOOTING.md) / [Changes](CHANGELOG.md)

## Updating an existing installation

**Upgrading from v1.4.0?** Keep your current folder. Open **Settings → Check for updates** and choose **Update**. Once downloaded, leave the track and bring AGA Plus to the foreground. The revised v1.4.0 restarts automatically. On the first v1.4.0 build, **Cancel installation** means the update is queued. Exit AGA Plus from the tray, wait a few seconds and reopen it. Clicking Cancel removes the download.

For a manual upgrade, exit AGA Plus, back up your folder and extract the ZIP elsewhere. Replace **only AGAPlus.exe** in the original folder. Keep your INI files, presets, car links, calibrations and EVO bindings. The in-app update also replaces only the executable. Older text guides in that folder may still describe v1.4.0.

## What changed in v1.4.1

**This release focuses on first-time setup.** If AGA Plus says “Waiting for gamepad” or EVO keeps picking the left stick, the new wizard helps you check each connection and bind vJoy X under Wheel. If steering already works, keep your current bindings.

The **Setup wizard** checks XInput and vJoy separately. Green means connected. A red indicator tells you which device needs attention. Open **EVO → Diagnostics → Setup wizard** at any time. Use **Next**, **Back** and **Replay** to follow the offline tutorial.

**Auto** can recover a single replacement XInput slot outside a drive. Manual selection stays fixed. New profiles start with Auto Calibration on. While parked, you can recheck steering range below the telemetry graph. Read the changes again in **Settings → What's new**.

## Steering and vibration

**Steering input.** With a connected pad, vJoy and live telemetry, the input loop now waits 1 ms between passes. This reduces the wait for the next stick reading. Actual timing depends on Windows and your hardware. Default, Drift and the calibration algorithms are unchanged.

**Vibration.** Use the sliders icon beside Vibration to adjust six effects and two trigger levels. Short bumps replace the continuous road buzz. New profiles start at 100% master strength. Upgrading keeps your saved level.

| What you feel | What it tells you |
| --- | --- |
| Left grip | Wheelspin or a sliding rear axle |
| Right grip | Front tyres losing grip, braking slip or ABS |
| LT, 80% by default | Brake lock and ABS pulses |
| RT, 60% by default | Wheelspin and traction control when EVO reports it |

> **Experimental trigger vibration**  
> LT and RT may work in **EVO → Diagnostics → Test LT / RT** but stay silent while driving, even on an Xbox Series X|S controller. Test while parked with one controller connected. The test runs at 80% even when muted. Set both trigger sliders to 0% to keep only the normal grip motors.

![Vibration settings in v1.4.1](docs/screenshots/effects.png)

**Updates are optional.** Choose **Update** to download, **Later** to defer or **Skip this version**. You can check again in Settings.

After you approve an update, AGA Plus verifies the download against the GitHub SHA-256 digest. Bring AGA Plus to the foreground after driving, loading or calibration ends. “Done! Restarting now...” appears for two seconds. AGA Plus then closes, backs up your profile in `Backup-update-*.zip`, installs the new EXE and reopens automatically. Keep this archive private. To roll back a later update, disable update checks, exit and restore `AGAPlus.previous.exe` as `AGAPlus.exe`.

**PlayStation controllers.** DualShock 4 and DualSense still require a mapper that exposes one XInput controller to AGA Plus. See **EVO → Diagnostics → Pad help**. Native PlayStation input and adaptive triggers are unsupported.

## 1st Setup Guide

1. **Check the controller first.** Exit older copies from the tray. Extract the entire Portable ZIP into a writable folder. Connect one controller and start AGAPlus.exe. Open **EVO → Diagnostics → Setup wizard** if needed. Move the left stick. If XInput stays red, check the controller in **Win + R → joy.cpl → Properties** and try a USB data cable. AGA needs an XInput controller. PS4 and PS5 pads need one Xbox-compatible mapping.

2. **Check vJoy X.** Green and Connected? Skip to step 3. If vJoy is missing, close EVO and exit AGA Plus from the tray. In [vJoy 2.2.2.0 → Assets](https://github.com/BrunnerInnovation/vJoy/releases/tag/v2.2.2.0), run **vJoySetup_v2.2.2.0_Win10_Win11.exe**. Leave the defaults and restart Windows if prompted. SDK.zip is for developers.

   Open **Start → Configure vJoy**. At the bottom left, tick **Enable vJoy** only if it is unchecked. Choose device **1** or a free ID. On the left under **Axes (max 8)** tick **X**. Leave **Enable Effects**, other axes and buttons alone. Click **Apply** if available and close the window. Keep **vJoy Feeder** closed.

   Reopen AGA Plus. In **Diagnostics → Find axes**, choose the same vJoy ID marked **OK** and click **Apply devices** if needed. XInput 0 and vJoy #1 work together. Their numbers do not need to match.

3. **Check both bars outside a drive.** Move the stick past 20% each way, then release it. Both bars should follow the same direction and return to centre. Different percentages are normal. Wait for **Ready to bind**.

4. **Bind the virtual wheel.** Open controls from EVO’s main menu. In **Gamepad → Steering**, clear only **L Stick** with the X. Keep throttle, brake and buttons. Open **Wheel**. In AGA Plus choose **Bind steering axis** and confirm. Within **8 seconds**, switch back to EVO and click the **Steering** binding. Release the stick and triggers. AGA sends a one-second pulse. Verify that the game picked **vJoy X**. If already bound, just check it.

5. **First drive.** Auto Calibration starts enabled on new profiles. On a new car, press **Drive**, keep EVO focused and stay parked with all controls released for about five seconds. Wait for the wheel to return to centre. **Brake to cancel.** Check centre and both directions before driving.

![Steering test with both devices connected](docs/screenshots/ready-bind.png)

<details>
<summary>Troubleshooting the controller, driver and binding</summary>

![vJoy installation guide](docs/screenshots/vjoy-install.png)

| What you see | What to do |
| --- | --- |
| XInput red, vJoy green | Leave the driver alone. Try one pad via USB, select its XInput slot in Diagnostics and click Apply devices. If Windows sees the pad but AGA does not, check your mapper or HidHide access. |
| vJoy red, XInput green | Check Enable vJoy at the bottom left, the device ID, then X under Axes. A grey Apply button can mean nothing changed. Reopen AGA Plus after installing the driver. |
| Busy | Exit any other AGA Plus from the tray and close vJoy Feeder. Retry Reconnect vJoy. If another app needs that device, choose a free ID in both programs and bind that axis again. |
| Driver mismatch or missing DLL | Repair the x64 driver using its installer, then restart Windows. Avoid loose DLL downloads. |
| Bind steering axis is grey | Turn Assist on. Both devices must be green. Finish the steering test and open EVO control settings from the main menu, outside Drive. No telemetry in menus is normal. |
| The pulse stops or EVO picks L Stick | Clear the incorrect binding. Release the stick, buttons and triggers. Check for stick drift in joy.cpl and click Steering with the mouse before the countdown ends. |

</details>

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

After checking the binding, verify **Settings → Auto Calibration**. Enter **Drive** with EVO focused. Stay parked, centre the stick and release the pedals for about five seconds. **The virtual wheel turns fully right, then returns to centre. Press the brake to cancel.** EVO still receives throttle and buttons. Movement or losing the live session interrupts measurement.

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
