using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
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

        public MainForm()
        {
            Text = "BOXING TIMER v7.0.1rev6";
            MinimumSize = new Size(480, 380);
            ApplyInitialWindowSize();
            StartPosition = FormStartPosition.CenterScreen;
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
                    StorageManager.Save(true);
                }
            };
        }

        private void ApplyInitialWindowSize()
        {
            Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
            var win = StorageManager.CurrentConfig.Window;
            int w = (win != null && win.MainW >= MinimumSize.Width) ? win.MainW : 800;
            int h = (win != null && win.MainH >= MinimumSize.Height) ? win.MainH : 600;
            w = Math.Max(MinimumSize.Width, Math.Min(w, area.Width - 20));
            h = Math.Max(MinimumSize.Height, Math.Min(h, area.Height - 20));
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
            var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 56));

            btnFullscreen = CreateFlatButton("FULLSCREEN", Color.FromArgb(45, 0, 0, 0), 9.5f);
            btnFullscreen.FlatAppearance.MouseOverBackColor = Color.FromArgb(80, 0, 0, 0);
            btnFullscreen.Click += (s, e) => ToggleFullscreen();

            lblTotalTime = new Label
            {
                Text = "SESSIONE: 00:00",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(235, 255, 255, 255)
            };

            btnSettings = CreateMdl2Button("\uE713", Color.FromArgb(45, 0, 0, 0), 16f);
            btnSettings.FlatAppearance.MouseOverBackColor = Color.FromArgb(80, 0, 0, 0);
            btnSettings.Click += (s, e) => OpenSettings();

            header.Controls.Add(btnFullscreen, 0, 0);
            header.Controls.Add(lblTotalTime, 1, 0);
            header.Controls.Add(btnSettings, 2, 0);

            // CENTER DISPLAY
            var center = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1 };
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

            lblTime = new Label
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
            var controls = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, Padding = new Padding(0, 8, 0, 8) };
            controls.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            controls.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
            controls.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            controls.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));

            btnPrev = CreateMdl2Button("\uE892", Color.FromArgb(52, 52, 58), 16f);
            btnPrev.Margin = new Padding(5);
            btnPrev.FlatAppearance.MouseOverBackColor = Color.FromArgb(74, 74, 82);
            btnPrev.Click += (s, e) => SkipPrev();

            btnToggle = CreateFlatButton("START", ColorTranslator.FromHtml("#2196f3"), 18f);
            btnToggle.Margin = new Padding(5);
            btnToggle.FlatAppearance.MouseOverBackColor = Color.FromArgb(45, 165, 248);
            btnToggle.Click += (s, e) => ToggleTimer();

            btnNext = CreateMdl2Button("\uE893", Color.FromArgb(52, 52, 58), 16f);
            btnNext.Margin = new Padding(5);
            btnNext.FlatAppearance.MouseOverBackColor = Color.FromArgb(74, 74, 82);
            btnNext.Click += (s, e) => SkipNext();

            btnReset = CreateFlatButton("RESET", Color.FromArgb(38, 38, 44), 13f);
            btnReset.Margin = new Padding(5);
            btnReset.FlatAppearance.MouseOverBackColor = Color.FromArgb(62, 62, 70);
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

        private Button CreateFlatButton(string text, Color bg, float fontSize)
        {
            var btn = new Button
            {
                Text = text,
                Dock = DockStyle.Fill,
                FlatStyle = FlatStyle.Flat,
                BackColor = bg,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", fontSize, FontStyle.Bold),
                Cursor = Cursors.Hand,
                TabStop = false
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private Button CreateMdl2Button(string glyph, Color bg, float fontSize)
        {
            var btn = new Button
            {
                Text = glyph,
                Dock = DockStyle.Fill,
                FlatStyle = FlatStyle.Flat,
                BackColor = bg,
                ForeColor = Color.White,
                Font = new Font("Segoe MDL2 Assets", fontSize, FontStyle.Regular),
                Cursor = Cursors.Hand,
                TabStop = false
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private void AdjustDynamicFontSizes()
        {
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
    }
}
