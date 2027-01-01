using System;
using System.Collections.Generic;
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
        private readonly FlowLayoutPanel grid = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true };
        private readonly Func<string> gameFolder;
        private readonly string dataFolder;
        private readonly Action<string> log;

        public AddonsTab(Func<string> gameFolder, string dataFolder, Action<string> log)
        {
            this.gameFolder = gameFolder;
            this.dataFolder = dataFolder;
            this.log = log;
            Dock = DockStyle.Fill;
            var refresh = new Button { Text = "Refresh", Dock = DockStyle.Top, Height = 30 };
            refresh.Click += async (s, e) => await Reload();
            Controls.Add(grid);
            Controls.Add(refresh);
        }

        /// <summary>Reads the addon folders again and rebuilds the grid.</summary>
        public async Task Reload()
        {
            foreach (var old in grid.Controls.Cast<Control>().ToArray()) old.Dispose();
            if (!AddonFolder.IsGameFolder(gameFolder())) return;
            var cards = new List<AddonCard>();
            Try(() => cards.AddRange(new AddonLibrary(gameFolder()).List().Select(CreateCard)));
            grid.Controls.AddRange(cards.ToArray());
            await LoadDetails(cards.Where(card => card.Addon.Id != null).ToList());
        }

        private AddonCard CreateCard(InstalledAddon addon) => new AddonCard(
            addon,
            () => Change(() => new AddonLibrary(gameFolder()).SetEnabled(addon, !addon.Enabled)),
            () => Uninstall(addon));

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
        }

        private async Task LoadDetails(List<AddonCard> cards)
        {
            if (cards.Count == 0) return;
            try
            {
                var ids = cards.Select(card => card.Addon.Id).Distinct().ToList();
                var details = await Task.Run(() => Workshop.GetDetails(ids));
                var cache = new PreviewCache(dataFolder);
                foreach (var card in cards)
                {
                    Workshop.Item item;
                    if (!details.TryGetValue(card.Addon.Id, out item)) continue;
                    var file = await Task.Run(() => cache.Get(card.Addon.Id, item.PreviewUrl));
                    // A newer reload disposes the cards this one was filling.
                    if (card.IsDisposed) return;
                    card.ShowDetails(item.Title, file);
                }
            }
            catch (WebException error) { log("Could not load addon details: " + error.Message); }
            catch (SerializationException error) { log("Could not read addon details: " + error.Message); }
            catch (IOException error) { log("Could not save a picture: " + error.Message); }
        }
    }
}
