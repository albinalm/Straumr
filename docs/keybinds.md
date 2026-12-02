# Keybindings

Every key Straumr reacts to is a named action, and every action can be rebound. Pick a preset for the overall feel, then override the handful of actions you want moved.

The bindings also cover the CLI's interactive prompts, so a choice made here follows you into `straumr create auth`, not only into the terminal UI.

## Choose a preset

Presets are `vim` (the default), `emacs`, `commander`, and `client`. Each one is complete in its own idiom: every action has a key chosen for that preset, and none of them falls back to a vim key. Only the universal keys — `Enter`, `Escape`, `Tab`, the arrows, `Home`/`End`, `PageUp`/`PageDown`, `Delete`, `Backspace`, `Space`, `F1`, `Ctrl+c`, `Ctrl+s` and a few more — are shared.

```toml
keybind-preset = "emacs"
```

- **vim** — bare letters. `j`/`k` to move, `h`/`l` between panes, `g`/`G` for top and bottom, `/` to filter, `:` for the command prompt, `y` copies, `Ctrl+h`/`j`/`k`/`l` resize.
- **emacs** — Emacs navigation with Magit and Dired letters for actions. `Ctrl+n`/`Ctrl+p` to move, `Ctrl+f`/`Ctrl+b` between panes, `Ctrl+s` to filter, `Ctrl+g` to back out of anything, `Alt+x` for the command prompt. The mnemonic letters stay — `c` creates, `e` edits, `d` deletes, `s` sends, `x` exports, `i` imports, `v` views — but vim-only ones do not: `Alt+w` copies, as it does in Emacs, `Alt+c` copies to another workspace, and `Alt` plus an arrow resizes.
- **commander** — Far Manager and Midnight Commander, so no bare letters at all. `F1` lists the keys, `F2` saves, `F3` views, `F4` edits, `F5` copies, `F6` sends, `F7` creates, `F8` deletes, `F9` opens the command prompt. `Shift` and `Alt` with a function key cover the rest — `Shift+F4` edits as JSON, `Shift+F1` and `Shift+F2` export and import, as Far's archive keys do — and `Ctrl` plus an arrow resizes. Desktop environments claim some `Alt`+function keys for themselves (GNOME takes `Alt+F1` and `Alt+F7`); rebind an action if its key seems ignored.
- **client** — what a graphical API client such as Postman, Insomnia or VS Code trains into your fingers, again with no bare letters. `F1` lists the keys, `F2` edits, `Ctrl+r` sends, `Ctrl+n` creates, `Ctrl+d` duplicates, `Delete` deletes, `Ctrl+f` finds, `Ctrl+o` imports, `Ctrl+c` copies from a body or headers pane, `Ctrl+Shift` plus an arrow resizes, and `Alt` letters work like menu accelerators for everything else.

All presets use the same navigation rules:

- **Up and down** moves through whatever is in front of you: list rows, headers, and the fields of an editor alike. Vim uses `j`/`k`, Emacs uses `Ctrl+n`/`Ctrl+p`, and commander and client use `Down`/`Up`. Arrow keys work in every preset. At the end of a list inside an editor, the same key carries on to the next field.
- **Left and right** moves between panes on a screen. In the v2 layout it steps through them in panel-number order, so on the Requests screen it goes list, response, log, request by default; `panes.requests` in `settings.toml` changes that order and the numbers with it. Vim uses `h`/`l`, Emacs uses `Ctrl+b`/`Ctrl+f`, and the arrow keys work in every preset.
- **Panel numbers** (v2 layout) jump straight to a panel: the number in its border, `[1]` to `[4]`. Vim uses `1`–`4`, and the other presets use `Alt+1`–`Alt+4`. While you type in a filter or the prompt, digits stay text.
- **Find, keys and workspaces** work in both layouts. `Straumr.Find` searches every request, auth, variable, secret and workspace by name or URL, and opens the one you pick. `Straumr.Shortcuts` lists every key the focused pane and the app answer to; `Enter` runs the selected one. `Straumr.SwitchWorkspace` picks the active workspace.
- **Zoom** (v2 layout) grows the focused detail panel: once to three quarters of the column, again to the whole screen, a third time back. `Request.Fullscreen` is v1 only, where there is no zoom: it opens the response on its own screen.
- **`Tab` and `Shift+Tab`** switch tabs — **Body**, **Headers**, **Params** — in whichever pane or editor has focus. `Ctrl+PageDown` and `Ctrl+PageUp` do the same.
- **`Enter`** edits. Landing on a field only selects it. `Enter` opens a popup for that one value; a list such as the headers opens a popup for its row; a body opens your `$EDITOR`; a switch flips.
- **Inside a popup** — an edit box, a pick list, a confirmation — `Tab` moves forward through everything in it, fields and buttons alike, and `Shift+Tab` moves back. In a pick list they move through the options. `Enter` selects what has focus, and `Escape` closes the popup.

The footer shows the actions for the current focus. In the v2 layout it stays on one row: when the actions do not fit, it ends in `more`, and `Straumr.MoreHints` unfolds the full list until you press it again. The command prompt and file-browser location input use `Tab` for completion, as shown in their hints.

By default, `Enter` and `Space` activate the selected row on a focused list. That means use a workspace, edit a resource, open a browser folder, or choose an onboarding option. `c` creates or adds, `e` edits, and `d` deletes or removes the focused item, including within editors and the file browser. Commander uses `F7`, `F4` and `F8`, and client uses `Ctrl+n`, `F2` and `Delete`. These are separate actions, so each key can be changed or disabled independently.

## Override single actions

Add a `[keybinds]` table to `~/.straumr/settings.toml`. Quote the action name — the dots are part of it.

```toml
keybind-preset = "vim"

[keybinds]
"Request.Send" = "Ctrl+r"
"Editor.Save" = "F2"
"Straumr.Interrupt" = "none"
```

An override is applied on top of the preset. `"none"` disables an action; `"default"`, or removing the line, restores it. An unknown action name or an unparsable key is reported when settings load, and that one line falls back to its default — the rest of the file still applies.

Straumr reloads settings when you close the editor you opened with `:settings`. A keybinding change rebuilds the interface in place, so the new keys are live immediately.

## Writing a key

A binding is an optional run of modifiers followed by one key, joined with `+`:

```text
s            Ctrl+r          Shift+Tab        Ctrl+Alt+Delete
```

- Modifiers are `Ctrl` (or `Control`), `Alt`, and `Shift`, in any order, each at most once.
- A single printable character binds that character. Only the movement actions — `First`/`Last` and `Top`/`Bottom` — tell an uppercase letter from its lowercase, which is how the vim preset gets both `g` and `G`. Every other action treats `s` and `S` as the same key, so bind those in lowercase.
- Named keys are `Enter`, `Escape`, `Tab`, `Backspace`, `Delete`, `Insert`, `Home`, `End`, `Up`, `Down`, `Left`, `Right`, `PageUp`, `PageDown`, and `F1`–`F12`. `Esc` and `Return` are accepted as spellings of `Escape` and `Enter`.
- `Space` and `Plus` name the two characters you cannot write directly.

Key and modifier names ignore case; letters do not. A capital letter means `Shift`, with or without `Ctrl` or `Alt`: `G` is `Shift+g`, and `Ctrl+S` is `Ctrl+S`, which you can still write out. Hints and these docs always use the short form — `Ctrl+r`, `s`, `G`, `Ctrl+S` — and spell `Shift` only on keys that have no capital, such as `Shift+Tab` or `Shift+F4`.

Terminals differ in what they can deliver. `Ctrl` with a capital letter, and some `Alt` combinations, never reach a terminal application on many setups — if a binding seems ignored, try it in lowercase first.

## Every action

`·` means the preset uses the same universal key as vim. `none` means the action has no key in that preset. Every other cell names the key that preset uses.


### Global

| Action | vim | emacs | commander | client |
| --- | --- | --- | --- | --- |
| `Straumr.OpenCommandPrompt` | `:` | `Alt+x` | `F9` | `Ctrl+p` |
| `Straumr.Interrupt` | `Ctrl+c` | · | · | · |
| `Straumr.Shortcuts` | `?` | `?` | `F1` | `F1` |
| `Straumr.NextTab` | `Tab` | · | · | · |
| `Straumr.NextTabAlternate` | `Ctrl+PageDown` | · | · | · |
| `Straumr.PreviousTab` | `Shift+Tab` | · | · | · |
| `Straumr.PreviousTabAlternate` | `Ctrl+PageUp` | · | · | · |
| `Straumr.NextPane` | `l` | `Ctrl+f` | `Right` | `Right` |
| `Straumr.NextPaneAlternate` | `Right` | · | none | none |
| `Straumr.PreviousPane` | `h` | `Ctrl+b` | `Left` | `Left` |
| `Straumr.PreviousPaneAlternate` | `Left` | · | none | none |
| `Straumr.FocusPanel1` | `1` | `Alt+1` | `Alt+1` | `Alt+1` |
| `Straumr.FocusPanel2` | `2` | `Alt+2` | `Alt+2` | `Alt+2` |
| `Straumr.FocusPanel3` | `3` | `Alt+3` | `Alt+3` | `Alt+3` |
| `Straumr.FocusPanel4` | `4` | `Alt+4` | `Alt+4` | `Alt+4` |
| `Straumr.Zoom` | `z` | `Alt+z` | `Shift+F3` | `Alt+z` |
| `Straumr.Find` | `f` | `Alt+g` | `Alt+F7` | `Ctrl+k` |
| `Straumr.SwitchWorkspace` | `w` | `Alt+o` | `Alt+F1` | `Alt+w` |
| `Straumr.MoreHints` | `m` | `Alt+m` | `Shift+F9` | `Alt+m` |
| `Straumr.NextField` | `Tab` | · | · | · |
| `Straumr.PreviousField` | `Shift+Tab` | · | · | · |

`Straumr.NextField` and `Straumr.PreviousField` move through the fields, buttons, and pick-list options of a popup. Existing overrides for `Straumr.FocusNext` and `Straumr.FocusPreviousTab` also apply here. On screens and in editors, `Tab` switches tabs. In quick start it steps between a card's content and its buttons.

### Command prompt

| Action | vim | emacs | commander | client |
| --- | --- | --- | --- | --- |
| `CommandPrompt.Accept` | `Enter` | · | · | · |
| `CommandPrompt.Cancel` | `Escape` | `Ctrl+g` | · | · |
| `CommandPrompt.Complete` | `Tab` | · | · | · |
| `CommandPrompt.HistoryPrevious` | `Up` | · | · | · |
| `CommandPrompt.HistoryNext` | `Down` | · | · | · |

### Lists, scrolling, and filtering

The request preview's **Variables & Secrets** pane uses `ResourceList` navigation actions. `ResourceList.Activate` and `ResourceList.ActivateAlternate` appear as **Go to**, opening the selected secret or workspace variable form, including creation for a missing reference.

| Action | vim | emacs | commander | client |
| --- | --- | --- | --- | --- |
| `ResourceList.Next` | `j` | `Ctrl+n` | `Down` | `Down` |
| `ResourceList.Previous` | `k` | `Ctrl+p` | `Up` | `Up` |
| `ResourceList.First` | `g` | `Home` | `Home` | `Home` |
| `ResourceList.Last` | `G` | `End` | `End` | `End` |
| `ResourceList.Activate` | `Enter` | · | · | · |
| `ResourceList.ActivateAlternate` | `Space` | · | · | · |
| `ResourceList.Up` | `Up` | · | · | · |
| `ResourceList.Down` | `Down` | · | · | · |
| `ResourceList.Home` | `Home` | · | · | · |
| `ResourceList.End` | `End` | · | · | · |
| `ResourceList.PageUp` | `PageUp` | · | · | · |
| `ResourceList.PageDown` | `PageDown` | `Ctrl+v` | · | · |
| `ScrollableContent.Next` | `j` | `Ctrl+n` | `Down` | `Down` |
| `ScrollableContent.Previous` | `k` | `Ctrl+p` | `Up` | `Up` |
| `ScrollableContent.Top` | `g` | `Home` | `Home` | `Home` |
| `ScrollableContent.Bottom` | `G` | `End` | `End` | `End` |
| `ScrollableContent.Up` | `Up` | · | · | · |
| `ScrollableContent.Down` | `Down` | · | · | · |
| `ScrollableContent.Home` | `Home` | · | · | · |
| `ScrollableContent.End` | `End` | · | · | · |
| `ScrollableContent.PageUp` | `PageUp` | · | · | · |
| `ScrollableContent.PageDown` | `PageDown` | `Ctrl+v` | · | · |
| `Select.Next` | `j` | `Ctrl+n` | `Down` | `Down` |
| `Select.Previous` | `k` | `Ctrl+p` | `Up` | `Up` |
| `Select.First` | `g` | `Home` | `Home` | `Home` |
| `Select.Last` | `G` | `End` | `End` | `End` |
| `ResourceFilter.Open` | `/` | `Ctrl+s` | `Ctrl+s` | `Ctrl+f` |
| `ResourceFilter.Accept` | `Enter` | · | · | · |
| `ResourceFilter.Cancel` | `Escape` | `Ctrl+g` | · | · |

### Panes and tabs

| Action | vim | emacs | commander | client |
| --- | --- | --- | --- | --- |
| `ResourceScreen.ResizeLeft` | `Ctrl+h` | `Alt+Left` | `Ctrl+Left` | `Ctrl+Shift+Left` |
| `ResourceScreen.ResizeRight` | `Ctrl+l` | `Alt+Right` | `Ctrl+Right` | `Ctrl+Shift+Right` |
| `ResourceScreen.ResizeUp` | `Ctrl+k` | `Alt+Up` | `Ctrl+Up` | `Ctrl+Shift+Up` |
| `ResourceScreen.ResizeDown` | `Ctrl+j` | `Alt+Down` | `Ctrl+Down` | `Ctrl+Shift+Down` |

### Workspaces

| Action | vim | emacs | commander | client |
| --- | --- | --- | --- | --- |
| `Workspace.Create` | `c` | `c` | `F7` | `Ctrl+n` |
| `Workspace.Edit` | `e` | `e` | `F4` | `F2` |
| `Workspace.Copy` | `y` | `Alt+w` | `F5` | `Ctrl+d` |
| `Workspace.Delete` | `d` | `d` | `F8` | `Delete` |
| `Workspace.Import` | `i` | `i` | `Shift+F2` | `Ctrl+o` |
| `Workspace.Export` | `x` | `x` | `Shift+F1` | `Alt+x` |

### Requests

| Action | vim | emacs | commander | client |
| --- | --- | --- | --- | --- |
| `Request.New` | `c` | `c` | `F7` | `Ctrl+n` |
| `Request.Edit` | `e` | `e` | `F4` | `F2` |
| `Request.Copy` | `y` | `Alt+w` | `F5` | `Ctrl+d` |
| `Request.CopyToWorkspace` | `Ctrl+y` | `Alt+c` | `Shift+F5` | `Ctrl+D` |
| `Request.Delete` | `d` | `d` | `F8` | `Delete` |
| `Request.EditJson` | `Ctrl+e` | `Ctrl+e` | `Shift+F4` | `Ctrl+e` |
| `Request.Send` | `s` | `s` | `F6` | `Ctrl+r` |
| `Request.Fullscreen` (v1) | `v` | `v` | `F3` | `Alt+v` |
| `Request.EditBody` | `e` | `e` | `F4` | `F2` |
| `Request.Export` | `x` | `x` | `Shift+F1` | `Alt+x` |

### Auths

| Action | vim | emacs | commander | client |
| --- | --- | --- | --- | --- |
| `Auth.New` | `c` | `c` | `F7` | `Ctrl+n` |
| `Auth.Edit` | `e` | `e` | `F4` | `F2` |
| `Auth.Copy` | `y` | `Alt+w` | `F5` | `Ctrl+d` |
| `Auth.CopyToWorkspace` | `Ctrl+y` | `Alt+c` | `Shift+F5` | `Ctrl+D` |
| `Auth.Delete` | `d` | `d` | `F8` | `Delete` |
| `Auth.EditJson` | `Ctrl+e` | `Ctrl+e` | `Shift+F4` | `Ctrl+e` |
| `Auth.Send` | `s` | `s` | `F6` | `Ctrl+r` |
| `Auth.Cancel` | `Escape` | `Ctrl+g` | · | · |
| `Auth.ExtractHelp` | `i` | `i` | none | none |
| `Auth.ExtractHelp.Function` | `F1` | · | · | · |

### Variables

| Action | vim | emacs | commander | client |
| --- | --- | --- | --- | --- |
| `Variable.New` | `c` | `c` | `F7` | `Ctrl+n` |
| `Variable.Fetch` | `s` | `s` | `F6` | `Ctrl+r` |
| `Variable.Edit` | `e` | `e` | `F4` | `F2` |
| `Variable.Copy` | `y` | `Alt+w` | `F5` | `Ctrl+d` |
| `Variable.CopyToWorkspace` | `Ctrl+y` | `Alt+c` | `Shift+F5` | `Ctrl+D` |
| `Variable.Delete` | `d` | `d` | `F8` | `Delete` |
| `Variable.EditJson` | `Ctrl+e` | `Ctrl+e` | `Shift+F4` | `Ctrl+e` |

### Secrets

| Action | vim | emacs | commander | client |
| --- | --- | --- | --- | --- |
| `Secret.New` | `c` | `c` | `F7` | `Ctrl+n` |
| `Secret.Edit` | `e` | `e` | `F4` | `F2` |
| `Secret.Copy` | `y` | `Alt+w` | `F5` | `Ctrl+d` |
| `Secret.Delete` | `d` | `d` | `F8` | `Delete` |
| `Secret.EditJson` | `Ctrl+e` | `Ctrl+e` | `Shift+F4` | `Ctrl+e` |

### Responses

| Action | vim | emacs | commander | client |
| --- | --- | --- | --- | --- |
| `Response.Send` | `s` | `s` | `F6` | `Ctrl+r` |
| `Response.Cancel` | `Escape` | `Ctrl+g` | · | · |
| `Response.Back` | `Escape` | `Ctrl+g` | · | · |
| `ResponseBody.Format` | `b` | `b` | `Ctrl+b` | `Ctrl+b` |
| `ResponseBody.Highlight` | `c` | `c` | `Alt+h` | `Alt+h` |
| `ResponseBody.Copy` | `y` | `Alt+w` | `F5` | `Ctrl+c` |
| `ResponseBody.Open` | `e` | `e` | `Shift+F4` | `Ctrl+e` |
| `ResponseBody.Tree` | `t` | `t` | `Ctrl+t` | `Alt+t` |
| `ResponseBody.CopyPath` | `Y` | `w` | `Ctrl+Insert` | `Alt+c` |
| `ResponseBody.Query` | `/` | `Ctrl+s` | `Ctrl+s` | `Ctrl+f` |
| `Response.Older` | `[` | `Alt+p` | `Alt+Left` | `Alt+Left` |
| `Response.Newer` | `]` | `Alt+n` | `Alt+Right` | `Alt+Right` |
| `Response.MarkDiff` | `D` | `=` | `Alt+d` | `Alt+d` |
| `JsonTree.ExpandAll` | `Plus` | · | · | · |
| `JsonTree.CollapseAll` | `-` | · | · | · |
| `Headers.Copy` | `y` | `Alt+w` | `F5` | `Ctrl+c` |
| `Headers.Expand` | `e` | `e` | `Alt+e` | `Alt+e` |

In the v2 layout a JSON response body opens as a tree. It moves with the list keys, `Enter` or `Space` folds a node, and `JsonTree.ExpandAll` and `JsonTree.CollapseAll` open or close everything under the selected object or array; on a plain value they act on the object or array that holds it, and collapsing moves the selection there. `+` and `-` are unshifted keys on Nordic and German layouts as well as US ones (where `+` is `Shift+=`, which also works). In the tree, `ResponseBody.Copy` copies the selected value and `ResponseBody.CopyPath` its path. `ResponseBody.Tree` switches between the tree and the text, and `ResponseBody.Query` uses each preset's filter key, so "filter what has focus" holds for the body too.

A headers tab moves by header rather than by line, so `ResourceList.Next`, `Previous`, `First`, and `Last` drive it — the same keys that move any list. `Headers.Copy` copies the selected header's value, and `Headers.Expand` unfolds a value too long for one line.

### Editing fields

`EditorField` actions open the popup for a single-value field — a name, a URL, a method. `ContentField` actions open a body in `$EDITOR`. In an editor, `ResourceList.Next` and `ResourceList.Previous` (and the arrow keys) move between fields.

| Action | vim | emacs | commander | client |
| --- | --- | --- | --- | --- |
| `Editor.Save` | `Ctrl+s` | · | `F2` | · |
| `Editor.SaveAndClose` | `Ctrl+S` | · | `Shift+F2` | · |
| `Editor.Close` | `Escape` | `Ctrl+g` | · | · |
| `EditorField.Activate` | `Enter` | · | · | · |
| `EditorField.ActivateAlternate` | `Space` | · | · | · |
| `EditorField.Edit` | `e` | `e` | `F4` | `F2` |
| `ContentField.Edit` | `e` | `e` | `F4` | `F2` |
| `ContentField.Activate` | `Enter` | · | · | · |
| `ContentField.ActivateAlternate` | `Space` | · | · | · |
| `ContentField.Edit.Control` | `Ctrl+e` | `Ctrl+e` | `Shift+F4` | `Ctrl+e` |
| `KeyValueField.Add` | `c` | `c` | `F7` | `Ctrl+n` |
| `KeyValueField.Edit` | `e` | `e` | `F4` | `F2` |
| `KeyValueField.Remove` | `d` | `d` | `F8` | `Delete` |
| `SecretSuggestions.Next` | `Down` | · | · | · |
| `SecretSuggestions.Previous` | `Up` | · | · | · |
| `SecretSuggestions.Insert` | `Enter` | · | · | · |
| `SecretSuggestions.Dismiss` | `Escape` | `Ctrl+g` | · | · |

### Dialogs

| Action | vim | emacs | commander | client |
| --- | --- | --- | --- | --- |
| `StraumrDialog.Cancel` | `Escape` | `Ctrl+g` | · | · |
| `ConfirmDialog.Cancel` | `Escape` | `Ctrl+g` | · | · |
| `TextPromptDialog.Submit` | `Enter` | · | · | · |
| `KeyValuePairDialog.Submit` | `Enter` | · | · | · |
| `WorkspaceFormDialog.Submit` | `Enter` | · | · | · |
| `BrowserDialog.Up` | `Backspace` | · | · | · |
| `BrowserDialog.Select` | `s` | `s` | `Insert` | `Alt+s` |
| `BrowserDialog.Select.Current` | `Ctrl+Enter` | · | · | · |
| `BrowserDialog.New` | `c` | `c` | `F7` | `Ctrl+n` |
| `BrowserDialog.Rename` | `e` | `e` | `F4` | `F2` |
| `BrowserDialog.Delete` | `d` | `d` | `F8` | `Delete` |
| `BrowserDialog.Cancel` | `Escape` | `Ctrl+g` | · | · |
| `BrowserDialog.Location` | `Ctrl+l` | · | · | · |
| `BrowserDialog.Location.Go` | `Enter` | · | · | · |
| `BrowserDialog.Location.Cancel` | `Escape` | `Ctrl+g` | · | · |
| `BrowserDialog.Location.Complete` | `Tab` | · | · | · |

### Quick start

Quick start has no actions of its own; it follows the same rules as the rest of the app. A card reads as one column: up and down move through its items and carry on past the last one to **Back** and **Next**, and back up again. `Tab` and `Shift+Tab` step between the content, **Back**, and **Next**. `Enter` chooses or presses. Its screen command examples show the active command prompt key.

### CLI prompts

| Action | vim | emacs | commander | client |
| --- | --- | --- | --- | --- |
| `Cli.Cancel` | `Escape` | `Ctrl+g` | · | · |
| `Cli.Next` | `j` | `Ctrl+n` | `Down` | `Down` |
| `Cli.NextUpper` | `J` | none | none | none |
| `Cli.Previous` | `k` | `Ctrl+p` | `Up` | `Up` |
| `Cli.PreviousUpper` | `K` | none | none | none |
| `Cli.First` | `g` | `Home` | `Home` | `Home` |
| `Cli.Last` | `G` | `End` | `End` | `End` |
| `Cli.Search` | `/` | `Ctrl+s` | `Ctrl+s` | `Ctrl+f` |

The same action name can be bound in several places — `Request.Edit` and `Workspace.Edit` are separate actions so you can move one without moving the other, and the presets change them together.
