using Tomlyn.Serialization;

namespace Straumr.Core.Models;

public sealed class StraumrPaneSettings
{
    [TomlPropertyName("requests")]
    public List<string>? Requests { get; set; }
}
