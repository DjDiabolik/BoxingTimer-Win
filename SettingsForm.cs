using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace BoxingTimer
{
    public class SettingsForm : Form
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wp, string lp);
        private const int EM_SETCUEBANNER = 0x1501;

        private static readonly Color ColBg = Color.FromArgb(20, 20, 24);
        private static readonly Color ColCard = Color.FromArgb(30, 30, 36);
        private static readonly Color ColCardBorder = Color.FromArgb(52, 52, 60);
        private static readonly Color ColInput = Color.FromArgb(16, 16, 20);
        private static readonly Color ColBtn = Color.FromArgb(54, 54, 62);
        private static readonly Color ColBtnHover = Color.FromArgb(72, 72, 82);
        private static readonly Color ColAccent = ColorTranslator.FromHtml("#2196f3");
        private static readonly Color ColAccentText = ColorTranslator.FromHtml("#4fc3f7");
        private static readonly Color ColMutedText = Color.FromArgb(176, 176, 186);

        private readonly bool _isLocked;
        private TabButton btnTabSetup;
        private TabButton btnTabLab;
        private BufferedFlowLayoutPanel setupContainer;
        private BufferedFlowLayoutPanel labContainer;
        private BufferedFlowLayoutPanel pnlPresets;
        private BufferedFlowLayoutPanel pnlPhases;
        private Label lblWorkTime;
        private Label lblCircuitTime;
        private TextBox txtNewPreset;
        private Timer loopTestTimer;
        private int loopCycle = 0;

        public SettingsForm(bool isLocked)
        {
            _isLocked = isLocked;
            Text = "Impostazioni - BOXING TIMER v7.0.1rev6";
            MinimumSize = new Size(570, 480);
            ApplyInitialWindowSize();
            StartPosition = FormStartPosition.CenterParent;
            BackColor = ColBg;
            ForeColor = Color.White;
            DoubleBuffered = true;

            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            loopTestTimer = new Timer { Interval = 1500 };
            loopTestTimer.Tick += (s, e) =>
            {
                if (loopCycle == 0) AudioEngine.Gong();
                else if (loopCycle == 1) AudioEngine.Tick();
                else if (loopCycle == 2) AudioEngine.Sprint();
                else AudioEngine.Warning();
                loopCycle = (loopCycle + 1) % 4;
            };

            BuildUI();
            FormClosing += (s, e) =>
            {
                loopTestTimer.Stop();
                if (WindowState == FormWindowState.Normal)
                {
                    if (StorageManager.CurrentConfig.Window == null)
                        StorageManager.CurrentConfig.Window = new WindowConfig();
                    StorageManager.CurrentConfig.Window.SettingsW = Width;
                    StorageManager.CurrentConfig.Window.SettingsH = Height;
                    StorageManager.Save(true);
                }
            };
        }

        private void ApplyInitialWindowSize()
        {
            Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
            var win = StorageManager.CurrentConfig.Window;
            int w = (win != null && win.SettingsW >= MinimumSize.Width) ? win.SettingsW : 600;
            int h = (win != null && win.SettingsH >= MinimumSize.Height) ? win.SettingsH : 680;
            w = Math.Max(MinimumSize.Width, Math.Min(w, area.Width - 20));
            h = Math.Max(MinimumSize.Height, Math.Min(h, area.Height - 24));
            Size = new Size(w, h);
        }

        private void BuildUI()
        {
            var mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 3,
                ColumnCount = 1,
                BackColor = ColBg,
                Padding = new Padding(12, 10, 12, 12)
            };
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));

            // BARRA TAB CUSTOM DARK
            var tabBar = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, 6),
                BackColor = Color.FromArgb(14, 14, 18)
            };
            tabBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            tabBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            tabBar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            btnTabSetup = CreateTabButton("ALLENAMENTO & PRESET");
            btnTabSetup.Margin = new Padding(0, 0, 2, 0);

            btnTabLab = CreateTabButton("LABORATORIO (Suoni & Colori)");
            btnTabLab.Margin = new Padding(2, 0, 0, 0);

            tabBar.Controls.Add(btnTabSetup, 0, 0);
            tabBar.Controls.Add(btnTabLab, 1, 0);

            // CONTENITORE PAGINE (senza doppio scroll)
            var pageHost = new Panel { Dock = DockStyle.Fill, BackColor = ColBg };

            setupContainer = new BufferedFlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = ColBg,
                Padding = new Padding(4, 6, 4, 8)
            };

            labContainer = new BufferedFlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = ColBg,
                Padding = new Padding(4, 6, 4, 8)
            };

            BuildSetupTab(setupContainer);
            BuildLabTab(labContainer);

            pageHost.Controls.Add(setupContainer);
            pageHost.Controls.Add(labContainer);

            btnTabSetup.Click += (s, e) => SwitchTab(true);
            btnTabLab.Click += (s, e) => SwitchTab(false);
            SwitchTab(true);

            var btnClose = new Button
            {
                Text = "CHIUDI E APPLICA",
                Dock = DockStyle.Fill,
                FlatStyle = FlatStyle.Flat,
                BackColor = ColAccent,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 8, 0, 0)
            };
            btnClose.FlatAppearance.BorderSize = 0;
            btnClose.FlatAppearance.MouseOverBackColor = Color.FromArgb(45, 165, 248);
            btnClose.Click += (s, e) => Close();

            mainLayout.Controls.Add(tabBar, 0, 0);
            mainLayout.Controls.Add(pageHost, 0, 1);
            mainLayout.Controls.Add(btnClose, 0, 2);
            Controls.Add(mainLayout);
        }

        private TabButton CreateTabButton(string text)
        {
            var b = new TabButton
            {
                Text = text,
                Dock = DockStyle.Fill,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                TabStop = false,
                AccentColor = ColAccent
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        private void SwitchTab(bool showSetup)
        {
            setupContainer.Visible = showSetup;
            labContainer.Visible = !showSetup;

            btnTabSetup.IsActive = showSetup;
            btnTabSetup.BackColor = showSetup ? ColCard : Color.FromArgb(16, 16, 20);
            btnTabSetup.ForeColor = showSetup ? Color.White : ColMutedText;
            btnTabSetup.Invalidate();

            btnTabLab.IsActive = !showSetup;
            btnTabLab.BackColor = !showSetup ? ColCard : Color.FromArgb(16, 16, 20);
            btnTabLab.ForeColor = !showSetup ? Color.White : ColMutedText;
            btnTabLab.Invalidate();
        }

        private void BuildSetupTab(FlowLayoutPanel container)
        {
            if (_isLocked)
            {
                var lblLock = new CardPanel
                {
                    Width = 520,
                    Height = 64,
                    BackColor = Color.FromArgb(56, 46, 16),
                    BorderColor = Color.FromArgb(160, 130, 30),
                    Margin = new Padding(0, 4, 0, 12)
                };
                var lblText = new Label
                {
                    Text = "Timer in corso. Ferma e resetta il timer per modificare preset o struttura.",
                    Dock = DockStyle.Fill,
                    ForeColor = Color.Gold,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
                };
                lblLock.Controls.Add(lblText);
                container.Controls.Add(lblLock);
                return;
            }

            // SEZIONE PRESET
            container.Controls.Add(CreateSectionHeader("PRESET ALLENAMENTO"));

            pnlPresets = new BufferedFlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                Width = 520,
                Margin = new Padding(0)
            };
            container.Controls.Add(pnlPresets);

            var newPresetRow = new Panel { Width = 520, Height = 36, Margin = new Padding(0, 6, 0, 8) };
            txtNewPreset = new TextBox
            {
                Location = new Point(0, 4),
                Width = 412,
                Font = new Font("Segoe UI", 10.5f),
                BackColor = ColInput,
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            SetPlaceholder(txtNewPreset, "Nome nuovo preset...");

            var btnSavePreset = CreateMiniBtn("SALVA", ColBtn, 100, 32);
            btnSavePreset.Location = new Point(420, 2);
            btnSavePreset.Click += (s, e) => SaveCurrentAsPreset();
            newPresetRow.Controls.Add(txtNewPreset);
            newPresetRow.Controls.Add(btnSavePreset);
            container.Controls.Add(newPresetRow);

            var backupRow = new Panel { Width = 520, Height = 36, Margin = new Padding(0, 0, 0, 14) };
            var btnBackup = CreateMiniBtn("BACKUP COMPLETO", ColBtn, 255, 34);
            btnBackup.Location = new Point(0, 0);
            btnBackup.Click += (s, e) => ExportFullBackup();
            var btnImport = CreateMiniBtn("IMPORTA JSON", ColBtn, 255, 34);
            btnImport.Location = new Point(265, 0);
            btnImport.Click += (s, e) => ImportJsonData();
            backupRow.Controls.Add(btnBackup);
            backupRow.Controls.Add(btnImport);
            container.Controls.Add(backupRow);

            // SEZIONE STRUTTURA
            container.Controls.Add(CreateSectionHeader("STRUTTURA CIRCUITO"));

            var statsPanel = new CardPanel
            {
                Width = 520,
                Height = 44,
                BackColor = ColCard,
                BorderColor = ColCardBorder,
                Padding = new Padding(12, 0, 12, 0),
                Margin = new Padding(0, 0, 0, 10)
            };
            lblWorkTime = new Label
            {
                Text = "TEMPO LAVORO: 00:00",
                Dock = DockStyle.Left,
                Width = 240,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = ColAccentText
            };
            lblCircuitTime = new Label
            {
                Text = "TEMPO CIRCUITO: 00:00",
                Dock = DockStyle.Right,
                Width = 240,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = ColAccentText
            };
            statsPanel.Controls.Add(lblWorkTime);
            statsPanel.Controls.Add(lblCircuitTime);
            container.Controls.Add(statsPanel);

            pnlPhases = new BufferedFlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                Width = 520,
                Margin = new Padding(0)
            };
            container.Controls.Add(pnlPhases);

            var btnAddPhase = CreateMiniBtn("+ AGGIUNGI FASE", ColBtn, 520, 40);
            btnAddPhase.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            btnAddPhase.Margin = new Padding(0, 8, 0, 16);
            btnAddPhase.Click += (s, e) =>
            {
                bool wasDirty = StorageManager.PresetDirty;
                StorageManager.CurrentConfig.Phases.Add(new PhaseConfig
                {
                    Type = "fight",
                    Dur = 60,
                    Label = "",
                    Random = new RandomConfig { Active = false, Min = 5, Max = 10 },
                    TickEnd = new ToggleConfig { Active = false }
                });
                StorageManager.Save();
                RenderPhases();
                if (!wasDirty && StorageManager.PresetDirty) RenderPresets();
            };
            container.Controls.Add(btnAddPhase);

            RenderPresets();
            RenderPhases();
        }

        private void RenderPresets()
        {
            if (pnlPresets == null) return;

            Point scrollPos = GetScrollPos(setupContainer);
            setupContainer.SuspendLayout();
            pnlPresets.SuspendLayout();
            pnlPresets.Controls.Clear();

            var sorted = StorageManager.Presets.Keys.OrderBy(k => k, StringComparer.CurrentCultureIgnoreCase).ToList();

            foreach (var name in sorted)
            {
                bool isActive = StorageManager.LastLoadedPreset == name;
                bool isDirty = isActive && StorageManager.PresetDirty;

                var row = new Panel { Width = 520, Height = 36, Margin = new Padding(0, 2, 0, 2) };

                string display = "  " + name + (isDirty ? " *" : "");
                int loadWidth = isDirty ? 330 : 394;

                var btnLoad = CreateMiniBtn(display, isActive ? Color.FromArgb(30, 88, 140) : Color.FromArgb(42, 42, 50), loadWidth, 32);
                btnLoad.Location = new Point(0, 2);
                btnLoad.TextAlign = ContentAlignment.MiddleLeft;
                btnLoad.Click += (s, e) => LoadPreset(name);
                row.Controls.Add(btnLoad);

                if (isDirty)
                {
                    var btnOverwrite = CreateMiniBtn("SALVA", ColAccent, 58, 32);
                    btnOverwrite.Location = new Point(336, 2);
                    btnOverwrite.Click += (s, e) =>
                    {
                        StorageManager.Presets[name] = StorageManager.Clone(StorageManager.CurrentConfig);
                        StorageManager.PresetDirty = false;
                        StorageManager.Save(true);
                        RenderPresets();
                    };
                    row.Controls.Add(btnOverwrite);
                }

                var btnExp = CreateMdl2Btn("\uE896", ColBtn, 36, 32);
                btnExp.Location = new Point(400, 2);
                btnExp.Click += (s, e) => ExportSinglePreset(name);

                var btnRen = CreateMdl2Btn("\uE70F", ColBtn, 36, 32);
                btnRen.Location = new Point(442, 2);
                btnRen.Click += (s, e) => RenamePreset(name);

                var btnDel = CreateMdl2Btn("\uE711", Color.FromArgb(175, 36, 36), 36, 32, 10f);
                btnDel.Location = new Point(484, 2);
                btnDel.FlatAppearance.MouseOverBackColor = Color.FromArgb(205, 50, 50);
                btnDel.Click += (s, e) => DeletePreset(name);

                row.Controls.Add(btnExp);
                row.Controls.Add(btnRen);
                row.Controls.Add(btnDel);

                pnlPresets.Controls.Add(row);
            }

            pnlPresets.ResumeLayout(true);
            setupContainer.ResumeLayout(true);
            RestoreScrollPos(setupContainer, scrollPos);
        }

        private void RenderPhases()
        {
            if (pnlPhases == null) return;

            Point scrollPos = GetScrollPos(setupContainer);
            setupContainer.SuspendLayout();
            pnlPhases.SuspendLayout();
            pnlPhases.Controls.Clear();

            var phases = StorageManager.CurrentConfig.Phases;

            for (int i = 0; i < phases.Count; i++)
            {
                int idx = i;
                var p = phases[idx];
                bool isFight = p.Type == "fight";
                bool randOn = isFight && p.Random != null && p.Random.Active;

                var card = new CardPanel
                {
                    Width = 520,
                    Height = randOn ? 160 : 122,
                    BackColor = ColCard,
                    BorderColor = ColCardBorder,
                    Margin = new Padding(0, 0, 0, 10)
                };

                // Riga 1: Ordine, Etichetta, Tipo, Clona, Elimina
                var btnUp = CreateMdl2Btn("\uE70E", ColBtn, 28, 28, 9.5f);
                btnUp.Location = new Point(10, 10);
                btnUp.Enabled = idx > 0;
                btnUp.Click += (s, e) => MovePhase(idx, -1);

                var btnDown = CreateMdl2Btn("\uE70D", ColBtn, 28, 28, 9.5f);
                btnDown.Location = new Point(42, 10);
                btnDown.Enabled = idx < phases.Count - 1;
                btnDown.Click += (s, e) => MovePhase(idx, 1);

                var txtLabel = new TextBox
                {
                    Text = p.Label ?? "",
                    Location = new Point(78, 12),
                    Width = 236,
                    Font = new Font("Segoe UI", 9.5f),
                    BackColor = ColInput,
                    ForeColor = Color.White,
                    BorderStyle = BorderStyle.FixedSingle
                };
                SetPlaceholder(txtLabel, isFight ? "COMBATTI!" : "RIPOSO");
                txtLabel.TextChanged += (s, e) =>
                {
                    bool wasDirty = StorageManager.PresetDirty;
                    p.Label = txtLabel.Text;
                    StorageManager.Save();
                    if (!wasDirty && StorageManager.PresetDirty) RenderPresets();
                };

                Color typeColor = SafeHtmlColor(isFight ? StorageManager.CurrentConfig.Theme.Fight : StorageManager.CurrentConfig.Theme.Rest, ColBtn);
                var btnType = CreateMiniBtn(isFight ? "LAVORO" : "RIPOSO", typeColor, 82, 28);
                btnType.Location = new Point(322, 10);
                btnType.Click += (s, e) =>
                {
                    bool wasDirty = StorageManager.PresetDirty;
                    if (p.Type == "fight")
                    {
                        p.Type = "rest";
                        p.Warning = new ToggleConfig { Active = false };
                    }
                    else
                    {
                        p.Type = "fight";
                        p.Random = new RandomConfig { Active = false, Min = 5, Max = 10 };
                        p.TickEnd = new ToggleConfig { Active = false };
                    }
                    StorageManager.Save();
                    RenderPhases();
                    if (!wasDirty && StorageManager.PresetDirty) RenderPresets();
                };

                var btnClone = CreateMiniBtn("COPIA", ColBtn, 58, 28);
                btnClone.Location = new Point(412, 10);
                btnClone.Click += (s, e) =>
                {
                    bool wasDirty = StorageManager.PresetDirty;
                    phases.Insert(idx + 1, StorageManager.Clone(p));
                    StorageManager.Save();
                    RenderPhases();
                    if (!wasDirty && StorageManager.PresetDirty) RenderPresets();
                };

                var btnDel = CreateMdl2Btn("\uE711", ColBtn, 34, 28, 9.5f);
                btnDel.Location = new Point(476, 10);
                btnDel.Enabled = phases.Count > 1;
                btnDel.Click += (s, e) =>
                {
                    if (phases.Count > 1)
                    {
                        bool wasDirty = StorageManager.PresetDirty;
                        phases.RemoveAt(idx);
                        StorageManager.Save();
                        RenderPhases();
                        if (!wasDirty && StorageManager.PresetDirty) RenderPresets();
                    }
                };

                // Riga 2: Durata
                var lblDur = new Label { Text = "Durata fase:", Location = new Point(10, 52), AutoSize = true, ForeColor = ColMutedText, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
                var numMin = CreateDarkNumeric(0, 99, p.Dur / 60, 58, 310, 49);
                var lblM = new Label { Text = "m :", Location = new Point(373, 52), AutoSize = true, ForeColor = ColMutedText, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
                var numSec = CreateDarkNumeric(0, 59, p.Dur % 60, 58, 403, 49);
                var lblS = new Label { Text = "s", Location = new Point(466, 52), AutoSize = true, ForeColor = ColMutedText, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };

                EventHandler durChanged = (s, e) =>
                {
                    int tot = (int)numMin.Value * 60 + (int)numSec.Value;
                    if (tot < 1) { tot = 1; numSec.Value = 1; }
                    bool wasDirty = StorageManager.PresetDirty;
                    p.Dur = tot;
                    StorageManager.Save();
                    CalculateTotals();
                    if (!wasDirty && StorageManager.PresetDirty) RenderPresets();
                };
                numMin.ValueChanged += durChanged;
                numSec.ValueChanged += durChanged;

                card.Controls.AddRange(new Control[] { btnUp, btnDown, txtLabel, btnType, btnClone, btnDel, lblDur, numMin, lblM, numSec, lblS });

                // Riga 3: Opzioni specifiche Fight / Rest
                if (isFight)
                {
                    bool tickOn = p.TickEnd != null && p.TickEnd.Active;
                    var btnTick = CreateMiniBtn($"TICK 3-2-1: {(tickOn ? "ON" : "OFF")}", tickOn ? ColAccent : Color.FromArgb(44, 44, 52), 245, 30);
                    btnTick.Location = new Point(10, 84);
                    btnTick.Click += (s, e) =>
                    {
                        bool wasDirty = StorageManager.PresetDirty;
                        if (p.TickEnd == null) p.TickEnd = new ToggleConfig();
                        p.TickEnd.Active = !p.TickEnd.Active;
                        StorageManager.Save();
                        RenderPhases();
                        if (!wasDirty && StorageManager.PresetDirty) RenderPresets();
                    };

                    var btnRand = CreateMiniBtn($"SCATTI: {(randOn ? "ON" : "OFF")}", randOn ? ColAccent : Color.FromArgb(44, 44, 52), 245, 30);
                    btnRand.Location = new Point(265, 84);
                    btnRand.Click += (s, e) =>
                    {
                        bool wasDirty = StorageManager.PresetDirty;
                        if (p.Random == null) p.Random = new RandomConfig { Min = 5, Max = 10 };
                        p.Random.Active = !p.Random.Active;
                        StorageManager.Save();
                        RenderPhases();
                        if (!wasDirty && StorageManager.PresetDirty) RenderPresets();
                    };

                    card.Controls.Add(btnTick);
                    card.Controls.Add(btnRand);

                    if (randOn)
                    {
                        var lblInt = new Label { Text = "Intervallo scatti (sec):", Location = new Point(10, 125), AutoSize = true, ForeColor = ColMutedText, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
                        var numRMin = CreateDarkNumeric(1, 999, Math.Max(1, p.Random.Min), 64, 362, 122);
                        var lblDash = new Label { Text = "-", Location = new Point(432, 125), AutoSize = true, ForeColor = ColMutedText, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
                        var numRMax = CreateDarkNumeric(1, 999, Math.Max(1, p.Random.Max), 64, 446, 122);

                        numRMin.ValueChanged += (s, e) =>
                        {
                            if (numRMin.Value > numRMax.Value) numRMax.Value = numRMin.Value;
                            bool wasDirty = StorageManager.PresetDirty;
                            p.Random.Min = (int)numRMin.Value;
                            StorageManager.Save();
                            if (!wasDirty && StorageManager.PresetDirty) RenderPresets();
                        };
                        numRMax.ValueChanged += (s, e) =>
                        {
                            if (numRMax.Value < numRMin.Value) numRMin.Value = numRMax.Value;
                            bool wasDirty = StorageManager.PresetDirty;
                            p.Random.Max = (int)numRMax.Value;
                            StorageManager.Save();
                            if (!wasDirty && StorageManager.PresetDirty) RenderPresets();
                        };

                        card.Controls.AddRange(new Control[] { lblInt, numRMin, lblDash, numRMax });
                    }
                }
                else
                {
                    bool warnOn = p.Warning != null && p.Warning.Active;
                    var btnWarn = CreateMiniBtn($"FUORI SECONDI (10s): {(warnOn ? "ON" : "OFF")}", warnOn ? ColAccent : Color.FromArgb(44, 44, 52), 500, 30);
                    btnWarn.Location = new Point(10, 84);
                    btnWarn.Click += (s, e) =>
                    {
                        bool wasDirty = StorageManager.PresetDirty;
                        if (p.Warning == null) p.Warning = new ToggleConfig();
                        p.Warning.Active = !p.Warning.Active;
                        StorageManager.Save();
                        RenderPhases();
                        if (!wasDirty && StorageManager.PresetDirty) RenderPresets();
                    };
                    card.Controls.Add(btnWarn);
                }

                pnlPhases.Controls.Add(card);
            }

            CalculateTotals();

            pnlPhases.ResumeLayout(true);
            setupContainer.ResumeLayout(true);
            RestoreScrollPos(setupContainer, scrollPos);
        }

        private void MovePhase(int idx, int dir)
        {
            var list = StorageManager.CurrentConfig.Phases;
            int target = idx + dir;
            if (target < 0 || target >= list.Count) return;
            bool wasDirty = StorageManager.PresetDirty;
            var temp = list[idx];
            list[idx] = list[target];
            list[target] = temp;
            StorageManager.Save();
            RenderPhases();
            if (!wasDirty && StorageManager.PresetDirty) RenderPresets();
        }

        private void CalculateTotals()
        {
            if (lblWorkTime == null || lblCircuitTime == null) return;
            int work = 0, total = 0;
            foreach (var p in StorageManager.CurrentConfig.Phases)
            {
                total += p.Dur;
                if (p.Type == "fight") work += p.Dur;
            }
            lblWorkTime.Text = $"TEMPO LAVORO: {work / 60:D2}:{work % 60:D2}";
            lblCircuitTime.Text = $"TEMPO CIRCUITO: {total / 60:D2}:{total % 60:D2}";
        }

        private void LoadPreset(string name)
        {
            if (StorageManager.PresetDirty && !string.IsNullOrEmpty(StorageManager.LastLoadedPreset))
            {
                var res = MessageBox.Show($"Il preset \"{StorageManager.LastLoadedPreset}\" ha modifiche non salvate.\nScartarle e caricare \"{name}\"?",
                    "Conferma", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (res != DialogResult.Yes) return;
            }
            StorageManager.LastLoadedPreset = name;
            StorageManager.PresetDirty = false;
            StorageManager.CurrentConfig = StorageManager.Clone(StorageManager.Presets[name]);
            StorageManager.CurrentConfig.EnsureDefaults();
            AudioEngine.RegenerateBuffers();
            StorageManager.Save(true);
            RenderPresets();
            RenderPhases();
        }

        private void SaveCurrentAsPreset()
        {
            string name = txtNewPreset.Text.Trim();
            if (string.IsNullOrEmpty(name)) return;
            if (StorageManager.Presets.ContainsKey(name))
            {
                if (MessageBox.Show($"Sovrascrivere il preset \"{name}\"?", "Conferma", MessageBoxButtons.YesNo) != DialogResult.Yes)
                    return;
            }
            StorageManager.Presets[name] = StorageManager.Clone(StorageManager.CurrentConfig);
            txtNewPreset.Text = "";
            LoadPreset(name);
        }

        private void RenamePreset(string oldName)
        {
            string newName = PromptBox("Nuovo nome preset:", oldName);
            if (string.IsNullOrWhiteSpace(newName) || newName.Trim() == oldName) return;
            newName = newName.Trim();
            if (StorageManager.Presets.ContainsKey(newName))
            {
                if (MessageBox.Show($"Sovrascrivere \"{newName}\"?", "Conferma", MessageBoxButtons.YesNo) != DialogResult.Yes)
                    return;
            }
            StorageManager.Presets[newName] = StorageManager.Presets[oldName];
            StorageManager.Presets.Remove(oldName);
            if (StorageManager.LastLoadedPreset == oldName) StorageManager.LastLoadedPreset = newName;
            StorageManager.Save(true);
            RenderPresets();
        }

        private void DeletePreset(string name)
        {
            if (MessageBox.Show($"Eliminare \"{name}\"?", "Conferma", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                StorageManager.Presets.Remove(name);
                if (StorageManager.LastLoadedPreset == name)
                {
                    StorageManager.LastLoadedPreset = null;
                    StorageManager.PresetDirty = false;
                }
                StorageManager.Save(true);
                RenderPresets();
            }
        }

        private void ExportFullBackup()
        {
            using (var sfd = new SaveFileDialog
            {
                Filter = "JSON File (*.json)|*.json",
                FileName = $"BoxingTimer_Backup_{DateTime.Now:yyyy-MM-dd_HH-mm}.json"
            })
            {
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    File.WriteAllText(sfd.FileName, StorageManager.ExportFullBackupJson(), Encoding.UTF8);
                }
            }
        }

        private void ExportSinglePreset(string name)
        {
            string safe = string.Join("_", name.Split(Path.GetInvalidFileNameChars())).Replace(' ', '_');
            using (var sfd = new SaveFileDialog
            {
                Filter = "JSON File (*.json)|*.json",
                FileName = $"Preset_{safe}.json"
            })
            {
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    File.WriteAllText(sfd.FileName, StorageManager.ExportSinglePresetJson(name), Encoding.UTF8);
                }
            }
        }

        private void ImportJsonData()
        {
            using (var ofd = new OpenFileDialog { Filter = "JSON File (*.json)|*.json" })
            {
                if (ofd.ShowDialog() != DialogResult.OK) return;
                try
                {
                    string raw = File.ReadAllText(ofd.FileName, Encoding.UTF8);
                    var pkg = StorageManager.Deserialize<ExportPackage>(raw);

                    if (pkg.ExportType == "FULL_BACKUP")
                    {
                        if (pkg.Presets == null || !StorageManager.IsValidConfig(pkg.Config))
                            throw new Exception("Backup incompleto");

                        var res = MessageBox.Show("Backup Completo rilevato.\n\nSÌ = SOVRASCRIVI tutti i preset correnti.\nNO = AGGIUNGI i nuovi preset alla lista attuale.",
                            "Importazione Backup", MessageBoxButtons.YesNoCancel);
                        if (res == DialogResult.Cancel) return;

                        if (res == DialogResult.Yes)
                        {
                            StorageManager.Presets = pkg.Presets;
                            StorageManager.CurrentConfig = pkg.Config;
                            StorageManager.LastLoadedPreset = null;
                            StorageManager.PresetDirty = false;
                        }
                        else
                        {
                            foreach (var kv in pkg.Presets)
                            {
                                if (!StorageManager.IsValidConfig(kv.Value)) continue;
                                if (!StorageManager.Presets.ContainsKey(kv.Key))
                                {
                                    StorageManager.Presets[kv.Key] = kv.Value;
                                }
                                else if (StorageManager.Serialize(StorageManager.Presets[kv.Key]) != StorageManager.Serialize(kv.Value))
                                {
                                    string finalName = kv.Key;
                                    int c = 1;
                                    while (StorageManager.Presets.ContainsKey(finalName)) finalName = $"{kv.Key} ({c++})";
                                    StorageManager.Presets[finalName] = kv.Value;
                                }
                            }
                        }
                    }
                    else if (pkg.ExportType == "SINGLE_PRESET")
                    {
                        if (!StorageManager.IsValidConfig(pkg.Config))
                            throw new Exception("Preset non valido");

                        string baseName = string.IsNullOrWhiteSpace(pkg.PresetName) ? "Imported Preset" : pkg.PresetName.Trim();
                        string finalName = baseName;
                        int c = 1;
                        while (StorageManager.Presets.ContainsKey(finalName)) finalName = $"{baseName} ({c++})";
                        StorageManager.Presets[finalName] = pkg.Config;
                        MessageBox.Show($"Preset \"{finalName}\" importato correttamente.");
                    }
                    else
                    {
                        throw new Exception("Formato non riconosciuto");
                    }

                    StorageManager.CurrentConfig.EnsureDefaults();
                    foreach (var kv in StorageManager.Presets) kv.Value?.EnsureDefaults();
                    AudioEngine.RegenerateBuffers();
                    StorageManager.Save(true);
                    RenderPresets();
                    RenderPhases();
                }
                catch
                {
                    MessageBox.Show("Errore nel file di importazione: file corrotto o formato non supportato.", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void BuildLabTab(FlowLayoutPanel container)
        {
            var cfg = StorageManager.CurrentConfig;

            // MASTER VOLUME
            var volBox = new CardPanel { Width = 520, Height = 92, BackColor = ColCard, BorderColor = ColCardBorder, Margin = new Padding(0, 4, 0, 10) };
            var lblVolTitle = new Label { Text = $"VOLUME MASTER: {(int)Math.Round(cfg.Volume * 100)}%", Location = new Point(12, 12), AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = ColAccentText };
            var btnLoop = CreateMiniBtn("▶ LOOP TEST", ColAccent, 120, 28);
            btnLoop.Location = new Point(388, 8);
            btnLoop.Click += (s, e) =>
            {
                if (loopTestTimer.Enabled)
                {
                    loopTestTimer.Stop();
                    btnLoop.Text = "▶ LOOP TEST";
                }
                else
                {
                    loopCycle = 0;
                    loopTestTimer.Start();
                    btnLoop.Text = "■ STOP";
                }
            };

            var trkMaster = new TrackBar { Minimum = 0, Maximum = 100, Value = Math.Max(0, Math.Min(100, (int)Math.Round(cfg.Volume * 100))), Width = 496, Location = new Point(12, 44), TickStyle = TickStyle.None, BackColor = ColCard };
            trkMaster.Scroll += (s, e) =>
            {
                cfg.Volume = trkMaster.Value / 100.0;
                lblVolTitle.Text = $"VOLUME MASTER: {trkMaster.Value}%";
                AudioEngine.RegenerateBuffers();
                StorageManager.Save(true);
            };
            volBox.Controls.AddRange(new Control[] { lblVolTitle, btnLoop, trkMaster });
            container.Controls.Add(volBox);

            // COLORI TEMA
            var colBox = new CardPanel { Width = 520, Height = 108, BackColor = ColCard, BorderColor = ColCardBorder, Margin = new Padding(0, 0, 0, 10) };
            var btnColFight = CreateMiniBtn("Colore LAVORO", SafeHtmlColor(cfg.Theme.Fight, ColBtn), 242, 36);
            btnColFight.Location = new Point(12, 12);
            btnColFight.Click += (s, e) =>
            {
                using (var cd = new ColorDialog { Color = btnColFight.BackColor })
                {
                    if (cd.ShowDialog() == DialogResult.OK)
                    {
                        cfg.Theme.Fight = ColorTranslator.ToHtml(cd.Color);
                        btnColFight.BackColor = cd.Color;
                        StorageManager.Save(true);
                        RenderPhases();
                    }
                }
            };

            var btnColRest = CreateMiniBtn("Colore RIPOSO", SafeHtmlColor(cfg.Theme.Rest, ColBtn), 242, 36);
            btnColRest.Location = new Point(266, 12);
            btnColRest.Click += (s, e) =>
            {
                using (var cd = new ColorDialog { Color = btnColRest.BackColor })
                {
                    if (cd.ShowDialog() == DialogResult.OK)
                    {
                        cfg.Theme.Rest = ColorTranslator.ToHtml(cd.Color);
                        btnColRest.BackColor = cd.Color;
                        StorageManager.Save(true);
                        RenderPhases();
                    }
                }
            };

            var btnResetCol = CreateMiniBtn("Ripristina Colori Default", ColBtn, 496, 32);
            btnResetCol.Location = new Point(12, 60);
            btnResetCol.Click += (s, e) =>
            {
                cfg.Theme = ThemeConfig.CreateDefault();
                btnColFight.BackColor = SafeHtmlColor(cfg.Theme.Fight, ColBtn);
                btnColRest.BackColor = SafeHtmlColor(cfg.Theme.Rest, ColBtn);
                StorageManager.Save(true);
                RenderPhases();
            };
            colBox.Controls.AddRange(new Control[] { btnColFight, btnColRest, btnResetCol });
            container.Controls.Add(colBox);

            // CANALI AUDIO (GONG, TICK, SPRINT)
            container.Controls.Add(CreateSoundChannelPanel("GONG", cfg.Audio.Gong, () => AudioEngine.Gong()));
            container.Controls.Add(CreateSoundChannelPanel("TICK", cfg.Audio.Tick, () => AudioEngine.Tick()));
            container.Controls.Add(CreateSoundChannelPanel("SCATTO", cfg.Audio.Sprint, () => AudioEngine.Sprint()));

            var btnResetAudio = CreateMiniBtn("Ripristina Suoni Default", ColBtn, 520, 38);
            btnResetAudio.Margin = new Padding(0, 4, 0, 16);
            btnResetAudio.Click += (s, e) =>
            {
                cfg.Audio = AudioSettings.CreateDefault();
                AudioEngine.RegenerateBuffers();
                StorageManager.Save(true);
                labContainer.SuspendLayout();
                labContainer.Controls.Clear();
                BuildLabTab(labContainer);
                labContainer.ResumeLayout(true);
            };
            container.Controls.Add(btnResetAudio);
        }

        private Panel CreateSoundChannelPanel(string title, SoundChannelConfig ch, Action testAction)
        {
            var pnl = new CardPanel { Width = 520, Height = 122, BackColor = ColCard, BorderColor = ColCardBorder, Margin = new Padding(0, 0, 0, 10) };
            var lblTitle = new Label { Text = title, Location = new Point(12, 12), AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = ColAccentText };

            var btnTest = CreateMiniBtn("▶ TEST", ColAccent, 90, 28);
            btnTest.Location = new Point(418, 8);
            btnTest.Click += (s, e) => testAction();

            var cmbWave = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(12, 46), Width = 105, BackColor = ColInput, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            cmbWave.Items.AddRange(new object[] { "square", "sine", "sawtooth", "triangle" });
            cmbWave.SelectedItem = ch.Type;

            var trkFreq = new TrackBar { Minimum = 100, Maximum = 1500, Value = Math.Max(100, Math.Min(1500, ch.Freq)), Width = 310, Location = new Point(125, 44), TickStyle = TickStyle.None, BackColor = ColCard };
            var lblFreq = new Label { Text = $"{ch.Freq} Hz", Location = new Point(442, 48), AutoSize = true, ForeColor = Color.White };

            var lblVol = new Label { Text = $"Vol: {(int)Math.Round(ch.Vol * 100)}%", Location = new Point(12, 86), AutoSize = true, ForeColor = ColMutedText };
            var trkVol = new TrackBar { Minimum = 0, Maximum = 100, Value = Math.Max(0, Math.Min(100, (int)Math.Round(ch.Vol * 100))), Width = 383, Location = new Point(125, 80), TickStyle = TickStyle.None, BackColor = ColCard };

            cmbWave.SelectedIndexChanged += (s, e) =>
            {
                ch.Type = cmbWave.SelectedItem.ToString();
                AudioEngine.RegenerateBuffers();
                StorageManager.Save(true);
            };
            trkFreq.Scroll += (s, e) =>
            {
                ch.Freq = trkFreq.Value;
                lblFreq.Text = $"{ch.Freq} Hz";
                AudioEngine.RegenerateBuffers();
                StorageManager.Save(true);
            };
            trkVol.Scroll += (s, e) =>
            {
                ch.Vol = trkVol.Value / 100.0;
                lblVol.Text = $"Vol: {trkVol.Value}%";
                AudioEngine.RegenerateBuffers();
                StorageManager.Save(true);
            };

            pnl.Controls.AddRange(new Control[] { lblTitle, btnTest, cmbWave, trkFreq, lblFreq, lblVol, trkVol });
            return pnl;
        }

        private Label CreateSectionHeader(string text)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                ForeColor = ColAccentText,
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Margin = new Padding(0, 6, 0, 8)
            };
        }

        private Button CreateMiniBtn(string text, Color bg, int w, int h)
        {
            var b = new Button
            {
                Text = text,
                Width = w,
                Height = h,
                FlatStyle = FlatStyle.Flat,
                BackColor = bg,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                TabStop = false
            };
            b.FlatAppearance.BorderSize = 0;
            if (bg == ColBtn)
                b.FlatAppearance.MouseOverBackColor = ColBtnHover;
            return b;
        }

        private Button CreateMdl2Btn(string glyph, Color bg, int w, int h, float fontSize = 11f)
        {
            var b = new Button
            {
                Text = glyph,
                Width = w,
                Height = h,
                FlatStyle = FlatStyle.Flat,
                BackColor = bg,
                ForeColor = Color.White,
                Font = new Font("Segoe MDL2 Assets", fontSize, FontStyle.Regular),
                Cursor = Cursors.Hand,
                TabStop = false
            };
            b.FlatAppearance.BorderSize = 0;
            if (bg == ColBtn)
                b.FlatAppearance.MouseOverBackColor = ColBtnHover;
            return b;
        }

        private NumericUpDown CreateDarkNumeric(decimal min, decimal max, decimal value, int width, int x, int y)
        {
            var num = new NumericUpDown
            {
                Minimum = min,
                Maximum = max,
                Value = Math.Max(min, Math.Min(max, value)),
                Width = width,
                Location = new Point(x, y),
                BackColor = ColInput,
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                TextAlign = HorizontalAlignment.Center
            };
            foreach (Control c in num.Controls)
            {
                c.BackColor = ColInput;
                c.ForeColor = Color.White;
            }
            return num;
        }

        private static void SetPlaceholder(TextBox tb, string text)
        {
            void Apply()
            {
                if (tb.IsHandleCreated && !tb.IsDisposed)
                    SendMessage(tb.Handle, EM_SETCUEBANNER, (IntPtr)1, text);
            }
            if (tb.IsHandleCreated) Apply();
            else tb.HandleCreated += (s, e) => Apply();
        }

        private static Color SafeHtmlColor(string hex, Color fallback)
        {
            try { return ColorTranslator.FromHtml(hex); }
            catch { return fallback; }
        }

        private static Point GetScrollPos(ScrollableControl ctrl)
        {
            return new Point(-ctrl.AutoScrollPosition.X, -ctrl.AutoScrollPosition.Y);
        }

        private static void RestoreScrollPos(ScrollableControl ctrl, Point pos)
        {
            ctrl.AutoScrollPosition = pos;
        }

        private string PromptBox(string prompt, string defaultVal)
        {
            using (var f = new Form { Width = 360, Height = 155, Text = "Rinomina", StartPosition = FormStartPosition.CenterParent, BackColor = ColCard, ForeColor = Color.White, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false })
            {
                var lbl = new Label { Left = 15, Top = 15, Text = prompt, AutoSize = true };
                var txt = new TextBox { Left = 15, Top = 40, Width = 310, Text = defaultVal, BackColor = ColInput, ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
                var ok = new Button { Text = "OK", Left = 245, Top = 78, Width = 80, DialogResult = DialogResult.OK, FlatStyle = FlatStyle.Flat, BackColor = ColAccent, ForeColor = Color.White };
                ok.FlatAppearance.BorderSize = 0;
                f.Controls.AddRange(new Control[] { lbl, txt, ok });
                f.AcceptButton = ok;
                return f.ShowDialog() == DialogResult.OK ? txt.Text : null;
            }
        }

        private sealed class TabButton : Button
        {
            public bool IsActive { get; set; }
            public Color AccentColor { get; set; } = ColorTranslator.FromHtml("#2196f3");

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                if (IsActive)
                {
                    using (var brush = new SolidBrush(AccentColor))
                    {
                        e.Graphics.FillRectangle(brush, 0, Height - 3, Width, 3);
                    }
                }
            }
        }

        private sealed class BufferedFlowLayoutPanel : FlowLayoutPanel
        {
            public BufferedFlowLayoutPanel()
            {
                DoubleBuffered = true;
            }
        }

        private sealed class CardPanel : Panel
        {
            public Color BorderColor { get; set; } = Color.FromArgb(52, 52, 60);

            public CardPanel()
            {
                DoubleBuffered = true;
                ResizeRedraw = true;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                using (var pen = new Pen(BorderColor, 1))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
                }
            }
        }
    }
}
