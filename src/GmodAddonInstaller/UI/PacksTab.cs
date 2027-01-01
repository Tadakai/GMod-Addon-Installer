using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Windows.Forms;
using GmodAddonInstaller.Core;

namespace GmodAddonInstaller.UI
{
    /// <summary>Shows packs as cards and opens the pack editor.</summary>
    internal sealed class PacksTab : UserControl
    {
        private readonly SmoothPanel grid = new SmoothPanel();
        private readonly Panel overview = new Panel { Dock = DockStyle.Fill };
        private readonly PackEditor editor;
        private readonly Func<string> gameFolder;
        private readonly PackStore store;
        private readonly Thumbnails thumbnails;
        private readonly DetailsCache details;
        private readonly Action<string> log;
        private string editing;

        public PacksTab(Func<string> gameFolder, string dataFolder, Thumbnails thumbnails, Action<string> log)
        {
            this.gameFolder = gameFolder;
            this.thumbnails = thumbnails;
            this.log = log;
            store = new PackStore(dataFolder);
            details = new DetailsCache(dataFolder);
            editor = new PackEditor(new Catalog(dataFolder, thumbnails, log), Save, Reload) { Visible = false };
            Dock = DockStyle.Fill;
            var create = Theme.Button("+ New pack", true);
            create.Dock = DockStyle.Top;
            create.Click += (s, e) => Edit(null);
            overview.Controls.AddRange(new Control[] { grid, create });
            Controls.AddRange(new Control[] { overview, editor });
        }

        /// <summary>Refreshes the cards, keeping a pack that is still being edited.</summary>
        public void ShowTab()
        {
            if (!editor.Visible) Reload();
        }

        /// <summary>Returns to the pack cards and reads everything again.</summary>
        public void Reload() => Try(() =>
        {
            editor.Visible = false;
            overview.Visible = true;
            foreach (var old in grid.Controls.Cast<Control>().ToArray()) old.Dispose();
            var installed = Installed();
            var packs = store.Load();
            if (packs.Length == 0)
                grid.Controls.Add(new Label { Text = "No packs yet. A pack turns on a group of addons and turns off all others.", AutoSize = true });
            foreach (var pack in packs)
            {
                var card = new PackCard(pack, PackStore.IsActive(installed, pack), () => Apply(pack), () => Edit(pack), () => Delete(pack));
                grid.Controls.Add(card);
                FillCover(card, PackCard.CoverAddons(pack, installed));
            }
        });

        private List<InstalledAddon> Installed() => AddonFolder.IsGameFolder(gameFolder())
            ? new AddonLibrary(gameFolder()).List() : new List<InstalledAddon>();

        private async void FillCover(PackCard card, List<InstalledAddon> addons)
        {
            if (addons.Count == 0) return;
            try
            {
                var ids = addons.Select(a => a.Id).ToList();
                var found = await System.Threading.Tasks.Task.Run(() => details.Get(ids));
                for (var i = 0; i < ids.Count; i++)
                {
                    var picture = await thumbnails.Get(ids[i], found[ids[i]].PreviewUrl);
                    if (card.IsDisposed) return;
                    card.Covers[i].Image = picture;
                }
            }
            catch (System.Net.WebException error) { log("Could not load pack pictures: " + error.Message); }
            catch (SerializationException error) { log("Could not read addon details: " + error.Message); }
        }

        private async void Edit(Pack pack)
        {
            List<InstalledAddon> installed = null;
            Try(() => installed = Installed());
            if (installed == null) return;
            editing = pack?.Name;
            overview.Visible = false;
            editor.Visible = true;
            await editor.Open(pack, installed);
        }

        private void Save(Pack pack) => Try(() =>
        {
            if (pack.Name.Length == 0)
            {
                log("Give the pack a name.");
                return;
            }
            store.Put(pack, editing);
            log("Saved pack: " + pack.Name);
            Reload();
        });

        private void Apply(Pack pack) => Try(() =>
        {
            if (!AddonFolder.IsGameFolder(gameFolder())) return;
            var errors = store.Apply(new AddonLibrary(gameFolder()), pack);
            foreach (var error in errors) log(error);
            log("Applied pack " + pack.Name + (errors.Count == 0 ? "." : " with " + errors.Count + " problem(s). See the debug log."));
            Reload();
        });

        private void Delete(Pack pack) => Try(() =>
        {
            var answer = MessageBox.Show(this, "Delete the pack \"" + pack.Name + "\"? Addons are kept.", "Packs",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes) return;
            store.Remove(pack.Name);
            Reload();
        });

        private void Try(Action action)
        {
            try { action(); }
            catch (IOException error) { log(error.Message); }
            catch (UnauthorizedAccessException error) { log(error.Message); }
            catch (SerializationException error) { log("The packs file is unreadable: " + error.Message); }
        }
    }
}
