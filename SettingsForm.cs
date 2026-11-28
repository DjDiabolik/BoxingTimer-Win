using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace BoxingTimer
{
    public class SettingsForm : Form
    {
        private readonly bool _isLocked;
        private TabControl tabs;
        private FlowLayoutPanel pnlPresets;
        private FlowLayoutPanel pnlPhases;
        private Label lblWorkTime;
        private Label lblCircuitTime;
        private TextBox txtNewPreset;
        private Timer loopTestTimer;
        private int loopCycle = 0;

        public SettingsForm(bool isLocked)
        {
            _isLocked = isLocked;
            Text = "Impostazioni - BOXING TIMER v7.0.1rev6";
            Size = new Size(580, 740);
            MinimumSize = new Size(520, 600);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(24, 24, 24);
            ForeColor = Color.White;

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
            FormClosing += (s, e) => loopTestTimer.Stop();
        }

        private void BuildUI()
        {
            var mainLayout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Padding = new Padding(10) };
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 55));

            tabs = new TabControl { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10f, FontStyle.Bold) };

            var tabSetup = new TabPage("ALLENAMENTO & PRESET") { BackColor = Color.FromArgb(24, 24, 24), ForeColor = Color.White, AutoScroll = true };
            var tabLab = new TabPage("🧪 LABORATORIO (Suoni & Colori)") { BackColor = Color.FromArgb(24, 24, 24), ForeColor = Color.White, AutoScroll = true };

            BuildSetupTab(tabSetup);
            BuildLabTab(tabLab);

            tabs.TabPages.Add(tabSetup);
            tabs.TabPages.Add(tabLab);

            var btnClose = new Button
            {
                Text = "CHIUDI E APPLICA",
                Dock = DockStyle.Fill,
                FlatStyle = FlatStyle.Flat,
                BackColor = ColorTranslator.FromHtml("#2196f3"),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnClose.FlatAppearance.BorderSize = 0;
            btnClose.Click += (s, e) => Close();

            mainLayout.Controls.Add(tabs, 0, 0);
            mainLayout.Controls.Add(btnClose, 0, 1);
            Controls.Add(mainLayout);
        }

        private void BuildSetupTab(TabPage page)
        {
            var container = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(8)
            };

            if (_isLocked)
            {
                var lblLock = new Label
                {
                    Text = "⚠ Timer in corso. Ferma e resetta il timer per modificare preset o struttura.",
                    AutoSize = false,
                    Width = 500,
                    Height = 55,
                    BackColor = Color.FromArgb(60, 50, 15),
                    ForeColor = Color.Gold,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    Margin = new Padding(0, 0, 0, 12)
                };
                container.Controls.Add(lblLock);
                page.Controls.Add(container);
                return;
            }

            // SEZIONE PRESET
            container.Controls.Add(CreateSectionHeader("PRESET ALLENAMENTO"));

            pnlPresets = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                Width = 500
            };
            container.Controls.Add(pnlPresets);

            var newPresetRow = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, Width = 500, Height = 38, Margin = new Padding(0, 6, 0, 6) };
            txtNewPreset = new TextBox { Width = 380, Font = new Font("Segoe UI", 10.5f), BackColor = Color.FromArgb(40, 40, 40), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            var btnSavePreset = CreateMiniBtn("SALVA", Color.FromArgb(68, 68, 68), 100, 30);
            btnSavePreset.Click += (s, e) => SaveCurrentAsPreset();
            newPresetRow.Controls.Add(txtNewPreset);
            newPresetRow.Controls.Add(btnSavePreset);
            container.Controls.Add(newPresetRow);

            var backupRow = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, Width = 500, Height = 38, Margin = new Padding(0, 0, 0, 14) };
            var btnBackup = CreateMiniBtn("⬇ BACKUP COMPLETO", Color.FromArgb(68, 68, 68), 240, 32);
            btnBackup.Click += (s, e) => ExportFullBackup();
            var btnImport = CreateMiniBtn("⬆ IMPORTA JSON", Color.FromArgb(68, 68, 68), 240, 32);
            btnImport.Click += (s, e) => ImportJsonData();
            backupRow.Controls.Add(btnBackup);
            backupRow.Controls.Add(btnImport);
            container.Controls.Add(backupRow);

            // SEZIONE STRUTTURA
            container.Controls.Add(CreateSectionHeader("STRUTTURA CIRCUITO"));

            var statsPanel = new Panel { Width = 500, Height = 48, BackColor = Color.FromArgb(34, 34, 34), Padding = new Padding(8), Margin = new Padding(0, 0, 0, 10) };
            lblWorkTime = new Label { Text = "TEMPO LAVORO: 00:00", Dock = DockStyle.Left, Width = 230, TextAlign = ContentAlignment.MiddleLeft, ForeColor = ColorTranslator.FromHtml("#2196f3") };
            lblCircuitTime = new Label { Text = "TEMPO CIRCUITO: 00:00", Dock = DockStyle.Right, Width = 230, TextAlign = ContentAlignment.MiddleRight, ForeColor = ColorTranslator.FromHtml("#2196f3") };
            statsPanel.Controls.Add(lblWorkTime);
            statsPanel.Controls.Add(lblCircuitTime);
            container.Controls.Add(statsPanel);

            pnlPhases = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                Width = 500
            };
            container.Controls.Add(pnlPhases);

            var btnAddPhase = CreateMiniBtn("+ AGGIUNGI FASE", Color.FromArgb(68, 68, 68), 500, 40);
            btnAddPhase.Margin = new Padding(0, 8, 0, 20);
            btnAddPhase.Click += (s, e) =>
            {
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
                RenderPresets();
            };
            container.Controls.Add(btnAddPhase);

            page.Controls.Add(container);
            RenderPresets();
            RenderPhases();
        }

        private void RenderPresets()
        {
            pnlPresets.Controls.Clear();
            var sorted = StorageManager.Presets.Keys.OrderBy(k => k, StringComparer.CurrentCultureIgnoreCase).ToList();

            foreach (var name in sorted)
            {
                bool isActive = StorageManager.LastLoadedPreset == name;
                bool isDirty = isActive && StorageManager.PresetDirty;

                var row = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, Width = 500, Height = 36, Margin = new Padding(0, 2, 0, 2) };

                string display = name + (isDirty ? " *" : "");
                var btnLoad = CreateMiniBtn(display, isActive ? Color.FromArgb(33, 90, 140) : Color.FromArgb(50, 50, 50), isDirty ? 310 : 352, 32);
                btnLoad.TextAlign = ContentAlignment.MiddleLeft;
                btnLoad.Click += (s, e) => LoadPreset(name);
                row.Controls.Add(btnLoad);

                if (isDirty)
                {
                    var btnOverwrite = CreateMiniBtn("💾", ColorTranslator.FromHtml("#2196f3"), 38, 32);
                    btnOverwrite.Click += (s, e) =>
                    {
                        StorageManager.Presets[name] = StorageManager.Clone(StorageManager.CurrentConfig);
                        StorageManager.PresetDirty = false;
                        StorageManager.Save(true);
                        RenderPresets();
                    };
                    row.Controls.Add(btnOverwrite);
                }

                var btnExp = CreateMiniBtn("📤", Color.FromArgb(68, 68, 68), 38, 32);
                btnExp.Click += (s, e) => ExportSinglePreset(name);

                var btnRen = CreateMiniBtn("✎", Color.FromArgb(68, 68, 68), 38, 32);
                btnRen.Click += (s, e) => RenamePreset(name);

                var btnDel = CreateMiniBtn("✕", Color.FromArgb(183, 28, 28), 38, 32);
                btnDel.Click += (s, e) => DeletePreset(name);

                row.Controls.Add(btnExp);
                row.Controls.Add(btnRen);
                row.Controls.Add(btnDel);

                pnlPresets.Controls.Add(row);
            }
        }

        private void RenderPhases()
        {
            pnlPhases.Controls.Clear();
            var phases = StorageManager.CurrentConfig.Phases;

            for (int i = 0; i < phases.Count; i++)
            {
                int idx = i;
                var p = phases[idx];
                bool isFight = p.Type == "fight";

                var card = new Panel
                {
                    Width = 500,
                    Height = isFight ? (p.Random != null && p.Random.Active ? 148 : 112) : 112,
                    BackColor = Color.FromArgb(34, 34, 34),
                    Margin = new Padding(0, 0, 0, 8),
                    Padding = new Padding(6)
                };

                // Riga 1: Ordine, Etichetta, Tipo, Clona, Elimina
                var btnUp = CreateMiniBtn("▲", Color.FromArgb(68, 68, 68), 28, 28);
                btnUp.Location = new Point(6, 6);
                btnUp.Enabled = idx > 0;
                btnUp.Click += (s, e) => MovePhase(idx, -1);

                var btnDown = CreateMiniBtn("▼", Color.FromArgb(68, 68, 68), 28, 28);
                btnDown.Location = new Point(36, 6);
                btnDown.Enabled = idx < phases.Count - 1;
                btnDown.Click += (s, e) => MovePhase(idx, 1);

                var txtLabel = new TextBox
                {
                    Text = p.Label ?? "",
                    Location = new Point(70, 8),
                    Width = 265,
                    BackColor = Color.FromArgb(18, 18, 18),
                    ForeColor = Color.White,
                    BorderStyle = BorderStyle.FixedSingle
                };
                txtLabel.TextChanged += (s, e) =>
                {
                    p.Label = txtLabel.Text;
                    StorageManager.Save();
                    RenderPresets();
                };

                var btnType = CreateMiniBtn(isFight ? "LAVORO" : "RIPOSO",
                    ColorTranslator.FromHtml(isFight ? StorageManager.CurrentConfig.Theme.Fight : StorageManager.CurrentConfig.Theme.Rest), 76, 28);
                btnType.Location = new Point(341, 6);
                btnType.Click += (s, e) =>
                {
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
                    RenderPresets();
                };

                var btnClone = CreateMiniBtn("📄", Color.FromArgb(68, 68, 68), 32, 28);
                btnClone.Location = new Point(422, 6);
                btnClone.Click += (s, e) =>
                {
                    phases.Insert(idx + 1, StorageManager.Clone(p));
                    StorageManager.Save();
                    RenderPhases();
                    RenderPresets();
                };

                var btnDel = CreateMiniBtn("✕", Color.FromArgb(68, 68, 68), 32, 28);
                btnDel.Location = new Point(458, 6);
                btnDel.Enabled = phases.Count > 1;
                btnDel.Click += (s, e) =>
                {
                    if (phases.Count > 1)
                    {
                        phases.RemoveAt(idx);
                        StorageManager.Save();
                        RenderPhases();
                        RenderPresets();
                    }
                };

                // Riga 2: Durata
                var lblDur = new Label { Text = "Durata fase:", Location = new Point(8, 44), AutoSize = true, ForeColor = Color.LightGray };
                var numMin = new NumericUpDown { Minimum = 0, Maximum = 99, Value = Math.Min(99, p.Dur / 60), Width = 55, Location = new Point(310, 41), BackColor = Color.FromArgb(18, 18, 18), ForeColor = Color.White };
                var lblM = new Label { Text = "m :", Location = new Point(370, 44), AutoSize = true };
                var numSec = new NumericUpDown { Minimum = 0, Maximum = 59, Value = p.Dur % 60, Width = 55, Location = new Point(398, 41), BackColor = Color.FromArgb(18, 18, 18), ForeColor = Color.White };
                var lblS = new Label { Text = "s", Location = new Point(458, 44), AutoSize = true };

                EventHandler durChanged = (s, e) =>
                {
                    int tot = (int)numMin.Value * 60 + (int)numSec.Value;
                    if (tot < 1) { tot = 1; numSec.Value = 1; }
                    p.Dur = tot;
                    StorageManager.Save();
                    CalculateTotals();
                    RenderPresets();
                };
                numMin.ValueChanged += durChanged;
                numSec.ValueChanged += durChanged;

                card.Controls.AddRange(new Control[] { btnUp, btnDown, txtLabel, btnType, btnClone, btnDel, lblDur, numMin, lblM, numSec, lblS });

                // Riga 3: Opzioni specifiche Fight / Rest
                if (isFight)
                {
                    bool tickOn = p.TickEnd != null && p.TickEnd.Active;
                    var btnTick = CreateMiniBtn($"⏱ TICK 3-2-1 {(tickOn ? "ON" : "OFF")}", tickOn ? ColorTranslator.FromHtml("#2196f3") : Color.FromArgb(51, 51, 51), 236, 28);
                    btnTick.Location = new Point(6, 74);
                    btnTick.Click += (s, e) =>
                    {
                        if (p.TickEnd == null) p.TickEnd = new ToggleConfig();
                        p.TickEnd.Active = !p.TickEnd.Active;
                        StorageManager.Save();
                        RenderPhases();
                        RenderPresets();
                    };

                    bool randOn = p.Random != null && p.Random.Active;
                    var btnRand = CreateMiniBtn($"⚡ SCATTI {(randOn ? "ON" : "OFF")}", randOn ? ColorTranslator.FromHtml("#2196f3") : Color.FromArgb(51, 51, 51), 236, 28);
                    btnRand.Location = new Point(252, 74);
                    btnRand.Click += (s, e) =>
                    {
                        if (p.Random == null) p.Random = new RandomConfig { Min = 5, Max = 10 };
                        p.Random.Active = !p.Random.Active;
                        StorageManager.Save();
                        RenderPhases();
                        RenderPresets();
                    };

                    card.Controls.Add(btnTick);
                    card.Controls.Add(btnRand);

                    if (randOn)
                    {
                        var lblInt = new Label { Text = "Intervallo scatti (sec):", Location = new Point(8, 112), AutoSize = true, ForeColor = Color.LightGray };
                        var numRMin = new NumericUpDown { Minimum = 1, Maximum = 999, Value = Math.Max(1, p.Random.Min), Width = 60, Location = new Point(310, 109), BackColor = Color.FromArgb(18, 18, 18), ForeColor = Color.White };
                        var lblDash = new Label { Text = "-", Location = new Point(376, 112), AutoSize = true };
                        var numRMax = new NumericUpDown { Minimum = 1, Maximum = 999, Value = Math.Max(1, p.Random.Max), Width = 60, Location = new Point(392, 109), BackColor = Color.FromArgb(18, 18, 18), ForeColor = Color.White };

                        numRMin.ValueChanged += (s, e) =>
                        {
                            if (numRMin.Value > numRMax.Value) numRMax.Value = numRMin.Value;
                            p.Random.Min = (int)numRMin.Value;
                            StorageManager.Save();
                            RenderPresets();
                        };
                        numRMax.ValueChanged += (s, e) =>
                        {
                            if (numRMax.Value < numRMin.Value) numRMin.Value = numRMax.Value;
                            p.Random.Max = (int)numRMax.Value;
                            StorageManager.Save();
                            RenderPresets();
                        };

                        card.Controls.AddRange(new Control[] { lblInt, numRMin, lblDash, numRMax });
                    }
                }
                else
                {
                    bool warnOn = p.Warning != null && p.Warning.Active;
                    var btnWarn = CreateMiniBtn($"🔔 FUORI SECONDI {(warnOn ? "ON" : "OFF")}", warnOn ? ColorTranslator.FromHtml("#2196f3") : Color.FromArgb(51, 51, 51), 482, 28);
                    btnWarn.Location = new Point(6, 74);
                    btnWarn.Click += (s, e) =>
                    {
                        if (p.Warning == null) p.Warning = new ToggleConfig();
                        p.Warning.Active = !p.Warning.Active;
                        StorageManager.Save();
                        RenderPhases();
                        RenderPresets();
                    };
                    card.Controls.Add(btnWarn);
                }

                pnlPhases.Controls.Add(card);
            }

            CalculateTotals();
        }

        private void MovePhase(int idx, int dir)
        {
            var list = StorageManager.CurrentConfig.Phases;
            int target = idx + dir;
            if (target < 0 || target >= list.Count) return;
            var temp = list[idx];
            list[idx] = list[target];
            list[target] = temp;
            StorageManager.Save();
            RenderPhases();
            RenderPresets();
        }

        private void CalculateTotals()
        {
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

        private void BuildLabTab(TabPage page)
        {
            var cfg = StorageManager.CurrentConfig;
            var container = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(8) };

            // MASTER VOLUME
            var volBox = new Panel { Width = 500, Height = 85, BackColor = Color.FromArgb(34, 34, 34), Padding = new Padding(10), Margin = new Padding(0, 0, 0, 10) };
            var lblVolTitle = new Label { Text = $"VOLUME MASTER: {(int)Math.Round(cfg.Volume * 100)}%", Location = new Point(10, 10), AutoSize = true, ForeColor = ColorTranslator.FromHtml("#2196f3") };
            var btnLoop = CreateMiniBtn("▶ LOOP TEST", ColorTranslator.FromHtml("#2196f3"), 120, 28);
            btnLoop.Location = new Point(365, 6);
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

            var trkMaster = new TrackBar { Minimum = 0, Maximum = 100, Value = (int)Math.Round(cfg.Volume * 100), Width = 475, Location = new Point(10, 38), TickStyle = TickStyle.None };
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
            var colBox = new Panel { Width = 500, Height = 125, BackColor = Color.FromArgb(34, 34, 34), Padding = new Padding(10), Margin = new Padding(0, 0, 0, 10) };
            var btnColFight = CreateMiniBtn("Colore LAVORO", ColorTranslator.FromHtml(cfg.Theme.Fight), 230, 35);
            btnColFight.Location = new Point(10, 10);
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

            var btnColRest = CreateMiniBtn("Colore RIPOSO", ColorTranslator.FromHtml(cfg.Theme.Rest), 230, 35);
            btnColRest.Location = new Point(255, 10);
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

            var btnResetCol = CreateMiniBtn("↺ Ripristina Colori Default", Color.FromArgb(68, 68, 68), 475, 32);
            btnResetCol.Location = new Point(10, 65);
            btnResetCol.Click += (s, e) =>
            {
                cfg.Theme = ThemeConfig.CreateDefault();
                btnColFight.BackColor = ColorTranslator.FromHtml(cfg.Theme.Fight);
                btnColRest.BackColor = ColorTranslator.FromHtml(cfg.Theme.Rest);
                StorageManager.Save(true);
                RenderPhases();
            };
            colBox.Controls.AddRange(new Control[] { btnColFight, btnColRest, btnResetCol });
            container.Controls.Add(colBox);

            // CANALI AUDIO (GONG, TICK, SPRINT)
            container.Controls.Add(CreateSoundChannelPanel("GONG", cfg.Audio.Gong, () => AudioEngine.Gong()));
            container.Controls.Add(CreateSoundChannelPanel("TICK", cfg.Audio.Tick, () => AudioEngine.Tick()));
            container.Controls.Add(CreateSoundChannelPanel("SCATTO", cfg.Audio.Sprint, () => AudioEngine.Sprint()));

            var btnResetAudio = CreateMiniBtn("↺ Ripristina Suoni Default", Color.FromArgb(68, 68, 68), 500, 36);
            btnResetAudio.Margin = new Padding(0, 4, 0, 20);
            btnResetAudio.Click += (s, e) =>
            {
                cfg.Audio = AudioSettings.CreateDefault();
                AudioEngine.RegenerateBuffers();
                StorageManager.Save(true);
                page.Controls.Clear();
                BuildLabTab(page);
            };
            container.Controls.Add(btnResetAudio);

            page.Controls.Add(container);
        }

        private Panel CreateSoundChannelPanel(string title, SoundChannelConfig ch, Action testAction)
        {
            var pnl = new Panel { Width = 500, Height = 115, BackColor = Color.FromArgb(34, 34, 34), Padding = new Padding(10), Margin = new Padding(0, 0, 0, 8) };
            var lblTitle = new Label { Text = title, Location = new Point(10, 10), AutoSize = true, ForeColor = ColorTranslator.FromHtml("#2196f3") };

            var btnTest = CreateMiniBtn("▶ TEST", ColorTranslator.FromHtml("#2196f3"), 85, 26);
            btnTest.Location = new Point(400, 6);
            btnTest.Click += (s, e) => testAction();

            var cmbWave = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(10, 40), Width = 100, BackColor = Color.FromArgb(18, 18, 18), ForeColor = Color.White };
            cmbWave.Items.AddRange(new object[] { "square", "sine", "sawtooth", "triangle" });
            cmbWave.SelectedItem = ch.Type;

            var trkFreq = new TrackBar { Minimum = 100, Maximum = 1500, Value = Math.Max(100, Math.Min(1500, ch.Freq)), Width = 300, Location = new Point(120, 38), TickStyle = TickStyle.None };
            var lblFreq = new Label { Text = $"{ch.Freq} Hz", Location = new Point(425, 42), AutoSize = true };

            var lblVol = new Label { Text = $"Vol: {(int)Math.Round(ch.Vol * 100)}%", Location = new Point(10, 80), AutoSize = true };
            var trkVol = new TrackBar { Minimum = 0, Maximum = 100, Value = (int)Math.Round(ch.Vol * 100), Width = 370, Location = new Point(110, 74), TickStyle = TickStyle.None };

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
                ForeColor = ColorTranslator.FromHtml("#2196f3"),
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Margin = new Padding(0, 4, 0, 8)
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
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        private string PromptBox(string prompt, string defaultVal)
        {
            using (var f = new Form { Width = 360, Height = 150, Text = "Rinomina", StartPosition = FormStartPosition.CenterParent, BackColor = Color.FromArgb(30, 30, 30), ForeColor = Color.White })
            {
                var lbl = new Label { Left = 15, Top = 15, Text = prompt, AutoSize = true };
                var txt = new TextBox { Left = 15, Top = 40, Width = 310, Text = defaultVal, BackColor = Color.FromArgb(18, 18, 18), ForeColor = Color.White };
                var ok = new Button { Text = "OK", Left = 245, Top = 75, Width = 80, DialogResult = DialogResult.OK, FlatStyle = FlatStyle.Flat, BackColor = ColorTranslator.FromHtml("#2196f3") };
                f.Controls.AddRange(new Control[] { lbl, txt, ok });
                f.AcceptButton = ok;
                return f.ShowDialog() == DialogResult.OK ? txt.Text : null;
            }
        }
    }
}
