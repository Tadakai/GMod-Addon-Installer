using System;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Windows.Forms;
using GmodAddonInstaller.Core;

namespace GmodAddonInstaller.UI
{
    /// <summary>Creates, applies and deletes addon packs.</summary>
    internal sealed class PacksTab : UserControl
    {
        private readonly ListBox packs = new ListBox { Dock = DockStyle.Left, Width = 180 };
        private readonly CheckedListBox addons = new CheckedListBox { Dock = DockStyle.Fill, CheckOnClick = true };
        private readonly TextBox name = new TextBox { Width = 180 };
        private readonly FlowLayoutPanel bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        private readonly Func<string> gameFolder;
        private readonly PackStore store;
        private readonly Action<string> log;

        public PacksTab(Func<string> gameFolder, string dataFolder, Action<string> log)
        {
            this.gameFolder = gameFolder;
            this.log = log;
            store = new PackStore(dataFolder);
            Dock = DockStyle.Fill;
            bar.Controls.Add(new Label { Text = "Pack name", AutoSize = true, Margin = new Padding(3, 8, 3, 3) });
            bar.Controls.Add(name);
            AddButton("New", () => { packs.ClearSelected(); ShowPack(null); });
            AddButton("Save", Save);
            AddButton("Apply", Apply);
            AddButton("Delete", Delete);
            Controls.Add(addons);
            Controls.Add(packs);
            Controls.Add(bar);
            packs.SelectedIndexChanged += (s, e) => Try(() => ShowPack(packs.SelectedItem as Pack));
        }

        /// <summary>Reads the saved packs and the addon folders again.</summary>
        public void Reload() => Try(() =>
        {
            packs.Items.Clear();
            packs.Items.AddRange(store.Load());
            ShowPack(null);
        });

        private void ShowPack(Pack pack)
        {
            name.Text = pack?.Name ?? "";
            addons.Items.Clear();
            if (!AddonFolder.IsGameFolder(gameFolder())) return;
            var installed = new AddonLibrary(gameFolder()).List().Select(a => a.Name).ToArray();
            var wanted = pack?.Addons ?? new string[0];
            // Missing addons stay listed so that saving does not drop them from the pack.
            foreach (var addon in installed.Union(wanted, StringComparer.OrdinalIgnoreCase))
                addons.Items.Add(addon, wanted.Contains(addon, StringComparer.OrdinalIgnoreCase));
        }

        private void Save()
        {
            var title = name.Text.Trim();
            if (title.Length == 0)
            {
                log("Enter a pack name.");
                return;
            }
            var pack = new Pack { Name = title, Addons = addons.CheckedItems.Cast<string>().ToArray() };
            // Loading first keeps an unreadable file from being overwritten.
            store.Save(store.Load().Where(p => p.Name != title).Concat(new[] { pack }).ToArray());
            Reload();
            log("Saved pack: " + title);
        }

        private void Apply()
        {
            var pack = packs.SelectedItem as Pack;
            if (pack == null || !AddonFolder.IsGameFolder(gameFolder())) return;
            var errors = store.Apply(new AddonLibrary(gameFolder()), pack);
            foreach (var error in errors) log(error);
            log("Applied pack " + pack.Name + (errors.Count == 0 ? "." : " with problems."));
        }

        private void Delete()
        {
            var pack = packs.SelectedItem as Pack;
            if (pack == null) return;
            var answer = MessageBox.Show(this, "Delete the pack \"" + pack.Name + "\"? Addons are kept.", "Packs",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes) return;
            store.Save(store.Load().Where(p => p.Name != pack.Name).ToArray());
            Reload();
        }

        private void AddButton(string text, Action action)
        {
            var button = new Button { Text = text, AutoSize = true };
            button.Click += (s, e) => Try(action);
            bar.Controls.Add(button);
        }

        private void Try(Action action)
        {
            try { action(); }
            catch (IOException error) { log(error.Message); }
            catch (UnauthorizedAccessException error) { log(error.Message); }
            catch (SerializationException error) { log("The packs file is unreadable: " + error.Message); }
        }
    }
}
