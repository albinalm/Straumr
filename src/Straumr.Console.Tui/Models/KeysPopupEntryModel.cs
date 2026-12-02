using XenoAtom.Terminal.UI;
using XenoAtom.Terminal.UI.Commands;

namespace Straumr.Console.Tui.Models;

internal sealed record KeysPopupEntryModel(Command Command, Visual Target, string Key, string Label, bool IsGlobal);
