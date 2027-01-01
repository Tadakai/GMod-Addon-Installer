using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using GmodAddonInstaller.Core;
using GmodAddonInstaller.UI;

namespace GmodAddonInstaller
{
    /// <summary>Main window: game folder, sections and activity log.</summary>
    public sealed class MainForm : Form
    {
        private static readonly string DataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GmodAddonInstaller");
        private static readonly string Settings = Path.Combine(DataFolder, "game-folder.txt");

        private readonly TextBox folder = new TextBox { ReadOnly = true, Dock = DockStyle.Fill };
        private readonly TextBox log = new TextBox { Multiline = true, ReadOnly = true, Dock = DockStyle.Bottom, Height = 90, ScrollBars = ScrollBars.Vertical };
        private readonly Button browse = Theme.Button("Browse...");
        private readonly Panel content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 8) };
        private readonly FlowLayoutPanel navigation = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        private readonly ProgressBar progress = new ProgressBar { Dock = DockStyle.Bottom, Height = 6, Visible = false };
        private readonly InstallTab install;
        private readonly AddonsTab addons;
        private readonly PacksTab packs;

        public MainForm()
        {
            Text = "GMod Addon Installer";
            Font = new Font("Segoe UI", 9.5f);
            ClientSize = new Size(820, 700);
            MinimumSize = new Size(660, 600);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            var thumbnails = new Thumbnails(DataFolder);
            install = new InstallTab(() => folder.Text, DataFolder, thumbnails, Write);
            addons = new AddonsTab(() => folder.Text, DataFolder, thumbnails, Write);
            packs = new PacksTab(() => folder.Text, DataFolder, Write);
            BuildLayout();
            Theme.Apply(this);
            browse.Click += (s, e) => ChooseFolder();
            install.BusyChanged += SetBusy;
            FormClosing += (s, e) => e.Cancel = install.Busy;
            Shown += (s, e) => LoadFolder();
        }

        private void BuildLayout()
        {
            var header = new Panel { Dock = DockStyle.Top, Height = 34 };
            browse.Dock = DockStyle.Right;
            header.Controls.AddRange(new Control[] { folder, browse });
            AddSection("Install", install);
            AddSection("My addons", addons);
            AddSection("Packs", packs);
            Select(install);
            var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(14) };
            body.Controls.AddRange(new Control[] { content, navigation, header, log });
            Controls.Add(body);
            Controls.Add(progress);
        }

        private void AddSection(string name, Control section)
        {
            var button = Theme.Button(name);
            button.Tag = section;
            button.Click += async (s, e) =>
            {
                Select(section);
                if (section == addons) await addons.Reload();
                if (section == packs) packs.Reload();
            };
            navigation.Controls.Add(button);
            content.Controls.Add(section);
        }

        private void Select(Control section)
        {
            foreach (Control control in content.Controls) control.Visible = control == section;
            foreach (Control button in navigation.Controls)
                button.BackColor = button.Tag == section ? Theme.Accent : Theme.Surface;
        }

        private void SetBusy(bool busy)
        {
            // The other sections move addon folders, so they wait for the installation.
            addons.Enabled = packs.Enabled = browse.Enabled = !busy;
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
            }
            if (addons.Visible) await addons.Reload();
            if (packs.Visible) packs.Reload();
        }

        private void Write(string message) => log.AppendText(message + Environment.NewLine);

        private void Warn(string message) =>
            MessageBox.Show(this, message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}
