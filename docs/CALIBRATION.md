# Steering lock and range

**Steering lock** measures road wheel angle in degrees. **Range** is the fraction of vJoy X needed to reach that lock. It is independent of the steering wheel animation. A 72% coefficient maps a full assisted steering command to 72% of the axis. Stick position can differ from the command due to filtering, speed and countersteer.

1. Verify centre and direction on a parked car. Check Settings → Advanced → Auto wheelbase and steering lock.
2. Auto Calibration is on for new profiles. Check your saved choice in Settings after an upgrade. Steering Range Correction is enabled in Advanced by default and is only applied with valid data. This applies to Default and Drift.
3. Enter Drive. Keep EVO in focus, car stationary, stick and accelerator released. On a missing measurement the virtual axis moves toward full right lock and returns to centre. Allow about six seconds. Press the brake to cancel. The steering stick is ignored during automatic movement. EVO still receives pedals and buttons directly. Movement, stale data or leaving Drive aborts the sweep.
4. Confirm the saved angle and range. Slowly check both endpoints on a stationary car. The measurement uses the right side for both directions.

The button below live telemetry, the EVO tab and Settings share the same calibration action. When a sweep is interrupted, use **Retry auto calibration** if offered. After changing axis settings use **Recalibrate range** below the graph or **Recheck range** in EVO while parked, then focus EVO. For a changed mechanical steering lock, turn Auto Calibration off, choose **Recalibrate steering** and follow the prompts to hold full right for two seconds, release and repeat. Turn automatic measurement back on if wanted.

With Auto Calibration off, saved measurements remain available. Turning correction off restores full output range. Direct input and binding bypass correction. If data is missing or unreliable, check Diagnostics before trying again. Avoid copying SteeringLocks between different EVO control configurations.

