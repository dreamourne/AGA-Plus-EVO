# Changelog

## 1.3.0

First standard GitHub release with a versioned Windows x64 portable build, six presets and direct download links. Steering, Drift and calibration behaviour are unchanged from v1.3.0-beta.1.

## 1.3.0-beta.1

- Package the RC4 steering, Drift, Drive detection and continuous calibration for public testing.
- Add bilingual setup and mode comparisons, refreshed screenshots and a simulated calibration animation.
- Wait for a fresh centred reading in the simulated binding test after a forced stall.

## 1.3.0-rc.4

- Measure steering range during continuous travel with a soft start and return. Preserve previous values on an uncertain fit.
- Press the brake to cancel an automatic sweep. Stick and throttle no longer request cancellation. EVO still receives physical pad inputs. Motion and telemetry safeguards remain active.

## 1.3.0-rc.3

- Require a recent Drive transition and live player checks before automatic steering measurement. Pause, map and garage transitions revoke permission.
- Show EVO page status and restrict binding to detected settings. The check command no longer moves the axis.

## 1.3.0-rc.2

- Added calibration access on the EVO tab with the same action, availability and hints as in Settings.
- Added six steering presets, quick selection on Assist, a vehicle summary and a settings window with advanced options.
- Removed Simplified settings. Linked presets now load automatically. Set vibration to zero to disable it.
- The system cursor hides during a live drive and returns on mouse movement.
- Kept the stable steering, drift and calibration calculations.

## 1.3.0-rc.1

This public release candidate was prepared from the local 1.3.0 stable snapshot. It remains a separate folder.

- Added a first-run device check, language selection, X axis selection and opt-in calibration.
- Added machine-wide vJoy installation discovery, library/driver compatibility checks, free device scanning and guidance for resolving conflicts.
- Extended English and Russian localization to the main controls, settings, tray and diagnostics. Reports retain English field names.
- Added About, open folder and preference reset with backup. Clean initialization no longer reports recovery.
- Added release checks, bilingual guides, sample screenshots and a clean portable package.

Steering calculations, Default, Drift, calibration, range mapping and output timing are inherited from the stable baseline.

## Local 1.3.0 baseline

Per-car lock and range measurement, optional correction, runtime diagnostics and recovery. Physical tests of range on Hyundai i30 N and KTM X-Bow GT4 were performed on the Alpha 4 baseline.

## Local 1.2.0 baseline

Default and Drift modes with car-specific steering lock. Kept separately for rollback.

