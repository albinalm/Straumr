using XenoAtom.Terminal.UI;
using XenoAtom.Terminal.UI.Styling;

namespace Straumr.Console.Tui.Screens.Components.Chrome;

internal static class ChromeDrawing
{
    public static Style Ink(Color color, TextStyle textStyle = TextStyle.None) =>
        Style.None.WithForeground(color).WithBackground(StraumrStyleService.Background).WithTextStyle(textStyle);
}
