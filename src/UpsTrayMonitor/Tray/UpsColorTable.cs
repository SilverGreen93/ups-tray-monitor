using System.Drawing;
using System.Windows.Forms;

namespace UpSTrayMonitor.Tray;

/// <summary>Professional renderer colors that follow the Windows application theme.</summary>
internal sealed class UpsColorTable : ProfessionalColorTable
{
    public override Color ToolStripDropDownBackground => UpsPresentation.WindowBackground;
    public override Color MenuBorder => UpsPresentation.CardBackground;
    public override Color MenuItemBorder => UpsPresentation.CardBackground;
    public override Color MenuItemSelected => UpsPresentation.CardBackground;
    public override Color MenuItemSelectedGradientBegin => UpsPresentation.CardBackground;
    public override Color MenuItemSelectedGradientEnd => UpsPresentation.CardBackground;
    public override Color MenuItemPressedGradientBegin => UpsPresentation.CardBackground;
    public override Color MenuItemPressedGradientMiddle => UpsPresentation.CardBackground;
    public override Color MenuItemPressedGradientEnd => UpsPresentation.CardBackground;
    public override Color ImageMarginGradientBegin => UpsPresentation.WindowBackground;
    public override Color ImageMarginGradientMiddle => UpsPresentation.WindowBackground;
    public override Color ImageMarginGradientEnd => UpsPresentation.WindowBackground;
    public override Color SeparatorDark => UpsPresentation.CardBackground;
    public override Color SeparatorLight => UpsPresentation.CardBackground;
    public override Color ToolStripBorder => UpsPresentation.CardBackground;
}
