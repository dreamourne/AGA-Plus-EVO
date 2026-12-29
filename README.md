> [Advanced Gamepad Assist](https://www.overtake.gg/downloads/advanced-gamepad-assist.62485/) by **adam10603** powers the steering assist. I ported it to EVO and added features with help from Codex. **This port is free. I don’t accept donations.** [Thank the original author](https://www.paypal.com/paypalme/adam10603).

![AGA Plus — Advanced Gamepad Assist for Assetto Corsa EVO](docs/banner.png)

**[Download AGA Plus v1.4.1](https://github.com/dreamourne/AGA-Plus-EVO/releases/download/v1.4.1/AGA-Plus-v1.4.1-Portable.zip)** / Windows x64 / [Watch on YouTube](https://www.youtube.com/watch?v=9uv4o8JHpyQ) / [Русский](README-RU.md)

Steer with your gamepad in **Assetto Corsa EVO**. AGA Plus adjusts steering at speed and helps you countersteer.

## 1st Setup Guide

> [!IMPORTANT]
> **[vJoy](https://github.com/BrunnerInnovation/vJoy/releases/tag/v2.2.2.0) is required.** It’s the virtual joystick that sends your steering to EVO.
>
> Even if you already installed it, open **Start → Configure vJoy**. In the **bottom-left corner**, make sure **Enable vJoy** is checked. If the box is empty, click it once. Leave **Enable Effects** alone.

### 1. Set up [vJoy](https://github.com/BrunnerInnovation/vJoy/releases/tag/v2.2.2.0)

New to [vJoy](https://github.com/BrunnerInnovation/vJoy/releases/tag/v2.2.2.0)? Close EVO and AGA Plus. Download **vJoySetup_v2.2.2.0_Win10_Win11.exe** from [vJoy 2.2.2.0 → Assets](https://github.com/BrunnerInnovation/vJoy/releases/tag/v2.2.2.0). Install with the defaults and restart Windows if prompted.

In **Configure vJoy**, select **Device 1**, check **X** under **Axes**, then click **Apply** if available. Close the window. Keep **vJoy Feeder** closed.

### 2. Check your gamepad

Extract the AGA Plus ZIP, connect your controller and run **AGAPlus.exe**. In **Setup wizard**, check that **Gamepad** and **vJoy X** are both green. Move the left stick past 20% each way, then release it. Both bars should move together and return to centre.

**Wait for “Ready to bind”.** If either light stays red, open **Diagnostics → Refresh devices**. PS4 and PS5 controllers need an XInput mapper.

<details>
<summary><strong>Show me what “Ready to bind” looks like</strong></summary>

![Steering test with both devices connected](docs/screenshots/ready-bind.png)

</details>

### 3. Bind steering in EVO

From the main menu, open **Controls → Gamepad**. Click the **X** next to **Steering → L Stick**. Keep your pedals and buttons.

Open **Wheel**. In AGA Plus, click **Bind steering axis** and confirm. Within **8 seconds**, switch back to EVO and click **Steering** with the mouse. Keep your hands off the controller. Check that EVO picked **vJoy X**.

### 4. First drive

Press **Drive** with a new car. Keep EVO in focus, stay parked and release all controls for about **5 seconds**. Let the wheel turn and return to centre. **Brake to cancel.**

[Full setup guide](docs/INSTALL.md) / [Troubleshooting](docs/TROUBLESHOOTING.md) / [Release notes](https://github.com/dreamourne/AGA-Plus-EVO/releases/tag/v1.4.1)

## More help and features

<details>
<summary><strong>Gamepad, vJoy and binding problems</strong></summary>

![vJoy installation guide](docs/screenshots/vjoy-install.png)

| What you see | What to do |
| --- | --- |
| Gamepad red, vJoy green | Try one pad via USB. Check Gamepad help. If Windows sees the pad but AGA does not, check your mapper or HidHide access. Advanced diagnostics lets you reset a fixed slot to Auto. |
| vJoy red, XInput green | Check Enable vJoy at the bottom left, the device ID, then X under Axes. A grey Apply button can mean nothing changed. Reopen AGA Plus after installing the driver. |
| Busy | Exit any other AGA Plus from the tray and close vJoy Feeder. Retry Reconnect vJoy. If another app needs that device, choose a free ID in both programs and bind that axis again. |
| Driver mismatch or missing DLL | Repair the x64 driver using its installer, then restart Windows. Avoid loose DLL downloads. |
| Bind steering axis is grey | Turn Assist on. Both devices must be green. Finish the steering test and open EVO control settings from the main menu, outside Drive. No telemetry in menus is normal. |
| The pulse stops or EVO picks L Stick | Clear the incorrect binding. Release the stick, buttons and triggers. Check for stick drift in joy.cpl and click Steering with the mouse before the countdown ends. |

**PlayStation controllers.** DualShock 4 and DualSense still require a mapper that exposes one XInput controller to AGA Plus. See **EVO → Diagnostics → Gamepad help**. Native PlayStation input and adaptive triggers are unsupported.

</details>

<details>
<summary><strong>Updating without losing your settings</strong></summary>

**Updates are now manual** so you can see exactly what you download and where it comes from. AGA Plus checks for new versions and opens GitHub only when you click **Open GitHub**. You can also choose **Later** or **Skip this version**.

**Already using v1.4.0 or the earlier v1.4.1 build?** Choose **Later** if prompted and download the current Portable ZIP here. The first v1.4.1 build was withdrawn after a Microsoft Defender alert. The cause remains unconfirmed. The replacement has the same version number, so earlier v1.4.1 installations will not prompt you. If Defender blocks a file, leave it quarantined.

Download the Portable ZIP from https://github.com/dreamourne/AGA-Plus-EVO/releases/latest and extract it separately. Exit AGA Plus from the tray, back up your entire folder and replace only AGAPlus.exe. Keep your INI files, presets, Cars and SteeringLocks. To roll back, close the app and restore the backup.

</details>

<details>
<summary><strong>Default vs Drift</strong></summary>

> **Drift is a heavily experimental mode.** I built it to explore what drifting with a thumbstick feels like in a simulator. Handling can be unpredictable. It’s no substitute for drifting with a steering wheel.

| | Default | Drift |
| --- | --- | --- |
| Best for | Grip laps and everyday driving | Sustained slides and transitions |
| Stick released | Speed and tyre slip guide countersteer | A settled slide can become the target angle |
| Your input | Steer through the corner as usual | Initiate the slide, ease off the stick and balance it with throttle |
| Activation | Active at launch | Turn on **Assist → Drift** |

![Default in Motorsport with the virtual wheel and steering traces](docs/screenshots/race.png)

*Motorsport theme / Sample telemetry. White shows the stick, yellow shows the output sent to EVO.*

![Drift in Teal with matching current and held slide angles](docs/screenshots/drift.png)

*Teal theme / Simulated slide. Both angles read 27° with the stick centred. A deliberate steering override releases the target.*

Tune **Angle hold** for support, **Transition speed** for direction changes and **Spin protection** for large slides. The **Drift preset** only changes steering values. The **Drift switch** enables the mode.

</details>

<details>
<summary><strong>Automatic calibration</strong></summary>

![Simulated steering sweep, measured road wheel angle and saved range](docs/calibration.gif)

*Simulation using the calibration code. The car reaches 32° before the virtual axis reaches 100%. AGA Plus saves a 72.3% range for this example car.*

After checking the binding, verify **Settings → Auto Calibration**. Enter **Drive** with EVO focused. Stay parked, centre the stick and release the pedals for about five seconds. **The virtual wheel turns fully right, then returns to centre. Press the brake to cancel.** EVO still receives throttle and buttons. Movement or losing the live session interrupts measurement.

A new automatic measurement can start in the first 20 seconds after a supported Drive entry. Changing cars in the garage or resuming from pause does not start one. If needed, park and use **EVO → Recheck range** or **Retry auto calibration**, then refocus EVO. [How lock and range work](docs/CALIBRATION.md)

</details>

<details>
<summary><strong>Steering and vibration</strong></summary>

**Steering input.** With a connected pad, vJoy and live telemetry, the input loop now waits 1 ms between passes. This reduces the wait for the next stick reading. Actual timing depends on Windows and your hardware. Default, Drift and the calibration algorithms are unchanged.

**Vibration.** Use the sliders icon beside Vibration to adjust six effects and two trigger levels. Short bumps replace the continuous road buzz. New profiles start at 100% master strength. Upgrading keeps your saved level.

| What you feel | What it tells you |
| --- | --- |
| Left grip | Wheelspin or a sliding rear axle |
| Right grip | Front tyres losing grip, braking slip or ABS |
| LT, 80% by default | Brake lock and ABS pulses |
| RT, 60% by default | Wheelspin and traction control when EVO reports it |

> **Experimental trigger vibration**<br>
> LT and RT may work in **EVO → Diagnostics → Test LT / RT** but stay silent while driving, even on an Xbox Series X|S controller. Test while parked with one controller connected. The test runs at 80% even when muted. Set both trigger sliders to 0% to keep only the normal grip motors.

![Vibration settings in v1.4.1](docs/screenshots/effects.png)

</details>

<details>
<summary><strong>Presets, themes and diagnostics</strong></summary>

Choose AC Test, EVO Original, Stable, Loose, Drift or Author’s Preference. Link a preset to the current car from **Presets**. Hold Shift for fine adjustments or Ctrl-click a slider to type a value.

![Per-car presets](docs/screenshots/presets.png)

Use the palette for Motorsport or Teal, and the gear for language, calibration and startup. English is the default. Open **EVO → Diagnostics** to check devices and preview a report.

![Calibration action on the EVO page](docs/screenshots/EVO-range.png)

</details>

<details>
<summary><strong>Known limitations and local data</strong></summary>

The EXE is unsigned. DirectInput-only controllers need an XInput mapping. EVO updates or delayed log writes can affect detection. If the game screen cannot be confirmed, automatic measurement and the binding pulse are blocked. See [test coverage and open checks](docs/TESTING.md).

Settings and per-car measurements stay beside the EXE. AGA Plus reads EVO shared memory and local logs. For a bug report, include the car, controller, driver version and reproduction steps. Review diagnostics or CSV files before sharing. Please omit full game logs.

</details>

<details>
<summary><strong>Build from source</strong></summary>

On an interactive Windows x64 desktop with PowerShell and the .NET Framework 4.x x64 compiler, run

```powershell
.\Build.ps1 -Test -Package
```

Find the portable ZIP and `SHA256SUMS.txt` in `dist`. The tests use simulated devices. [Contributing](CONTRIBUTING.md)

</details>

[Changelog](CHANGELOG.md) / Independent community project based on **Advanced Gamepad Assist 1.5.5** by Adam D. / [MIT](LICENSE.txt) / [Credits](docs/NOTICES.md)
