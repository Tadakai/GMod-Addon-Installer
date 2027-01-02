using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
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
        private readonly Label enabledTitle = SectionTitle();
        private readonly Label disabledTitle = SectionTitle();
        private readonly Dictionary<string, AddonCard> cards = new Dictionary<string, AddonCard>();
        private readonly SelectionBar bar;
        private readonly Func<string> gameFolder;
        private readonly Action<string> log;
        private readonly Catalog catalog;
        private readonly PackStore packs;
        // Set while addons are being selected.
        private Action<string> confirmed;
        private Func<InstalledAddon, bool> selectable;

        public AddonsTab(Func<string> gameFolder, string dataFolder, Thumbnails thumbnails, Action<string> log)
        {
            this.gameFolder = gameFolder;
            this.log = log;
            catalog = new Catalog(dataFolder, thumbnails, log);
            packs = new PackStore(dataFolder);
            bar = new SelectionBar(name => confirmed(name), EndSelection);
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
            await catalog.Fill(cards.Values.ToList(), refresh);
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
            var position = 0;
            Arrange(enabledTitle, "Enabled", addons.Where(x => x.Enabled).ToList(), addons.Count, ref position);
            Arrange(disabledTitle, "Disabled", addons.Where(x => !x.Enabled).ToList(), addons.Count, ref position);
            grid.ResumeLayout();
        }

        // Places a title and its cards, each group starting on its own row.
        private void Arrange(Label title, string name, List<InstalledAddon> group, int total, ref int position)
        {
            title.Text = name + " (" + group.Count + ")";
            title.Visible = total > 0;
            grid.Controls.Add(title);
            grid.Controls.SetChildIndex(title, position++);
            grid.SetFlowBreak(title, true);
            for (var i = 0; i < group.Count; i++)
            {
                AddonCard card;
                if (!cards.TryGetValue(Key(group[i]), out card))
                    grid.Controls.Add(card = cards[Key(group[i])] = new AddonCard(group[i], Clicked, ShowMenu));
                card.Show(group[i]);
                grid.Controls.SetChildIndex(card, position++);
                grid.SetFlowBreak(card, i == group.Count - 1);
            }
        }

        private static Label SectionTitle() => new Label
        {
            AutoSize = true,
            Margin = new Padding(6, 12, 6, 2),
            Font = new Font("Segoe UI", 11f, FontStyle.Bold)
        };

        private string Key(InstalledAddon addon) => gameFolder() + "|" + addon.Name;

        private void ShowMenu(AddonCard card, Point position)
        {
            var addon = card.Addon;
            var menu = new ContextMenuStrip { BackColor = Theme.Field, ForeColor = Theme.Text, ShowImageMargin = false };
            if (addon.Enabled)
                menu.Items.Add("Disable...", null, (s, e) => SelectToDisable(card));
            else
                menu.Items.Add("Enable...", null, (s, e) => SelectToEnable(card));
            menu.Items.Add("Add to pack...", null, (s, e) => Try(() => SelectForPack(card)));
            menu.Items.Add("Uninstall...", null, (s, e) => SelectToUninstall(card));
            // Disposed after the click handlers have run.
            menu.Closed += (s, e) => BeginInvoke(new Action(menu.Dispose));
            menu.Show(position);
        }

        private void SelectToEnable(AddonCard first) => StartSelection(first, "Enable", null,
            addon => !addon.Enabled, name => Enable());

        private void SelectToDisable(AddonCard first) => StartSelection(first, "Disable", null,
            addon => addon.Enabled, name => Disable());

        private void SelectToUninstall(AddonCard first) => StartSelection(first, "Uninstall", null,
            addon => true, name => Uninstall());

        private void SelectForPack(AddonCard first) => StartSelection(first, "Add",
            packs.Load().Select(p => (object)p.Name).ToArray(), addon => true, AddToPack);

        private void StartSelection(AddonCard first, string verb, object[] packNames,
            Func<InstalledAddon, bool> filter, Action<string> action)
        {
            EndSelection();
            bar.Open(verb, packNames);
            selectable = filter;
            confirmed = action;
            Clicked(first);
        }

        private void Clicked(AddonCard card)
        {
            if (confirmed == null || !selectable(card.Addon)) return;
            card.Selected = !card.Selected;
            bar.Count = Selected().Count;
        }

        private List<InstalledAddon> Selected() =>
            cards.Values.Where(c => c.Selected).Select(c => c.Addon).ToList();

        private void Enable()
        {
            var library = new AddonLibrary(gameFolder());
            Finish("Enabled", Selected(), addon => library.SetEnabled(addon, true));
        }

        private void Disable()
        {
            var library = new AddonLibrary(gameFolder());
            Finish("Disabled", Selected(), addon => library.SetEnabled(addon, false));
        }

        private void Uninstall()
        {
            var chosen = Selected();
            var names = string.Join("\n", chosen.Take(10).Select(a => a.Name))
                + (chosen.Count > 10 ? "\n..." : "");
            var answer = MessageBox.Show(this, "Permanently delete " + chosen.Count + " addon(s)?\n\n" + names,
                "Uninstall", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (answer == DialogResult.Yes) Finish("Uninstalled", chosen, new AddonLibrary(gameFolder()).Uninstall);
        }

        private void Finish(string done, List<InstalledAddon> chosen, Action<InstalledAddon> action)
        {
            var errors = AddonLibrary.ForEach(chosen, action);
            foreach (var error in errors) log(error);
            log(done + " " + (chosen.Count - errors.Count) + " addon(s)."
                + (errors.Count == 0 ? "" : " " + errors.Count + " failed, see the debug log."));
            EndSelection();
            Change(() => { });
        }

        private void AddToPack(string name)
        {
            if (name.Length == 0)
            {
                log("Enter a pack name.");
                return;
            }
            var names = Selected().Select(a => a.Name).ToList();
            Try(() =>
            {
                packs.Add(name, names);
                log("Added " + names.Count + " addon(s) to pack: " + name);
                EndSelection();
            });
        }

        private void EndSelection()
        {
            confirmed = null;
            bar.Visible = false;
            foreach (var card in cards.Values) card.Selected = false;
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
