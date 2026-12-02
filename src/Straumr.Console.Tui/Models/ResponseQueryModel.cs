using Straumr.Core.Enums;

namespace Straumr.Console.Tui.Models;

internal sealed record ResponseQueryModel(ExtractionSource Source, string Expression, string Value);
