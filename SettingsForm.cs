using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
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

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 19;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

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
        private Timer saveDebounceTimer;
        private bool _pendingLabSave = false;
        private bool _isResizingContent = false;
        private int loopCycle = 0;
        private MouseWheelFilter _wheelFilter;

        public SettingsForm(bool isLocked)
        {
            _isLocked = isLocked;
            Text = $"Impostazioni - {MainForm.AppTitle}";
            MinimumSize = new Size(S(580), S(480));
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

            saveDebounceTimer = new Timer { Interval = 350 };
            saveDebounceTimer.Tick += (s, e) => FlushLabSave();

            BuildUI();
            _wheelFilter = new MouseWheelFilter(this);
            Application.AddMessageFilter(_wheelFilter);

            FormClosing += (s, e) =>
            {
                loopTestTimer.Stop();
                if (WindowState == FormWindowState.Normal)
                {
                    if (StorageManager.CurrentConfig.Window == null)
                        StorageManager.CurrentConfig.Window = new WindowConfig();
                    StorageManager.CurrentConfig.Window.SettingsW = Width;
                    StorageManager.CurrentConfig.Window.SettingsH = Height;
                    _pendingLabSave = true;
                }
                FlushLabSave();
            };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _wheelFilter != null)
            {
                Application.RemoveMessageFilter(_wheelFilter);
                _wheelFilter = null;
            }
            base.Dispose(disposing);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            EnableDarkTitleBar(Handle);
        }

        private int S(int px) => (int)Math.Round(px * (DeviceDpi / 96f));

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
                Padding = new Padding(S(12), S(10), S(12), S(12))
            };
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, S(44)));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, S(54)));

            // BARRA TAB CUSTOM DARK
            var tabBar = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, S(6)),
                BackColor = Color.FromArgb(14, 14, 18)
            };
            tabBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            tabBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            tabBar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            btnTabSetup = CreateTabButton("ALLENAMENTO & PRESET");
            btnTabSetup.Margin = new Padding(0, 0, S(2), 0);

            btnTabLab = CreateTabButton("LABORATORIO (Suoni & Colori)");
            btnTabLab.Margin = new Padding(S(2), 0, 0, 0);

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
                Padding = new Padding(S(4), S(6), S(4), S(8))
            };

            labContainer = new BufferedFlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = ColBg,
                Padding = new Padding(S(4), S(6), S(4), S(8))
            };

            BuildSetupTab(setupContainer);
            BuildLabTab(labContainer);

            setupContainer.SizeChanged += (s, e) => ResizeSetupContent();
            labContainer.SizeChanged += (s, e) => ResizeLabContent();

            pageHost.Controls.Add(setupContainer);
            pageHost.Controls.Add(labContainer);

            btnTabSetup.Click += (s, e) => { SwitchTab(true); ResizeSetupContent(); };
            btnTabLab.Click += (s, e) => { SwitchTab(false); ResizeLabContent(); };
            SwitchTab(true);

            var btnClose = new RoundedButton
            {
                Text = "CHIUDI E APPLICA",
                Dock = DockStyle.Fill,
                FillColor = ColAccent,
                HoverColor = Color.FromArgb(45, 165, 248),
                PressedColor = Color.FromArgb(25, 118, 210),
                CornerRadius = 10,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(0, S(8), 0, 0)
            };
            btnClose.Click += (s, e) => Close();

            mainLayout.Controls.Add(tabBar, 0, 0);
            mainLayout.Controls.Add(pageHost, 0, 1);
            mainLayout.Controls.Add(btnClose, 0, 2);
            Controls.Add(mainLayout);

            ResizeSetupContent();
            ResizeLabContent();
        }

        private TabButton CreateTabButton(string text)
        {
            var b = new TabButton
            {
                Text = text,
                UseMnemonic = false,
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
                    Width = S(520),
                    Height = S(64),
                    CardColor = Color.FromArgb(56, 46, 16),
                    BorderColor = Color.FromArgb(160, 130, 30),
                    CornerRadius = 10,
                    Margin = new Padding(0, S(4), 0, S(12))
                };
                var lblText = new Label
                {
                    Text = "Timer in corso. Ferma e resetta il timer per modificare preset o struttura.",
                    Dock = DockStyle.Fill,
                    BackColor = Color.FromArgb(56, 46, 16),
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
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0)
            };
            container.Controls.Add(pnlPresets);

            var newPresetRow = new Panel { Width = S(520), Height = S(36), Margin = new Padding(0, S(6), 0, S(8)) };
            txtNewPreset = new TextBox
            {
                Location = new Point(0, S(4)),
                Width = S(412),
                Font = new Font("Segoe UI", 10.5f),
                BackColor = ColInput,
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            SetPlaceholder(txtNewPreset, "Nome nuovo preset...");

            var btnSavePreset = CreateMiniBtn("SALVA", ColBtn, S(100), S(32));
            btnSavePreset.Location = new Point(S(420), S(2));
            btnSavePreset.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnSavePreset.Click += (s, e) => SaveCurrentAsPreset();
            newPresetRow.Controls.Add(txtNewPreset);
            newPresetRow.Controls.Add(btnSavePreset);
            container.Controls.Add(newPresetRow);

            var backupRow = new TableLayoutPanel
            {
                Width = S(520),
                Height = S(38),
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, S(14)),
                BackColor = ColBg
            };
            backupRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            backupRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            backupRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var btnBackup = CreateMiniBtn("BACKUP COMPLETO", ColBtn, S(255), S(34));
            btnBackup.Dock = DockStyle.Fill;
            btnBackup.Margin = new Padding(0, 0, S(5), 0);
            btnBackup.Click += (s, e) => ExportFullBackup();

            var btnImport = CreateMiniBtn("IMPORTA JSON", ColBtn, S(255), S(34));
            btnImport.Dock = DockStyle.Fill;
            btnImport.Margin = new Padding(S(5), 0, 0, 0);
            btnImport.Click += (s, e) => ImportJsonData();

            backupRow.Controls.Add(btnBackup, 0, 0);
            backupRow.Controls.Add(btnImport, 1, 0);
            container.Controls.Add(backupRow);

            // SEZIONE STRUTTURA
            container.Controls.Add(CreateSectionHeader("STRUTTURA CIRCUITO"));

            var statsPanel = new CardPanel
            {
                Width = S(520),
                Height = S(44),
                CardColor = ColCard,
                BorderColor = ColCardBorder,
                CornerRadius = 10,
                Padding = new Padding(S(12), S(2), S(12), S(2)),
                Margin = new Padding(0, 0, 0, S(10))
            };
            var statsGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = ColCard
            };
            statsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            statsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            statsGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            lblWorkTime = new Label
            {
                Text = "TEMPO LAVORO: 00:00",
                Dock = DockStyle.Fill,
                BackColor = ColCard,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = ColAccentText
            };
            lblCircuitTime = new Label
            {
                Text = "TEMPO CIRCUITO: 00:00",
                Dock = DockStyle.Fill,
                BackColor = ColCard,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = ColAccentText
            };
            statsGrid.Controls.Add(lblWorkTime, 0, 0);
            statsGrid.Controls.Add(lblCircuitTime, 1, 0);
            statsPanel.Controls.Add(statsGrid);
            container.Controls.Add(statsPanel);

            pnlPhases = new BufferedFlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0)
            };
            container.Controls.Add(pnlPhases);

            var btnAddPhase = CreateMiniBtn("+ AGGIUNGI FASE", ColBtn, S(520), S(40), 10);
            btnAddPhase.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            btnAddPhase.Margin = new Padding(0, S(8), 0, S(16));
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
            DisposeChildren(pnlPresets);

            var sorted = StorageManager.Presets.Keys.OrderBy(k => k, StringComparer.CurrentCultureIgnoreCase).ToList();

            foreach (var name in sorted)
            {
                bool isActive = StorageManager.LastLoadedPreset == name;
                bool isDirty = isActive && StorageManager.PresetDirty;

                var row = new Panel { Width = S(520), Height = S(36), Margin = new Padding(0, S(2), 0, S(2)), BackColor = ColBg };

                string display = "  " + name + (isDirty ? " *" : "");
                int loadWidth = S(isDirty ? 330 : 394);

                var btnLoad = CreateMiniBtn(display, isActive ? Color.FromArgb(30, 88, 140) : Color.FromArgb(42, 42, 50), loadWidth, S(32));
                btnLoad.Location = new Point(0, S(2));
                btnLoad.TextAlign = ContentAlignment.MiddleLeft;
                btnLoad.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                btnLoad.Click += (s, e) => LoadPreset(name);
                row.Controls.Add(btnLoad);

                if (isDirty)
                {
                    var btnOverwrite = CreateMiniBtn("SALVA", ColAccent, S(58), S(32));
                    btnOverwrite.Location = new Point(S(336), S(2));
                    btnOverwrite.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                    btnOverwrite.Click += (s, e) =>
                    {
                        var presetCopy = StorageManager.Clone(StorageManager.CurrentConfig);
                        presetCopy.Window = null;
                        StorageManager.Presets[name] = presetCopy;
                        StorageManager.PresetDirty = false;
                        StorageManager.Save(true);
                        RenderPresets();
                    };
                    row.Controls.Add(btnOverwrite);
                }

                var btnExp = CreateMdl2Btn("\uE896", ColBtn, S(36), S(32));
                btnExp.Location = new Point(S(400), S(2));
                btnExp.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                btnExp.Click += (s, e) => ExportSinglePreset(name);

                var btnRen = CreateMdl2Btn("\uE70F", ColBtn, S(36), S(32));
                btnRen.Location = new Point(S(442), S(2));
                btnRen.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                btnRen.Click += (s, e) => RenamePreset(name);

                var btnDel = CreateMdl2Btn("\uE711", Color.FromArgb(175, 36, 36), S(36), S(32), 10f);
                btnDel.Location = new Point(S(484), S(2));
                btnDel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                btnDel.HoverColor = Color.FromArgb(205, 50, 50);
                btnDel.Click += (s, e) => DeletePreset(name);

                row.Controls.Add(btnExp);
                row.Controls.Add(btnRen);
                row.Controls.Add(btnDel);

                pnlPresets.Controls.Add(row);
            }

            pnlPresets.ResumeLayout(true);
            setupContainer.ResumeLayout(true);
            ResizeSetupContent();
            RestoreScrollPos(setupContainer, scrollPos);
        }

        private void RenderPhases()
        {
            if (pnlPhases == null) return;

            Point scrollPos = GetScrollPos(setupContainer);
            setupContainer.SuspendLayout();
            pnlPhases.SuspendLayout();
            DisposeChildren(pnlPhases);

            var phases = StorageManager.CurrentConfig.Phases;

            for (int i = 0; i < phases.Count; i++)
            {
                int idx = i;
                var p = phases[idx];
                bool isFight = p.Type == "fight";
                bool randOn = isFight && p.Random != null && p.Random.Active;

                var card = new CardPanel
                {
                    Width = S(520),
                    Height = S(randOn ? 162 : 124),
                    CardColor = ColCard,
                    BorderColor = ColCardBorder,
                    CornerRadius = 10,
                    Margin = new Padding(0, 0, 0, S(10))
                };

                // Riga 1: Ordine, Etichetta, Tipo, Clona, Elimina
                var btnUp = CreateMdl2Btn("\uE70E", ColBtn, S(28), S(28), 9.5f);
                btnUp.Location = new Point(S(10), S(10));
                btnUp.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                btnUp.Enabled = idx > 0;
                btnUp.Click += (s, e) => MovePhase(idx, -1);

                var btnDown = CreateMdl2Btn("\uE70D", ColBtn, S(28), S(28), 9.5f);
                btnDown.Location = new Point(S(42), S(10));
                btnDown.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                btnDown.Enabled = idx < phases.Count - 1;
                btnDown.Click += (s, e) => MovePhase(idx, 1);

                var txtLabel = new TextBox
                {
                    Text = p.Label ?? "",
                    Location = new Point(S(78), S(12)),
                    Width = S(236),
                    Font = new Font("Segoe UI", 9.5f),
                    BackColor = ColInput,
                    ForeColor = Color.White,
                    BorderStyle = BorderStyle.FixedSingle,
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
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
                var btnType = CreateMiniBtn(isFight ? "LAVORO" : "RIPOSO", typeColor, S(82), S(28));
                btnType.Location = new Point(S(322), S(10));
                btnType.Anchor = AnchorStyles.Top | AnchorStyles.Right;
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

                var btnClone = CreateMiniBtn("COPIA", ColBtn, S(58), S(28));
                btnClone.Location = new Point(S(412), S(10));
                btnClone.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                btnClone.Click += (s, e) =>
                {
                    bool wasDirty = StorageManager.PresetDirty;
                    phases.Insert(idx + 1, StorageManager.Clone(p));
                    StorageManager.Save();
                    RenderPhases();
                    if (!wasDirty && StorageManager.PresetDirty) RenderPresets();
                };

                var btnDel = CreateMdl2Btn("\uE711", ColBtn, S(34), S(28), 9.5f);
                btnDel.Location = new Point(S(476), S(10));
                btnDel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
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
                var lblDur = new Label { Text = "Durata fase:", Location = new Point(S(10), S(52)), AutoSize = true, BackColor = ColCard, ForeColor = ColMutedText, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), Anchor = AnchorStyles.Top | AnchorStyles.Left };
                var numMin = CreateDarkNumeric(0, 99, p.Dur / 60, S(58), S(310), S(49));
                numMin.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                var lblM = new Label { Text = "m :", Location = new Point(S(373), S(52)), AutoSize = true, BackColor = ColCard, ForeColor = ColMutedText, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), Anchor = AnchorStyles.Top | AnchorStyles.Right };
                var numSec = CreateDarkNumeric(0, 59, p.Dur % 60, S(58), S(403), S(49));
                numSec.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                var lblS = new Label { Text = "s", Location = new Point(S(466), S(52)), AutoSize = true, BackColor = ColCard, ForeColor = ColMutedText, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), Anchor = AnchorStyles.Top | AnchorStyles.Right };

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

                    var optGrid = new TableLayoutPanel
                    {
                        Location = new Point(S(10), S(84)),
                        Width = S(500),
                        Height = S(32),
                        ColumnCount = 2,
                        RowCount = 1,
                        BackColor = ColCard,
                        Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
                    };
                    optGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
                    optGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
                    optGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

                    var btnTick = new ToggleSwitchButton("TICK 3-2-1", tickOn, ColAccent)
                    {
                        Dock = DockStyle.Fill,
                        Margin = new Padding(0, 0, S(5), 0)
                    };
                    btnTick.Click += (s, e) =>
                    {
                        bool wasDirty = StorageManager.PresetDirty;
                        if (p.TickEnd == null) p.TickEnd = new ToggleConfig();
                        p.TickEnd.Active = !p.TickEnd.Active;
                        StorageManager.Save();
                        RenderPhases();
                        if (!wasDirty && StorageManager.PresetDirty) RenderPresets();
                    };

                    var btnRand = new ToggleSwitchButton("SCATTI", randOn, ColAccent)
                    {
                        Dock = DockStyle.Fill,
                        Margin = new Padding(S(5), 0, 0, 0)
                    };
                    btnRand.Click += (s, e) =>
                    {
                        bool wasDirty = StorageManager.PresetDirty;
                        if (p.Random == null) p.Random = new RandomConfig { Min = 5, Max = 10 };
                        p.Random.Active = !p.Random.Active;
                        StorageManager.Save();
                        RenderPhases();
                        if (!wasDirty && StorageManager.PresetDirty) RenderPresets();
                    };

                    optGrid.Controls.Add(btnTick, 0, 0);
                    optGrid.Controls.Add(btnRand, 1, 0);
                    card.Controls.Add(optGrid);

                    if (randOn)
                    {
                        var lblInt = new Label { Text = "Intervallo scatti (sec):", Location = new Point(S(10), S(127)), AutoSize = true, BackColor = ColCard, ForeColor = ColMutedText, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), Anchor = AnchorStyles.Top | AnchorStyles.Left };
                        var numRMin = CreateDarkNumeric(1, 999, Math.Max(1, p.Random.Min), S(64), S(362), S(124));
                        numRMin.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                        var lblDash = new Label { Text = "-", Location = new Point(S(432), S(127)), AutoSize = true, BackColor = ColCard, ForeColor = ColMutedText, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), Anchor = AnchorStyles.Top | AnchorStyles.Right };
                        var numRMax = CreateDarkNumeric(1, 999, Math.Max(1, p.Random.Max), S(64), S(446), S(124));
                        numRMax.Anchor = AnchorStyles.Top | AnchorStyles.Right;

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
                    var btnWarn = new ToggleSwitchButton("FUORI SECONDI (10s)", warnOn, ColAccent)
                    {
                        Location = new Point(S(10), S(84)),
                        Width = S(500),
                        Height = S(32),
                        Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
                    };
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
            ResizeSetupContent();
            RestoreScrollPos(setupContainer, scrollPos);
        }

        private int GetContainerContentWidth(FlowLayoutPanel container)
        {
            int sb = container.VerticalScroll.Visible ? S(2) : SystemInformation.VerticalScrollBarWidth + S(2);
            return Math.Max(S(460), container.ClientSize.Width - container.Padding.Horizontal - sb - S(4));
        }

        private void ResizeSetupContent()
        {
            if (setupContainer == null || _isResizingContent) return;
            _isResizingContent = true;
            try
            {
                int contentW = GetContainerContentWidth(setupContainer);
                setupContainer.SuspendLayout();
                pnlPresets?.SuspendLayout();
                pnlPhases?.SuspendLayout();

                if (pnlPresets != null)
                {
                    foreach (Control row in pnlPresets.Controls)
                        row.Width = contentW;
                }
                if (pnlPhases != null)
                {
                    foreach (Control card in pnlPhases.Controls)
                        card.Width = contentW;
                }
                foreach (Control c in setupContainer.Controls)
                {
                    if (!(c is Label))
                        c.Width = contentW;
                }

                pnlPhases?.ResumeLayout(true);
                pnlPresets?.ResumeLayout(true);
                setupContainer.ResumeLayout(true);
            }
            finally
            {
                _isResizingContent = false;
            }
        }

        private void ResizeLabContent()
        {
            if (labContainer == null || _isResizingContent) return;
            _isResizingContent = true;
            try
            {
                int contentW = GetContainerContentWidth(labContainer);
                labContainer.SuspendLayout();
                foreach (Control c in labContainer.Controls)
                {
                    if (!(c is Label))
                        c.Width = contentW;
                }
                labContainer.ResumeLayout(true);
            }
            finally
            {
                _isResizingContent = false;
            }
        }

        private static void DisposeChildren(Control parent)
        {
            var old = new Control[parent.Controls.Count];
            parent.Controls.CopyTo(old, 0);
            parent.Controls.Clear();
            foreach (var c in old) c.Dispose();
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
            saveDebounceTimer.Stop();
            _pendingLabSave = false;
            StorageManager.LastLoadedPreset = name;
            StorageManager.PresetDirty = false;
            // Ignora le impostazioni del laboratorio (volumi, suoni, colori) e finestra salvate nel preset
            // StorageManager.CurrentConfig = StorageManager.Clone(StorageManager.Presets[name]);
            StorageManager.CurrentConfig.Phases = StorageManager.Clone(StorageManager.Presets[name].Phases);
            StorageManager.CurrentConfig.EnsureDefaults();
            // AudioEngine.RegenerateBuffers();
            StorageManager.Save(true);
            RenderPresets();
            RenderPhases();
            // RebuildLabTab();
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
            var presetCopy = StorageManager.Clone(StorageManager.CurrentConfig);
            presetCopy.Window = null;
            StorageManager.Presets[name] = presetCopy;
            txtNewPreset.Text = "";
            StorageManager.PresetDirty = false;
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
                            var validPresets = new Dictionary<string, AppConfig>();
                            foreach (var kv in pkg.Presets)
                            {
                                if (StorageManager.IsValidConfig(kv.Value))
                                    validPresets[kv.Key] = kv.Value;
                            }
                            StorageManager.Presets = validPresets;
                            // Ignora le impostazioni del laboratorio (volumi, suoni, colori) e finestra salvate nel backup
                            // StorageManager.CurrentConfig = pkg.Config;
                            StorageManager.CurrentConfig.Phases = pkg.Config.Phases;
                            StorageManager.LastLoadedPreset = null;
                            StorageManager.PresetDirty = false;
                        }
                        else
                        {
                            foreach (var kv in pkg.Presets)
                            {
                                if (!StorageManager.IsValidConfig(kv.Value)) continue;
                                kv.Value.Window = null;
                                if (!StorageManager.Presets.ContainsKey(kv.Key))
                                {
                                    StorageManager.Presets[kv.Key] = kv.Value;
                                }
                                else
                                {
                                    var existingNoWin = StorageManager.Clone(StorageManager.Presets[kv.Key]);
                                    existingNoWin.Window = null;
                                    if (StorageManager.Serialize(existingNoWin) != StorageManager.Serialize(kv.Value))
                                    {
                                        string finalName = kv.Key;
                                        int c = 1;
                                        while (StorageManager.Presets.ContainsKey(finalName)) finalName = $"{kv.Key} ({c++})";
                                        StorageManager.Presets[finalName] = kv.Value;
                                    }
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

                    saveDebounceTimer.Stop();
                    _pendingLabSave = false;
                    StorageManager.CurrentConfig.EnsureDefaults();
                    foreach (var kv in StorageManager.Presets) kv.Value?.EnsureDefaults();
                    // AudioEngine.RegenerateBuffers();
                    StorageManager.Save(true);
                    RenderPresets();
                    RenderPhases();
                    // RebuildLabTab();
                }
                catch
                {
                    MessageBox.Show("Errore nel file di importazione: file corrotto o formato non supportato.", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void ScheduleLabSave()
        {
            _pendingLabSave = true;
            saveDebounceTimer.Stop();
            saveDebounceTimer.Start();
        }

        private void FlushLabSave()
        {
            saveDebounceTimer.Stop();
            if (_pendingLabSave)
            {
                _pendingLabSave = false;
                StorageManager.Save(true);
            }
        }

        private void RebuildLabTab()
        {
            if (labContainer == null) return;
            Point scrollPos = GetScrollPos(labContainer);
            labContainer.SuspendLayout();
            DisposeChildren(labContainer);
            BuildLabTab(labContainer);
            labContainer.ResumeLayout(true);
            ResizeLabContent();
            RestoreScrollPos(labContainer, scrollPos);
        }

        private void BuildLabTab(FlowLayoutPanel container)
        {
            var cfg = StorageManager.CurrentConfig;

            // MASTER VOLUME
            var volBox = new CardPanel { Width = S(520), Height = S(92), CardColor = ColCard, BorderColor = ColCardBorder, CornerRadius = 10, Margin = new Padding(0, S(4), 0, S(10)) };
            var lblVolTitle = new Label { Text = $"VOLUME MASTER: {(int)Math.Round(cfg.Volume * 100)}%", Location = new Point(S(12), S(12)), AutoSize = true, BackColor = ColCard, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = ColAccentText, Anchor = AnchorStyles.Top | AnchorStyles.Left };
            var btnLoop = CreateMiniBtn("▶ LOOP TEST", ColAccent, S(120), S(28));
            btnLoop.Location = new Point(S(388), S(8));
            btnLoop.Anchor = AnchorStyles.Top | AnchorStyles.Right;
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

            var trkMaster = new ModernSlider { Minimum = 0, Maximum = 100, Value = Math.Max(0, Math.Min(100, (int)Math.Round(cfg.Volume * 100))), Width = S(496), Height = S(30), Location = new Point(S(12), S(46)), BackColor = ColCard, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            trkMaster.Scroll += (s, e) =>
            {
                StorageManager.CurrentConfig.Volume = trkMaster.Value / 100.0;
                lblVolTitle.Text = $"VOLUME MASTER: {trkMaster.Value}%";
                AudioEngine.RegenerateBuffers();
                ScheduleLabSave();
            };
            trkMaster.MouseUp += (s, e) => FlushLabSave();
            volBox.Controls.AddRange(new Control[] { lblVolTitle, btnLoop, trkMaster });
            container.Controls.Add(volBox);

            // COLORI TEMA
            var colBox = new CardPanel { Width = S(520), Height = S(108), CardColor = ColCard, BorderColor = ColCardBorder, CornerRadius = 10, Margin = new Padding(0, 0, 0, S(10)) };

            var colGrid = new TableLayoutPanel
            {
                Location = new Point(S(12), S(12)),
                Width = S(496),
                Height = S(36),
                ColumnCount = 2,
                RowCount = 1,
                BackColor = ColCard,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            colGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            colGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            colGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var btnColFight = CreateMiniBtn("Colore LAVORO", SafeHtmlColor(cfg.Theme.Fight, ColBtn), S(242), S(36));
            btnColFight.Dock = DockStyle.Fill;
            btnColFight.Margin = new Padding(0, 0, S(5), 0);
            btnColFight.Click += (s, e) =>
            {
                using (var cd = new ColorDialog { Color = btnColFight.FillColor })
                {
                    if (cd.ShowDialog() == DialogResult.OK)
                    {
                        StorageManager.CurrentConfig.Theme.Fight = ColorTranslator.ToHtml(cd.Color);
                        btnColFight.SetSolidFill(cd.Color);
                        saveDebounceTimer.Stop();
                        _pendingLabSave = false;
                        StorageManager.Save(true);
                        RenderPhases();
                    }
                }
            };

            var btnColRest = CreateMiniBtn("Colore RIPOSO", SafeHtmlColor(cfg.Theme.Rest, ColBtn), S(242), S(36));
            btnColRest.Dock = DockStyle.Fill;
            btnColRest.Margin = new Padding(S(5), 0, 0, 0);
            btnColRest.Click += (s, e) =>
            {
                using (var cd = new ColorDialog { Color = btnColRest.FillColor })
                {
                    if (cd.ShowDialog() == DialogResult.OK)
                    {
                        StorageManager.CurrentConfig.Theme.Rest = ColorTranslator.ToHtml(cd.Color);
                        btnColRest.SetSolidFill(cd.Color);
                        saveDebounceTimer.Stop();
                        _pendingLabSave = false;
                        StorageManager.Save(true);
                        RenderPhases();
                    }
                }
            };

            colGrid.Controls.Add(btnColFight, 0, 0);
            colGrid.Controls.Add(btnColRest, 1, 0);

            var btnResetCol = CreateMiniBtn("Ripristina Colori Default", ColBtn, S(496), S(32));
            btnResetCol.Location = new Point(S(12), S(60));
            btnResetCol.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            btnResetCol.Click += (s, e) =>
            {
                StorageManager.CurrentConfig.Theme = ThemeConfig.CreateDefault();
                btnColFight.SetSolidFill(SafeHtmlColor(StorageManager.CurrentConfig.Theme.Fight, ColBtn));
                btnColRest.SetSolidFill(SafeHtmlColor(StorageManager.CurrentConfig.Theme.Rest, ColBtn));
                saveDebounceTimer.Stop();
                _pendingLabSave = false;
                StorageManager.Save(true);
                RenderPhases();
            };
            colBox.Controls.AddRange(new Control[] { colGrid, btnResetCol });
            container.Controls.Add(colBox);

            // CANALI AUDIO (GONG, TICK, SPRINT)
            container.Controls.Add(CreateSoundChannelPanel("GONG", cfg.Audio.Gong, () => AudioEngine.Gong()));
            container.Controls.Add(CreateSoundChannelPanel("TICK", cfg.Audio.Tick, () => AudioEngine.Tick()));
            container.Controls.Add(CreateSoundChannelPanel("SCATTO", cfg.Audio.Sprint, () => AudioEngine.Sprint()));

            var btnResetAudio = CreateMiniBtn("Ripristina Suoni Default", ColBtn, S(520), S(38), 10);
            btnResetAudio.Margin = new Padding(0, S(4), 0, S(16));
            btnResetAudio.Click += (s, e) =>
            {
                StorageManager.CurrentConfig.Audio = AudioSettings.CreateDefault();
                AudioEngine.RegenerateBuffers();
                saveDebounceTimer.Stop();
                _pendingLabSave = false;
                StorageManager.Save(true);
                RebuildLabTab();
            };
            container.Controls.Add(btnResetAudio);
        }

        private Panel CreateSoundChannelPanel(string title, SoundChannelConfig ch, Action testAction)
        {
            var pnl = new CardPanel { Width = S(520), Height = S(124), CardColor = ColCard, BorderColor = ColCardBorder, CornerRadius = 10, Margin = new Padding(0, 0, 0, S(10)) };
            var lblTitle = new Label { Text = title, Location = new Point(S(12), S(12)), AutoSize = true, BackColor = ColCard, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = ColAccentText, Anchor = AnchorStyles.Top | AnchorStyles.Left };

            var btnTest = CreateMiniBtn("▶ TEST", ColAccent, S(90), S(28));
            btnTest.Location = new Point(S(418), S(8));
            btnTest.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnTest.Click += (s, e) => testAction();

            var cmbWave = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(S(12), S(46)), Width = S(105), BackColor = ColInput, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Anchor = AnchorStyles.Top | AnchorStyles.Left };
            cmbWave.Items.AddRange(new object[] { "square", "sine", "sawtooth", "triangle" });
            cmbWave.SelectedItem = ch.Type;

            var trkFreq = new ModernSlider { Minimum = 100, Maximum = 1500, Value = Math.Max(100, Math.Min(1500, ch.Freq)), Width = S(305), Height = S(28), Location = new Point(S(125), S(43)), BackColor = ColCard, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            var lblFreq = new Label { Text = $"{ch.Freq} Hz", Location = new Point(S(438), S(48)), Width = S(70), TextAlign = ContentAlignment.MiddleRight, BackColor = ColCard, ForeColor = Color.White, Anchor = AnchorStyles.Top | AnchorStyles.Right };

            var lblVol = new Label { Text = $"Vol: {(int)Math.Round(ch.Vol * 100)}%", Location = new Point(S(12), S(86)), Width = S(105), BackColor = ColCard, ForeColor = ColMutedText, Anchor = AnchorStyles.Top | AnchorStyles.Left };
            var trkVol = new ModernSlider { Minimum = 0, Maximum = 100, Value = Math.Max(0, Math.Min(100, (int)Math.Round(ch.Vol * 100))), Width = S(383), Height = S(28), Location = new Point(S(125), S(82)), BackColor = ColCard, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };

            cmbWave.SelectedIndexChanged += (s, e) =>
            {
                ch.Type = cmbWave.SelectedItem.ToString();
                AudioEngine.RegenerateBuffers();
                saveDebounceTimer.Stop();
                _pendingLabSave = false;
                StorageManager.Save(true);
            };
            trkFreq.Scroll += (s, e) =>
            {
                ch.Freq = trkFreq.Value;
                lblFreq.Text = $"{ch.Freq} Hz";
                AudioEngine.RegenerateBuffers();
                ScheduleLabSave();
            };
            trkFreq.MouseUp += (s, e) => FlushLabSave();
            trkVol.Scroll += (s, e) =>
            {
                ch.Vol = trkVol.Value / 100.0;
                lblVol.Text = $"Vol: {trkVol.Value}%";
                AudioEngine.RegenerateBuffers();
                ScheduleLabSave();
            };
            trkVol.MouseUp += (s, e) => FlushLabSave();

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
                Margin = new Padding(0, S(6), 0, S(8))
            };
        }

        private RoundedButton CreateMiniBtn(string text, Color bg, int w, int h, int radius = 8)
        {
            var b = new RoundedButton
            {
                Text = text,
                Width = w,
                Height = h,
                CornerRadius = radius,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                TabStop = false
            };
            b.SetSolidFill(bg);
            return b;
        }

        private RoundedButton CreateMdl2Btn(string glyph, Color bg, int w, int h, float fontSize = 11f)
        {
            var b = new RoundedButton
            {
                Text = glyph,
                Width = w,
                Height = h,
                CornerRadius = 8,
                ForeColor = Color.White,
                Font = new Font("Segoe MDL2 Assets", fontSize, FontStyle.Regular),
                Cursor = Cursors.Hand,
                TabStop = false
            };
            b.SetSolidFill(bg);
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
            public Color CardColor { get; set; } = ColCard;
            public Color BorderColor { get; set; } = ColCardBorder;
            public int CornerRadius { get; set; } = 10;

            public CardPanel()
            {
                DoubleBuffered = true;
                ResizeRedraw = true;
                BackColor = ColBg;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var bgBrush = new SolidBrush(ColBg))
                {
                    g.FillRectangle(bgBrush, ClientRectangle);
                }

                RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
                if (rect.Width <= 1 || rect.Height <= 1) return;

                using (var path = CreateRoundedPath(rect, CornerRadius))
                {
                    using (var cardBrush = new SolidBrush(CardColor))
                    {
                        g.FillPath(cardBrush, path);
                    }
                    using (var pen = new Pen(BorderColor, 1f))
                    {
                        g.DrawPath(pen, path);
                    }
                }
            }
        }

        private sealed class RoundedButton : Button
        {
            public int CornerRadius { get; set; } = 8;
            public Color FillColor { get; set; } = ColBtn;
            public Color HoverColor { get; set; } = ColBtnHover;
            public Color PressedColor { get; set; } = Color.FromArgb(40, 40, 48);

            private bool _hovered;
            private bool _pressed;

            public RoundedButton()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                FlatStyle = FlatStyle.Flat;
                FlatAppearance.BorderSize = 0;
            }

            public void SetSolidFill(Color c)
            {
                FillColor = c;
                HoverColor = Color.FromArgb(c.A, Math.Min(255, c.R + 18), Math.Min(255, c.G + 18), Math.Min(255, c.B + 18));
                PressedColor = Color.FromArgb(c.A, Math.Max(0, c.R - 14), Math.Max(0, c.G - 14), Math.Max(0, c.B - 14));
                Invalidate();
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
                Color outer = (Parent is CardPanel cp) ? cp.CardColor : (Parent?.BackColor ?? ColBg);
                using (var bgBrush = new SolidBrush(outer))
                {
                    g.FillRectangle(bgBrush, ClientRectangle);
                }

                g.SmoothingMode = SmoothingMode.AntiAlias;

                RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
                if (rect.Width <= 1 || rect.Height <= 1) return;

                Color fill = !Enabled
                    ? Color.FromArgb(120, FillColor.R, FillColor.G, FillColor.B)
                    : _pressed ? PressedColor : (_hovered ? HoverColor : FillColor);

                using (var path = CreateRoundedPath(rect, CornerRadius))
                using (var brush = new SolidBrush(fill))
                {
                    g.FillPath(brush, path);
                }

                Color textColor = Enabled ? ForeColor : Color.FromArgb(115, ForeColor.R, ForeColor.G, ForeColor.B);
                TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
                flags |= (TextAlign == ContentAlignment.MiddleLeft) ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter;

                Rectangle textRect = ClientRectangle;
                if (TextAlign == ContentAlignment.MiddleLeft)
                    textRect = new Rectangle(6, 0, Math.Max(1, Width - 12), Height);

                TextRenderer.DrawText(g, Text, Font, textRect, textColor, flags);
            }
        }

        private sealed class ToggleSwitchButton : Control
        {
            private readonly Color _accent;
            private bool _hovered;
            private bool _pressed;

            public bool IsOn { get; }

            public ToggleSwitchButton(string label, bool isOn, Color accent)
            {
                Text = label;
                IsOn = isOn;
                _accent = accent;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                BackColor = ColCard;
                ForeColor = Color.White;
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
                Cursor = Cursors.Hand;
                TabStop = false;
            }

            protected override void OnMouseEnter(EventArgs e) { _hovered = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { _hovered = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
            protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); } base.OnMouseDown(e); }
            protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                Color outer = (Parent is CardPanel cp) ? cp.CardColor : (Parent?.BackColor ?? ColCard);
                using (var outerBrush = new SolidBrush(outer))
                {
                    g.FillRectangle(outerBrush, ClientRectangle);
                }

                g.SmoothingMode = SmoothingMode.AntiAlias;

                RectangleF bgRect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
                if (bgRect.Width <= 2 || bgRect.Height <= 2) return;

                Color bg = IsOn
                    ? (_pressed ? Color.FromArgb(24, 92, 160) : (_hovered ? Color.FromArgb(40, 125, 200) : Color.FromArgb(30, 108, 180)))
                    : (_pressed ? Color.FromArgb(36, 36, 44) : (_hovered ? Color.FromArgb(56, 56, 66) : Color.FromArgb(44, 44, 52)));

                using (var bgPath = CreateRoundedPath(bgRect, 8))
                using (var bgBrush = new SolidBrush(bg))
                {
                    g.FillPath(bgBrush, bgPath);
                }

                int swW = Math.Min(36, Math.Max(28, Height));
                int swH = Math.Min(18, Math.Max(14, Height - 12));
                float swX = Width - swW - 10f;
                float swY = (Height - swH) / 2f;

                RectangleF pillRect = new RectangleF(swX, swY, swW, swH);
                Color pillColor = IsOn ? _accent : Color.FromArgb(72, 72, 84);
                using (var pillPath = CreateRoundedPath(pillRect, swH / 2f))
                using (var pillBrush = new SolidBrush(pillColor))
                {
                    g.FillPath(pillBrush, pillPath);
                }

                float knobD = swH - 4f;
                float knobX = IsOn ? (swX + swW - knobD - 2f) : (swX + 2f);
                float knobY = swY + 2f;
                using (var knobBrush = new SolidBrush(Color.White))
                {
                    g.FillEllipse(knobBrush, knobX, knobY, knobD, knobD);
                }

                Rectangle textRect = new Rectangle(10, 0, Math.Max(10, (int)swX - 16), Height);
                TextRenderer.DrawText(g, Text, Font, textRect, ForeColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            }
        }

        private sealed class ModernSlider : Control
        {
            private int _minimum = 0;
            private int _maximum = 100;
            private int _value = 50;
            private bool _dragging = false;
            private bool _hovered = false;

            public event EventHandler Scroll;

            public int Minimum
            {
                get => _minimum;
                set { _minimum = value; if (_value < _minimum) _value = _minimum; Invalidate(); }
            }

            public int Maximum
            {
                get => _maximum;
                set { _maximum = value; if (_value > _maximum) _value = _maximum; Invalidate(); }
            }

            public int Value
            {
                get => _value;
                set
                {
                    int clamped = Math.Max(_minimum, Math.Min(_maximum, value));
                    if (_value != clamped)
                    {
                        _value = clamped;
                        Invalidate();
                    }
                }
            }

            public ModernSlider()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                BackColor = ColCard;
                Cursor = Cursors.Hand;
                TabStop = false;
            }

            protected override void OnMouseEnter(EventArgs e) { _hovered = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { _hovered = false; Invalidate(); base.OnMouseLeave(e); }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                {
                    if (CanFocus) Focus();
                    _dragging = true;
                    UpdateFromX(e.X);
                }
                base.OnMouseDown(e);
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                if (_dragging)
                {
                    UpdateFromX(e.X);
                }
                base.OnMouseMove(e);
            }

            protected override void OnMouseUp(MouseEventArgs e)
            {
                _dragging = false;
                Invalidate();
                base.OnMouseUp(e);
            }

            protected override void OnMouseWheel(MouseEventArgs e)
            {
                int step = Math.Max(1, (_maximum - _minimum) / 50);
                int next = Value + (e.Delta > 0 ? step : -step);
                next = Math.Max(_minimum, Math.Min(_maximum, next));
                if (next != _value)
                {
                    _value = next;
                    Invalidate();
                    Scroll?.Invoke(this, EventArgs.Empty);
                }
                if (e is HandledMouseEventArgs hme) hme.Handled = true;
                base.OnMouseWheel(e);
            }

            private void UpdateFromX(int x)
            {
                int pad = 9;
                int usable = Math.Max(1, Width - pad * 2);
                double ratio = (double)(x - pad) / usable;
                ratio = Math.Max(0.0, Math.Min(1.0, ratio));
                int next = _minimum + (int)Math.Round(ratio * (_maximum - _minimum));
                if (next != _value)
                {
                    _value = next;
                    Invalidate();
                    Scroll?.Invoke(this, EventArgs.Empty);
                }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                using (var bgBrush = new SolidBrush(BackColor))
                {
                    g.FillRectangle(bgBrush, ClientRectangle);
                }

                g.SmoothingMode = SmoothingMode.AntiAlias;

                int pad = 9;
                int usable = Math.Max(1, Width - pad * 2);
                float trackH = 6f;
                float trackY = (Height - trackH) / 2f;

                RectangleF trackRect = new RectangleF(pad, trackY, usable, trackH);
                using (var trackPath = CreateRoundedPath(trackRect, trackH / 2f))
                using (var trackBrush = new SolidBrush(Color.FromArgb(62, 62, 74)))
                {
                    g.FillPath(trackBrush, trackPath);
                }

                int range = Math.Max(1, _maximum - _minimum);
                float ratio = (float)(_value - _minimum) / range;
                float thumbX = pad + usable * ratio;

                if (thumbX > pad + 1)
                {
                    RectangleF fillRect = new RectangleF(pad, trackY, Math.Max(trackH, thumbX - pad), trackH);
                    using (var fillPath = CreateRoundedPath(fillRect, trackH / 2f))
                    using (var fillBrush = new SolidBrush(ColAccent))
                    {
                        g.FillPath(fillBrush, fillPath);
                    }
                }

                float thumbR = (_dragging || _hovered) ? 8f : 7f;
                RectangleF thumbRect = new RectangleF(thumbX - thumbR, Height / 2f - thumbR, thumbR * 2f, thumbR * 2f);
                using (var thumbBrush = new SolidBrush(Color.White))
                using (var thumbPen = new Pen(ColAccent, 2f))
                {
                    g.FillEllipse(thumbBrush, thumbRect);
                    g.DrawEllipse(thumbPen, thumbRect);
                }
            }
        }

        private sealed class MouseWheelFilter : IMessageFilter
        {
            private const int WM_LBUTTONDOWN = 0x0201;
            private const int WM_MOUSEWHEEL = 0x020A;

            [DllImport("user32.dll", EntryPoint = "SendMessageW")]
            private static extern IntPtr SendWheelMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

            private readonly SettingsForm _owner;
            private bool _forwarding;

            public MouseWheelFilter(SettingsForm owner)
            {
                _owner = owner;
            }

            public bool PreFilterMessage(ref Message m)
            {
                if (_owner == null || _owner.IsDisposed || !_owner.Visible)
                    return false;

                if (m.Msg == WM_LBUTTONDOWN)
                {
                    Control clicked = Control.FromChildHandle(m.HWnd);
                    if (clicked != null && clicked.FindForm() == _owner)
                    {
                        if (FindInputControl(clicked) == null && _owner.ActiveControl != null)
                        {
                            _owner.ActiveControl = null;
                        }
                    }
                    return false;
                }

                if (m.Msg != WM_MOUSEWHEEL || _forwarding)
                    return false;

                Control msgTarget = Control.FromChildHandle(m.HWnd);
                if (msgTarget == null || msgTarget.FindForm() != _owner)
                    return false;

                int lp = unchecked((int)(long)m.LParam);
                Point screenPt = new Point((short)(lp & 0xFFFF), (short)((lp >> 16) & 0xFFFF));

                Control underCursor = FindControlAtScreenPoint(_owner, screenPt);
                Control wheelUnderCursor = FindWheelControl(underCursor);

                if (wheelUnderCursor != null && wheelUnderCursor.ContainsFocus)
                {
                    if (FindWheelControl(msgTarget) == wheelUnderCursor)
                        return false;

                    _forwarding = true;
                    try
                    {
                        SendWheelMessage(wheelUnderCursor.Handle, WM_MOUSEWHEEL, m.WParam, m.LParam);
                    }
                    finally
                    {
                        _forwarding = false;
                    }
                    return true;
                }

                Control wheelTarget = FindWheelControl(msgTarget);
                bool singleLineEditTarget = (msgTarget is TextBoxBase tb && !tb.Multiline);
                if (wheelTarget == null && !singleLineEditTarget)
                    return false;

                BufferedFlowLayoutPanel activeContainer =
                    (_owner.setupContainer != null && _owner.setupContainer.Visible) ? _owner.setupContainer :
                    (_owner.labContainer != null && _owner.labContainer.Visible) ? _owner.labContainer : null;

                if (activeContainer != null && activeContainer.IsHandleCreated)
                {
                    Point containerClientPt = activeContainer.PointToClient(screenPt);
                    if (activeContainer.ClientRectangle.Contains(containerClientPt))
                    {
                        _forwarding = true;
                        try
                        {
                            SendWheelMessage(activeContainer.Handle, WM_MOUSEWHEEL, m.WParam, m.LParam);
                        }
                        finally
                        {
                            _forwarding = false;
                        }
                    }
                }

                return true;
            }

            private static Control FindControlAtScreenPoint(Control root, Point screenPt)
            {
                if (root == null || !root.Visible) return null;
                Point clientPt = root.PointToClient(screenPt);
                if (!root.ClientRectangle.Contains(clientPt)) return null;

                Control child = root.GetChildAtPoint(clientPt, GetChildAtPointSkip.Invisible | GetChildAtPointSkip.Disabled);
                if (child != null)
                {
                    Control deeper = FindControlAtScreenPoint(child, screenPt);
                    return deeper ?? child;
                }
                return root;
            }

            private static Control FindWheelControl(Control c)
            {
                while (c != null)
                {
                    if (c is NumericUpDown || c is ComboBox || c is ModernSlider)
                        return c;
                    if (c is Form)
                        break;
                    c = c.Parent;
                }
                return null;
            }

            private static Control FindInputControl(Control c)
            {
                while (c != null)
                {
                    if (c is NumericUpDown || c is ComboBox || c is ModernSlider || c is TextBoxBase)
                        return c;
                    if (c is Form)
                        break;
                    c = c.Parent;
                }
                return null;
            }
        }

        private static GraphicsPath CreateRoundedPath(RectangleF bounds, float radius)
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
