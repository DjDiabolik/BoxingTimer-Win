using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace BoxingTimer
{
    public class MainForm : Form
    {
        // Impedisce lo stand-by dello schermo durante l'allenamento (equivalente WakeLock PWA)
        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern uint SetThreadExecutionState(uint esFlags);
        private const uint ES_CONTINUOUS = 0x80000000;
        private const uint ES_DISPLAY_REQUIRED = 0x00000002;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 19;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

        private Label lblTotalTime;
        private Label lblRound;
        private Label lblStatus;
        private Label lblTime;
        private Button btnFullscreen;
        private Button btnSettings;
        private Button btnPrev;
        private Button btnToggle;
        private Button btnNext;
        private Button btnReset;

        private Timer engineTimer;
        private Stopwatch stopwatch = new Stopwatch();
        private long lastTickMs = 0;

        private List<PhaseConfig> sessionPhases = new List<PhaseConfig>();
        private int timeLeft = 0;
        private int totalTime = 0;
        private int currentRound = 1;
        private int phaseIndex = 0;
        private bool isRunning = false;
        private int nextRandomTick = -1;
        private bool gongJustPlayed = false;
        private Timer gongDebounceTimer;
        private Random rng = new Random();

        private bool isFullscreen = false;
        private FormWindowState prevWindowState;
        private FormBorderStyle prevBorderStyle;

        public const string AppVersion = "7.0.1rev10";
        public const string AppTitle = "BOXING TIMER v" + AppVersion;

        public MainForm()
        {
            Text = AppTitle;
            MinimumSize = new Size(480, 380);
            ApplyInitialWindowSize();
            BackColor = ColorTranslator.FromHtml("#121212");
            ForeColor = Color.White;
            KeyPreview = true;
            DoubleBuffered = true;

            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            BuildUI();
            AudioEngine.RegenerateBuffers();
            InitTimer();

            engineTimer = new Timer { Interval = 50 };
            engineTimer.Tick += EngineTimer_Tick;

            gongDebounceTimer = new Timer { Interval = 250 };
            gongDebounceTimer.Tick += (s, e) =>
            {
                gongDebounceTimer.Stop();
                AudioEngine.Gong();
                gongJustPlayed = true;
            };

            KeyDown += MainForm_KeyDown;
            Resize += (s, e) => AdjustDynamicFontSizes();
            FormClosing += (s, e) =>
            {
                SetThreadExecutionState(ES_CONTINUOUS);
                if (!isFullscreen && WindowState == FormWindowState.Normal)
                {
                    if (StorageManager.CurrentConfig.Window == null)
                        StorageManager.CurrentConfig.Window = new WindowConfig();
                    StorageManager.CurrentConfig.Window.MainW = Width;
                    StorageManager.CurrentConfig.Window.MainH = Height;
                    StorageManager.CurrentConfig.Window.MainX = Location.X;
                    StorageManager.CurrentConfig.Window.MainY = Location.Y;
                    StorageManager.Save(true);
                }
            };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            EnableDarkTitleBar(Handle);
        }

        private void ApplyInitialWindowSize()
        {
            var win = StorageManager.CurrentConfig.Window;
            int w = (win != null && win.MainW >= MinimumSize.Width) ? win.MainW : 800;
            int h = (win != null && win.MainH >= MinimumSize.Height) ? win.MainH : 600;

            if (win != null && win.MainX.HasValue && win.MainY.HasValue)
            {
                Rectangle candidate = new Rectangle(win.MainX.Value, win.MainY.Value, w, h);
                Screen matchedScreen = null;
                foreach (var scr in Screen.AllScreens)
                {
                    Rectangle inter = Rectangle.Intersect(scr.WorkingArea, candidate);
                    if (inter.Width >= 80 && inter.Height >= 40)
                    {
                        matchedScreen = scr;
                        break;
                    }
                }

                if (matchedScreen != null)
                {
                    Rectangle area = matchedScreen.WorkingArea;
                    w = Math.Max(MinimumSize.Width, Math.Min(w, area.Width));
                    h = Math.Max(MinimumSize.Height, Math.Min(h, area.Height));
                    int x = Math.Max(area.Left - 10, Math.Min(win.MainX.Value, area.Right - 80));
                    int y = Math.Max(area.Top, Math.Min(win.MainY.Value, area.Bottom - 40));

                    StartPosition = FormStartPosition.Manual;
                    Location = new Point(x, y);
                    Size = new Size(w, h);
                    return;
                }
            }

            Rectangle fallbackArea = Screen.FromPoint(Cursor.Position).WorkingArea;
            w = Math.Max(MinimumSize.Width, Math.Min(w, fallbackArea.Width - 20));
            h = Math.Max(MinimumSize.Height, Math.Min(h, fallbackArea.Height - 20));
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(w, h);
        }

        private void BuildUI()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 3,
                ColumnCount = 1,
                BackColor = Color.Transparent,
                Padding = new Padding(18)
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 95));

            // HEADER
            var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = Color.Transparent };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 56));

            btnFullscreen = CreateFlatButton("FULLSCREEN", Color.FromArgb(45, 0, 0, 0), 9.5f, 10);
            btnFullscreen.Click += (s, e) => ToggleFullscreen();

            lblTotalTime = new Label
            {
                Text = "SESSIONE: 00:00",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(235, 255, 255, 255)
            };

            btnSettings = CreateMdl2Button("\uE713", Color.FromArgb(45, 0, 0, 0), 16f, 10);
            btnSettings.Click += (s, e) => OpenSettings();

            header.Controls.Add(btnFullscreen, 0, 0);
            header.Controls.Add(lblTotalTime, 1, 0);
            header.Controls.Add(btnSettings, 2, 0);

            // CENTER DISPLAY
            var center = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1, BackColor = Color.Transparent };
            center.RowStyles.Add(new RowStyle(SizeType.Percent, 20));
            center.RowStyles.Add(new RowStyle(SizeType.Percent, 15));
            center.RowStyles.Add(new RowStyle(SizeType.Percent, 65));

            lblRound = new Label
            {
                Text = "ROUND 1",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.BottomCenter,
                Font = new Font("Segoe UI", 22f, FontStyle.Bold)
            };

            lblStatus = new Label
            {
                Text = "PRONTO?",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.TopCenter,
                Font = new Font("Segoe UI", 14f, FontStyle.Regular),
                ForeColor = Color.FromArgb(230, 255, 255, 255)
            };

            lblTime = new TabularTimerLabel
            {
                Text = "00:00",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Arial", 110f, FontStyle.Bold)
            };

            center.Controls.Add(lblRound, 0, 0);
            center.Controls.Add(lblStatus, 0, 1);
            center.Controls.Add(lblTime, 0, 2);

            // CONTROLS
            var controls = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, Padding = new Padding(0, 8, 0, 8), BackColor = Color.Transparent };
            controls.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            controls.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
            controls.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            controls.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));

            btnPrev = CreateMdl2Button("\uE892", Color.FromArgb(52, 52, 58), 16f, 14);
            btnPrev.Margin = new Padding(5);
            btnPrev.Click += (s, e) => SkipPrev();

            var btnToggleCtrl = CreateFlatButton("START", ColorTranslator.FromHtml("#2196f3"), 18f, 14);
            btnToggleCtrl.HoverColor = Color.FromArgb(45, 165, 248);
            btnToggleCtrl.PressedColor = Color.FromArgb(25, 118, 210);
            btnToggle = btnToggleCtrl;
            btnToggle.Margin = new Padding(5);
            btnToggle.Click += (s, e) => ToggleTimer();

            btnNext = CreateMdl2Button("\uE893", Color.FromArgb(52, 52, 58), 16f, 14);
            btnNext.Margin = new Padding(5);
            btnNext.Click += (s, e) => SkipNext();

            btnReset = CreateFlatButton("RESET", Color.FromArgb(38, 38, 44), 13f, 14);
            btnReset.Margin = new Padding(5);
            btnReset.Click += (s, e) => ResetTimer();

            controls.Controls.Add(btnPrev, 0, 0);
            controls.Controls.Add(btnToggle, 1, 0);
            controls.Controls.Add(btnNext, 2, 0);
            controls.Controls.Add(btnReset, 3, 0);

            root.Controls.Add(header, 0, 0);
            root.Controls.Add(center, 0, 1);
            root.Controls.Add(controls, 0, 2);
            Controls.Add(root);
        }

        private RoundedButton CreateFlatButton(string text, Color bg, float fontSize, int radius = 12)
        {
            return new RoundedButton
            {
                Text = text,
                Dock = DockStyle.Fill,
                FillColor = bg,
                HoverColor = Lighten(bg, 22),
                PressedColor = Darken(bg, 14),
                CornerRadius = radius,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", fontSize, FontStyle.Bold),
                Cursor = Cursors.Hand,
                TabStop = false
            };
        }

        private RoundedButton CreateMdl2Button(string glyph, Color bg, float fontSize, int radius = 12)
        {
            return new RoundedButton
            {
                Text = glyph,
                Dock = DockStyle.Fill,
                FillColor = bg,
                HoverColor = Lighten(bg, 22),
                PressedColor = Darken(bg, 14),
                CornerRadius = radius,
                ForeColor = Color.White,
                Font = new Font("Segoe MDL2 Assets", fontSize, FontStyle.Regular),
                Cursor = Cursors.Hand,
                TabStop = false
            };
        }

        private void AdjustDynamicFontSizes()
        {
            if (IsDisposed || ClientSize.Height <= 0 || ClientSize.Width <= 0) return;

            float h = Math.Max(300, ClientSize.Height);
            float w = Math.Max(400, ClientSize.Width);
            float timerSize = Math.Max(60f, Math.Min(h * 0.34f, w * 0.22f));

            var oldTime = lblTime.Font;
            var oldRound = lblRound.Font;
            var oldStatus = lblStatus.Font;

            lblTime.Font = new Font("Arial", timerSize, FontStyle.Bold);
            lblRound.Font = new Font("Segoe UI", Math.Max(14f, h * 0.042f), FontStyle.Bold);
            lblStatus.Font = new Font("Segoe UI", Math.Max(11f, h * 0.028f), FontStyle.Regular);

            oldTime?.Dispose();
            oldRound?.Dispose();
            oldStatus?.Dispose();
        }

        private string GetPhaseLabel(PhaseConfig p)
        {
            if (!string.IsNullOrWhiteSpace(p.Label)) return p.Label.Trim().ToUpper();
            return p.Type == "fight" ? "COMBATTI!" : "RIPOSO";
        }

        private void SetNextRandom()
        {
            var p = sessionPhases[phaseIndex];
            if (p.Type == "fight" && p.Random != null && p.Random.Active)
            {
                int min = Math.Max(1, p.Random.Min);
                int max = Math.Max(min, p.Random.Max);
                nextRandomTick = timeLeft - rng.Next(min, max + 1);
            }
            else
            {
                nextRandomTick = -1;
            }
        }

        private void InitTimer()
        {
            sessionPhases = StorageManager.Clone(StorageManager.CurrentConfig.Phases);
            timeLeft = sessionPhases[0].Dur;
            totalTime = 0;
            currentRound = 1;
            phaseIndex = 0;
            isRunning = false;
            gongJustPlayed = false;
            engineTimer?.Stop();
            stopwatch.Reset();
            btnToggle.Text = "START";
            lblStatus.Text = "PRONTO?";
            SetThreadExecutionState(ES_CONTINUOUS);
            UpdateUI();
            UpdateTheme();
        }

        private void ToggleTimer()
        {
            if (isRunning)
            {
                isRunning = false;
                engineTimer.Stop();
                stopwatch.Stop();
                btnToggle.Text = "RIPRENDI";
                SetThreadExecutionState(ES_CONTINUOUS);
            }
            else
            {
                gongDebounceTimer.Stop();
                isRunning = true;
                stopwatch.Restart();
                lastTickMs = 0;
                engineTimer.Start();
                btnToggle.Text = "PAUSA";
                SetThreadExecutionState(ES_CONTINUOUS | ES_DISPLAY_REQUIRED);

                if (timeLeft == sessionPhases[phaseIndex].Dur)
                {
                    if (!gongJustPlayed) AudioEngine.Gong();
                    if (lblStatus.Text == "PRONTO?")
                        lblStatus.Text = GetPhaseLabel(sessionPhases[phaseIndex]);
                }

                gongJustPlayed = false;
                SetNextRandom();
            }
        }

        private void EngineTimer_Tick(object sender, EventArgs e)
        {
            if (!isRunning) return;
            long nowMs = stopwatch.ElapsedMilliseconds;
            int elapsedSec = (int)((nowMs - lastTickMs) / 1000);
            if (elapsedSec <= 0) return;

            for (int i = 0; i < elapsedSec; i++)
            {
                totalTime++;
                lastTickMs += 1000;

                if (timeLeft > 1)
                {
                    timeLeft--;
                    var currentP = sessionPhases[phaseIndex];

                    if (currentP.Type == "rest")
                    {
                        if (timeLeft == 10 && currentP.Warning != null && currentP.Warning.Active)
                            AudioEngine.Warning();
                        if (timeLeft == 3)
                            AudioEngine.TickCountdown();
                    }
                    else if (currentP.Type == "fight")
                    {
                        if (timeLeft == 3 && currentP.TickEnd != null && currentP.TickEnd.Active)
                            AudioEngine.TickCountdown();
                    }

                    if (nextRandomTick != -1 && timeLeft <= nextRandomTick)
                    {
                        AudioEngine.Sprint();
                        SetNextRandom();
                    }
                }
                else
                {
                    NextPhase();
                }
            }
            UpdateUI();
        }

        private void NextPhase()
        {
            AudioEngine.Gong();
            phaseIndex++;
            if (phaseIndex >= sessionPhases.Count)
            {
                phaseIndex = 0;
                currentRound++;
            }

            var p = sessionPhases[phaseIndex];
            timeLeft = p.Dur;
            lblStatus.Text = GetPhaseLabel(p);
            SetNextRandom();
            UpdateTheme();
        }

        private void SkipNext()
        {
            AudioEngine.StopAllScheduled();
            if (isRunning)
            {
                gongDebounceTimer.Stop();
                gongDebounceTimer.Start();
            }

            stopwatch.Restart();
            lastTickMs = 0;

            phaseIndex++;
            if (phaseIndex >= sessionPhases.Count)
            {
                phaseIndex = 0;
                currentRound++;
            }

            timeLeft = sessionPhases[phaseIndex].Dur;
            lblStatus.Text = GetPhaseLabel(sessionPhases[phaseIndex]);
            SetNextRandom();
            UpdateTheme();
            UpdateUI();
        }

        private void SkipPrev()
        {
            AudioEngine.StopAllScheduled();
            if (isRunning)
            {
                gongDebounceTimer.Stop();
                gongDebounceTimer.Start();
            }

            stopwatch.Restart();
            lastTickMs = 0;

            int currentPhaseDur = sessionPhases[phaseIndex].Dur;
            if (timeLeft < currentPhaseDur - 2)
            {
                timeLeft = currentPhaseDur;
            }
            else
            {
                phaseIndex--;
                if (phaseIndex < 0)
                {
                    if (currentRound > 1)
                    {
                        currentRound--;
                        phaseIndex = sessionPhases.Count - 1;
                    }
                    else
                    {
                        phaseIndex = 0;
                    }
                }
                timeLeft = sessionPhases[phaseIndex].Dur;
            }

            lblStatus.Text = GetPhaseLabel(sessionPhases[phaseIndex]);
            SetNextRandom();
            UpdateTheme();
            UpdateUI();
        }

        private void ResetTimer()
        {
            gongDebounceTimer.Stop();
            AudioEngine.StopAllScheduled();
            InitTimer();
        }

        private void UpdateUI()
        {
            string timeStr = $"{timeLeft / 60:D2}:{timeLeft % 60:D2}";
            if (lblTime.Text != timeStr) lblTime.Text = timeStr;

            string totalStr = $"SESSIONE: {totalTime / 60:D2}:{totalTime % 60:D2}";
            if (lblTotalTime.Text != totalStr) lblTotalTime.Text = totalStr;

            string roundStr = $"ROUND {currentRound}";
            if (lblRound.Text != roundStr) lblRound.Text = roundStr;
        }

        private void UpdateTheme()
        {
            var cfg = StorageManager.CurrentConfig;
            try
            {
                if (sessionPhases.Count > 0 && phaseIndex < sessionPhases.Count)
                {
                    string hex = sessionPhases[phaseIndex].Type == "fight" ? cfg.Theme.Fight : cfg.Theme.Rest;
                    BackColor = ColorTranslator.FromHtml(hex);
                }
                else
                {
                    BackColor = ColorTranslator.FromHtml("#121212");
                }
            }
            catch
            {
                BackColor = ColorTranslator.FromHtml("#121212");
            }
            Invalidate(true);
        }

        private void ToggleFullscreen()
        {
            if (!isFullscreen)
            {
                prevWindowState = WindowState;
                prevBorderStyle = FormBorderStyle;
                FormBorderStyle = FormBorderStyle.None;
                WindowState = FormWindowState.Maximized;
                btnFullscreen.Text = "FINESTRA";
                isFullscreen = true;
            }
            else
            {
                FormBorderStyle = prevBorderStyle;
                WindowState = prevWindowState;
                btnFullscreen.Text = "FULLSCREEN";
                isFullscreen = false;
            }
        }

        private void OpenSettings()
        {
            bool locked = isRunning || totalTime > 0;
            using (var sf = new SettingsForm(locked))
            {
                sf.ShowDialog(this);
            }
            if (!isRunning && totalTime == 0)
            {
                InitTimer();
            }
            else
            {
                UpdateTheme();
            }
        }

        private void MainForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space)
            {
                e.Handled = true;
                ToggleTimer();
            }
            else if (e.KeyCode == Keys.Right)
            {
                e.Handled = true;
                SkipNext();
            }
            else if (e.KeyCode == Keys.Left)
            {
                e.Handled = true;
                SkipPrev();
            }
            else if (e.KeyCode == Keys.R)
            {
                e.Handled = true;
                ResetTimer();
            }
            else if (e.KeyCode == Keys.F11)
            {
                e.Handled = true;
                ToggleFullscreen();
            }
        }

        private static Color Lighten(Color c, int delta)
        {
            if (c.A < 255)
                return Color.FromArgb(Math.Min(255, c.A + delta * 2), c.R, c.G, c.B);
            return Color.FromArgb(c.A, Math.Min(255, c.R + delta), Math.Min(255, c.G + delta), Math.Min(255, c.B + delta));
        }

        private static Color Darken(Color c, int delta)
        {
            if (c.A < 255)
                return Color.FromArgb(Math.Min(255, c.A + delta * 4), c.R, c.G, c.B);
            return Color.FromArgb(c.A, Math.Max(0, c.R - delta), Math.Max(0, c.G - delta), Math.Max(0, c.B - delta));
        }

        private static void EnableDarkTitleBar(IntPtr handle)
        {
            try
            {
                int dark = 1;
                if (DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1, ref dark, sizeof(int));
                }
            }
            catch { }
        }

        private sealed class TabularTimerLabel : Label
        {
            public TabularTimerLabel()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            protected override void OnTextChanged(EventArgs e)
            {
                base.OnTextChanged(e);
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Color bg = FindForm()?.BackColor ?? Color.FromArgb(18, 18, 18);
                using (var bgBrush = new SolidBrush(bg))
                {
                    e.Graphics.FillRectangle(bgBrush, ClientRectangle);
                }

                string txt = Text ?? "";
                if (txt.Length == 0) return;

                Size digitBox = TextRenderer.MeasureText(e.Graphics, "0", Font, Size.Empty,
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                Size colonBox = TextRenderer.MeasureText(e.Graphics, ":", Font, Size.Empty,
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);

                int digitW = Math.Max(1, digitBox.Width);
                int colonW = Math.Max(1, colonBox.Width);
                int totalW = 0;
                for (int i = 0; i < txt.Length; i++)
                    totalW += (txt[i] == ':') ? colonW : digitW;

                int x = (Width - totalW) / 2;
                int y = (Height - digitBox.Height) / 2;

                for (int i = 0; i < txt.Length; i++)
                {
                    int slotW = (txt[i] == ':') ? colonW : digitW;
                    Rectangle slot = new Rectangle(x, y, slotW, digitBox.Height);
                    TextRenderer.DrawText(e.Graphics, txt[i].ToString(), Font, slot, ForeColor,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                        TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                    x += slotW;
                }
            }
        }

        private sealed class RoundedButton : Button
        {
            public int CornerRadius { get; set; } = 12;
            public Color FillColor { get; set; } = Color.FromArgb(52, 52, 58);
            public Color HoverColor { get; set; } = Color.FromArgb(74, 74, 82);
            public Color PressedColor { get; set; } = Color.FromArgb(40, 40, 46);

            private bool _hovered;
            private bool _pressed;

            public RoundedButton()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                FlatStyle = FlatStyle.Flat;
                FlatAppearance.BorderSize = 0;
            }

            protected override bool ShowFocusCues => false;
            protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
            protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

            protected override void OnMouseEnter(EventArgs e)
            {
                _hovered = true;
                Invalidate();
                base.OnMouseEnter(e);
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                _hovered = false;
                _pressed = false;
                Invalidate();
                base.OnMouseLeave(e);
            }

            protected override void OnMouseDown(MouseEventArgs mevent)
            {
                if (mevent.Button == MouseButtons.Left)
                {
                    _pressed = true;
                    Invalidate();
                }
                base.OnMouseDown(mevent);
            }

            protected override void OnMouseUp(MouseEventArgs mevent)
            {
                _pressed = false;
                Invalidate();
                base.OnMouseUp(mevent);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                Color outer = FindForm()?.BackColor ?? Color.FromArgb(18, 18, 18);
                using (var bgBrush = new SolidBrush(outer))
                {
                    g.FillRectangle(bgBrush, ClientRectangle);
                }

                g.SmoothingMode = SmoothingMode.AntiAlias;

                RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
                if (rect.Width <= 1 || rect.Height <= 1) return;

                Color fill = !Enabled
                    ? Color.FromArgb(Math.Max(40, FillColor.A / 2), FillColor.R, FillColor.G, FillColor.B)
                    : _pressed ? PressedColor : (_hovered ? HoverColor : FillColor);

                using (GraphicsPath path = CreateRoundedRect(rect, CornerRadius))
                using (var brush = new SolidBrush(fill))
                {
                    g.FillPath(brush, path);
                }

                Color textColor = Enabled ? ForeColor : Color.FromArgb(120, ForeColor.R, ForeColor.G, ForeColor.B);
                TextRenderer.DrawText(g, Text, Font, ClientRectangle, textColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }

            private static GraphicsPath CreateRoundedRect(RectangleF bounds, float radius)
            {
                float d = Math.Min(radius * 2f, Math.Min(bounds.Width, bounds.Height));
                var path = new GraphicsPath();
                if (d <= 0.5f)
                {
                    path.AddRectangle(bounds);
                    return path;
                }
                path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
                path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
                path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
                path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
                path.CloseFigure();
                return path;
            }
        }
    }
}
