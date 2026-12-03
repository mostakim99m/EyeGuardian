// EyeGuardian's two pop-ups: the pre-break toast (bottom-right, never steals
// focus) and the full-screen break overlay (all monitors).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Suite.Core;
using Suite.Shared;

namespace EyeGuardian
{
    sealed class Exercise
    {
        public string Name, Icon, Instruction;
        public Color Color;
        public Exercise(string name, string icon, string color, string instruction)
        {
            Name = name; Icon = icon; Color = ColorTranslator.FromHtml(color); Instruction = instruction;
        }
    }

    static class Exercises
    {
        public static readonly Exercise[] Short =
        {
            new Exercise("20-20-20 Rule", "👁", "#4FC3F7", "Look at something 20 feet (6 metres) away\nfor 20 seconds to relax your eye muscles."),
            new Exercise("Blink Rapidly", "≈", "#81C784", "Blink your eyes rapidly 10–15 times.\nThis re-moistens dry eyes and reduces strain."),
            new Exercise("Eye Rolls", "↻", "#FFB74D", "Slowly roll your eyes clockwise 5 times,\nthen counter-clockwise 5 times."),
            new Exercise("Focus Shift", "✚", "#CE93D8", "Hold your finger 10 cm from your face.\nAlternate focus between finger and a\ndistant object — repeat 10 times."),
            new Exercise("Palming", "✋", "#F48FB1", "Rub your palms together until warm.\nCup them gently over your closed eyes\nfor 30 seconds. Breathe deeply."),
            new Exercise("Figure Eight", "∞", "#80DEEA", "Trace a large figure-8 with your eyes\nslowly on an imaginary surface in front\nof you. Do this for 30 seconds."),
        };

        public static readonly Exercise[] Long =
        {
            new Exercise("Full Eye Rest", "☾", "#FFB74D", "Close your eyes completely.\nRelax all facial muscles.\nBreathe deeply and rest."),
            new Exercise("Warm Palming", "✋", "#F48FB1", "Rub your palms until warm.\nCup them over your closed eyes.\nHold for 60 seconds and breathe deeply."),
            new Exercise("Distant Gazing", "⛰", "#80DEEA", "Look out a window at the farthest\npoint you can see. Let your eyes\ncompletely relax for the full break."),
            new Exercise("Mindful Blinking", "◉", "#A5D6A7", "Close eyes slowly, hold 2 seconds,\nopen slowly. Repeat at a calm pace\nfor the full break duration."),
        };
    }

    /// <summary>Bottom-right pre-break countdown. Shows without taking keyboard focus.</summary>
    sealed class ToastForm : Form
    {
        readonly Palette P = Palette.Navy;
        readonly Color accent;
        readonly string label;
        readonly Timer tick = new Timer { Interval = 1000 };
        readonly string sub;
        int remaining;
        bool done;

        public event Action StartNow;
        public event Action Postpone;

        public ToastForm(string breakType, int seconds, int postponesUsed, int maxPostpones, int postponeMinutes)
        {
            accent = breakType == "short" ? P.Accent : P.Orange;
            label = breakType == "short" ? "Short Break" : "Long Break";
            remaining = seconds;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = P.Surface;
            DoubleBuffered = true;
            Font = Fonts.Ui(9f);
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(320, 118);

            bool canPostpone = maxPostpones == 0 || postponesUsed < maxPostpones;
            sub = maxPostpones == 0
                ? $"Postpone +{postponeMinutes} min each time."
                : $"Strict — {maxPostpones - postponesUsed} postpone(s) left ({postponesUsed}/{maxPostpones} used)";

            var start = Ui.Button(P, "Start Now", P.Bg, accent, true);
            start.Location = new Point(14, 76);
            start.Click += (s, e) => Finish(StartNow);
            Controls.Add(start);
            if (canPostpone)
            {
                string txt = $"Postpone +{postponeMinutes} min" + (maxPostpones > 0 ? $"  [{maxPostpones - postponesUsed} left]" : "");
                var post = Ui.Button(P, txt, P.Muted, P.Surface2, true);
                post.Font = Fonts.Ui(9f);
                post.Location = new Point(110, 76);
                post.Click += (s, e) => Finish(Postpone);
                Controls.Add(post);
            }
            else
            {
                var l = Ui.Label($"No postpones left ({maxPostpones}/{maxPostpones})", P.Red, 9f, FontStyle.Bold);
                l.Location = new Point(110, 80);
                Controls.Add(l);
            }
            tick.Tick += (s, e) =>
            {
                remaining--;
                Invalidate();
                if (remaining <= 0) Finish(StartNow);
            };
        }

        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= Win32.WS_EX_NOACTIVATE | Win32.WS_EX_TOOLWINDOW | Win32.WS_EX_TOPMOST;
                return cp;
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            var wa = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(wa.Right - Width - 20, wa.Bottom - Height - 20);
            using (var path = Ui.RoundRect(new RectangleF(0, 0, Width, Height), 10)) Region = new Region(path);
            tick.Start();
        }

        void Finish(Action handler)
        {
            if (done) return;
            done = true;
            tick.Stop();
            Close();
            handler?.Invoke();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float s = e.Graphics.DpiX / 96f;
            using (var b = new SolidBrush(accent)) g.FillRectangle(b, 0, 0, Width, 3 * s);
            using (var f = Fonts.Ui(10f, FontStyle.Bold)) using (var b = new SolidBrush(accent))
                g.DrawString("Break incoming: " + label, f, b, 14 * s, 12 * s);
            using (var f = Fonts.Mono(16f, FontStyle.Bold)) using (var b = new SolidBrush(accent))
            {
                string n = remaining.ToString();
                var sz = g.MeasureString(n, f);
                g.DrawString(n, f, b, Width - 14 * s - sz.Width, 6 * s);
            }
            using (var f = Fonts.Ui(9f)) using (var b = new SolidBrush(P.Muted))
                g.DrawString(sub, f, b, 14 * s, 40 * s);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) tick.Dispose();
            base.Dispose(disposing);
        }
    }

    /// <summary>Full-screen break with exercise, countdown and progress; other monitors get a cover.</summary>
    sealed class BreakForm : Form
    {
        readonly Palette P = Palette.Navy;
        readonly Exercise ex;
        readonly string badge;
        readonly double duration;
        readonly bool strict;
        readonly Timer tick = new Timer { Interval = 500 };
        readonly Timer focus = new Timer { Interval = 300 };
        readonly System.Collections.Generic.List<Form> covers = new System.Collections.Generic.List<Form>();
        readonly Button skip;
        double remaining;
        bool finished;

        public event Action Done;
        public event Action Skipped;

        public BreakForm(string breakType, int durationSec, Exercise exercise, bool strict)
        {
            ex = exercise;
            badge = breakType == "long" ? "LONG BREAK" : "SHORT BREAK";
            duration = Math.Max(1, durationSec);
            remaining = duration;
            this.strict = strict;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = P.Bg;
            DoubleBuffered = true;
            KeyPreview = true;
            Bounds = Screen.PrimaryScreen.Bounds;

            skip = Ui.Button(P, "Skip Break", P.Muted, P.Surface);
            skip.Font = Fonts.Ui(10f);
            skip.Visible = !strict;
            skip.Click += (s, e) => Finish(Skipped);
            Controls.Add(skip);

            tick.Tick += (s, e) =>
            {
                OverlayGuard.Heartbeat();          // prove our overlay claim is live (FaceGuard checks it)
                remaining -= 0.5;
                if (remaining <= 0) { Finish(Done); return; }
                Invalidate();
            };
            focus.Tick += (s, e) => Reclaim();
        }

        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ExStyle |= Win32.WS_EX_TOOLWINDOW; return cp; }
        }

        float S { get { using (var g = CreateGraphics()) return g.DpiX / 96f; } }

        RectangleF Card
        {
            get
            {
                float s = S, w = 540 * s, h = 440 * s;
                return new RectangleF((ClientSize.Width - w) / 2, (ClientSize.Height - h) / 2, w, h);
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            foreach (var scr in Screen.AllScreens)
            {
                if (scr.Primary) continue;
                var c = new Form
                {
                    FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, TopMost = true, BackColor = P.Bg,
                    StartPosition = FormStartPosition.Manual, Bounds = scr.Bounds,
                };
                c.Controls.Add(new Label
                {
                    Text = "Break time — look away from the screen", ForeColor = P.Muted, Font = Fonts.Ui(16f),
                    Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter,
                });
                c.Show();
                covers.Add(c);
            }
            var card = Card;
            skip.Location = new Point((int)(card.X + card.Width / 2 - skip.Width / 2), (int)(card.Bottom - 50 * S));
            OverlayGuard.Heartbeat();
            tick.Start();
            focus.Start();
            Reclaim();
        }

        void Reclaim()
        {
            if (finished || OverlayGuard.FaceGuardActive) return;
            foreach (var c in covers) Win32.ForceTopmost(c.Handle);
            Win32.ForceTopmost(Handle);
            if (ContainsFocus || Control.MouseButtons != MouseButtons.None) return;   // don't break a click on Skip
            Activate();
            Win32.SetForegroundWindow(Handle);
        }

        void Finish(Action handler)
        {
            if (finished) return;
            finished = true;
            tick.Stop();
            focus.Stop();
            foreach (var c in covers) { c.Close(); c.Dispose(); }
            covers.Clear();
            Close();
            handler?.Invoke();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Alt | Keys.F4) || keyData == Keys.Escape) return true;
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!finished && e.CloseReason == CloseReason.UserClosing) e.Cancel = true;
            base.OnFormClosing(e);
        }

        static void Centered(Graphics g, string text, Font f, Color c, float cx, float y)
        {
            var sz = g.MeasureString(text, f);
            using (var b = new SolidBrush(c)) g.DrawString(text, f, b, cx - sz.Width / 2, y);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            float s = S;
            var card = Card;
            float cx = card.X + card.Width / 2;
            using (var path = Ui.RoundRect(card, 14 * s))
            {
                using (var b = new SolidBrush(P.Surface)) g.FillPath(b, path);
                using (var pen = new Pen(ex.Color, 2 * s)) g.DrawPath(pen, path);
            }
            using (var f = Fonts.Ui(11f, FontStyle.Bold)) Centered(g, badge, f, ex.Color, cx, card.Y + 26 * s);
            using (var f = new Font("Segoe UI Symbol", 40f)) Centered(g, ex.Icon, f, ex.Color, cx, card.Y + 50 * s);
            using (var f = Fonts.Ui(19f, FontStyle.Bold)) Centered(g, ex.Name, f, P.Text, cx, card.Y + 130 * s);
            using (var f = Fonts.Ui(12f))
            using (var b = new SolidBrush(ColorTranslator.FromHtml("#B0BEC5")))
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center })
                g.DrawString(ex.Instruction, f, b, new RectangleF(card.X + 30 * s, card.Y + 172 * s, card.Width - 60 * s, 90 * s), fmt);
            using (var f = Fonts.Mono(32f, FontStyle.Bold))
                Centered(g, BreakScheduler.FormatCountdown(Math.Ceiling(remaining)), f, ex.Color, cx, card.Y + 262 * s);
            var bar = new RectangleF(card.X + 40 * s, card.Y + 332 * s, card.Width - 80 * s, 8 * s);
            using (var b = new SolidBrush(P.Bg)) g.FillRectangle(b, bar);
            float frac = (float)Math.Min(1, (duration - remaining) / duration);
            using (var b = new SolidBrush(ex.Color)) g.FillRectangle(b, bar.X, bar.Y, bar.Width * frac, bar.Height);
            if (strict)
                using (var f = Fonts.Ui(9f, FontStyle.Bold)) Centered(g, "Strict mode — no skipping this break!", f, P.Faint, cx, card.Bottom - 44 * s);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { tick.Dispose(); focus.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
