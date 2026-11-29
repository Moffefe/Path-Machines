# Contributing

Bug reports, ideas and small, focused pull requests are welcome. Search existing issues before opening a new one; discuss larger changes first.

- For bugs, include the affected file or screen, expected behavior and steps to reproduce. Add a commit or game version when available.
- Keep pull requests focused and describe how you checked the change.
- Include only material you have permission to submit. Do not add third-party assets, libraries, save files or credentials.

This repository contains original source code and screenshots, not a runnable Unity project. Gameplay changes need validation in the complete development project before acceptance.

From the repository root, run with Python 3.9 or newer:

```sh
python .github/scripts/check_repository.py
```

The check verifies source hashes and local documentation links; it does not build or test the game. When updating a source snapshot, refresh the paths, SHA-256 hashes, file count and revision in [source-manifest.json](Docs/source-manifest.json).

See the [code of conduct](CODE_OF_CONDUCT.md), [security policy](SECURITY.md) and [license](LICENSE). Public availability does not grant an open-source license.
