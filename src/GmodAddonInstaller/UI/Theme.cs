using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;

namespace GmodAddonInstaller.UI
{
    /// <summary>Colors of the light and dark themes.</summary>
    internal static class Theme
    {
        private static Color[] palette = Palette(true);

        public static Color Background => palette[0];
        public static Color Surface => palette[1];
        public static Color Field => palette[2];
        public static Color Accent => palette[3];
        public static Color Text => palette[4];
        public static Color Muted => palette[5];
        public static Color OnAccent => Color.White;

        /// <summary>Switches to "Light", "Dark" or the Windows preference, and recolors a window.</summary>
        public static void Use(string mode, Control window)
        {
            var old = palette;
            palette = Palette(mode == "Dark" || (mode != "Light" && SystemIsDark()));
            Recolor(window, old);
        }

        /// <summary>Creates a flat button.</summary>
        public static Button Button(string text, bool primary = false)
        {
            var button = new Button { Text = text, AutoSize = true, FlatStyle = FlatStyle.Flat, MinimumSize = new Size(90, 32), BackColor = primary ? Accent : Field, ForeColor = primary ? OnAccent : Text };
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
            }
            foreach (Control child in root.Controls) Apply(child);
        }

        private static Color[] Palette(bool dark) => dark
            ? new[] { Color.FromArgb(24, 26, 31), Color.FromArgb(36, 39, 46), Color.FromArgb(48, 52, 61), Color.FromArgb(45, 125, 220), Color.FromArgb(232, 234, 237), Color.FromArgb(150, 156, 168) }
            : new[] { Color.FromArgb(243, 244, 246), Color.FromArgb(255, 255, 255), Color.FromArgb(226, 229, 234), Color.FromArgb(37, 110, 205), Color.FromArgb(28, 30, 34), Color.FromArgb(95, 101, 112) };

        private static bool SystemIsDark()
        {
            const string key = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
            return Registry.GetValue(key, "AppsUseLightTheme", 1) is int light && light == 0;
        }

        private static void Recolor(Control control, Color[] old)
        {
            var back = control.BackColor;
            var fore = control.ForeColor;
            for (var i = 0; i < 4; i++)
                if (back.ToArgb() == old[i].ToArgb()) { control.BackColor = palette[i]; break; }
            for (var i = 4; i < 6; i++)
                if (fore.ToArgb() == old[i].ToArgb()) { control.ForeColor = palette[i]; break; }
            foreach (Control child in control.Controls) Recolor(child, old);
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
