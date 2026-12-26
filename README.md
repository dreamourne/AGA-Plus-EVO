![AGA Plus — Advanced Gamepad Assist for Assetto Corsa EVO](docs/banner.png)

<p align="center"><strong>v1.3.0-beta.1</strong> &nbsp; / &nbsp; Windows x64 &nbsp; / &nbsp; XInput + vJoy &nbsp; / &nbsp; <a href="README-RU.md">Русский</a></p>

AGA Plus turns the left stick into a virtual steering axis for **Assetto Corsa EVO**. It uses live car data to limit steering at speed and help you countersteer. When you want to hold a slide, switch on Drift and ease off the stick. You still control the pedals and gears.

**Get the beta** — Open **Releases → v1.3.0-beta.1 → Assets** and choose `AGA-Plus-v1.3.0-beta.1-Portable.zip`. The two *Source code* archives require a build. Install [vJoy x64](https://github.com/BrunnerInnovation/vJoy/releases) separately.

[Setup guide](docs/INSTALL.md) · [Driving modes](#default-vs-drift) · [Calibration](#automatic-calibration) · [Troubleshooting](docs/TROUBLESHOOTING.md) · [Changes](CHANGELOG.md)

![Default in Motorsport with the virtual wheel and steering traces](docs/screenshots/race.png)

*Motorsport theme · Sample telemetry. White shows the stick, yellow shows the output sent to EVO.*

## First drive

1. Exit older copies from the tray. Extract the entire ZIP into a writable folder and connect an XInput pad. For a PlayStation pad, see [controller setup](docs/INSTALL.md#controllers).
2. In **Configure vJoy**, enable X on a free device. Run **AGAPlus.exe** and check the same device ID and gamepad slot. Leave **Auto Calibration** off for now.
3. Open EVO’s control settings from the main menu. Remove the physical stick’s steering binding. In AGA Plus choose **EVO → Bind steering axis**, confirm, then activate steering assignment in the game within eight seconds. Expect a one-second movement to full right.
4. While parked, check centre, left and right. Only **vJoy X** should steer. Keep throttle, brake and buttons on the pad. Start in Default.

## Default vs Drift

| | Default | Drift |
| --- | --- | --- |
| Best for | Grip laps and everyday driving | Sustained slides and transitions |
| Stick released | Speed and tyre slip guide countersteer | A settled slide can become the target angle |
| Your input | Steer through the corner as usual | Initiate the slide, ease off the stick and balance it with throttle |
| Activation | Active at launch | Turn on **Assist → Drift** |

![Drift in Teal with matching current and held slide angles](docs/screenshots/drift.png)

*Teal theme · Simulated slide. Both angles read 27° with the stick centred. A deliberate steering override releases the target.*

Tune **Angle hold** for support, **Transition speed** for direction changes and **Spin protection** for large slides. The **Drift preset** only changes steering values. The **Drift switch** enables the mode.

## Automatic calibration

![Simulated steering sweep, measured road wheel angle and saved range](docs/calibration.gif)

*Simulation using the beta calibration code. The car reaches 32° before the virtual axis reaches 100%. AGA Plus saves a 72.3% range for this example car.*

After checking the binding, enable **Settings → Auto Calibration**. Enter **Drive** with EVO focused. Stay parked, centre the stick and release the pedals for about six seconds. **The virtual wheel turns fully right, then returns to centre. Press the brake to cancel.** EVO still receives throttle and buttons. Movement or losing the live session interrupts measurement.

A new automatic measurement can start in the first 20 seconds after a supported Drive entry. Changing cars in the garage or resuming from pause does not start one. If needed, park and use **EVO → Recheck range** or **Retry auto calibration**, then refocus EVO. [How lock and range work](docs/CALIBRATION.md)

<details>
<summary><strong>Presets, themes and diagnostics</strong></summary>

Choose AC Test, EVO Original, Stable, Loose, Drift or Author’s Preference. Link a preset to the current car from **Presets**. Hold Shift for fine adjustments or Ctrl-click a slider to type a value.

![Per-car presets](docs/screenshots/presets.png)

Use the palette for Motorsport or Teal, and the gear for language, calibration and startup. English is the default. Open **EVO → Diagnostics** to check devices and preview a report.

![Calibration action on the EVO page](docs/screenshots/EVO-range.png)

</details>

## Beta notes

The EXE is unsigned. DirectInput-only controllers need an XInput mapping. EVO updates or delayed log writes can affect detection. If the game screen cannot be confirmed, automatic measurement and the binding pulse are blocked. See [test coverage and open checks](docs/TESTING.md).

Settings and per-car measurements stay beside the EXE. AGA Plus reads EVO shared memory and local logs. For a bug report, include the car, controller, driver version and reproduction steps. Review diagnostics or CSV files before sharing. Please omit full game logs.

## Build from source

On an interactive Windows x64 desktop with PowerShell and the .NET Framework 4.x x64 compiler, run

```powershell
.\Build.ps1 -Test -Package
```

Find the portable ZIP and `SHA256SUMS.txt` in `dist`. The tests use simulated devices. [Contributing](CONTRIBUTING.md)

Independent community project based on **Advanced Gamepad Assist 1.5.5** by Adam D. · [MIT](LICENSE.txt) · [Credits](docs/NOTICES.md)
