using Tomlyn.Serialization;

namespace Straumr.Core.Models;

public sealed class StraumrSettings
{

    public const string Template =
        """
        # Straumr settings. Reopen this file any time with `:settings`.
        # Values not written here take the defaults shown in the comments.

        # The theme. Either a built-in or custom name, or a path to a theme file.
        #
        #   "straumr"    the dark blue Straumr palette (default)
        #   "terminal"   follow the terminal's own colours and palette
        #
        # A custom theme name is looked up in ~/.straumr/themes; `.toml` may be omitted:
        #
        #   theme = "mine"
        #
        # A theme file carries only what it wants to be different; everything it leaves out follows
        # the terminal. A whole theme can be three lines:
        #
        #   name = "Mine"
        #   [colors]
        #   brand = "magenta"
        #
        # To start from the dark palette instead, `:theme export straumr` writes it out as a file
        # to copy and change.
        theme = "straumr"

        # The interface layout, and whether it moves. Both normally come from the theme; set them
        # here to keep your choice whichever theme is active.
        #
        #   "v2"   the modern layout: live network stats up top, a slim status line (default)
        #   "v1"   the classic framed layout, with the full key list along the bottom
        #
        #   layout = "v1"
        #
        # false stills every animation: the busy spinner, the message pulse and the transitions. Values
        # that change, like an elapsed time or the network stats, keep updating.
        #
        #   animations = false

        # Named defaults, followed by your individual [keybinds] overrides.
        # Choices: vim (default), emacs, commander, client.
        # keybind-preset = "vim"

        # Absent or false shows the quick start. Run it again with :quickstart.
        # quick-start-completed = false

        [paths]
        # Where a new workspace is offered. Unset, the app suggests nowhere and you pick each time.
        # A leading ~ and environment variables are expanded.
        #
        #   workspaces = "~/code/apis"

        # Where the global secret store lives. Defaults to ~/.straumr/secrets.
        #
        #   secrets = "~/.straumr/secrets"

        [response]
        # What to do with a response body the moment it arrives.
        #
        #   "none"       show it exactly as it was sent (default)
        #   "beautify"   lay it out over indented lines
        #   "minify"     strip it down to one line
        #
        # Beautify and minify cover JSON, XML and HTML. A body of any other kind is shown as it
        # was sent whatever this says, and `b` on a body pane still does it by hand either way.
        # A request's own body preview is always laid out, since it previews what you wrote.
        format = "none"

        # Whether a body is coloured by token: keys, strings, numbers, the literals and the
        # punctuation between them. Straumr reads the kind from the `Content-Type`, falling back
        # to the body itself, and colours JSON, XML, HTML, YAML and form-urlencoded. It applies to
        # the request pane as much as the response. The colours are the theme's `[code]` table.
        # Default: true.
        #
        #   highlight = false
        #
        # `c` on a body pane turns it on and off by hand whatever this says.

        # The size, in KiB, past which a body arrives uncoloured. Colouring walks every line that
        # is drawn, which a body of several megabytes is felt through; past this it is off until
        # `c` asks for it. Default: 256.
        #
        #   highlight-limit = 1024

        # The largest response body, in KiB, that a request file keeps. A sent response is written
        # into the request beside the request itself, so the pane still shows it after a `:refresh`
        # or a restart. One larger than this is kept without its body — the status, the headers and
        # the measurements stay, and the Body page says the body was not saved. 0 keeps nothing.
        # Default: 1024.
        #
        #   store-limit = 4096

        # Whether a JSON body opens in the v2 tree with every level expanded. Off, the tree opens
        # the top level and the objects and arrays directly under it. `+` and `-` expand or
        # collapse everything under the selected node either way. Default: false.
        #
        #   expand-tree = true

        # How many sent responses each request remembers, newest first. The v2 layout steps through
        # them in the Response panel. They are kept in responses/ beside this file, never in the
        # workspace, so a workspace under version control does not collect response bodies. Each
        # one is held to store-limit. 0 keeps no history. Default: 20.
        #
        #   history = 50

        [panes]
        # The order of the panes on the Requests screen in the v2 layout: their numbers, which
        # number key focuses each, and the order the next- and previous-pane keys step through.
        # Name all four once each: list, response, log, request.
        # Default: ["list", "response", "log", "request"].
        #
        #   requests = ["list", "request", "response", "log"]

        [keybinds]
        # Override only the actions you want to change. Everything else keeps its default.
        # Quote action names (the dots are part of the name). Every action, and every preset, is listed at
        # https://github.com/albinalm/Straumr/blob/main/docs/keybinds.md
        #
        #   "Request.Send" = "Ctrl+r"
        #   "Editor.Save" = "F2"
        #   "ResourceList.Next" = "Down"
        # Use "none" to disable a binding, or remove the entry to restore its default.

        """;
    [TomlPropertyName("theme")]
    public string? Theme { get; set; }

    [TomlPropertyName("layout")]
    public string? Layout { get; set; }

    [TomlPropertyName("animations")]
    public bool? Animations { get; set; }

    [TomlPropertyName("keybind-preset")]
    public string? KeybindPreset { get; set; }

    [TomlPropertyName("quick-start-completed")]
    public bool QuickStartCompleted { get; set; }

    [TomlPropertyName("paths")]
    public StraumrPathSettings Paths { get; set; } = new();

    [TomlPropertyName("response")]
    public StraumrResponseSettings Response { get; set; } = new();

    [TomlPropertyName("panes")]
    public StraumrPaneSettings Panes { get; set; } = new();

    [TomlPropertyName("keybinds")]
    public Dictionary<string, string> Keybinds { get; set; } = new(StringComparer.Ordinal);
}
