# Changelog

All notable changes to this package are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.1] - 2026-12-12

### Added

- Todo List: an undo bar after removing an item, "Clear Done" or "Clear All", to restore the
  removed items in their original positions.
- Todo List: a Markdown menu to copy or export the list as a `- [ ]` / `- [x]` checklist, and to
  import checklist items from the clipboard or a file.

### Changed

- Todo List: "Sort Done" keeps the manual order within the open and done groups.

### Fixed

- Todo List: the remove button could delete a different item with the same text and done state.
  Items now have a unique id.
- Todo List: the item text box now wraps long text correctly.

## [1.0.0] - 2026-09-23

First release as a Unity Package Manager package. Previously distributed as a `.unitypackage`.

### Added

- Scene view overlay toolbar with transform copy / paste / zero, move to view, snap to ground and
  hierarchy creation shortcuts.
- Grid Builder, Align Transform and Randomize Transform scene view overlays.
- Quick Select, Todo List and Bulk Rename editor windows.
- Git Blame action for the selected asset.
- MIT license.

### Changed

- Asset paths are resolved relative to the package folder, so the tools work the same whether the
  package is installed from a git URL, from disk, or embedded in a project.

### Fixed

- Bulk Rename showed an empty window on a fresh install, because its UXML came from a serialized
  reference that was never assigned. It now loads the UXML by path.
