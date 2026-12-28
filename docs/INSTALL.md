# First setup for Windows x64

[Русский](../README-RU.md)

1. **Check the controller first.** Exit older copies from the tray. Extract the entire Portable ZIP into a writable folder. Connect one controller and start AGAPlus.exe. Open **EVO → Diagnostics → Setup wizard** if needed. Move the left stick. If XInput stays red, check the controller in **Win + R → joy.cpl → Properties** and try a USB data cable. AGA needs an XInput controller. PS4 and PS5 pads need one Xbox-compatible mapping.

2. **Check vJoy X.** Green and Connected? Skip to step 3. If vJoy is missing, close EVO and exit AGA Plus from the tray. In [vJoy 2.2.2.0 → Assets](https://github.com/BrunnerInnovation/vJoy/releases/tag/v2.2.2.0), run **vJoySetup_v2.2.2.0_Win10_Win11.exe**. Leave the defaults and restart Windows if prompted. SDK.zip is for developers.

   Open **Start → Configure vJoy**. At the bottom left, tick **Enable vJoy** only if it is unchecked. Choose device **1** or a free ID. On the left under **Axes (max 8)** tick **X**. Leave **Enable Effects**, other axes and buttons alone. Click **Apply** if available and close the window. Keep **vJoy Feeder** closed.

   Reopen AGA Plus. In **Diagnostics → Find axes**, choose the same vJoy ID marked **OK** and click **Apply devices** if needed. XInput 0 and vJoy #1 work together. Their numbers do not need to match.

3. **Check both bars outside a drive.** Move the stick past 20% each way, then release it. Both bars should follow the same direction and return to centre. Different percentages are normal. Wait for **Ready to bind**.

4. **Bind the virtual wheel.** Open controls from EVO’s main menu. In **Gamepad → Steering**, clear only **L Stick** with the X. Keep throttle, brake and buttons. Open **Wheel**. In AGA Plus choose **Bind steering axis** and confirm. Within **8 seconds**, switch back to EVO and click the **Steering** binding. Release the stick and triggers. AGA sends a one-second pulse. Verify that the game picked **vJoy X**. If already bound, just check it.

5. **First drive.** Auto Calibration starts enabled on new profiles. On a new car, press **Drive**, keep EVO focused and stay parked with all controls released for about five seconds. Wait for the wheel to return to centre. **Brake to cancel.** Check centre and both directions before driving.

![Expected result when both devices respond](screenshots/ready-bind.png)

## When setup stops

| What you see | What to do |
| --- | --- |
| XInput red, vJoy green | Leave the driver alone. Try one pad via USB, select its XInput slot in Diagnostics and click Apply devices. If Windows sees the pad but AGA does not, check your mapper or HidHide access. |
| vJoy red, XInput green | Check Enable vJoy at the bottom left, the device ID, then X under Axes. A grey Apply button can mean nothing changed. Reopen AGA Plus after installing the driver. |
| Busy | Exit any other AGA Plus from the tray and close vJoy Feeder. Retry Reconnect vJoy. If another app needs that device, choose a free ID in both programs and bind that axis again. |
| Driver mismatch or missing DLL | Repair the x64 driver using its installer, then restart Windows. Avoid loose DLL downloads. |
| Bind steering axis is grey | Turn Assist on. Both devices must be green. Finish the steering test and open EVO control settings from the main menu, outside Drive. No telemetry in menus is normal. |
| The pulse stops or EVO picks L Stick | Clear the incorrect binding. Release the stick, buttons and triggers. Check for stick drift in joy.cpl and click Steering with the mouse before the countdown ends. |

![Where to find vJoy setup in the wizard](screenshots/vjoy-install.png)

## Updating an existing copy

**Upgrading from v1.4.0?** Keep your current folder. Open **Settings → Check for updates** and choose **Update**. Once downloaded, leave the track and bring AGA Plus to the foreground. The revised v1.4.0 restarts automatically. On the first v1.4.0 build, **Cancel installation** means the update is queued. Exit AGA Plus from the tray, wait a few seconds and reopen it. Clicking Cancel removes the download.

For a manual upgrade, exit AGA Plus, back up your folder and extract the ZIP elsewhere. Replace **only AGAPlus.exe** in the original folder. Keep your INI files, presets, car links, calibrations and EVO bindings. The in-app update also replaces only the executable. Older text guides in that folder may still describe v1.4.0.

[Calibration](CALIBRATION.md) / [Troubleshooting](TROUBLESHOOTING.md)
