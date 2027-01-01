using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using GmodAddonInstaller.Core;
using GmodAddonInstaller.UI;

namespace GmodAddonInstaller
{
    /// <summary>Main window: game folder, sections and status bar.</summary>
    public sealed class MainForm : Form
    {
        private static readonly string DataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GmodAddonInstaller");
        private readonly AppSettings settings = AppSettings.Load(DataFolder);
        private readonly TextBox log = new TextBox { Multiline = true, ReadOnly = true, Dock = DockStyle.Bottom, Height = 150, ScrollBars = ScrollBars.Vertical, Font = new Font("Consolas", 8.5f) };
        private readonly Label status = new Label { Dock = DockStyle.Bottom, Height = 26, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, Text = "Ready" };
        private readonly Panel content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 8) };
        private readonly FlowLayoutPanel navigation = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        private readonly ProgressBar progress = new ProgressBar { Dock = DockStyle.Bottom, Height = 6, Visible = false };
        private readonly InstallTab install;
        private readonly AddonsTab addons;
        private readonly PacksTab packs;
        private readonly SettingsTab options;

        public MainForm()
        {
            Text = "GMod Addon Installer";
            Font = new Font("Segoe UI", 9.5f);
            ClientSize = new Size(860, 700);
            MinimumSize = new Size(660, 600);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            Trace.Listeners.Add(new LogListener(AppendLog));
            var thumbnails = new Thumbnails(DataFolder);
            Func<string> game = () => settings.GameFolder;
            install = new InstallTab(game, DataFolder, thumbnails, Notify);
            addons = new AddonsTab(game, DataFolder, thumbnails, Notify);
            packs = new PacksTab(game, DataFolder, thumbnails, Notify);
            options = new SettingsTab(settings, SettingsChanged, Notify);
            BuildLayout();
            Theme.Apply(this);
            ShowPreferences();
            install.BusyChanged += SetBusy;
            FormClosing += (s, e) => e.Cancel = install.Busy;
            Shown += (s, e) => CheckFolder();
        }

        private void BuildLayout()
        {
            AddSection("Install", install);
            AddSection("My addons", addons);
            AddSection("Packs", packs);
            AddSection("Settings", options);
            Select(install);
            var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(14, 10, 14, 4) };
            body.Controls.AddRange(new Control[] { content, navigation, log, status });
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
                if (section == packs) packs.ShowTab();
            };
            navigation.Controls.Add(button);
            content.Controls.Add(section);
        }

        private void Select(Control section)
        {
            foreach (Control control in content.Controls) control.Visible = control == section;
            foreach (Control button in navigation.Controls)
            {
                button.BackColor = button.Tag == section ? Theme.Accent : Theme.Surface;
                button.ForeColor = button.Tag == section ? Theme.OnAccent : Theme.Text;
            }
        }

        private void SetBusy(bool busy)
        {
            // The other sections move addon folders, so they wait for the installation.
            addons.Enabled = packs.Enabled = options.Enabled = !busy;
            progress.Visible = busy;
            progress.Style = busy ? ProgressBarStyle.Marquee : ProgressBarStyle.Blocks;
        }

        private void CheckFolder()
        {
            if (AddonFolder.IsGameFolder(settings.GameFolder)) return;
            Select(options);
            Notify("Choose your Garry's Mod folder to get started.");
        }

        private void SettingsChanged()
        {
            ShowPreferences();
            try { settings.Save(DataFolder); }
            catch (IOException error) { Notify("Could not save the settings: " + error.Message); }
            catch (UnauthorizedAccessException error) { Notify("Could not save the settings: " + error.Message); }
        }

        private void ShowPreferences()
        {
            log.Visible = settings.ShowDebugLog;
            Theme.Use(settings.Theme, this);
            foreach (Control section in content.Controls)
                if (section.Visible) Select(section);
        }

        private void Notify(string message)
        {
            status.Text = message;
            Trace.WriteLine(message);
        }

        // Called from any thread through the trace listener.
        private void AppendLog(string line)
        {
            if (log.InvokeRequired)
            {
                log.BeginInvoke(new Action<string>(AppendLog), line);
                return;
            }
            if (log.TextLength > 100000) log.Text = log.Text.Substring(50000);
            log.AppendText(line + Environment.NewLine);
        }
    }
}
