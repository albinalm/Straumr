namespace Straumr.Console.Tui.Models;

internal readonly record struct ZoomModel(int Panel, PanelZoomLevel Level)
{
    public static readonly ZoomModel None = new(-1, PanelZoomLevel.Normal);

    public ZoomModel Next(int panel) => Panel != panel
        ? new ZoomModel(panel, PanelZoomLevel.Half)
        : Level switch
        {
            PanelZoomLevel.Normal => this with { Level = PanelZoomLevel.Half },
            PanelZoomLevel.Half => this with { Level = PanelZoomLevel.Full },
            _ => None
        };
}
