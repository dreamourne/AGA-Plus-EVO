# AGA Plus v1.4.0 for Assetto Corsa EVO

Download **AGA-Plus-v1.4.0-Portable.zip** for Windows x64. New users can follow the [first setup guide](https://github.com/dreamourne/AGA-Plus-EVO/blob/v1.4.0/README.md#1st-setup-guide). The source archives require a build.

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

**Updates are optional.** Choose **Update** to download, **Later** to defer or **Skip this version**. You can check again in Settings.

After you approve an update, AGA Plus verifies the download against the GitHub SHA-256 digest. Bring AGA Plus to the foreground after driving, loading or calibration ends. “Done! Restarting now...” appears for two seconds. AGA Plus then closes, backs up your profile in `Backup-update-*.zip`, installs the new EXE and reopens automatically. Keep this archive private. To roll back a later update, disable update checks, exit and restore `AGAPlus.previous.exe` as `AGAPlus.exe`.

**PlayStation controllers.** DualShock 4 and DualSense still require a mapper that exposes one XInput controller to AGA Plus. See **EVO → Diagnostics → Pad help**. Native PlayStation input and adaptive triggers are unsupported.

## Known limits

The EXE is unsigned. DirectInput requires mapping to XInput. Changes to EVO telemetry and delayed game logs can prevent or delay calibration. A clean Windows installation and a real driver stall remain unverified. If an axis sticks, stop driving and check the device before continuing.

Please report issues with controller model, vJoy version, car, mode and steps to reproduce. Review reports for personal details before sharing. No full game logs are needed.

Based on Advanced Gamepad Assist 1.5.5 by Adam D. Released under MIT.
