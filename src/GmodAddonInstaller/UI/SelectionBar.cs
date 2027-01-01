using System;
using System.Windows.Forms;

namespace GmodAddonInstaller.UI
{
    /// <summary>Bar shown while addons are being picked for a pack.</summary>
    internal sealed class SelectionBar : FlowLayoutPanel
    {
        private readonly ComboBox pack = new ComboBox { Width = 200, FlatStyle = FlatStyle.Flat, Margin = new Padding(3, 8, 3, 3) };
        private readonly Label hint = new Label { AutoSize = true, Margin = new Padding(3, 12, 3, 3) };
        private string verb;
        private readonly Button add = Theme.Button("Add", true);

        public SelectionBar(Action<string> confirmed, Action cancelled)
        {
            Dock = DockStyle.Top;
            AutoSize = true;
            Visible = false;
            var cancel = Theme.Button("Cancel");
            add.Click += (s, e) => confirmed(pack.Text.Trim());
            cancel.Click += (s, e) => cancelled();
            Controls.Add(hint);
            Controls.AddRange(new Control[] { pack, add, cancel });
        }

        /// <summary>Shows the bar; pack names are given only when adding to a pack.</summary>
        public void Open(string verb, object[] names)
        {
            this.verb = verb;
            pack.Visible = names != null;
            pack.Items.Clear();
            if (names != null) pack.Items.AddRange(names);
            pack.Text = names?.Length > 0 ? names[0].ToString() : "My pack";
            hint.Text = "Click addons to select them." + (names == null ? "" : " Pack:");
            Visible = true;
        }

        public int Count
        {
            set
            {
                add.Text = verb + " " + value;
                add.Enabled = value > 0;
            }
        }
    }
}
