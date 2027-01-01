using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using GmodAddonInstaller.Core;
using GmodAddonInstaller.UI;

namespace GmodAddonInstaller
{
    /// <summary>Main window: game folder, tabs and activity log.</summary>
    public sealed class MainForm : Form
    {
        private static readonly string DataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GmodAddonInstaller");
        private static readonly string Settings = Path.Combine(DataFolder, "game-folder.txt");

        private readonly TextBox folder = new TextBox { ReadOnly = true, Dock = DockStyle.Fill };
        private readonly TextBox items = new TextBox { Multiline = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical };
        private readonly TextBox log = new TextBox { Multiline = true, ReadOnly = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical };
        private readonly Button browse = new Button { Text = "Browse...", AutoSize = true, MinimumSize = new Size(110, 0) };
        private readonly Button install = new Button
        {
            Text = "Install",
            AutoSize = true,
            MinimumSize = new Size(110, 32),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(0, 99, 177),
            ForeColor = Color.White
        };
        private readonly Label status = new Label { Text = "Ready", AutoSize = true, Anchor = AnchorStyles.Left };
        private readonly ProgressBar progress = new ProgressBar { Dock = DockStyle.Bottom, Height = 6, Visible = false };

        private readonly TabControl tabs = new TabControl { Dock = DockStyle.Fill };
        private readonly AddonsTab addons;
        private readonly PacksTab packs;

        public MainForm()
        {
            Text = "GMod Addon Installer";
            Font = new Font("Segoe UI", 9.5f);
            ClientSize = new Size(760, 680);
            MinimumSize = new Size(620, 600);
            StartPosition = FormStartPosition.CenterScreen;
            addons = new AddonsTab(() => folder.Text, DataFolder, new Thumbnails(DataFolder), Write);
            packs = new PacksTab(() => folder.Text, DataFolder, Write);
            BuildLayout();
            tabs.SelectedIndexChanged += async (s, e) => await ReloadTab();
            browse.Click += (s, e) => ChooseFolder();
            install.Click += async (s, e) => await InstallAll();
            FormClosing += (s, e) => e.Cancel = !install.Enabled;
            Shown += (s, e) => LoadFolder();
        }

        private void BuildLayout()
        {
            var table = NewTable(0, 0, 0, 70, 0, 30);
            AddWide(table, Heading("Game folder"), 0);
            folder.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            folder.Dock = DockStyle.None;
            table.Controls.Add(folder, 0, 1);
            table.Controls.Add(browse, 1, 1);
            tabs.TabPages.Add(Page("Install", BuildInstall()));
            tabs.TabPages.Add(Page("My addons", addons));
            tabs.TabPages.Add(Page("Packs", packs));
            AddWide(table, tabs, 3);
            AddWide(table, Heading("Activity"), 4);
            AddWide(table, log, 5);
            Controls.Add(table);
            Controls.Add(progress);
        }

        private Control BuildInstall()
        {
            var table = NewTable(0, 100, 0);
            AddWide(table, Heading("Workshop IDs or links (one per line)"), 0);
            AddWide(table, items, 1);
            table.Controls.Add(status, 0, 2);
            table.Controls.Add(install, 1, 2);
            return table;
        }

        private static TableLayoutPanel NewTable(params int[] heights)
        {
            var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = heights.Length, Padding = new Padding(8) };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            foreach (var height in heights)
                table.RowStyles.Add(height == 0 ? new RowStyle(SizeType.AutoSize) : new RowStyle(SizeType.Percent, height));
            return table;
        }

        private static TabPage Page(string text, Control content)
        {
            var page = new TabPage(text) { UseVisualStyleBackColor = true };
            page.Controls.Add(content);
            return page;
        }

        private async Task ReloadTab()
        {
            if (tabs.SelectedIndex == 1) await addons.Reload();
            if (tabs.SelectedIndex == 2) packs.Reload();
        }

        private Label Heading(string text) => new Label
        {
            Text = text,
            AutoSize = true,
            Margin = new Padding(3, 8, 3, 3),
            Font = new Font(Font, FontStyle.Bold)
        };

        private static void AddWide(TableLayoutPanel table, Control control, int row)
        {
            table.Controls.Add(control, 0, row);
            table.SetColumnSpan(control, 2);
        }

        private void SetBusy(bool busy)
        {
            install.Enabled = browse.Enabled = !busy;
            items.ReadOnly = busy;
            // Other tabs move addon folders, so they wait for the installation.
            for (var i = 1; i < tabs.TabCount; i++) tabs.TabPages[i].Enabled = !busy;
            progress.Visible = busy;
            progress.Style = busy ? ProgressBarStyle.Marquee : ProgressBarStyle.Blocks;
        }

        private void LoadFolder()
        {
            try
            {
                if (!File.Exists(Settings)) return;
                folder.Text = File.ReadAllText(Settings);
            }
            catch (IOException error) { Write(error.Message); }
            if (!AddonFolder.IsGameFolder(folder.Text))
                Warn("The saved game folder no longer exists. Choose a new folder.");
        }

        private async void ChooseFolder()
        {
            using (var dialog = new FolderBrowserDialog { Description = "Select the Garry's Mod base folder" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                if (!AddonFolder.IsGameFolder(dialog.SelectedPath))
                {
                    Warn("This folder has no \"garrysmod\" subfolder.");
                    return;
                }
                folder.Text = dialog.SelectedPath;
                try
                {
                    Directory.CreateDirectory(DataFolder);
                    File.WriteAllText(Settings, folder.Text);
                }
                catch (IOException error) { Write("Could not save the folder: " + error.Message); }
                await ReloadTab();
            }
        }

        private async Task InstallAll()
        {
            if (!AddonFolder.IsGameFolder(folder.Text))
            {
                Warn("Game folder not found. Choose a new folder.");
                return;
            }
            var lines = items.Lines.Where(line => line.Trim().Length > 0).ToArray();
            if (lines.Length == 0)
            {
                Warn("Enter at least one Workshop ID or link.");
                return;
            }
            SetBusy(true);
            var parsed = ParseIds(lines);
            var failures = lines.Length - parsed.Count;
            var ids = parsed.Distinct().ToList();
            var workshop = new Workshop(DataFolder);
            var game = folder.Text;
            var downloads = await DownloadAll(workshop, ids);
            for (var i = 0; i < ids.Count; i++)
            {
                status.Text = "Installing " + (i + 1) + " of " + ids.Count + "...";
                if (!await InstallOne(workshop, game, ids[i], downloads)) failures++;
            }
            status.Text = failures == 0 ? "Done" : "Done, " + failures + " failed";
            SetBusy(false);
        }

        private List<string> ParseIds(IEnumerable<string> lines)
        {
            var ids = new List<string>();
            foreach (var line in lines)
            {
                try { ids.Add(Naming.ParseId(line)); }
                catch (FormatException error) { Write("Failed: " + error.Message); }
            }
            return ids;
        }

        private async Task<IDictionary<string, string>> DownloadAll(Workshop workshop, List<string> ids)
        {
            if (ids.Count == 0) return new Dictionary<string, string>();
            status.Text = "Downloading " + ids.Count + " item(s)...";
            IProgress<string> output = new Progress<string>(Write);
            try { return await Task.Run(() => workshop.Download(ids, output.Report)); }
            // UI boundary: without a download, every item is then reported as failed.
            catch (Exception error)
            {
                Write("Download failed: " + error.Message);
                return new Dictionary<string, string>();
            }
        }

        private async Task<bool> InstallOne(
            Workshop workshop, string game, string id, IDictionary<string, string> downloads)
        {
            try
            {
                string download;
                if (!downloads.TryGetValue(id, out download))
                    throw new IOException("SteamCMD could not download item " + id + ".");
                var path = await Task.Run(() => Installer.Install(workshop, game, id, download));
                Write("Installed: " + path);
                return true;
            }
            // UI boundary: report any failure and continue with the next item.
            catch (Exception error)
            {
                Write("Failed: " + error.Message);
                return false;
            }
        }

        private void Write(string message) => log.AppendText(message + Environment.NewLine);

        private void Warn(string message) =>
            MessageBox.Show(this, message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}
