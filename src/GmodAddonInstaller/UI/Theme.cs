using System.Drawing;
using System.Windows.Forms;

namespace GmodAddonInstaller.UI
{
    /// <summary>Colors and styling of the dark theme.</summary>
    internal static class Theme
    {
        public static readonly Color Background = Color.FromArgb(24, 26, 31);
        public static readonly Color Surface = Color.FromArgb(36, 39, 46);
        public static readonly Color Field = Color.FromArgb(48, 52, 61);
        public static readonly Color Text = Color.FromArgb(232, 234, 237);
        public static readonly Color Muted = Color.FromArgb(150, 156, 168);
        public static readonly Color Accent = Color.FromArgb(45, 125, 220);

        /// <summary>Creates a flat button.</summary>
        public static Button Button(string text, bool primary = false)
        {
            var button = new Button { Text = text, AutoSize = true, FlatStyle = FlatStyle.Flat, MinimumSize = new Size(90, 32), BackColor = primary ? Accent : Field, ForeColor = Text };
            button.FlatAppearance.BorderSize = 0;
            return button;
        }

        /// <summary>Colors the inputs and lists inside a control.</summary>
        public static void Apply(Control root)
        {
            if (root is TextBoxBase || root is ListControl)
            {
                root.BackColor = Field;
                root.ForeColor = Text;
                if (root is TextBox box) box.BorderStyle = BorderStyle.FixedSingle;
                if (root is ListBox list) list.BorderStyle = BorderStyle.None;
            }
            foreach (Control child in root.Controls) Apply(child);
        }
    }

    /// <summary>Flow panel that scrolls without flicker.</summary>
    internal sealed class SmoothPanel : FlowLayoutPanel
    {
        public SmoothPanel()
        {
            DoubleBuffered = true;
            AutoScroll = true;
            Dock = DockStyle.Fill;
        }
    }
}
