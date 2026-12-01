# Architecture

Straumr is a .NET 11 solution: a host, two peer terminal frontends, and a core everything else sits on.

| Project | Responsibility |
| --- | --- |
| `Straumr.Console.App` | Builds DI, registers integrations, and dispatches arguments. |
| `Straumr.Console.Cli` | Spectre.Console commands, CLI prompts, editor orchestration, and CLI output. |
| `Straumr.Console.Tui` | XenoAtom.Terminal.UI application, screens, components, themes, and TUI interaction. |
| `Straumr.Console.Shared` | Integration contracts and frontend-neutral editing abstractions. |
| `Straumr.Core` | Models, JSONC persistence, settings/state, workspace/request/auth/variable/secret services, and HTTP execution. |

## Dispatch

`ConsoleIntegrationCatalog` collects the integrations the build includes; `ConsoleIntegrationResolver` picks one per invocation, in order: an explicit integration name or alias (`cli`, `console`, `tui`, `ui`), then an integration that claims the first argument as a command noun, then the integration marked default. The TUI is the default and is `OnlyRunOnEntrypoint`, so a bare `straumr` opens it and any registered noun routes to the CLI.

`IncludeTui=false` drops the TUI project and its `INCLUDE_TUI` define, leaving a CLI-only host. New functionality must not make the CLI depend on TUI registration, and the two variants build to separate output trees so switching between them never needs a clean.

## Where behavior lives

Core services are the boundary for persistent data and application behavior. Frontends may format, prompt, and hold interaction state; they do not duplicate request sending, reference resolution, auth, or storage. `StraumrRequestService` performs send-time resolution and HTTP dispatch, `StraumrAuthService` owns OAuth and custom auth, and workspace import/export is zip-based `.straumrpak` handling in `StraumrWorkspaceService`.

`StraumrRequestService` resolves `{{...}}` in one pass over the original text, so a substituted value is never rescanned; a token whose name starts with `secret:` reads the global secret store and every other token reads the sending workspace's variables. That is also why a variable name may not start with `secret:`. `CustomAuthConfig.ApplyHeaderTemplate` owns `{{value}}` as the fetched token's slot, so that one name is reserved in that one field — the resolver and both reference scanners skip it there.

Overlays are not free in `XenoAtom.Terminal.UI`: every `Popup` reports `IsModal`, so opening one makes it the focus scope and `EnsureFocusInScope` pulls focus off whatever anchored it. Anything that must keep the caret where it is — the `{{` suggestion box under a `FormTextBox` — renders inline in the field layout instead, and gates visibility on the input's `HasFocus`. Gestures are resolved before `OnKeyDown`, walking commands from the focused visual upwards, so a field-level command with `ConsumesGestureWhenUnavailable = false` overrides a dialog's `Enter` or `Escape` only while it can execute. Assigning `TextBox.Text` is not a document edit: the backing `DynamicTextDocument` picks the new value up silently on its next read and raises no `Changed`, so nothing bound to the field learns of it. Programmatic edits that must reach the model go through `TextDocument.Replace`.

Gestures resolving upwards is also why a text input may not sit under a bare-letter command without care. The filter inside a preview pane's headers tabs has `Request.Send` (`s`), `Request.Fullscreen` (`v`) and the command prompt's `:` above it, and each would swallow a keystroke meant for the box. Those commands guard on `FocusScopeHelpers.IsTyping` with `ConsumesGestureWhenUnavailable = false`, so the gesture falls through to text input while any editor holds focus. A new command over a pane that contains an input needs the same pair.

Navigation follows one model everywhere, after terminal Git clients such as lazygit and gitui: up and down move within whatever has focus, left and right move between panes, `Tab` switches tabs, and `Enter` edits. Nothing outside a popup is ever in edit mode, which is what lets bare letters (`j`, `h`, `s`, `e`) be commands on screens and in editors. `TextField` and `ChoiceField` therefore render a focusable `FieldValue`, not an input, and open `TextPromptDialog` or `ChoicePickerDialog` on `Enter`; the popup is the only place a caret lives. `EditorForm` moves between fields with routed commands on the list actions whose `CanExecute` is false until a nested `ResourceList` or `ScrollableContent` is at its edge, so the inner control keeps the key until it has nowhere to go. `Tab` has four owners: `PagedPane` takes it for tabs, `BlockFieldTraversal` swallows it on the main shell and on full-screen dialogs, quick start binds it to stepping between a card's content, **Back** and **Next**, and inside any other dialog it reaches the global `Straumr.NextField` command, which steps focus itself in both directions rather than leaving `Tab` to the framework. Pane movement is a shell command that steps through the current screen's focusable, non-text visuals; it stands aside while typing so `h` and `l` reach a filter. In popups every button is its own `Tab` stop and `ButtonRowHelpers.Hover` only moves focus to the button under the pointer; quick start, which is not a popup, treats each card as one column instead: `EditorForm.Leave` and its own routed list actions carry focus from the last item onto **Back** and **Next** and back up to the last item.

Body highlighting is per line and stateless: `PreviewPane` renders a `Paragraph` per line and hands each one to a `Func<string, StyledRun[]>`, never holding the document. That bounds what the highlighters in `Formatting` can know — a construct spanning lines, an XML comment or a folded YAML block, is styled as whatever each of its lines looks like alone. So `ContentFormatHelpers.Detect` resolves the language once, off the render path, from the `Content-Type` and then the body itself, and the highlighter only classifies tokens within a line. Beautify and minify are the opposite: they need a real parse, so they cover only the languages that have one — JSON through `System.Text.Json`, XML and HTML through `XDocument` — and everything else is highlight-only rather than reformatted by guesswork.

An external editor cannot share the terminal with the TUI, so `TuiExternalActionModel` stops the input loop, runs the process, and restarts `Terminal.RunAsync` over the same visual tree. A dialog does not survive that restart: `ResourceEditorView` and `RequestResponseView` each close on `Suspend`, remember the focused element, and re-`Show` from their next `Update`. A message raised while the loop is down is held in a field and reported on that same `Update`, because a notice timed from inside the handoff would expire before the editor closes.

The interface has two layouts, and the choice is a theme property rather than a code path per screen. `StraumrThemeService` parses `layout`, `[animations]`, `section` and `[gradient]` into a `StraumrChromeModel` beside the palette; layout and animations inherit from `terminal` like colours do, while the gradient is derived from the theme's own palette when it leaves them out, because inheriting the root's palette slots would put ANSI hues on a hex theme. `ThemeSelectionService` lays `layout` and `animations` from `settings.toml` over the theme and compares palette and chrome together, so a layout switch rebuilds the scoped app tree exactly as a theme switch does. Screens never branch on the layout: the shared builders do — `StraumrHeaderHelpers`, `StraumrSurfaceHelpers.TitledDivider` and `FooterDivider`, `StraumrFooterHelpers`, `InFlightPulseHelpers` — and the style set swaps border glyphs and spinner frames. The few v2-only additions a screen makes (a list row's status token, the custom Network page) are guarded on `StraumrStyleService.IsModern` at construction, which holds for the life of the tree.

Everything that moves is an `IAnimatedVisual` in `Screens/Components/Chrome`, drawn straight into the cell buffer from the elapsed time; none of them holds state that a frame could get wrong, so a still frame is the same code at a fixed time. `NextAnimationTick` returns `long.MaxValue` whenever the matching motion flag is off or there is nothing to move, which is what keeps an idle v2 screen from redrawing. Gradients blend in Oklab only when every stop is RGB; palette slots cannot be mixed, so a ramp of them steps instead of guessing at the reader's hues.

The v2 header's network stats come from `NetworkStatsService`, which samples interface byte counters on a background timer once a second and keeps a short history; the header only reads the latest snapshot, so the render path never touches the operating system. The timer skips its work once nothing has read a snapshot for a few seconds, and stops for good if the platform cannot report interface statistics, which simply hides the traffic figures.

Dividers and rules join themselves. `JunctionDivider` and `JunctionRule` register in `ChromeJunctions`, and each frame a divider asks which visible rules in its own layer (the main window or one dialog) end or start beside each of its cells, and a rule asks which dividers touch it from above or below. A line never draws over a label or the gap around it, which is why a title sitting against a divider gets a clean corner rather than a stub. XenoAtom's `Rule` is sealed, so `JunctionRule` is Straumr's own one-row rule with a start and an end label.

Keybindings are Core, not TUI: `StraumrKeybinds` holds the action table and `StraumrKeybindPresets` the preset overlays, because the CLI's interactive prompts bind against the same actions. A new action needs a default entry and a row in `docs/keybinds.md`, which `settings.toml` points users to.

## On disk

| Path | Contents |
| --- | --- |
| `~/.straumr/settings.toml` | User settings; written from `StraumrSettings.Template` on first run. |
| `~/.straumr/state.json` | Active workspace, pane layouts, and the global secret index. |
| `~/.straumr/secrets/` | One JSONC file per secret. Plaintext by design. |
| `~/.straumr/themes/` | Installed and exported themes. |
| `<workspace root>/<name>/` | One folder per workspace; `<id>.straumr` files inside. |

Resources are JSONC and are meant to stay hand-editable. `IStraumrFileService` preserves comments across writes, so a rewrite must go through it. Requests, auths, and variables share a workspace directory and the `.jsonc` extension, which is why the workspace manifest's membership sets are meaningful rather than redundant. `ReadStraumrModelAsync` updates `LastAccessed`; `PeekStraumrModelAsync` is the non-mutating read.

## Native AOT

The host publishes self-contained, single-file, AOT-compiled. That constrains two things. Serialization is source-generated: persisted models belong in `StraumrJsonContext`, CLI DTOs in `CliJsonContext`, and a newly serialised type needs an entry in one of them. Reflection is not: Spectre command and settings types are preserved through `Straumr.Console.Cli/CliRoots.xml`, so a change to CLI registration must keep that descriptor in step.

## Request-derived values

`StraumrRequestService` owns request-backed resolution and response capture so both frontends use the normal auth and HTTP pipeline. Its async-local resolution context records the request/variable chain, dry-run policy, send options, and value-free notices. A per-workspace semaphore serializes variable fetches and capture writes within the process; nested dependencies share the held lock. This does not coordinate separate CLI processes.

Variable cache fingerprints cover workspace identity/path and reachable source configuration, variables, and secrets. Access metadata and stored responses are excluded. Nested variable caches and expiry affect reuse, while the configuration-only fingerprint detects edits during a fetch. Auth runtime caches are excluded to allow normal auth renewal. Fingerprints are hashes and never include plaintext inputs in notices. All extraction uses `ResponseValueExtractor`; custom auth retains its existing permissive result handling, while variables and captures require usable scalar values.

Request export (`ExportAsync`) runs inside the same resolution context in its no-fetch mode, so variables resolve exactly as a dry run would and nothing is sent, stamped, or renewed. When secrets are left out, the context's `KeepSecretReferences` flag makes `{{secret:…}}` tokens resolve to themselves, and the auth header is built from a placeholder. `RequestExportHelpers` then renders the resolved request, mirroring `ToHttpRequestMessage` for query building, body content types, and which side owns `Content-Type`. Frontends only choose the format and answer the secrets question.

Captures run only for explicit successful sends, validate/extract every result before writing, and attempt rollback if persistence fails. Request copy plans include capture targets and remap their IDs. Request-backed source requests are not implicitly cloned across workspaces; callers must select an existing destination variable configured for a destination source request.
