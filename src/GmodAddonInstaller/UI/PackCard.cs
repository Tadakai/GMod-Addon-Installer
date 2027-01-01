using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using GmodAddonInstaller.Core;

namespace GmodAddonInstaller.UI
{
    /// <summary>Card of one pack with a cover made of its first addons.</summary>
    internal sealed class PackCard : Panel
    {
        private const int CoverSize = 4;

        public PackCard(Pack pack, bool active, Action apply, Action edit, Action delete)
        {
            Size = new Size(220, 310);
            Margin = new Padding(8);
            BackColor = Theme.Surface;
            for (var i = 0; i < CoverSize; i++)
            {
                var slot = new PictureBox { Bounds = new Rectangle(10 + i % 2 * 101, 10 + i / 2 * 101, 99, 99), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Theme.Field };
                Covers.Add(slot);
                Controls.Add(slot);
            }
            var count = pack.Addons?.Length ?? 0;
            Controls.Add(new Label { Text = pack.Name, Bounds = new Rectangle(8, 214, 204, 24), Font = new Font("Segoe UI", 11f, FontStyle.Bold), AutoEllipsis = true, UseMnemonic = false });
            Controls.Add(new Label { Text = count + (count == 1 ? " addon" : " addons") + (active ? "  -  Active" : ""), Bounds = new Rectangle(8, 240, 204, 20), ForeColor = Theme.Muted });
            var use = Theme.Button(active ? "Active" : "Apply", !active);
            use.AutoSize = false;
            use.Bounds = new Rectangle(10, 266, 82, 32);
            use.MinimumSize = Size.Empty;
            use.Enabled = !active;
            use.Click += (s, e) => apply();
            var editButton = Small("Edit", 98, 56, edit);
            var remove = Small("Delete", 158, 58, delete);
            Controls.AddRange(new Control[] { use, editButton, remove });
        }

        private static Button Small(string text, int left, int width, Action action)
        {
            var button = Theme.Button(text);
            button.AutoSize = false;
            button.MinimumSize = Size.Empty;
            button.Bounds = new Rectangle(left, 266, width, 32);
            button.Click += (s, e) => action();
            return button;
        }

        /// <summary>Picture slots of the cover.</summary>
        public List<PictureBox> Covers { get; } = new List<PictureBox>();

        /// <summary>Returns the addons of the pack that can provide a cover picture.</summary>
        public static List<InstalledAddon> CoverAddons(Pack pack, IEnumerable<InstalledAddon> installed) =>
            installed.Where(a => a.Id != null && (pack.Addons ?? new string[0]).Contains(a.Name, StringComparer.OrdinalIgnoreCase))
                .Take(CoverSize).ToList();
    }
}
