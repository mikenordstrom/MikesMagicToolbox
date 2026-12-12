# Mikes Magic Toolbox

A collection of Unity editor tools, surfaced through a single Scene view overlay toolbar.

Requires **Unity 6000.0** or newer. Editor-only — the package compiles into an Editor assembly and
contributes nothing to player builds.

## Installation

In Unity, open **Window → Package Manager → + → Install package from git URL…** and paste:

```
https://github.com/mikenordstrom/MikesMagicToolbox.git
```

To pin a version, append a tag:

```
https://github.com/mikenordstrom/MikesMagicToolbox.git#v1.0.1
```

Or add it directly to `Packages/manifest.json`:

```json
"com.mikesmagictoolbox": "https://github.com/mikenordstrom/MikesMagicToolbox.git"
```

Git must be installed and on your `PATH` for git URL packages to resolve.

## Usage

Open a Scene view — the **Mikes Magic Toolbox** overlay appears in the overlay list (press `` ` `` in the
Scene view to show it if hidden). Everything is reachable from there.

| Button | What it does |
| --- | --- |
| Copy / Paste / Zero Transform | Copy a transform, paste it onto another selection, or reset it to identity |
| Move To View | Move the selection in front of the Scene view camera |
| Snap To Ground | Drop the selection onto the surface below it |
| Create Cube / Empty / Parent | Spawn hierarchy objects, including wrapping the current selection in a new parent |
| Grid Builder | Scene view overlay for laying objects out on a grid |
| Align Transform Tool | Scene view overlay for aligning the selection along an axis |
| Randomize Transform Tool | Scene view overlay for randomizing position, rotation and scale |
| Quick Select | Window for jumping between saved selections |
| Todo List | Project-scoped todo list window |
| Bulk Rename | Window for renaming many objects at once with stackable operations (prefix, suffix, replace, trim, iterate) |
| Git Blame | Runs `git blame` against the selected asset |

## License

See [LICENSE.md](LICENSE.md).
