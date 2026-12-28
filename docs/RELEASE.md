# AGA Plus v1.4.1 for Assetto Corsa EVO

**This release focuses on first-time setup.** If AGA Plus says “Waiting for gamepad” or EVO keeps picking the left stick, the new wizard helps you check each connection and bind vJoy X under Wheel. If steering already works, keep your current bindings.

Download **AGA-Plus-v1.4.1-Portable.zip** for Windows x64. Extract the whole ZIP for a new installation. The source archives require a build. [First setup and vJoy guide](https://github.com/dreamourne/AGA-Plus-EVO/blob/v1.4.1/docs/INSTALL.md)

## What's new

The **Setup wizard** checks XInput and vJoy separately. Green means connected. A red indicator tells you which device needs attention. Open **EVO → Diagnostics → Setup wizard** at any time. Use **Next**, **Back** and **Replay** to follow the offline tutorial.

**Auto** can recover a single replacement XInput slot outside a drive. Manual selection stays fixed. New profiles start with Auto Calibration on. While parked, you can recheck steering range below the telemetry graph. Read the changes again in **Settings → What's new**.

## Updating

**Upgrading from v1.4.0?** Keep your current folder. Open **Settings → Check for updates** and choose **Update**. Once downloaded, leave the track and bring AGA Plus to the foreground. The revised v1.4.0 restarts automatically. On the first v1.4.0 build, **Cancel installation** means the update is queued. Exit AGA Plus from the tray, wait a few seconds and reopen it. Clicking Cancel removes the download.

For a manual upgrade, exit AGA Plus, back up your folder and extract the ZIP elsewhere. Replace **only AGAPlus.exe** in the original folder. Keep your INI files, presets, car links, calibrations and EVO bindings. The in-app update also replaces only the executable. Older text guides in that folder may still describe v1.4.0.

Before updating, keep a separate copy of your folder. The updater saves a local Backup-update ZIP and AGAPlus.previous.exe. To roll back, exit the app completely and restore your saved folder. Keep backups private.

## Compatibility

XInput and vJoy are required. PlayStation controllers need a mapper. Trigger vibration remains experimental. The EXE is unsigned. The steering, Drift and calibration algorithms are unchanged.

Based on Advanced Gamepad Assist by adam10603. The port is free.
