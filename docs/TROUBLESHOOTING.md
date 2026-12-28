# Troubleshooting

| Symptom | Action |
| --- | --- |
| Running a new copy shows an older window | Exit the old tray instance. Disable its EVO auto-start before switching folders. |
| Missing DLL, incompatible API or driver mismatch | Repair the x64 vJoy installation and restart Windows. Do not copy a random DLL beside the EXE. |
| Driver disabled, device not configured, X axis missing | Enable the driver and X axis for one device in Configure vJoy. Check the ID. |
| Busy or failed write | Close the other feeder. Click Reconnect vJoy or Refresh devices. If several axes are shown, select a free one and apply while parked. Bind the same device in EVO. |
| No controller | Check the selected slot. Use one XInput mapping. Reconnect the pad or explicitly change the slot while parked. |
| No telemetry | Start Drive and check that packets update. Without live telemetry, assisted steering uses filtering. Check whether the game updated. |
| No calibration | Check focus, neutral stick, gas, wheel centre, geometry and the calibration and geometry settings. Check the saved car ID, then retry on a stationary car. |
| Steering hits full lock early | Check that only the virtual axis is bound. Follow [range calibration](CALIBRATION.md) after changing the EVO axis settings. |
| Settings fail to save | Exit, extract into a new writable folder and check access to the INI files. Do not run from inside a ZIP. |

## Reset and rollback

Settings → Reset preferences creates a Backup folder, restores five settings files and closes the program. Presets, calibration, car links and Windows startup registration remain. Restore backed-up INI files only with AGA Plus closed. To switch versions disable EVO auto-start in the old copy before exiting it.

## Reporting

Use EVO → Diagnostics → Preview report. Review car identifiers and error details before sharing. The timing figures cover application processing and exclude hardware, display and game latency. For Drift there is a local CSV export of up to 30 seconds. Include Windows, game and driver versions, pad model, mapping method and exact steps. No need to post a full game log.

## Updating

Choose Open GitHub to visit the latest release in your browser. AGA Plus only checks the version. It never downloads or installs updates. Later dismisses the notice. Skip this version silences reminders for that release only. Manual checks still work.

Download the Portable ZIP from https://github.com/dreamourne/AGA-Plus-EVO/releases/latest and extract it separately. Exit AGA Plus from the tray, back up your entire folder and replace only AGAPlus.exe. Keep your INI files, presets, Cars and SteeringLocks. To roll back, close the app and restore the backup.
