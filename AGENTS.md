# 2-5 Racer · Agent Guide

## Navigation
- For Godot game development, visual captures, race comparisons and city edits, use the repository skill [$godot-racer](.agents/skills/godot-racer/SKILL.md).
- Build, layout, CLI modes, and data pipeline: [csharp/README.md](csharp/README.md)
- Review-time judgement standards: [CODING_STANDARDS.md](CODING_STANDARDS.md)
- All checks (CI runs this exact script): [tools/check.sh](tools/check.sh)
- 1,000-line source file cap: [tests/line_limit_check.py](tests/line_limit_check.py)

## Non-Obvious Environment Facts
- **Headless & muted:** Run all tests, probes, and captures with `RACER_MUTE=1 SDL_VIDEO_DRIVER=dummy SDL_AUDIO_DRIVER=dummy` (`tools/check.sh` sets these automatically).
- **Assembly & solution names:** `csharp/src/Racer.Game` compiles to `Racer.dll` (not `Racer.Game.dll`); the solution is `csharp/Racer.sln`.
- **Invariant globalization:** `csharp/Directory.Build.props` sets `<InvariantGlobalization>true</InvariantGlobalization>` and `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` for both app and tests. `string.Normalize` is a no-op under invariant mode—use explicit folding (see `CraftSearch.cs`).
- **Pre-commit hook:** Enable once per clone with `git config core.hooksPath .githooks`.
- **Live Godot visuals:** Use `tools/check.sh godot` or `tools/godot_capture.py`. The Godot host builds separately with `dotnet build csharp/godot`.
- **Offline reference probes:** Use `Racer.dll` CLI flags (`--car3d`, `--parts`, `--shots`, `--view`) instead of scaffolding throwaway `.csproj` harnesses.
- **Handling, clipping, wheel or sound changes:** run `tools/playtest.py run` before and after, then `compare`. Look at the pictures, save verdicts with `note`, and finish with `done`.
