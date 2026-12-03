// EyeGuardian main window: countdown cards, controls, settings, tray icon and
// the break flow (toast → break overlay, postpone, strict mode).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Suite.Core;
using Suite.Shared;

namespace EyeGuardian
{
    static class ConfigStore
    {
        public static readonly string Dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EyeGuardian");
        public static readonly string File_ = Path.Combine(Dir, "eyeguardian_config.json");

        public static EyeConfig Load()
        {
            try
            {
                if (File.Exists(File_)) return EyeConfig.FromJson(MiniJson.Obj(MiniJson.Parse(File.ReadAllText(File_))));
            }
            catch { }
            return new EyeConfig();
        }

        public static bool Save(EyeConfig c)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                string tmp = File_ + ".tmp";
                File.WriteAllText(tmp, MiniJson.Serialize(c.ToJson()));
                if (File.Exists(File_)) File.Replace(tmp, File_, null); else File.Move(tmp, File_);
                return true;
            }
            catch { return false; }
        }
    }

    sealed class CountdownCard : Panel
    {
        readonly Palette P;
        readonly string title, subtitle;
        readonly Color color;
        public bool Enabled_ = true;
        public string Value = "--:--";

        public CountdownCard(Palette p, string title, string subtitle, Color color)
        {
            P = p; this.title = title; this.subtitle = subtitle; this.color = color;
            DoubleBuffered = true;
            Height = 108;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            float s = g.DpiX / 96f;
            Color bg = Enabled_ ? P.Surface : ColorTranslator.FromHtml("#2A3A4A");
            Color fg = Enabled_ ? color : ColorTranslator.FromHtml("#3A5068");
            g.Clear(bg);
            using (var pen = new Pen(fg)) g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            using (var f = Fonts.Ui(10f, FontStyle.Bold)) using (var b = new SolidBrush(Enabled_ ? P.Text : fg))
                g.DrawString(title, f, b, 12 * s, 10 * s);
            using (var f = Fonts.Ui(8f)) using (var b = new SolidBrush(Enabled_ ? P.Faint : ColorTranslator.FromHtml("#2A3A4A")))
                g.DrawString(subtitle + (Enabled_ ? "" : "  (disabled)"), f, b, 12 * s, 30 * s);
            using (var f = Fonts.Mono(22f, FontStyle.Bold)) using (var b = new SolidBrush(fg))
                g.DrawString(Enabled_ ? Value : "off", f, b, 8 * s, 50 * s);
        }
    }

    sealed class MainForm : DarkForm
    {
        public const string Version = "1.2.0";
        const string StartupName = "EyeGuardian";

        EyeConfig cfg;
        readonly BreakScheduler sched;
        readonly Timer tick = new Timer { Interval = 1000 };
        readonly Timer postponeTimer = new Timer();
        double lastTick;
        readonly NotifyIcon tray;
        readonly Icon appIcon;
        readonly Random rng = new Random();
        List<Exercise> shortOrder = new List<Exercise>();
        int shortIdx, longIdx;
        string postponedType;
        bool quitting;

        Label status, idleLbl, modeInfo, err;
        CountdownCard shortCard, longCard;
        Button pauseBtn, saveBtn;
        readonly Dictionary<string, NumericUpDown> spins = new Dictionary<string, NumericUpDown>();
        readonly Dictionary<string, CheckBox> checks = new Dictionary<string, CheckBox>();
        bool loading;
        ComboBox soundBox;
        readonly System.Windows.Forms.Timer previewTimer = new System.Windows.Forms.Timer { Interval = 1800 };
        ToolStripMenuItem trayCountdown, trayPause, trayQuit;
        TrayMenu trayMenu;

        static readonly (string Key, string Label)[] CheckRows =
        {
            ("enable_short_break", "Enable short breaks"),
            ("enable_long_break", "Enable long breaks"),
            ("strict_mode", "Strict mode (limit postpones, no skip)"),
            ("start_minimized", "Start minimized to tray"),
            ("enable_sound", "Enable sounds"),
            ("idle_detection", "Idle detection (pause when away)"),
            ("run_at_startup", "Run at Windows startup"),
            ("respect_fullscreen", "Wait during full-screen apps"),
            ("block_shortcuts", "Block Win / Alt+Tab during breaks"),
        };

        public MainForm(EyeConfig config) : base(Palette.Navy)
        {
            cfg = config;
            sched = new BreakScheduler(cfg);
            appIcon = AppIcons.ToIcon(AppIcons.Eye(64));
            Text = "EyeGuardian";
            Icon = appIcon;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(560, 690);

            BuildUi();
            LoadIntoControls();

            tray = new NotifyIcon { Icon = appIcon, Text = "EyeGuardian", Visible = true, ContextMenuStrip = BuildTrayMenu() };
            tray.DoubleClick += (s, e) => ShowFromTray();

            tick.Tick += (s, e) => OnTick();
            postponeTimer.Tick += (s, e) => OnPostponeElapsed();
            OverlayGuard.Release("EyeGuardian");      // clear a stale claim left by a crash
            FinishLayout();
            RefreshModeInfo();
            SyncStrictControls();
            lastTick = WallClock;
            tick.Start();
            UpdateCountdowns();

            if (cfg.StartMinimized) { WindowState = FormWindowState.Minimized; ShowInTaskbar = false; }
        }

        // ── layout ───────────────────────────────────────────────────────
        void BuildUi()
        {
            var header = new Panel { Location = new Point(0, 0), Size = new Size(560, 60), BackColor = P.Surface };
            var title = Ui.Label("EyeGuardian", P.Text, 15f, FontStyle.Bold);
            title.Location = new Point(18, 14);
            status = Ui.Label("Active", P.Green, 9f, FontStyle.Bold);
            status.AutoSize = false;
            status.TextAlign = ContentAlignment.MiddleRight;
            status.SetBounds(300, 20, 242, 20);
            idleLbl = Ui.Label("", P.Faint, 9f);
            idleLbl.Location = new Point(200, 21);
            header.Controls.AddRange(new Control[] { title, status, idleLbl });
            Controls.Add(header);

            shortCard = new CountdownCard(P, "Short Break", "Eye exercise", P.Accent) { Location = new Point(14, 74), Width = 262 };
            longCard = new CountdownCard(P, "Long Break", "Full rest", P.Orange) { Location = new Point(284, 74), Width = 262 };
            Controls.Add(shortCard);
            Controls.Add(longCard);

            pauseBtn = Ui.Button(P, "Pause", P.Text, P.Surface2);
            pauseBtn.AutoSize = false;
            pauseBtn.SetBounds(14, 194, 110, 40);
            pauseBtn.Click += (s, e) => TogglePause();
            var breakNow = Ui.Button(P, "Break Now", P.Accent, P.Surface2);
            breakNow.AutoSize = false;
            breakNow.Font = Fonts.Ui(10f);
            breakNow.SetBounds(131, 194, 415, 40);
            breakNow.Click += (s, e) => BreakNow();
            Controls.Add(pauseBtn);
            Controls.Add(breakNow);

            Controls.Add(new Panel { Location = new Point(14, 246), Size = new Size(532, 1), BackColor = P.Border });
            var st = Ui.Label("Settings", P.Text, 11f, FontStyle.Bold);
            st.Location = new Point(16, 254);
            Controls.Add(st);

            var grid = new TableLayoutPanel { Location = new Point(18, 282), Size = new Size(528, 140), ColumnCount = 4, RowCount = 5 };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 60));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 60));
            for (int r = 0; r < 5; r++) grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            for (int i = 0; i < EyeConfig.Ranges.Length; i++)
            {
                var range = EyeConfig.Ranges[i];
                int col = (i % 2) * 2, row = i / 2;
                var l = new Label { Text = range.Label, ForeColor = P.Muted, AutoSize = true, Anchor = AnchorStyles.Left, Font = Fonts.Ui(9f) };
                var n = new NumericUpDown { Minimum = range.Min, Maximum = range.Max, Width = 54, Anchor = AnchorStyles.Right, Font = Fonts.Ui(9f) };
                Ui.StyleInput(n, P);
                n.ValueChanged += (s, e) => MarkDirty();
                spins[range.Key] = n;
                grid.Controls.Add(l, col, row);
                grid.Controls.Add(n, col + 1, row);
            }
            Controls.Add(grid);

            var checkGrid = new TableLayoutPanel { Location = new Point(18, 428), Size = new Size(528, 130), ColumnCount = 2, RowCount = 5 };
            checkGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            checkGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            for (int i = 0; i < CheckRows.Length; i++)
            {
                var c = new CheckBox { Text = CheckRows[i].Label, ForeColor = P.Muted, AutoSize = true, Font = Fonts.Ui(9f), Margin = new Padding(0, 2, 0, 2) };
                c.CheckedChanged += (s, e) => MarkDirty();
                checks[CheckRows[i].Key] = c;
                checkGrid.Controls.Add(c, i % 2, i / 2);
            }
            // sound set: in the free cell next to the last checkbox
            var soundRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0), Anchor = AnchorStyles.Left };
            var soundLbl = new Label { Text = "Sound", ForeColor = P.Muted, AutoSize = true, Font = Fonts.Ui(9f), Margin = new Padding(0, 5, 6, 0) };
            soundBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 128, Font = Fonts.Ui(9f), FlatStyle = FlatStyle.Flat,
                                      BackColor = P.Surface2, ForeColor = P.Text, Margin = new Padding(0, 1, 4, 0) };
            foreach (var set in SoundSets.All) soundBox.Items.Add(set.Label);
            soundBox.SelectedIndexChanged += (s, e) => MarkDirty();
            var test = Ui.Button(P, "▶", P.Accent, P.Surface2, true);
            test.AutoSize = false;
            test.Size = new Size(30, 24);
            test.Margin = new Padding(0, 1, 0, 0);
            new ToolTip().SetToolTip(test, "Play: lock, then unlock");
            test.Click += (s, e) => PreviewSound();
            soundRow.Controls.AddRange(new Control[] { soundLbl, soundBox, test });
            checkGrid.Controls.Add(soundRow, 1, 4);
            Controls.Add(checkGrid);

            var restore = Ui.Button(P, "Restore Defaults", P.Muted, P.Surface2, true);
            restore.Font = Fonts.Ui(9f);
            restore.Location = new Point(18, 566);
            restore.Click += (s, e) => RestoreDefaults();
            saveBtn = Ui.Button(P, "Save Settings", P.Bg, P.Accent, true);
            saveBtn.Location = new Point(440, 566);
            saveBtn.Click += (s, e) => SaveSettings();
            Controls.Add(restore);
            Controls.Add(saveBtn);

            err = Ui.Label("", P.Red, 9f);
            err.MaximumSize = new Size(520, 0);
            err.Location = new Point(18, 600);
            Controls.Add(err);

            Controls.Add(new Panel { Location = new Point(14, 624), Size = new Size(532, 1), BackColor = P.Border });
            modeInfo = new Label { ForeColor = P.Muted, Font = Fonts.Ui(8.5f), AutoSize = false, TextAlign = ContentAlignment.MiddleCenter,
                                   Location = new Point(10, 630), Size = new Size(540, 22) };
            Controls.Add(modeInfo);
            var footer = new Label { Text = "Protecting your eyes, one break at a time", ForeColor = ColorTranslator.FromHtml("#2A3F55"),
                                     Font = Fonts.Ui(9f, FontStyle.Italic), AutoSize = false, TextAlign = ContentAlignment.MiddleCenter,
                                     Location = new Point(10, 656), Size = new Size(540, 22) };
            Controls.Add(footer);
        }

        ContextMenuStrip BuildTrayMenu()
        {
            trayMenu = new TrayMenu(P);
            trayCountdown = trayMenu.Header("Next Break: --:--", "clock", P.Accent);
            trayMenu.Separator();
            trayMenu.Add("Show EyeGuardian", "eye", P.Accent, ShowFromTray);
            trayPause = trayMenu.Add("Pause", "pause", P.Orange, TogglePause);
            trayMenu.Separator();
            trayMenu.Add("About", "info", P.Accent, () => DarkMessage.Show(Visible ? this : null, P, "About EyeGuardian",
                $"EyeGuardian {Version}\nNative Windows build\n\nDeveloped by Md Mostakim Alam", AppIcons.Eye(96)));
            trayQuit = trayMenu.Add("Quit EyeGuardian", "close", P.Red, Quit);
            return trayMenu.Strip;
        }

        // ── settings ─────────────────────────────────────────────────────
        void LoadIntoControls()
        {
            loading = true;
            foreach (var r in EyeConfig.Ranges) spins[r.Key].Value = Math.Max(r.Min, Math.Min(r.Max, cfg.GetSpin(r.Key)));
            var j = cfg.ToJson();
            foreach (var c in CheckRows) checks[c.Key].Checked = MiniJson.GetBool(j, c.Key, false);
            checks["run_at_startup"].Checked = StartupRegistry.Get(StartupName) == StartupRegistry.CommandFor(Application.ExecutablePath);
            soundBox.SelectedIndex = Math.Max(0, Array.FindIndex(SoundSets.All, x => x.Id == SoundSets.Find(cfg.SoundSet).Id));
            loading = false;
            SetDirty(false);
        }

        void MarkDirty() { if (!loading) SetDirty(true); }

        string SelectedSoundSet() => SoundSets.All[Math.Max(0, soundBox.SelectedIndex)].Id;

        /// <summary>Plays the selected set's lock sound, then its unlock sound.</summary>
        void PreviewSound()
        {
            string id = SelectedSoundSet();
            previewTimer.Stop();
            Sounds.Play(id, SoundKind.Lock);
            previewTimer.Tick -= PreviewUnlock;
            previewTimer.Tag = id;
            previewTimer.Tick += PreviewUnlock;
            previewTimer.Start();
        }

        void PreviewUnlock(object s, EventArgs e)
        {
            previewTimer.Stop();
            Sounds.Play((string)previewTimer.Tag, SoundKind.Unlock);
        }

        void SetDirty(bool d)
        {
            saveBtn.Text = d ? "Save Settings  •" : "Save Settings";
            Ui.Restyle(saveBtn, P.Bg, d ? P.Orange : P.Accent);
        }

        void RestoreDefaults()
        {
            if (!DarkMessage.Ask(this, P, "Restore Defaults", "Reset all settings to their default values?\n\nThis will not save until you click Save Settings.", "Reset"))
                return;
            var keep = cfg;
            cfg = new EyeConfig();
            LoadIntoControls();
            cfg = keep;
            SetDirty(true);
        }

        void SaveSettings()
        {
            err.Text = "";
            var n = cfg.Clone();
            foreach (var r in EyeConfig.Ranges) n.SetSpin(r.Key, (int)spins[r.Key].Value);
            var j = n.ToJson();
            foreach (var c in CheckRows) j[c.Key] = checks[c.Key].Checked;
            j["sound_set"] = SelectedSoundSet();
            n = EyeConfig.FromJson(j);
            string problem = n.Validate();
            if (problem != null) { err.Text = problem; return; }

            bool wantStartup = n.RunAtStartup;
            bool isStartup = StartupRegistry.Get(StartupName) == StartupRegistry.CommandFor(Application.ExecutablePath);
            if (wantStartup != isStartup &&
                !StartupRegistry.Set(StartupName, wantStartup ? StartupRegistry.CommandFor(Application.ExecutablePath) : null))
            {
                err.Text = "Could not change the Windows startup setting.";
                return;
            }
            if (!ConfigStore.Save(n)) { err.Text = "Could not write " + ConfigStore.File_; return; }

            bool timingChanged = n.ShortBreakInterval != cfg.ShortBreakInterval || n.LongBreakInterval != cfg.LongBreakInterval
                                 || n.EnableShortBreak != cfg.EnableShortBreak || n.EnableLongBreak != cfg.EnableLongBreak;
            cfg = n;
            sched.Config = n;
            if (timingChanged) { sched.ShortElapsed = 0; sched.LongElapsed = 0; }
            SetDirty(false);
            RefreshModeInfo();
            SyncStrictControls();
            UpdateCountdowns();
        }

        void RefreshModeInfo()
        {
            string mode = cfg.StrictMode
                ? $"Strict — max {cfg.StrictMaxPostpones} postpone(s) per break (+{cfg.PostponeMinutes} min each), no skip"
                : $"Normal — unlimited postpones (+{cfg.PostponeMinutes} min each), free skip";
            string idle = cfg.IdleDetection ? $"  |  Idle: pause >{cfg.IdleThresholdMin}min, reset >{cfg.IdleResetMin}min" : "  |  Idle detection off";
            modeInfo.Text = mode + idle;
            shortCard.Enabled_ = cfg.EnableShortBreak;
            longCard.Enabled_ = cfg.EnableLongBreak;
            shortCard.Invalidate();
            longCard.Invalidate();
        }

        void SyncStrictControls()
        {
            bool strict = cfg.StrictMode;
            pauseBtn.Enabled = !strict || sched.Paused;
            if (trayPause != null)
            {
                trayPause.Enabled = !strict || sched.Paused;
                trayPause.Text = sched.Paused ? "Resume" : "Pause";
                trayMenu.SetIcon(trayPause, sched.Paused ? "play" : "pause", sched.Paused ? P.Green : P.Orange);
                trayQuit.Enabled = !strict;
            }
        }

        // ── timer ────────────────────────────────────────────────────────
        static double WallClock => OverlayGuard.UnixNow();

        void OnTick()
        {
            double now = WallClock;
            double gap = now - lastTick;     // wall clock: a big gap means the PC was asleep
            lastTick = now;
            AdvanceResult r;
            try { r = sched.Advance(gap, now, Win32.IdleSeconds(), cfg.RespectFullscreen && Win32.UserIsBusy()); }
            catch { return; }

            if (r.IdleStarted) idleLbl.Text = "Idle";
            if (r.IdleEnded) idleLbl.Text = "";
            if (r.TimersReset) Flash("Welcome back!", P.Accent);
            if (r.BusyStarted) SetStatus("Waiting — full-screen app", P.Orange);
            if (r.BusyEnded) RestoreStatus();
            if (r.Due != null) StartPreCountdown(r.Due, true, false);
            UpdateCountdowns();
        }

        void UpdateCountdowns()
        {
            bool idle = sched.IsIdle && cfg.IdleDetection;
            shortCard.Value = idle ? "idle" : BreakScheduler.FormatCountdown(sched.SecondsLeft("short"));
            longCard.Value = idle ? "idle" : BreakScheduler.FormatCountdown(sched.SecondsLeft("long"));
            shortCard.Invalidate();
            longCard.Invalidate();

            string text;
            if (sched.Paused) text = "Next Break: Paused";
            else if (idle) text = "Next Break: Idle";
            else if (sched.WaitingBusy) text = "Next Break: waiting (full-screen app)";
            else
            {
                double best = double.MaxValue;
                if (cfg.EnableShortBreak) best = Math.Min(best, sched.SecondsLeft("short"));
                if (cfg.EnableLongBreak) best = Math.Min(best, sched.SecondsLeft("long"));
                text = best == double.MaxValue ? "Next Break: Disabled" : "Next Break: " + BreakScheduler.FormatCountdown(best);
            }
            if (trayCountdown != null) trayCountdown.Text = text;
            try { tray.Text = "EyeGuardian — " + text; } catch { }
        }

        void SetStatus(string text, Color c) { status.Text = text; status.ForeColor = c; }

        void RestoreStatus()
        {
            if (sched.Paused) SetStatus("Paused", P.Orange);
            else if (sched.WaitingBusy) SetStatus("Waiting — full-screen app", P.Orange);
            else SetStatus("Active", P.Green);
        }

        void Flash(string text, Color c)
        {
            SetStatus(text, c);
            var t = new Timer { Interval = 3000 };
            t.Tick += (s, e) => { t.Stop(); t.Dispose(); RestoreStatus(); };
            t.Start();
        }

        // ── break flow ───────────────────────────────────────────────────
        void StartPreCountdown(string type, bool resetPostpones, bool forceNormal)
        {
            if (!sched.TryBeginBreak(resetPostpones)) return;
            postponeTimer.Stop();
            postponedType = null;
            var toast = new ToastForm(type, cfg.CountdownSeconds, sched.PostponesUsed, sched.MaxPostpones(forceNormal), cfg.PostponeMinutes);
            toast.StartNow += () => LaunchBreak(type, forceNormal);
            toast.Postpone += () => DoPostpone(type);
            toast.Show();
            if (cfg.EnableSound) Sounds.Play(cfg.SoundSet, SoundKind.Alert);
        }

        void DoPostpone(string type)
        {
            sched.OnPostpone(type, cfg.PostponeMinutes);
            postponedType = type;
            postponeTimer.Interval = Math.Max(1000, cfg.PostponeMinutes * 60000);
            postponeTimer.Start();
        }

        void OnPostponeElapsed()
        {
            postponeTimer.Stop();
            string type = postponedType;
            postponedType = null;
            if (type == null) return;
            if (sched.OnPostponeElapsed(type, Win32.IdleSeconds()) == "fire") StartPreCountdown(type, false, false);
        }

        void LaunchBreak(string type, bool forceNormal)
        {
            Exercise ex;
            int duration;
            if (type == "short")
            {
                if (shortIdx % Exercises.Short.Length == 0)
                {
                    shortOrder = new List<Exercise>(Exercises.Short);
                    for (int i = shortOrder.Count - 1; i > 0; i--) { int k = rng.Next(i + 1); var t = shortOrder[i]; shortOrder[i] = shortOrder[k]; shortOrder[k] = t; }
                }
                ex = shortOrder[shortIdx % shortOrder.Count];
                shortIdx++;
                duration = cfg.ShortBreakDuration;
            }
            else
            {
                ex = Exercises.Long[longIdx % Exercises.Long.Length];
                longIdx++;
                duration = cfg.LongBreakDuration;
            }
            bool strict = sched.IsStrict(forceNormal);
            OverlayGuard.Acquire("EyeGuardian");
            if (cfg.BlockShortcuts) KeyboardBlocker.Start();
            var b = new BreakForm(type, duration, ex, strict);
            b.Done += () =>
            {
                EndBreak();
                if (cfg.EnableSound) Sounds.Play(cfg.SoundSet, SoundKind.Unlock);
            };
            b.Skipped += () =>
            {
                EndBreak();
                if (cfg.EnableSound) Sounds.Play(cfg.SoundSet, SoundKind.Unlock);
            };
            b.Show();
            if (cfg.EnableSound) Sounds.Play(cfg.SoundSet, SoundKind.Lock);
        }

        void EndBreak()
        {
            KeyboardBlocker.Stop();
            sched.OnBreakFinished();
            OverlayGuard.Release("EyeGuardian");
        }

        void BreakNow()
        {
            postponeTimer.Stop();
            postponedType = null;
            if (sched.InBreak) return;
            if (sched.Paused) { Flash("Resume first to take a break", P.Orange); return; }
            StartPreCountdown("short", true, true);
        }

        void TogglePause()
        {
            if (!sched.TogglePause(out string fire))
            {
                Flash("Pause is off in strict mode", P.Red);
                return;
            }
            pauseBtn.Text = sched.Paused ? "Resume" : "Pause";
            RestoreStatus();
            lastTick = WallClock;
            if (fire != null) StartPreCountdown(fire, false, false);
            SyncStrictControls();
            UpdateCountdowns();
        }

        // ── window / tray ────────────────────────────────────────────────
        void ShowFromTray()
        {
            ShowInTaskbar = true;
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (WindowState == FormWindowState.Minimized && !ShowInTaskbar) Hide();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!quitting && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            KeyboardBlocker.Stop();
            OverlayGuard.Release("EyeGuardian");
            tray.Visible = false;
            base.OnFormClosing(e);
        }

        void Quit()
        {
            if (cfg.StrictMode) return;
            quitting = true;
            Close();
            Application.Exit();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { tick.Dispose(); postponeTimer.Dispose(); tray.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
