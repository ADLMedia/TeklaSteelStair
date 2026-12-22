using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using StairProInstaller.Deployment;
using StairProInstaller.Discovery;

namespace StairProInstaller.UI
{
    public class InstallerForm : Form
    {
        private readonly DataGridView _grid = new DataGridView();
        private readonly TextBox _log = new TextBox();
        private readonly ProgressBar _progress = new ProgressBar();
        private readonly Button _btnInstall = new Button();
        private readonly Button _btnUninstall = new Button();
        private readonly Button _btnRefresh = new Button();
        private readonly Button _btnBrowse = new Button();
        private readonly Button _btnAll = new Button();
        private readonly Button _btnNone = new Button();
        private readonly ComboBox _cmbLang = new ComboBox();
        private readonly Label _lblHeader = new Label();
        private readonly Label _lblSub = new Label();
        private List<TeklaInstallation> _installs = new List<TeklaInstallation>();
        private bool _isTr;

        public InstallerForm()
        {
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = true;
            ClientSize = new Size(880, 560);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.2f);

            // Baslik bandi (V2 SteelStairPro icin ayirt edici koyu petrol mavisi + kirmizi cizgi)
            var pnlTop = new Panel { BackColor = Color.FromArgb(20, 62, 82), Dock = DockStyle.Top, Height = 70 };
            var pnlAccent = new Panel { BackColor = Color.FromArgb(204, 51, 51), Dock = DockStyle.Bottom, Height = 3 };
            pnlTop.Controls.Add(pnlAccent);

            _lblHeader.ForeColor = Color.White;
            _lblHeader.Font = new Font("Segoe UI", 13.5f, FontStyle.Bold);
            _lblHeader.Location = new Point(16, 10);
            _lblHeader.Size = new Size(710, 26);
            pnlTop.Controls.Add(_lblHeader);

            _lblSub.ForeColor = Color.FromArgb(205, 228, 238);
            _lblSub.Font = new Font("Segoe UI", 8.8f);
            _lblSub.Location = new Point(18, 40);
            _lblSub.Size = new Size(710, 18);
            pnlTop.Controls.Add(_lblSub);

            _cmbLang.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbLang.Items.AddRange(new object[] { "English", "Türkçe" });
            _cmbLang.SelectedIndex = 0;
            _cmbLang.Location = new Point(750, 22);
            _cmbLang.Size = new Size(112, 24);
            _cmbLang.SelectedIndexChanged += delegate { _isTr = (_cmbLang.SelectedIndex == 1); ApplyLang(); RefreshGridRows(); };
            pnlTop.Controls.Add(_cmbLang);
            Controls.Add(pnlTop);

            // Tekla surum tablosu
            _grid.Location = new Point(14, 82);
            _grid.Size = new Size(852, 244);
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AllowUserToResizeRows = false;
            _grid.RowHeadersVisible = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.BackgroundColor = Color.White;
            _grid.BorderStyle = BorderStyle.FixedSingle;

            _grid.Columns.Add(new DataGridViewCheckBoxColumn { Name = "Sel", Width = 42 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Ver", Width = 74, ReadOnly = true });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Mode", Width = 148, ReadOnly = true });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Status", Width = 96, ReadOnly = true });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Date", Width = 114, ReadOnly = true });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Target", Width = 358, ReadOnly = true });
            Controls.Add(_grid);

            // Butonlar
            _btnAll.Location = new Point(14, 336); _btnAll.Size = new Size(86, 30);
            _btnAll.Click += delegate { SetAllChecked(true); };
            Controls.Add(_btnAll);

            _btnNone.Location = new Point(106, 336); _btnNone.Size = new Size(86, 30);
            _btnNone.Click += delegate { SetAllChecked(false); };
            Controls.Add(_btnNone);

            _btnRefresh.Location = new Point(198, 336); _btnRefresh.Size = new Size(82, 30);
            _btnRefresh.Click += delegate { ScanAndLoad(); };
            Controls.Add(_btnRefresh);

            _btnBrowse.Location = new Point(286, 336); _btnBrowse.Size = new Size(164, 30);
            _btnBrowse.Click += OnBrowseCustomClick;
            Controls.Add(_btnBrowse);

            _btnUninstall.Location = new Point(544, 336); _btnUninstall.Size = new Size(150, 32);
            _btnUninstall.Click += OnUninstallClick;
            Controls.Add(_btnUninstall);

            _btnInstall.Location = new Point(702, 336); _btnInstall.Size = new Size(164, 32);
            _btnInstall.BackColor = Color.FromArgb(20, 62, 82);
            _btnInstall.ForeColor = Color.White;
            _btnInstall.FlatStyle = FlatStyle.Flat;
            _btnInstall.Font = new Font("Segoe UI", 9.2f, FontStyle.Bold);
            _btnInstall.Click += OnInstallClick;
            Controls.Add(_btnInstall);

            _progress.Location = new Point(14, 376);
            _progress.Size = new Size(852, 12);
            _progress.Style = ProgressBarStyle.Continuous;
            Controls.Add(_progress);

            // Log kutusu
            _log.Location = new Point(14, 396);
            _log.Size = new Size(852, 150);
            _log.Multiline = true;
            _log.ReadOnly = true;
            _log.ScrollBars = ScrollBars.Vertical;
            _log.Font = new Font("Consolas", 8.7f);
            _log.BackColor = Color.FromArgb(248, 250, 252);
            Controls.Add(_log);

            ApplyLang();
            ScanAndLoad();
        }

        private void ApplyLang()
        {
            Text = _isTr ? "SteelStairPro V2 (Korkuluklu) — Tekla Structures Evrensel Kurulum (v19 – 2026+)" : "SteelStairPro V2 (with Railing) — Universal Tekla Installer (v19 – 2026+)";
            _lblHeader.Text = _isTr ? "Çelik Merdiven Pro V2 (Korkuluklu — SteelStairPro) Kurulum" : "Steel Stair Pro V2 (with Railing — SteelStairPro) Installer";
            _lblSub.Text = _isTr
                ? "Mevcut SteelStair (V1) makrosundan bağımsız kurulur. Tekla 19.0–2026+ ve tüm ara sürümler desteklenir."
                : "Installs independently alongside SteelStair (V1). Supports Tekla 19.0–2026+ and all intermediate versions.";
            _grid.Columns["Sel"].HeaderText = _isTr ? "Seç" : "Pick";
            _grid.Columns["Ver"].HeaderText = _isTr ? "Sürüm" : "Version";
            _grid.Columns["Mode"].HeaderText = _isTr ? "Kurulum Modu" : "Deploy Mode";
            _grid.Columns["Status"].HeaderText = _isTr ? "Durum" : "Status";
            _grid.Columns["Date"].HeaderText = _isTr ? "Kurulum Tarihi" : "Installed";
            _grid.Columns["Target"].HeaderText = _isTr ? "Hedef Eklenti Dizini" : "Target Plugin Folder";
            _btnAll.Text = _isTr ? "Tümünü Seç" : "Select All";
            _btnNone.Text = _isTr ? "Temizle" : "Select None";
            _btnRefresh.Text = _isTr ? "Yenile" : "Refresh";
            _btnBrowse.Text = _isTr ? "Özel Tekla Klasörü Ekle..." : "Add Tekla Folder...";
            _btnInstall.Text = _isTr ? "Kur / Güncelle" : "Install / Update";
            _btnUninstall.Text = _isTr ? "Seçilenleri Kaldır" : "Uninstall Selected";
        }

        private void ScanAndLoad()
        {
            _installs = TeklaScanner.ScanAll();
            RefreshGridRows();
            Log(_isTr
                ? string.Format("{0} adet Tekla Structures kurulumu tespit edildi.", _installs.Count)
                : string.Format("Detected {0} Tekla Structures installation(s).", _installs.Count));
        }

        private void OnBrowseCustomClick(object sender, EventArgs e)
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = _isTr
                    ? "Tekla Structures sürüm klasörünü seçin (örn. C:\\TeklaStructures\\2020.0):"
                    : "Select a Tekla Structures version folder (e.g. C:\\TeklaStructures\\2020.0):";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                TeklaInstallation custom = TeklaScanner.CreateFromCustomFolder(dlg.SelectedPath);
                if (custom == null)
                {
                    MessageBox.Show(
                        _isTr ? "Seçilen klasörde geçerli bir Tekla Structures (bin veya nt\\bin) yapısı bulunamadı." : "No valid Tekla Structures installation (bin or nt\\bin) found in the selected folder.",
                        Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                bool exists = false;
                foreach (var x in _installs)
                {
                    if (string.Equals(x.ProgramDir, custom.ProgramDir, StringComparison.OrdinalIgnoreCase))
                    {
                        exists = true;
                        break;
                    }
                }
                if (!exists)
                {
                    _installs.Add(custom);
                    RefreshGridRows();
                    Log("ADDED custom Tekla " + custom.Version + " -> " + custom.ProgramDir);
                }
            }
        }

        private void RefreshGridRows()
        {
            _grid.Rows.Clear();
            foreach (var inst in _installs)
            {
                string st = inst.IsInstalled
                    ? (_isTr ? "Kurulu" : "Installed")
                    : (_isTr ? "Kurulu değil" : "Not installed");
                string mode = inst.IsExactPrebuilt
                    ? (_isTr ? "Hazır Paket (" + inst.PayloadKey + ")" : "Prebuilt (" + inst.PayloadKey + ")")
                    : (_isTr ? "Otomatik Yerel Derleme" : "Native Auto-Compile");
                int rowIdx = _grid.Rows.Add(true, inst.Version, mode, st, inst.InstalledDate, inst.PluginTargetDir);
                _grid.Rows[rowIdx].Cells["Status"].Style.ForeColor = inst.IsInstalled
                    ? Color.FromArgb(22, 128, 61)
                    : Color.FromArgb(100, 116, 139);
                _grid.Rows[rowIdx].Cells["Mode"].Style.ForeColor = inst.IsExactPrebuilt
                    ? Color.FromArgb(20, 62, 82)
                    : Color.FromArgb(11, 114, 133);
            }
        }

        private void SetAllChecked(bool val)
        {
            foreach (DataGridViewRow row in _grid.Rows)
                row.Cells["Sel"].Value = val;
        }

        private List<TeklaInstallation> GetSelected()
        {
            _grid.EndEdit();
            var list = new List<TeklaInstallation>();
            for (int i = 0; i < _grid.Rows.Count && i < _installs.Count; i++)
            {
                object v = _grid.Rows[i].Cells["Sel"].Value;
                if (v is bool && (bool)v) list.Add(_installs[i]);
            }
            return list;
        }

        private void OnInstallClick(object sender, EventArgs e)
        {
            var selected = GetSelected();
            if (selected.Count == 0)
            {
                MessageBox.Show(_isTr ? "Lütfen en az bir Tekla sürümü seçin." : "Please select at least one Tekla version.",
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (PluginDeployer.IsTeklaRunning())
            {
                var r = MessageBox.Show(
                    _isTr
                        ? "Tekla Structures şu an çalışıyor. Açık sürümlerde DLL kilitli olabilir. Yine de devam edilsin mi?"
                        : "Tekla Structures is currently running. DLL files may be locked for open versions. Continue anyway?",
                    Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (r != DialogResult.Yes) return;
            }

            _progress.Maximum = selected.Count;
            _progress.Value = 0;
            int ok = 0, fail = 0;
            Cursor = Cursors.WaitCursor;
            try
            {
                foreach (var inst in selected)
                {
                    try { PluginDeployer.Install(inst, Log); ok++; }
                    catch (Exception ex) { Log("ERR [" + inst.Version + "]: " + ex.Message); fail++; }
                    _progress.Value = Math.Min(_progress.Maximum, _progress.Value + 1);
                    Application.DoEvents();
                }
            }
            finally
            {
                Cursor = Cursors.Default;
            }

            ScanAndLoad();
            MessageBox.Show(
                _isTr
                    ? string.Format("Kurulum tamamlandı. Başarılı: {0}, Hatalı: {1}\nTekla Structures'ı yeniden başlattığınızda SteelStairPro doğrudan Applications & Components kataloğunda görünecektir.", ok, fail)
                    : string.Format("Installation finished. Succeeded: {0}, Failed: {1}\nRestart Tekla Structures to see SteelStairPro directly in Applications & Components.", ok, fail),
                Text, MessageBoxButtons.OK, fail == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }

        private void OnUninstallClick(object sender, EventArgs e)
        {
            var selected = GetSelected();
            if (selected.Count == 0)
            {
                MessageBox.Show(_isTr ? "Lütfen kaldırmak için en az bir Tekla sürümü seçin." : "Please select at least one Tekla version to uninstall.",
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            _progress.Maximum = selected.Count;
            _progress.Value = 0;
            int ok = 0, fail = 0;
            foreach (var inst in selected)
            {
                try { PluginDeployer.Uninstall(inst, Log); ok++; }
                catch (Exception ex) { Log("ERR [" + inst.Version + "]: " + ex.Message); fail++; }
                _progress.Value = Math.Min(_progress.Maximum, _progress.Value + 1);
            }
            ScanAndLoad();
            MessageBox.Show(
                _isTr
                    ? string.Format("Kaldırma tamamlandı. Başarılı: {0}, Hatalı: {1}", ok, fail)
                    : string.Format("Uninstall finished. Succeeded: {0}, Failed: {1}", ok, fail),
                Text, MessageBoxButtons.OK, fail == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }

        private void Log(string msg)
        {
            _log.AppendText(DateTime.Now.ToString("HH:mm:ss ") + msg + Environment.NewLine);
        }
    }
}
