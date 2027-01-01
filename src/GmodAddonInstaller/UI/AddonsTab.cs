using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.Serialization;
using System.Threading.Tasks;
using System.Windows.Forms;
using GmodAddonInstaller.Core;

namespace GmodAddonInstaller.UI
{
    /// <summary>Grid of the installed addons.</summary>
    internal sealed class AddonsTab : UserControl
    {
        private readonly SmoothPanel grid = new SmoothPanel();
        private readonly Dictionary<string, AddonCard> cards = new Dictionary<string, AddonCard>();
        private readonly SelectionBar bar;
        private readonly Func<string> gameFolder;
        private readonly Action<string> log;
        private readonly DetailsCache details;
        private readonly PackStore packs;
        private readonly Thumbnails thumbnails;
        private bool selecting;

        public AddonsTab(Func<string> gameFolder, string dataFolder, Thumbnails thumbnails, Action<string> log)
        {
            this.gameFolder = gameFolder;
            this.log = log;
            this.thumbnails = thumbnails;
            details = new DetailsCache(dataFolder);
            packs = new PackStore(dataFolder);
            bar = new SelectionBar(AddToPack, EndSelection);
            Dock = DockStyle.Fill;
            var refresh = Theme.Button("Refresh");
            refresh.Dock = DockStyle.Top;
            refresh.Click += async (s, e) => await Reload(true);
            Controls.AddRange(new Control[] { grid, bar, refresh });
        }

        /// <summary>Syncs the grid with the folders; refreshing also asks Steam again.</summary>
        public async Task Reload(bool refresh = false)
        {
            Try(Sync);
            var shown = cards.Values.Where(card => card.Addon.Id != null).ToList();
            if (shown.Count == 0) return;
            try
            {
                var ids = shown.Select(card => card.Addon.Id).ToList();
                var found = await Task.Run(() => details.Get(ids, refresh));
                await Task.WhenAll(shown.Select(card => Fill(card, found[card.Addon.Id])));
            }
            catch (WebException error) { log("Could not load addon details: " + error.Message); }
            catch (SerializationException error) { log("Could not read addon details: " + error.Message); }
        }

        private async Task Fill(AddonCard card, Workshop.Item item)
        {
            card.Title = item.Title;
            var picture = await thumbnails.Get(card.Addon.Id, item.PreviewUrl);
            if (!card.IsDisposed) card.Picture = picture;
        }

        // Existing cards are kept, so only new or removed addons cost any work.
        private void Sync()
        {
            var addons = AddonFolder.IsGameFolder(gameFolder())
                ? new AddonLibrary(gameFolder()).List() : new List<InstalledAddon>();
            var keys = new HashSet<string>(addons.Select(Key));
            grid.SuspendLayout();
            foreach (var gone in cards.Keys.Where(key => !keys.Contains(key)).ToList())
            {
                cards[gone].Dispose();
                cards.Remove(gone);
            }
            for (var i = 0; i < addons.Count; i++)
            {
                if (!cards.TryGetValue(Key(addons[i]), out var card))
                    grid.Controls.Add(card = cards[Key(addons[i])] = new AddonCard(addons[i], Clicked, ShowMenu));
                card.Show(addons[i]);
                grid.Controls.SetChildIndex(card, i);
            }
            grid.ResumeLayout();
        }

        private string Key(InstalledAddon addon) => gameFolder() + "|" + addon.Name;

        private void ShowMenu(AddonCard card, Point position)
        {
            var addon = card.Addon;
            var menu = new ContextMenuStrip { BackColor = Theme.Field, ForeColor = Theme.Text, ShowImageMargin = false };
            menu.Items.Add(addon.Enabled ? "Disable" : "Enable", null,
                (s, e) => Change(() => new AddonLibrary(gameFolder()).SetEnabled(addon, !addon.Enabled)));
            menu.Items.Add("Add to pack...", null, (s, e) => Try(() => StartSelection(card)));
            menu.Items.Add("Uninstall...", null, (s, e) => Uninstall(addon));
            // Disposed after the click handlers have run.
            menu.Closed += (s, e) => BeginInvoke(new Action(menu.Dispose));
            menu.Show(position);
        }

        private void Clicked(AddonCard card)
        {
            if (!selecting) return;
            card.Selected = !card.Selected;
            bar.Count = cards.Values.Count(c => c.Selected);
        }

        private void StartSelection(AddonCard first)
        {
            bar.Open(packs.Load().Select(p => (object)p.Name).ToArray());
            selecting = true;
            first.Selected = false;
            Clicked(first);
        }

        private void AddToPack(string name)
        {
            if (name.Length == 0)
            {
                log("Enter a pack name.");
                return;
            }
            var names = cards.Values.Where(c => c.Selected).Select(c => c.Addon.Name).ToList();
            Try(() =>
            {
                packs.Add(name, names);
                log("Added " + names.Count + " addon(s) to pack: " + name);
                EndSelection();
            });
        }

        private void EndSelection()
        {
            selecting = false;
            bar.Visible = false;
            foreach (var card in cards.Values) card.Selected = false;
        }

        private void Uninstall(InstalledAddon addon)
        {
            var answer = MessageBox.Show(this, "Permanently delete \"" + addon.Name + "\"?", "Uninstall",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (answer == DialogResult.Yes) Change(() => new AddonLibrary(gameFolder()).Uninstall(addon));
        }

        private async void Change(Action action)
        {
            Try(action);
            await Reload();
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
