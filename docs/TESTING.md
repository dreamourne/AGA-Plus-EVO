# AGA Plus 1.4.1 verification

Run `.\Build.ps1 -Test -Package` on an interactive Windows x64 desktop. Test output includes a temporary directory for screenshots. Hardware is simulated unless a developer explicitly enables the optional read-only device check.

| Check | Scope and result |
| --- | --- |
| Baseline | The release checks pinned RC4 source regions including the continuous sweep and brake cancellation. Check-Steering.ps1 normalizes line endings and surrounding whitespace. |
| Runtime | Fake inputs, disconnect, reconnect, write failure, watchdog, direct input, assisted range, bypass, shutdown and reports passed. |
| Calibration | Synthetic car ID, spawn, sweep, stale data, interruption, curve rejection and storage scenarios passed. |
| User interface | Off-screen WinForms audit passed 24 combinations per language. Tooltips covered 59 controls per theme and language. Work-area simulations passed at 100%, 125% and 150% equivalents. |
| Portable | Fresh directory with spaces and Cyrillic characters, built-in tests, preview rendering and all six bundled presets passed. Missing devices were simulated. An unavailable directory was rejected. |
| Update | Run `./tests/UpdateCycle.ps1` after a stable package build. It tests the child process, corruption rejection, backup, restart and rollback using a disposable local profile. The optional live UpdateTests check only downloads and verifies the current public asset. |
| PlayStation | XInput mapping only. USB, Bluetooth and rumble forwarding on physical DualShock 4 and DualSense devices still need owner testing. |
| Installed driver | Read-only check on the development computer found vJoy via registry, matched version 222 hex for both sides and detected a busy device. No live axis ownership was requested by this check. |

In a separate stress test, a simulated 350 ms block inside the device write left the last accepted command active until the call returned. The worker still serializes writes. A delayed telemetry test exercises a different path. Real driver behaviour under a blocked write remains unverified.

## Release checks

The live input loop uses the shorter wait only with a connected pad, active vJoy output and online telemetry outside binding and calibration. The source check verifies this timing change separately. Timing in Windows varies. No end-to-end display latency is claimed.

The trigger test can work while LT and RT stay silent during a drive. This was observed on Xbox Series X|S hardware. The XInput grip motors continued to work. Trigger effects remain experimental.

## Outstanding manual checks

1. Start the extracted ZIP on a clean Windows x64 machine without vJoy or a pad. Confirm first-run guidance, local monitor mode and retry after driver installation.
1. Verify actual Windows display scaling at 100%, 125% and 150%, including a smaller desktop and mixed-DPI screen changes.
1. Test a genuinely read-only install directory, a normal non-admin user and a protected settings file.
1. Test physical Xbox and mapped PlayStation pads, wireless disconnect, second pad, occupied axis and release. Check neutral and recovery while parked.
1. Bind the axis in EVO, run fresh and cached calibration, cancel a sweep, compare both stationary endpoints and restart EVO. Check Default and Drift independently. Repeat after changing steering setup.

The migration audit used a local release fixture with the original and revised 1.4.0 binaries, compared profile files and backups, and checked rollback. Restart was tested separately in check mode. Public GitHub delivery needs verification after publication.

Work-area simulation is a screen-fit check. It does not change Windows DPI. A fresh folder on the development PC does not verify driver installation or a clean operating system.

