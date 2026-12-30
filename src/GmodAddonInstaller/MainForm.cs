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
        private readonly Button browse = new Button { Text = "Browse...", AutoSize = true };
        private readonly Button install = new Button { Text = "Install", AutoSize = true };

        public MainForm()
        {
            Text = "GMod Addon Installer";
            ClientSize = new Size(600, 420);
            MinimumSize = new Size(480, 360);
            BuildLayout();
            browse.Click += (s, e) => ChooseFolder();
            install.Click += async (s, e) => await InstallAll();
            FormClosing += (s, e) => e.Cancel = !install.Enabled;
            Shown += (s, e) => LoadFolder();
        }

        private void BuildLayout()
        {
            var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 6, Padding = new Padding(10) };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            foreach (var height in new[] { 0, 0, 0, 40, 0, 60 })
                table.RowStyles.Add(height == 0 ? new RowStyle(SizeType.AutoSize) : new RowStyle(SizeType.Percent, height));
            Add(table, new Label { Text = "Game folder", AutoSize = true }, 0, 0);
            Add(table, folder, 0, 1);
            table.Controls.Add(browse, 1, 1);
            Add(table, new Label { Text = "Workshop IDs or links, one per line", AutoSize = true }, 0, 2);
            Add(table, items, 0, 3);
            table.Controls.Add(install, 1, 4);
            Add(table, log, 0, 5);
            Controls.Add(table);
        }

        private static void Add(TableLayoutPanel table, Control control, int column, int row)
        {
            table.Controls.Add(control, column, row);
            if (row != 1) table.SetColumnSpan(control, 2);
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
            install.Enabled = browse.Enabled = false;
            var workshop = new Workshop(DataFolder);
            var game = folder.Text;
            foreach (var line in lines)
            {
                try
                {
                    var id = Naming.ParseId(line);
                    Write("Installing " + id + "...");
                    var path = await Task.Run(() => Installer.Install(workshop, game, id));
                    Write("Installed: " + path);
                }
                // UI boundary: report any failure and continue with the next item.
                catch (Exception error) { Write("Failed: " + error.Message); }
            }
            Write("Done.");
            install.Enabled = browse.Enabled = true;
        }

        private void Write(string message) => log.AppendText(message + Environment.NewLine);

        private void Warn(string message) =>
            MessageBox.Show(this, message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}
