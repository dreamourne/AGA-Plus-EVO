# Installation and controls

[Full first-run sequence](START-EN.txt) · [Инструкция на русском](START-RU.txt)

![First launch example with no pad or driver](screenshots/welcome.png)

## Upgrading from v1.3.0

Close AGA Plus from the tray. Back up its folder and extract the new ZIP separately. Replace only **AGAPlus.exe** in your existing folder and launch it there. Your custom presets, car profiles and steering measurements stay in place.

If you already have v1.4.0, the updater will not offer the same version again. To get automatic restarts, follow the manual steps above once.

## Automatic updates

After you approve an update, AGA Plus verifies the download against the GitHub SHA-256 digest. Bring AGA Plus to the foreground after driving, loading or calibration ends. “Done! Restarting now...” appears for two seconds. AGA Plus then closes, backs up your profile in `Backup-update-*.zip`, installs the new EXE and reopens automatically.

## Controllers

| Controller | Setup |
| --- | --- |
| Xbox or compatible XInput | Connect before starting. Check a slot appears in the welcome screen. |
| DualShock 4 / DualSense | In one controller mapper, select an Xbox-compatible XInput output for the pad. Verify AGA Plus itself sees an XInput slot. A game-specific mapping may be invisible outside the game. |
| Switchable generic pad | Select XInput mode before connecting. DirectInput alone is unsupported. |
| Multiple pads | In EVO → Diagnostics select a specific XInput slot and apply while stationary. Auto retains the first detected slot until restart. |

If one pad appears twice, disable overlapping mappings. Check steering, brake and throttle separately while parked. For unreliable input, test one wired connection first.

## Axis assignment

Use [vJoy releases](https://github.com/BrunnerInnovation/vJoy/releases). The development PC had vJoy 2.2.2.0. Use Configure vJoy to enable X for a free device ID. Check the same number in AGA Plus and bind its X axis to steering in EVO. Keep one steering binding. Check centre and direction before enabling automatic motion.

In **Gamepad → Steering**, click **X** beside **L Stick**. Click the **Wheel → Steering** binding, then move the left stick left or right. Confirm that EVO selected **vJoy X**.

If EVO selected the physical stick, clear that assignment and use **Bind steering axis**. Open EVO control settings from the main menu, then confirm in AGA Plus and put EVO in axis capture within eight seconds. A one-second full-axis command follows. Esc in AGA Plus cancels. If the button is unavailable check gamepad, assistance, vJoy and telemetry in Diagnostics.

[Calibration](CALIBRATION.md) · [Troubleshooting](TROUBLESHOOTING.md)
