using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using GmodAddonInstaller.Core;

namespace GmodAddonInstaller.UI
{
    /// <summary>Game folder, theme and debug log options.</summary>
    internal sealed class SettingsTab : UserControl
    {
        private readonly TextBox folder = new TextBox { ReadOnly = true, Width = 440, Margin = new Padding(3, 8, 8, 3) };
        private readonly Button browse = Theme.Button("Browse...");

        public SettingsTab(AppSettings settings, Action changed, Action<string> notify)
        {
            Dock = DockStyle.Fill;
            var rows = new SmoothPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false };
            var path = new FlowLayoutPanel { AutoSize = true };
            path.Controls.AddRange(new Control[] { folder, browse });
            folder.Text = settings.GameFolder;
            var theme = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, Width = 200 };
            theme.Items.AddRange(new object[] { "System", "Light", "Dark" });
            theme.SelectedItem = theme.Items.Contains(settings.Theme ?? "") ? settings.Theme : "System";
            var debug = new CheckBox { Text = "Show the debug log", AutoSize = true, Checked = settings.ShowDebugLog };
            rows.Controls.AddRange(new Control[] { Heading("Garry's Mod folder"), path, Heading("Theme"), theme, Heading("Advanced"), debug });
            Controls.Add(rows);
            theme.SelectedIndexChanged += (s, e) => { settings.Theme = (string)theme.SelectedItem; changed(); };
            debug.CheckedChanged += (s, e) => { settings.ShowDebugLog = debug.Checked; changed(); };
            browse.Click += (s, e) =>
            {
                var chosen = ChooseFolder(notify);
                if (chosen == null) return;
                folder.Text = settings.GameFolder = chosen;
                changed();
            };
        }

        private static Label Heading(string text) =>
            new Label { Text = text, AutoSize = true, Margin = new Padding(3, 18, 3, 4), Font = new Font("Segoe UI", 11f, FontStyle.Bold) };

        private string ChooseFolder(Action<string> notify)
        {
            using (var dialog = new FolderBrowserDialog { Description = "Select the Garry's Mod base folder" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return null;
                if (AddonFolder.IsGameFolder(dialog.SelectedPath)) return dialog.SelectedPath;
                notify("That folder has no \"garrysmod\" subfolder.");
                return null;
            }
        }
    }
}
