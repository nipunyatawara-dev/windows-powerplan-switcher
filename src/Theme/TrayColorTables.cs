using System.Drawing;
using System.Windows.Forms;

namespace PowerPlanSwitcher.Theme
{
    // Theme-driven ToolStrip ColorTable and cached shared renderers for tray & popup menus
    public class PaletteColorTable : ProfessionalColorTable
    {
        private readonly ThemePalette palette;

        public PaletteColorTable(ThemePalette palette)
        {
            this.palette = palette;
        }

        public override Color ToolStripDropDownBackground { get { return palette.TrayBackground; } }
        public override Color ImageMarginGradientBegin { get { return palette.TrayBackground; } }
        public override Color ImageMarginGradientMiddle { get { return palette.TrayBackground; } }
        public override Color ImageMarginGradientEnd { get { return palette.TrayBackground; } }
        public override Color MenuBorder { get { return palette.TrayBorder; } }
        public override Color MenuItemBorder { get { return palette.TrayItemBorder; } }
        public override Color MenuItemSelected { get { return palette.TrayItemSelected; } }
        public override Color MenuItemSelectedGradientBegin { get { return palette.TrayItemSelected; } }
        public override Color MenuItemSelectedGradientEnd { get { return palette.TrayItemSelected; } }
        public override Color MenuItemPressedGradientBegin { get { return palette.TrayBackground; } }
        public override Color MenuItemPressedGradientEnd { get { return palette.TrayBackground; } }
        public override Color SeparatorDark { get { return palette.TraySeparator; } }
    }

    public class DarkColorTable : PaletteColorTable
    {
        public DarkColorTable() : base(ThemePalette.Dark) { }
    }

    public class LightColorTable : PaletteColorTable
    {
        public LightColorTable() : base(ThemePalette.Light) { }
    }

    public static class TrayRenderers
    {
        private static ToolStripProfessionalRenderer darkRenderer;
        private static ToolStripProfessionalRenderer lightRenderer;

        public static ToolStripProfessionalRenderer Get(bool lightMode)
        {
            if (lightMode)
            {
                return lightRenderer ?? (lightRenderer = new ToolStripProfessionalRenderer(new LightColorTable()));
            }
            return darkRenderer ?? (darkRenderer = new ToolStripProfessionalRenderer(new DarkColorTable()));
        }
    }
}
