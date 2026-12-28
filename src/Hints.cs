using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Collections.Generic;

partial class AGA {
 static bool keyboardNav;
 static void FocusMark(Control c, Graphics g){
  if(!keyboardNav||!c.Focused)return;
  using(var pen=new Pen(hot,2))g.DrawLine(pen,2,4,2,c.Height-4);
 }
 partial class PanelForm {
  protected override bool ProcessCmdKey(ref Message msg,Keys key){
   if(key==Keys.Escape&&watch.Elapsed.TotalSeconds-bind<9){CancelAction("Cancelled");return true;}
   if((key&Keys.KeyCode)==Keys.Tab)keyboardNav=true;
   return base.ProcessCmdKey(ref msg,key);
  }
  // Translated and condensed steering guidance from Adam D., Advanced Gamepad Assist 1.5.5 (MIT).
  static readonly Dictionary<string,string> tips=new Dictionary<string,string>{
   {"Drift","Включает Drift и открывает настройки слева. Отпусти стик в заносе для захвата угла. Выключи Drift, чтобы вернуться в Default.|Enable Drift and open its settings on the left. Release the stick in a slide to capture the angle. Switch off for Default."},
   {"Save last 30 s to CSV","Сохраняет до 30 секунд руления, газа, тормоза и продольного скольжения обоих задних колёс. CSV остаётся в папке AGA Plus.|Export up to 30 seconds of steering, throttle, brake and individual rear slip ratios in the AGA Plus folder."},
   {"Slide0","Сила базового контрруления и поправки для удержания угла. Снизь, если машину резко выпрямляет. При 0% остаётся защита от разворота.|Strength of steady countersteering and angle correction. Lower if the car snaps straight. At 0% only spin protection remains."},
   {"Slide1","Скорость реакции стика и захвата угла при перекладке. Повысь, если руль запаздывает, снизь при рывках.|Steering response and capture speed during transitions. Raise if steering lags, lower if it feels abrupt."},
   {"Slide2","Добавляет контрруление при большом или быстро растущем угле. Снизь, если машину резко выпрямляет на больших углах.|Adds countersteering at high or rapidly growing angles. Lower if the car snaps straight at high angles."},
   {"Save drift","Сохраняет три настройки Drift в AngleHold.ini для всех машин. Default и пресеты не меняются.|Save three Drift settings to AngleHold.ini. Default and presets stay unchanged."},
   {"Reset drift","Вернуть значения 100%, 50% и 40%. Нажми Save drift для сохранения.|Restore 100%, 50% and 40%. Select Save drift to keep them."},
   {"Rate","Скорость реакции на стик. Меньше — плавнее и стабильнее, но слишком низкое значение даёт задержку.|Lower values smooth the steering and help stability. Too low can feel unresponsive."},
   {"RateIncrease","Как меняется отклик при разгоне. Плюс ускоряет руль, минус замедляет. При 0% ограничение угла всё равно действует.|Positive values speed up steering as you accelerate. Negative values slow it down. At 0% the steering limit still applies."},
   {"TargetSlip","Целевой угол увода передних шин в процентах от базового. Выше — больше выворот и скольжение. Начни с 90–100%.|Higher values allow more steering and more front tyre scrub. Try 90–100% of the base slip angle first."},
   {"Counter","Усиливает ручное контрруление в заносе. Если машину бросает в другую сторону, попробуй значение ниже 50%.|Higher values make countersteering stronger but can cause a slide the other way. Try staying below 50%."},
   {"DynamicLimit","При заносе ограничивает доворот внутрь поворота. Выше — сильнее ограничение, меньше скользят передние шины.|Higher values restrict inward steering more during oversteer to help preserve front grip."},
   {"Response","Насколько активно руль выравнивает машину. Меньше — легче пустить её в занос. Больше — сильнее стабилизация.|Low values let the rear slide more freely. Higher values help straighten the car and prevent oversteer."},
   {"MaxSelfDeg","Предел автоматического подруливания. 90° подходит для большинства машин. Попробуй 5° для большей свободы в заносе. На Damping не влияет.|Caps self-steering. Try 90° for most cars or 5° for a looser feel. Damping is independent of this limit."},
   {"Damping","Гасит раскачку при возврате руля в центр. Начни со значения Response и чуть повысь, если машину продолжает качать.|Counters yaw as steering returns to centre. Start near Response and increase if the car wobbles."},
   {"DeadZone","Игнорирует мелкие движения стика у центра. Выбери минимум, при котором отпущенный стик не поворачивает руль.|Use the smallest deadzone that prevents unwanted steering when you let go of the stick."},
   {"Settings","Открыть настройки программы и калибровку.|Application settings and calibration."},
   {"Enable Advanced Gamepad Assist","Включает обработку стика. Если выключить, vJoy передаёт прямой сигнал без сглаживания и коррекции.|Switch off to send the raw stick to vJoy without smoothing or correction."},
   {"SlipDeg","Базовый угол увода передних шин в градусах. При Target slip angle 100% это исходная цель до поправок на сцепление.|Base front slip angle in degrees. At 100% target slip this is the starting value before grip adjustments."},
   {"LockDeg","Максимальный угол поворота передних колёс в одну сторону. При меньшем значении тот же расчётный угол требует большего отклонения стика vJoy.|Maximum road wheel angle on one side. A smaller value gives more vJoy output for the same requested angle."},
   {"Wheelbase","Расстояние между осями в метрах. Нужно для расчёта скольжения задней оси. Укажи базу своей машины.|Distance between axles in metres. Set it to your car’s wheelbase to estimate rear slip correctly."},
   {"Assist","Настрой реакцию стика и помощь при заносе.|Tune stick response and steering correction."},
   {"EVO","Настрой ось vJoy и параметры машины. Режим меняется на Assist.|Set up vJoy and vehicle geometry. Use Assist to change modes."},
   {"Presets","Загружай и сохраняй наборы настроек руления.|Load or save groups of steering settings."},
   {"Show presets","Открывает список сохранённых настроек. Текущие значения пока не меняются.|Open the preset list without changing the current settings."},
   {"Steering setup","Открывает вкладку EVO с геометрией машины, мёртвой зоной и привязкой руля.|Open vehicle geometry, stick deadzone and steering binding on the EVO tab."},
   {"Save settings","Сохраняет параметры руления и Drift для следующего запуска. Именованные пресеты не меняются.|Save steering and drift settings for next launch. Named presets stay unchanged."},
   {"Load and apply","Сразу применяет выбранный пресет и сохраняет его значения для следующего запуска.|Apply the selected preset now and keep its settings for next launch."},
   {"Save preset","Записывает 12 параметров под указанным именем. Для копии введи новое имя.|Save 12 steering settings under this name. Enter a new name to create a copy."},
   {"Steering Range Correction","Подстраивает ход vJoy под точку полного выворота этой машины. Для замера включи Auto Calibration и остановись. Выключи коррекцию, чтобы вернуть полный диапазон оси.|Maps the vJoy output to this car’s full-lock point. Enable Auto Calibration and park to measure. Switch off to restore full axis travel."},
   {"Recheck range","Повторный замер диапазона. Вернись в EVO, удерживай машину на месте и отпусти стик и газ. Для ручного замера угла выключи Auto Calibration.|Measure travel again. Focus EVO, stay parked and release stick and throttle. Turn Auto Calibration off to remeasure lock manually."},
   {"Auto Calibration","Для новой машины или машины без замера диапазона в Default и Drift. На месте без газа программа сама повернёт руль вправо и вернёт в центр. Для отмены нажми тормоз. Не трогай газ, игра его видит. Отключение сохраняет уже измеренные углы.|For new cars or missing range data in Default and Drift. At rest with no throttle, steers right then returns to centre. Brake to cancel. EVO still receives throttle. Turning this off keeps saved locks."},
   {"Retry auto calibration","На стоянке нажми и вернись в EVO. Отпусти стик и газ. Программа повернёт руль и вернёт его в центр.|While parked, click and return to EVO. Release stick and throttle. The tool will steer to full lock and back."},
   {"Recalibrate steering","Остановись, нажми и удерживай стик вправо до упора 2 секунды. Если угол сильно изменился, отпусти и повтори. До проверки действует старое значение.|Stop, click and hold the stick fully right for 2 seconds. Release and repeat if prompted. Keeps the old lock until verified."},
   {"Cancel calibration","Оставляет прежнее значение выворота.|Keep the previous steering lock."},
   {"Diagnostics","Устройства, частота цикла, сбои и локальный отчёт.|Devices, loop rate, faults and local report."},
   {"Cancel binding","Немедленно отменяет привязку оси.|Cancel the binding pulse."},
   {"Bind steering axis","Только в меню управления EVO. После подтверждения есть 8 секунд, чтобы включить назначение руля. Затем ось отклонится вправо на секунду.|Use only in EVO control settings. After confirmation select steering within 8 seconds. The axis moves fully right for one second."},
   {"Link selected preset","Связывает выбранный на вкладке Presets профиль с текущей машиной и применяет его. Сначала проверь название машины.|Apply the preset selected in Presets and link it to the detected car. Check the car name first."},
   {"Unlink","Снимает привязку к этой машине и возвращает прежние настройки. Файл пресета остаётся.|Remove this car’s link and restore previous settings. Keeps the preset file."},
   {"Auto wheelbase and steering lock","Оценивает базу на малой скорости. Для автоматического замера включи автокалибровку в настройках. Выворот сохраняется отдельно для каждой машины.|Estimates wheelbase at low speed. Use Auto Calibration in Settings for hands-free measurement. Lock is saved per car."},
   {"Adapt to front tyre slip","При пробуксовке передних колёс или работе ABS уменьшает целевой угол увода максимум на 15%, чтобы сохранить сцепление.|Reduces the slip target by up to 15% during front wheel slip or ABS activity to help retain grip."},
   {"Always on top","Оставляет окно поверх игры. Подходит для оконного и безрамочного режимов.|Keep the panel above the game in windowed or borderless mode."},
   {"Hide to tray","Скрывает окно, помощь продолжает работать. Двойной щелчок по значку в трее вернёт окно.|Keep steering active in the background. Double-click the tray icon to reopen."},
   {"Compact view","Скрывает телеметрию и дополнительные настройки. Руление не меняется.|Hide live panels without changing steering."},
   {"Expand","Возвращает панель телеметрии и дополнительные настройки.|Show telemetry and live settings again."},
   {"Enable EVO auto-start","Запускает наблюдатель при входе в Windows. Он открывает AGA Plus вместе с EVO. Выключи, чтобы убрать автозапуск.|Run a watcher at Windows sign-in to open AGA Plus when EVO starts. Switch off to remove auto-start."}
  };

  void Explain(Control c,string pair){
   string[] parts=pair.Split('|');
   string text=parts[english?1:0];
   c.AccessibleDescription=text;
   string result="",line="";
   foreach(string word in text.Split(' ')){
    if(line.Length>0&&line.Length+word.Length>47){result+=line+Environment.NewLine;line="";}
    line+=(line.Length==0?"":" ")+word;
   }
   hint.SetToolTip(c,result+line);
  }
  void ExplainControls(Control group){
   foreach(Control c in group.Controls){
    string tip;
    if(tips.TryGetValue(c is Slider?((Slider)c).key:c.Text,out tip))Explain(c,tip);
    if(c is Panel)ExplainControls(c);
   }
  }
  void ExplainAll(){
   ExplainControls(this);
   Explain(driftState,"Holding angle означает, что цель зафиксирована. Для выхода из Drift выключи переключатель на Assist.|Holding angle means the target is locked. Turn Drift off on Assist to return to Default.");
   Explain(modeStatus,"Default — прежний режим Grip. Для включения Drift используй переключатель на Assist.|Default uses the original Grip steering. Use the Drift switch on Assist.");
   Explain(currentAngle,"Текущий угол скольжения задней оси. Знак показывает сторону заноса.|Estimated rear slip angle. The sign indicates slide direction.");
   Explain(heldAngle,"Цель удержания. Прочерк означает, что угол ещё не захвачен. Отклонение стика чуть больше половины хода снимает удержание.|Captured target. A dash means no lock. Move the stick just past halfway to release.");
   Explain(driftMeter,"Base — базовое контрруление по движению передней оси. Est. wheels — оценка выворота по выходу vJoy. Плюс вправо, минус влево.|Base is steady countersteering from front axle motion. Est. wheels is vJoy output times steering lock. Positive is right.");
   Explain(palette,"Выбрать тему оформления.|Choose a theme.");
   Explain(gearButton,"Язык, окно, калибровка и диагностика.|Language, window, calibration and diagnostics.");
   Explain(quick,"Загрузить настройки руля. Режим дрифта включается отдельно.|Apply a steering preset. Drift mode is separate.");
   ExplainControls(preferences);
   Explain(liveCalibration,tips[recalibrate.Text]);
   Explain(languageChoice,"Язык интерфейса и подсказок.|Language for controls and tooltips.");
   mixer.AccessibleName=T("Vibration effects","Эффекты вибрации");
   Explain(mixer,"Открыть настройки вибрации и вернуть значения по умолчанию.|Tune individual effects or restore vibration defaults.");
   Explain(updateSwitch,"Проверять стабильные релизы GitHub при запуске. Загрузка только с вашего согласия.|Check stable releases at launch. Downloads require your approval.");
   Explain(updateCheck,"Проверить релиз, открыть предложение или отменить установку до выхода.|Check for releases, review an offer or cancel installation before exit.");
   Explain(effectButton,"Отдельная сила вибрации шин, ABS, поребриков, передач, двигателя и дороги.|Tune grip, ABS, kerbs, shifts, engine and road vibration.");
   Explain(more,"Параметры геометрии, сцепления и коррекции диапазона.|Geometry, tyre slip and range correction.");
   Explain(folderButton,"Открыть папку с настройками, пресетами и замерами.|Open the folder containing settings, presets and measurements.");
   Explain(resetButton,"Создаёт резервную копию и возвращает исходные настройки. Замеры и пресеты сохраняются.|Back up and reset preferences. Keeps measurements and presets.");
   Explain(aboutButton,"Версия и справка по геймпадам.|Version and controller help.");
   Explain(newsButton,"Показать изменения в установленной версии AGA Plus. Работает без интернета.|Review changes in your installed version of AGA Plus, even offline.");
   Explain(names,"Выбери пресет для привязки. Двойной щелчок сразу загрузит его.|Select a preset to link it. Double-click to load and apply.");
   Explain(name,"Имя пресета. Измени его перед сохранением, чтобы оставить оригинал.|Change the name before saving to keep the original preset.");
   Explain(rumble,"Нажмите для настройки эффектов вибрации.|Click to tune vibration effects.");
   Explain(power,"Сила вибрации. Уменьши, если эффекты слишком резкие. При 0% моторы выключены.|Vibration strength. Lower it for gentler feedback. 0% silences the motors.");
   Explain(alpha,"Непрозрачность окна. Уменьши, чтобы видеть трассу за панелью.|Lower opacity to see the track through the panel.");
   Explain(rim,"Команда на виртуальный руль в масштабе ±90°. Фактический угол колёс машины может отличаться.|Virtual steering command scaled to ±90°. Actual road wheel angle may differ.");
   Explain(trace,"Последние 9 секунд. Сравни движение стика с командой на руль и вкладом самовыравнивания.|Compare stick input, steering output and automatic correction over the last 9 seconds.");
   string[] legend={"Отклонение левого стика до обработки.|Raw horizontal input from the left stick.","Итоговая команда руления для vJoy после обработки.|Final steering command sent to vJoy after processing.","Часть команды, которую добавило автовыравнивание.|Steering added by automatic correction."};
   for(int i=0;i<3;i++)Explain(meters[i],legend[i]);
   foreach(Control c in side.Controls){
    if(c.Tag as string=="legend")Explain(c,legend[c.Text=="Stick"?0:c.Text=="Output"?1:2]);
    if(c.Text.StartsWith("Opacity"))Explain(c,"Уменьши непрозрачность, чтобы видеть трассу за панелью.|Lower opacity to see the track through the panel.");
   }
   Explain(geoText,"База, выворот и поправка на сцепление. Saved — сохранено для машины, fallback — нужна калибровка, manual — вручную, session — не удалось записать на диск.|Current wheelbase, steering lock and grip adjustment multiplier.");
   Explain(checkText,"Сравнение направления автокоррекции с боковым скольжением задней оси.|Compares automatic steering direction with estimated rear slip.");
   Explain(tally,"Время коррекции против заноса и в его сторону. Счётчики показывают направление, а не успешность манёвра.|Time correcting against and with rear slip. Indicates direction, not whether the slide was recovered.");
   Explain(reading,"Геймпад, скорость, вход стика и выход на руль. Без данных EVO в режимах помощи работает только сглаживание.|Controller, speed, stick input and steering output. Offline, Assist only smooths the input.");
   Explain(speedText,"Скорость машины по данным EVO.|Vehicle speed from EVO telemetry.");
   foreach(Control p in new Control[]{this,main,pages[1],pages[2],driftPanel,side,preferences})foreach(Control c in p.Controls){
    if(c.Text=="Unpin window")Explain(c,"Снимает закрепление окна поверх игры.|Stop keeping the window above the game.");
   }
  }
  void HelpCheck(){
   timer.Stop();
   foreach(bool sport in new[]{true,false}){
    Skin(sport,false);Choose(0);
    foreach(bool language in new[]{false,true}){
     english=language;ExplainAll();int count=0;
     foreach(Control p in new Control[]{this,main,pages[1],pages[2],driftPanel,side,preferences})foreach(Control c in p.Controls){
      if(c is ButtonBase||c is Level||c is Slider||c is ListBox||c is TextBox||c is ComboBox){
       if(String.IsNullOrWhiteSpace(hint.GetToolTip(c)))throw new Exception("Missing hint "+c.Text);
       count++;
      }
     }
     Console.WriteLine(Text+" "+(language?"EN":"RU")+" controls with hints: "+count);
    }
    foreach(var b in values.Values)if(b.Visible){
     b.Focus();b.Refresh();
     using(Bitmap bmp=new Bitmap(b.Width,b.Height)){
      b.DrawToBitmap(bmp,b.ClientRectangle);
      if(bmp.GetPixel(0,0).ToArgb()!=surface.ToArgb())throw new Exception("Unexpected border "+b.Text);
     }
    }
   }
   Console.WriteLine("PASS mouse focus, RU and EN hints");
  }
  void HelpSetup(){
   hint.InitialDelay=450;hint.ReshowDelay=100;hint.AutoPopDelay=16000;hint.ShowAlways=true;
   english=EnglishPreference();
   CursorSetup();RefreshLanguage();
   recalibrate.TextChanged+=delegate{Explain(recalibrate,tips[recalibrate.Text]);Explain(quickCalibration,tips[recalibrate.Text]);Explain(liveCalibration,tips[recalibrate.Text]);};
   ExplainAll();
   foreach(Control p in new Control[]{this,main,pages[1],pages[2],driftPanel,side,preferences})foreach(Control c in p.Controls){
    if(c is Slider||c is Level||c is SoftButton||c is Toggle){
     if(c is SoftButton&&(c.Text=="Always on top"||c.Text=="Unpin window"))c.TextChanged+=delegate{Explain(c,c.Text=="Unpin window"?"Снимает закрепление окна поверх игры.|Stop keeping the window above the game.":tips["Always on top"]);};
     c.GotFocus+=delegate{c.Invalidate();};c.LostFocus+=delegate{c.Invalidate();};
     c.MouseDown+=delegate{keyboardNav=false;c.Invalidate();hint.Hide(c);};
    }
   }
  }
 }
}

