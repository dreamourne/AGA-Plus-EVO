# Changelog

## 1.4.1

Diagnostics shows detected controllers and vJoy devices with an X axis. If one pair is already connected, just move the left stick. The two bars show input and steering output. For all possible slots and IDs, open Advanced diagnostics.

Setup wizard now shows both live bars on its first three steps.

**Updates are now manual** so you can see exactly what you download and where it comes from. AGA Plus checks for new versions and opens GitHub only when you click **Open GitHub**. You can also choose **Later** or **Skip this version**.

**This release focuses on first-time setup.** If AGA Plus says “Waiting for gamepad” or EVO keeps picking the left stick, the new wizard helps you check each connection and bind vJoy X under Wheel. If steering already works, keep your current bindings.

The **Setup wizard** checks XInput and vJoy separately. Green means connected. A red indicator tells you which device needs attention. Open **EVO → Diagnostics → Setup wizard** at any time. Use **Next**, **Back** and **Replay** to follow the offline tutorial.

**Auto** can recover a single replacement XInput slot outside a drive. Manual selection stays fixed. New profiles start with Auto Calibration on. While parked, you can recheck steering range below the telemetry graph. Read the changes again in **Settings → What's new**.

Existing calibration files and preferences are retained. Older seven-line profiles without an automatic calibration field stay manual. [Upgrade instructions](README.md#updating-an-existing-installation).

## 1.4.0

### Input and feedback

The live input loop now requests a 1 ms wait between passes with a connected pad and vJoy. Binding and calibration keep the previous timing. Default, Drift and calibration calculations are unchanged.

Wheelspin and rear slides mainly use the left grip. Front slip and braking mainly use the right. Short road impacts replace continuous low-level vibration. XInput continues to drive the grips when trigger effects are active.

The vibration panel includes six effects and experimental LT and RT levels. New profiles start at 100% master, 80% LT and 60% RT. A successful trigger test does not guarantee feedback during a drive. Both trigger sliders can be set to zero.

### Updates and saved settings

AGA Plus checks stable GitHub releases at startup and asks before downloading. Users can postpone, skip or cancel. After you approve an update, AGA Plus verifies the download against the GitHub SHA-256 digest. Bring AGA Plus to the foreground after driving, loading or calibration ends. “Done! Restarting now...” appears for two seconds. AGA Plus then closes, backs up your profile in `Backup-update-*.zip`, installs the new EXE and reopens automatically. For the first upgrade from v1.3.0, follow the [manual upgrade steps](README.md#upgrading-from-v130).

## 1.3.0

First standard GitHub release with a versioned Windows x64 portable build, six presets and direct download links. Steering, Drift and calibration behaviour are unchanged from v1.3.0-beta.1.

## 1.3.0-beta.1

1. Package the RC4 steering, Drift, Drive detection and continuous calibration for public testing.
1. Add bilingual setup and mode comparisons, refreshed screenshots and a simulated calibration animation.
1. Wait for a fresh centred reading in the simulated binding test after a forced stall.

## 1.3.0-rc.4

1. Measure steering range during continuous travel with a soft start and return. Preserve previous values on an uncertain fit.
1. Press the brake to cancel an automatic sweep. Stick and throttle no longer request cancellation. EVO still receives physical pad inputs. Motion and telemetry safeguards remain active.

## 1.3.0-rc.3

1. Require a recent Drive transition and live player checks before automatic steering measurement. Pause, map and garage transitions revoke permission.
1. Show EVO page status and restrict binding to detected settings. The check command no longer moves the axis.

## 1.3.0 calibration preview

1. Added calibration access on the EVO tab with the same action, availability and hints as in Settings.
1. Added six steering presets, quick selection on Assist, a vehicle summary and a settings window with advanced options.
1. Removed Simplified settings. Linked presets now load automatically. Set vibration to zero to disable it.
1. The system cursor hides during a live drive and returns on mouse movement.
1. Kept the stable steering, drift and calibration calculations.

## 1.3.0-rc.1

This public release candidate was prepared from the local 1.3.0 stable snapshot. It remains a separate folder.

1. Added a first-run device check, language selection, X axis selection and opt-in calibration.
1. Added machine-wide vJoy installation discovery, library/driver compatibility checks, free device scanning and guidance for resolving conflicts.
1. Extended English and Russian localization to the main controls, settings, tray and diagnostics. Reports retain English field names.
1. Added About, open folder and preference reset with backup. Clean initialization no longer reports recovery.
1. Added release checks, bilingual guides, sample screenshots and a clean portable package.

Steering calculations, Default, Drift, calibration, range mapping and output timing are inherited from the stable baseline.

## Local 1.3.0 baseline

Per-car lock and range measurement, optional correction, runtime diagnostics and recovery. Physical tests of range on Hyundai i30 N and KTM X-Bow GT4 were performed on the Alpha 4 baseline.

## Local 1.2.0 baseline

Default and Drift modes with car-specific steering lock. Kept separately for rollback.

