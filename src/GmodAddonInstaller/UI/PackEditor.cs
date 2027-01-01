using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using GmodAddonInstaller.Core;

namespace GmodAddonInstaller.UI
{
    /// <summary>Creates or changes a pack by clicking addon pictures.</summary>
    internal sealed class PackEditor : UserControl
    {
        private readonly TextBox name = new TextBox { Width = 240, Margin = new Padding(3, 10, 12, 3) };
        private readonly Label summary = new Label { AutoSize = true, Margin = new Padding(12, 14, 3, 3) };
        private readonly SmoothPanel grid = new SmoothPanel();
        private readonly Catalog catalog;
        private string[] missing = new string[0];

        public PackEditor(Catalog catalog, Action<Pack> save, Action cancel)
        {
            this.catalog = catalog;
            Dock = DockStyle.Fill;
            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
            var accept = Theme.Button("Save pack", true);
            var back = Theme.Button("Cancel");
            accept.Click += (s, e) => save(new Pack { Name = name.Text.Trim(), Addons = Selected().Concat(missing).ToArray() });
            back.Click += (s, e) => cancel();
            bar.Controls.AddRange(new Control[] { new Label { Text = "Pack name", AutoSize = true, Margin = new Padding(3, 14, 3, 3) }, name, accept, back, summary });
            var hint = new Label { Text = "Click the addons that belong to this pack.", Dock = DockStyle.Top, Height = 26, ForeColor = Theme.Muted };
            Controls.AddRange(new Control[] { grid, hint, bar });
        }

        /// <summary>Shows the installed addons with those of the pack selected.</summary>
        public Task Open(Pack pack, List<InstalledAddon> installed)
        {
            name.Text = pack?.Name ?? "";
            var wanted = new HashSet<string>(pack?.Addons ?? new string[0], StringComparer.OrdinalIgnoreCase);
            // Missing addons are kept, so that editing does not drop them from the pack.
            missing = wanted.Except(installed.Select(a => a.Name), StringComparer.OrdinalIgnoreCase).ToArray();
            foreach (var old in grid.Controls.Cast<Control>().ToArray()) old.Dispose();
            var cards = installed.Select(a => new AddonCard(a, Toggle, null) { Selected = wanted.Contains(a.Name) }).ToList();
            grid.Controls.AddRange(cards.ToArray());
            Theme.Apply(this);
            Count();
            return catalog.Fill(cards);
        }

        private IEnumerable<string> Selected() =>
            grid.Controls.OfType<AddonCard>().Where(c => c.Selected).Select(c => c.Addon.Name);

        private void Toggle(AddonCard card)
        {
            card.Selected = !card.Selected;
            Count();
        }

        private void Count() => summary.Text = Selected().Count() + " selected"
            + (missing.Length == 0 ? "" : ", " + missing.Length + " not installed");
    }
}
