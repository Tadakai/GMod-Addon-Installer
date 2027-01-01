using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using GmodAddonInstaller.Core;

namespace GmodAddonInstaller
{
    /// <summary>Main window: game folder, item list, install button and log.</summary>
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

        public MainForm()
        {
            Text = "GMod Addon Installer";
            Font = new Font("Segoe UI", 9.5f);
            ClientSize = new Size(640, 500);
            MinimumSize = new Size(520, 440);
            StartPosition = FormStartPosition.CenterScreen;
            BuildLayout();
            browse.Click += (s, e) => ChooseFolder();
            install.Click += async (s, e) => await InstallAll();
            FormClosing += (s, e) => e.Cancel = !install.Enabled;
            Shown += (s, e) => LoadFolder();
        }

        private void BuildLayout()
        {
            var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 7, Padding = new Padding(14) };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            foreach (var height in new[] { 0, 0, 0, 40, 0, 0, 60 })
                table.RowStyles.Add(height == 0 ? new RowStyle(SizeType.AutoSize) : new RowStyle(SizeType.Percent, height));
            AddWide(table, Heading("Game folder"), 0);
            folder.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            folder.Dock = DockStyle.None;
            table.Controls.Add(folder, 0, 1);
            table.Controls.Add(browse, 1, 1);
            AddWide(table, Heading("Workshop IDs or links (one per line)"), 2);
            AddWide(table, items, 3);
            table.Controls.Add(status, 0, 4);
            table.Controls.Add(install, 1, 4);
            AddWide(table, Heading("Activity"), 5);
            AddWide(table, log, 6);
            Controls.Add(table);
            Controls.Add(progress);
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

        private void ChooseFolder()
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
            var failures = 0;
            var workshop = new Workshop(DataFolder);
            var game = folder.Text;
            for (var i = 0; i < lines.Length; i++)
            {
                status.Text = "Installing " + (i + 1) + " of " + lines.Length + "...";
                try
                {
                    var id = Naming.ParseId(lines[i]);
                    Write("Installing " + id + "...");
                    var path = await Task.Run(() => Installer.Install(workshop, game, id, workshop.Download(id)));
                    Write("Installed: " + path);
                }
                // UI boundary: report any failure and continue with the next item.
                catch (Exception error)
                {
                    failures++;
                    Write("Failed: " + error.Message);
                }
            }
            status.Text = failures == 0 ? "Done" : "Done, " + failures + " failed";
            SetBusy(false);
        }

        private void Write(string message) => log.AppendText(message + Environment.NewLine);

        private void Warn(string message) =>
            MessageBox.Show(this, message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}
