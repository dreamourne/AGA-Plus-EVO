# Troubleshooting

| Symptom | Action |
| --- | --- |
| Running a new copy shows an older window | Exit the old tray instance. Disable its EVO auto-start before switching folders. |
| Missing DLL, incompatible API or driver mismatch | Repair the x64 vJoy installation and restart Windows. Do not copy a random DLL beside the EXE. |
| Driver disabled, device not configured, X axis missing | Enable the driver and X axis for one device in Configure vJoy. Check the ID. |
| Busy or failed write | Close the other feeder. In Diagnostics use Find axes and select a usable ID. Apply while parked. Bind that same ID in the game. Retry with Reconnect vJoy. |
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

If Settings shows an update failure, check the connection and folder permissions, then retry. Keep the EXE named AGAPlus.exe. After you approve an update, AGA Plus verifies the download against the GitHub SHA-256 digest. Bring AGA Plus to the foreground after driving, loading or calibration ends. “Done! Restarting now...” appears for two seconds. AGA Plus then closes, backs up your profile in `Backup-update-*.zip`, installs the new EXE and reopens automatically. On an install error, check Update-error.txt. Before sharing a report, remove personal details. Do not upload Backup-update archives.

For older versions without the updater, exit the program and copy only AGAPlus.exe from the new ZIP into your original folder after making a backup. Do not overwrite presets. To roll back, disable updates first and restore AGAPlus.previous.exe under the original name while the app is closed.
