# Changelog

All notable changes to this package are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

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
