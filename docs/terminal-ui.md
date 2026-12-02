# The terminal UI

Run `straumr` with no arguments and you land in the terminal UI. It is the same data the CLI works on — the same workspaces, requests, auths, variables, and secrets — with a screen you can move around in.

## The first launch

The first time you open it, a short quick start asks three things: which keybinding preset feels familiar, which theme to use, and which workspace to work in. If you have no workspaces yet it offers to create one, suggesting `~/.straumr/workspaces` as the location unless you have already set one.

Nothing there is permanent. Run `:quickstart` any time to go through it again.

Each card reads as one column: up and down (`j`/`k` with vim) go through its items and carry on past the last one to **Back** and **Next**, and back up again. `Tab` and `Shift+Tab` step between the content, **Back**, and **Next**, and `Enter` chooses or presses. The footer uses the preset you picked as soon as you pick it.

The first card shows a wave rolling under the wordmark in the v2 layout; it holds still when the theme's `pulse` animation is off.

## Getting around

There are five screens, one per kind of thing:

| Screen | Command | Short | Plural |
| --- | --- | --- | --- |
| Requests | `:request` | `:rq` | `:requests` |
| Workspaces | `:workspace` | `:ws` | `:workspaces` |
| Auths | `:auth` | `:au` | `:auths` |
| Variables | `:variable` | `:vr` | `:variables` |
| Secrets | `:secret` | `:sc` | `:secrets` |

Each screen is a list on the left and detail panes on the right. Move through the list, and the panes follow the selection. The panes have tabs — a request shows **Body**, **Headers**, and **Params**; its response shows **Body**, **Headers**, **Sent headers**, and **Network**.

**Headers** on a response is what came back. **Sent headers** is what went out, resolved as it went — variables substituted, secrets filled in, auth applied — which is not the same as the request's own **Headers** tab, where those are still written as `{{name}}`. In the [v2 layout](#two-layouts) the tab is **Sent** and shows the whole request as it went out: the method and resolved URL, the headers, a blank line, then the body. The sent request is kept with the response history in `~/.straumr/responses/`, never in the workspace, so the tab has it for every saved response. Only a response from before they were kept, or one sent with `response.history = 0` before a restart, asks you to send again.

Nothing is hidden by which header it is — `Authorization` reads like any other. What stays hidden is a secret: a header whose configured value holds a `{{secret:name}}` is listed with that reference left in place, so you see the header and its scheme without its value ever reaching the screen. Everything else is shown resolved, variables and fetched auth tokens included.

The bottom of the screen always shows the keys that do something right now, for whatever has focus. It is the fastest way to learn your own keybindings; the full list is in [keybinds.md](keybinds.md).

Three popups work on every screen, in both layouts. The keys named here are the vim preset's; [keybinds.md](keybinds.md) has the others.

- **Find** (`f`) searches every request, auth, variable, secret and workspace by name, then by URL, and jumps to the one you pick with its list focused. A short tag in front says which kind each row is: `rq`, `au`, `vr`, `sc`, `ws`.
- **Keys** (`?`) lists every key the focused pane and the app answer to, including the alternates the bottom line leaves out. Type to filter; `Enter` runs the selected one as if you had pressed it.
- **Switch workspace** (`w`) picks the active workspace, the same as `:ws use <name>`, and reloads the screen you are on.

When `:` has more than one completion, the candidates show in a list above the prompt, with a short description beside each: a request's method and path, an auth's type, a variable's value. Matching is fuzzy, closest first, and `Tab` inserts them in the order the list shows.

## Two layouts

The terminal UI has two layouts, and the theme picks one.

**v2**, the default, is the modern one:

- **No header.** The screen starts with content; there is no title row and no outer frame.
- **Panels.** Every panel is a rounded box with a number in its border: `[1]` is the list, `[2]` and `[3]` the details, and on Requests `[4]` is the Log. The border of the panel that has focus turns the accent colour. Tabs, counts, the selected item's id and the response status sit in the border, so they cost no rows. `1`–`4` (`Alt+1`–`Alt+4` outside vim) jump to a panel.
- **Requests.** `[2]` is the request — **Body**, **Headers**, **Params**, **Auth** and **Refs** (its variables and secrets) — under its method and URL. When the URL uses variables, a muted row under it shows the URL they resolve to, with its query parameters and with secrets left as `{name}`; nothing is sent to work it out, so a request-backed variable without a cached value stays as written. A reference that cannot be resolved is underlined in red. `[3]` is the response.
- **Auths.** `[2]` holds **Config**, **Refs** and **Used by**; `[3]` is the credential.
- **Editors.** One full-height box with the editor's tabs in its border and the save state in the top-right corner.
- **Status line.** At the bottom: `☰`, which opens a menu of every screen and settings so the app works with the mouse alone, then `workspace › screen`, then every key for whatever has focus, over as many lines as it needs. Messages take the keys' place for a few seconds, with a green or red dot.
- **Command prompt.** `:` opens it on the status line, in place of the keys.
- **Status dots.** Each request in the list carries a coloured dot and the status code of its last response: green for 2xx, violet for 3xx, amber for 4xx, red for 5xx or a failed send. The response panel's border has the same dot.
- **Loading a request.** Moving to another request fills the request and response panels together, once its resolved URL, history and auth are read. If that takes more than a moment, both panels show a spinner until everything is ready, so no panel shows one request while another still shows the last.
- **Sending in place.** A send fills the response panel; nothing opens over the screen and focus stays where it was. While the request is in flight its list row and the response panel's border show a braille spinner, what the send is doing and the seconds counting up: `resolving token-source` while a request-backed variable is fetched (its row on the **Refs** tab spins too), `fetching token oauth-main` while an auth renews, `sending`, then `↓ 412 KB of 1.2 MB` while the body downloads. `Escape` cancels it. When it lands, the border reads `● 200 OK · 142 ms · 3.1 KB` and the dot pulses once. `:view` shows the response on its own, as `z` does at its full step; it stays fully usable — tabs, tree, query, history — and `z` brings the rest back. In the v1 layout `v` opens the response on its own screen.
- **JSON tree.** A JSON response body opens as a tree, with the root and its first level unfolded. `Enter` or `Space` folds a node, `+` and `-` unfold or fold everything under it, `y` copies its value and `Y` its path, and `t` switches to the text and back. The response panel's bottom-left corner shows the selected node's path in the same syntax a capture uses, such as `users.1.email`, so a copied path pastes straight into one. Bodies over the highlight limit stay text.
- **Query.** `/` on the body opens a query line under it, filled with the selected node's path. A path or `header:Name` shows its result as you type; `regex:pattern` runs on `Enter`. `Enter` on a result offers **Capture to variable**: **Set once** writes the value into a variable now, and **Capture on every send** adds a capture to the request so the variable updates on every send. Either can create a new variable. `Escape` closes the query.
- **Response history.** Each request remembers its last sent responses (`[response] history`, 20 by default). `[` and `]` step to an older or newer one, and the response panel's top-right shows where you are, such as `2/7`. Stepping only changes what the panel shows; captures and variables are never touched. Sending again returns to the newest.
- **Diff.** `D` (`=` in emacs, `Alt+d` in commander and client) marks the response on show as the diff base, and the response panel's bottom-left reads `diff base 14:01 · D clear`. Step to another response with `[` or `]`, or send again, and **Body** shows a line diff of the two beautified bodies, `+` lines green and `-` lines red, while **Headers** marks the headers that were added or removed. `D` again clears it. Selecting another request clears it too.
- **Log.** Under the request list, `[4]` lists this session's request sends, auth sends and variable fetches in the active workspace, newest first: the time, the method (or `AUTH`, `VAR`), the name, then a spinner while it runs or the status and how long it took. Moving onto a request entry selects that request and shows that exact response if it is still in the history, so you can step through past sends without pressing anything. When the request has been edited since that send, `[2]` shows the request as it was then, marked *as sent · edited since* in its bottom-left, and `e` is off until you go back to the newest response or pick the request again; the same goes for `[` and `]`. While you are elsewhere, the Log marks the newest send of the selected request that matches the request as it is now, so saving an edit moves the mark to an earlier send of the same request or clears it; while you step through the history it marks the send on show; `Enter` on an auth or a variable opens that screen. The Log keeps the last 200 entries, survives theme and layout switches, and hides when the terminal is shorter than 30 rows.
- **Zoom.** `z` on a detail panel gives it three quarters of the column, a second `z` the whole screen with the other boxes folded to their titles, and a third `z` puts it back. Moving to another panel ends the zoom.
- **Narrow terminals.** At 100 columns or more the list sits beside the details. From 60 to 99 columns the list goes on top, a third of the height, with the details below and the Log hidden. Under 60 columns only the panel with focus is shown, full size; `1`–`4` and `h`/`l` move between panels as usual, and the panel's number reads `[2/3]` so you know where you are. Selection, scroll position and focus carry over when the terminal is resized.
- **Frames.** Dialogs, dropdowns and menus have rounded corners.

**v1** is the classic layout: a framed window, `{straumr}` and the active workspace in the header, filled section chips, and every key listed along the bottom.

```text
:layout            show the active layout
:layout v1         switch to the classic layout
:layout v2         switch to the modern layout
:animations off    still every animation; :animations on brings them back
```

Both are saved to `settings.toml`, where they win over the theme. A theme can also set them itself, along with which animations run; see [the theme guide](../themes/README.md).

Four rules hold on every screen and in every editor:

| To | Press (vim) | Every preset |
| --- | --- | --- |
| Move up and down — rows, headers, form fields | `k` / `j` | `Up` / `Down` |
| Move between panes | `h` / `l` | `Left` / `Right` |
| Switch tabs — **Body**, **Headers**, **Params** | `Tab` / `Shift+Tab` | `Ctrl+PageUp` / `Ctrl+PageDown` |
| Edit what is selected | `Enter` | `Enter` |

Emacs moves with `Ctrl+p`/`Ctrl+n` and `Ctrl+b`/`Ctrl+f`; commander and client use the arrow keys for both.

Nothing is in edit mode until you press `Enter`. Editing a single value opens a small popup, and popups have their own short set of keys:

| In a popup | |
| --- | --- |
| `Tab` / `Shift+Tab` | forward / back through fields, buttons, or the options of a pick list |
| `Enter` | select what has focus — save from a text field, press a button, pick an option |
| `Escape` | close the popup |

Drag the splits with `Ctrl+h`/`Ctrl+l`/`Ctrl+k`/`Ctrl+j` (vim), `Alt` plus an arrow (emacs), `Ctrl` plus an arrow (commander), or `Ctrl+Shift` plus an arrow (client). Where you leave them is remembered per screen.

`/` opens the filter over the current list. On requests it matches the name, the URL, or the method, so `/post` and `/users` both narrow the list; elsewhere it matches the name. The count beside the screen title shows matches over total.

Every headers tab carries a filter of its own, opened with the same `/` while the tab has focus, with its own count above it. It matches header names and values, so `/auth` finds the header and `/json` finds whatever declares it.

Headers move a header at a time, not a line at a time, on the same keys that move any list — `j`/`k`, `g`/`G` in the vim preset. The selected one is marked down its left edge, and `y` copies its value (`Alt+w` with emacs, `F5` with commander, `Ctrl+c` with client).

Each header is one line, cut off where it runs out of room, so a list of twenty stays a list of twenty. `e` unfolds the selected one over as many lines as its value needs and folds it back again. That is the setting worth knowing for tokens: a bearer token wrapped in full is thirty lines and buries everything under it, which is why it is not the default.

## The command prompt

`:` opens a command prompt at the bottom of the screen. `Tab` completes, `Up` and `Down` walk back through what you have run, `Escape` closes it.

For resource arguments, `Tab` cycles names only. You can also type a full ID or an unambiguous ID prefix yourself. Names containing spaces are quoted automatically when completed. Unreadable resources with only an ID as their display name are omitted from completion; select them in the list or type their ID to repair them.

Anywhere:

```text
:quit              also :q, :exit
:settings          open settings.toml in $EDITOR — also :set
:theme             show the active theme
:theme <name>      switch theme, by name or by path
:theme export      write a copy of the built-in straumr theme to edit
:layout v1|v2      switch between the classic and the modern layout
:animations on|off turn the animations on or off
:quickstart        run the first-launch setup again
```

On a screen, against the thing it names — or against the selection, if you name nothing:

```text
:select <name>     move the selection — also :r, :w, :a, :v, :s per screen
:create            new — also :new
:edit <name>       open the editor
:copy <name>       duplicate
:delete <name>     remove, after a confirmation
:json <name>       open the raw JSONC file in $EDITOR
:refresh           re-read from disk
```

Requests add `:send`, `:view` (the last response, also `:response`), and `:export`. Workspaces add `:use` (make active, also `:activate`), `:import`, and `:export`. Auths add `:send`, which sends an OAuth or custom auth request and shows the extracted value in the credential pane. Auths that hold a bearer token or basic credentials have no request to send.

Use `:reset` to replace `settings.toml` with its factory template after a confirmation. The TUI reloads into quick start so you can choose a theme and keybind preset again. Workspaces and secrets stay in place.

Prefix a command with a screen name to run it from anywhere: `:rq send users` goes to Requests and sends, `:ws use my-api` switches the active workspace without leaving the screen you are on.

**Export** (`x` with the vim preset, or `:export <name>`) turns the selected request into a `curl`, `wget`, or PowerShell command and copies it to the clipboard. Pick the format first. Variables are resolved into the command. If the request uses secrets or has an auth, a dialog asks whether to include their values; **Leave out** exports `{{secret:name}}` and `{{auth:Name}}` placeholders instead. When the terminal has no clipboard, the command opens in `$EDITOR`.

Requests, auths and variables also offer **Copy to workspace**: `Ctrl+y` with vim, `Alt+c` with emacs, `Shift+F5` with commander, or `Ctrl+D` with client. Choose another workspace in the selector; `/` filters its names. The copy keeps its name unless that name is already taken, in which case a prompt asks for a new unique name. Cancel either step to leave everything as it was. The source and active workspace stay in place.

The same flow is available as `:copy-to <name>` on those screens, or `:rq copy-to users` from elsewhere. Each copy gets a new ID and keeps the entity's configuration and JSONC comments; saved request responses are not copied. Secrets are global and do not need a workspace copy.

When copying a request with a bound auth or variable references, choose **Carry dependencies** or **Request only**. Carrying includes variables referenced by the request and its auth. A conflicting request name always needs a new name. For a conflicting auth or variable, choose **Use existing**, **Replace existing**, or **Copy with new name**. Replacing preserves the destination entity's ID and updates its configuration, which also affects other requests using it. Renamed variables are rewired in the copied request and auth; the copied request is bound to the chosen auth's destination ID. Reusing a destination auth keeps its configuration and skips variables used only by the source auth.

For several variable conflicts, **Apply this choice to remaining variable conflicts** repeats that choice; choosing new names still asks for each name separately. A single conflict has no checkbox. All choices are collected before saving, so cancelling any dialog creates no copies and replaces nothing. If a dependency is missing in the source, repair it before carrying dependencies, or copy only the request. With **Request only**, references stay as configured and variables resolve from the destination workspace.

Copying an auth directly also checks its variable references. Choose **Carry variables** to copy them with the same conflict choices and reference remapping, or **Auth only** to leave its configuration unchanged and use the destination's variables. This works for bearer, basic, OAuth and custom auth configuration. Global secret references, cached auth results and custom auth's `{{value}}` placeholder are excluded from the variable-copy check.

## Editing

Editing a request opens a form: name, method, URL, auth, and the header and parameter tables. Move through it with the same up and down keys as a list, and switch between its **Request**, **Headers**, **Params**, and **Body** tabs with `Tab`. Landing on a field only selects it. `Enter` opens it:

- a name, URL, or other single value opens a popup with the value ready to change;
- a choice such as the method or auth opens a list to pick from;
- a header, parameter, or form-field row opens a popup with its name and value — `c` adds a row, `d` removes one;
- a switch flips.

Bodies are not edited in the form — `Enter` on the body field hands the file to your `$EDITOR`, and Straumr picks the change back up when you close it. That is deliberate: your editor already knows JSON better than any box inside a terminal UI would.

In request, auth, variable and secret forms, `Ctrl+s` saves and keeps the form open; `Ctrl+S` saves and closes it. The commander preset uses `F2` and `Shift+F2`. Save and close returns to the list only after a successful save; validation or save errors keep your edits open. Both actions can be changed in [keybind settings](keybinds.md).

Request URLs can use variable and secret references, including `{{baseUrl}}/orders`. If a request URL is invalid or empty, either save action offers **Save anyway** so you can keep your other edits, including query parameters. **Cancel** keeps the form open with all edits intact. Fix the URL before sending the request; name validation still needs to pass before saving.

Switching a form tab selects its first field. Moving down past the end of a header list carries on to the next field, and moving up from its first row goes back to the field above.

`Ctrl+e` on a list entry skips the form entirely and opens the underlying JSONC file. Comments you leave in that file survive everything Straumr writes afterwards.

Both paths need `$EDITOR` set. Without it, the commands that would hand off say so instead.

Type `{{` in any form field and a box of matching variable names opens under it; type `{{secret:` and it lists secrets instead. `Up` and `Down` move through it, `Enter` inserts the name and the closing braces, and `Escape` dismisses it — `Tab` is left alone so it still moves between the popup's fields. Keep typing to narrow the list.

A request and an auth show what they reference under **Variables & Secrets**, and whether each one resolves right now.

On Requests, move to **Variables & Secrets** with the pane keys (`h`/`l` or `Left`/`Right`) and use the list navigation keys to highlight a reference (`j`/`k` or `Up`/`Down` with the vim preset). **Go to** (`Enter` or `Space`) opens its secret or workspace variable form with the value field selected. Existing references have their saved value; missing ones have the name prefilled so you can enter a value and create them. Saving refreshes availability when you return, and closing the form returns focus to the selected reference.

## Sending

`s` on a request sends it (`F6` with commander, `Ctrl+r` with client). The response pane fills in as it arrives, and the divider above it carries the status and timing. `Escape` cancels a request still in flight. In the v2 layout the list row picks up the response's status dot and code the moment it comes back.

On a **Body** tab — the response's and the request's alike — `b` cycles beautify and minify, `c` turns highlighting on and off, and `y` copies. Straumr works out what the body is from its `Content-Type`, falling back to reading the body itself: JSON, XML, HTML, YAML, and form-urlencoded are coloured by token, and JSON, XML, and HTML are also beautified and minified. Anything else is shown as it was sent, and `b` says so rather than changing it.

On a response **Body** tab, `e` opens the whole body in your `$EDITOR` — the full body, not the preview's truncation. It is a reader, not an editor: Straumr discards whatever you leave behind and never writes it back to the response. Use it to search, fold, or copy pieces out with the keys your own editor has trained into your fingers.

Sent responses are stored next to the request, so they are still there after a `:refresh` or a restart — up to the size limit in [settings](customize.md).

## What it stores, and where

| Path | What |
| --- | --- |
| `~/.straumr/settings.toml` | your settings |
| `~/.straumr/state.json` | active workspace, pane layouts, the secret index |
| `~/.straumr/secrets/` | secrets, one JSONC file each |
| your workspace directory | variables too, one JSONC file each |
| `~/.straumr/themes/` | themes you install or export |
| your workspace directory | one folder per workspace, `.straumr` files inside |

All of it is text, and all of it is yours to edit.

## Request-backed variables and captures

In Variables, choose a source request in the variable editor to fetch its value automatically on use. Set its extraction source, expression, and optional TTL. The **Fetch** action (`s` by default) or `:fetch <name or ID>` refreshes that variable immediately. `:refresh` only reloads the screen.

The request editor's **Response captures** tab opens capture rules in `$EDITOR`. Captures write values into existing plain variables after a successful explicit send. Source requests sent automatically while resolving a variable do not run captures. Response details include fetch and capture notices. See [values from other requests](using-straumr.md#values-from-other-requests) for rules and examples.
