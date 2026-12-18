# Agent Notes

## Testing

- The `SmartHopper.Providers.Tests` project contains first-party provider integration tests and can be built and run without a strong-name key:

  ```powershell
  dotnet test src/SmartHopper.Providers.Tests/SmartHopper.Providers.Tests.csproj -p:SignAssembly=false
  ```

- Provider test classes use `[Collection("ProviderSdk")]` to disable xUnit parallelization. This lets tests safely reset shared mutable SDK state such as `AIModelCapabilityRegistry.Instance.Models`.

## Signing

- The official build scripts expect `signing.snk` / `signing.pfx` and update `SmartHopperPublicKey` in `Directory.Build.props` (shared by all projects that declare `InternalsVisibleTo` entries).
- Do not commit generated signing keys, certificates, or API keys. Leave them unstaged, no need to revert them.
- `SmartHopperPublicKey` changes made by local build tooling should be reverted before committing.

## Release artifact packaging

- When adding a new project or output layout, CI artifact collection (`.github/actions/compile-solution/action.yml`) must ship it in the same PR. Root-level `*.dll`/`*.gha` are automatic; subdirectories, native assets, and non-dll payloads are NOT — they need explicit collection rules.
- Trust-gated assemblies (e.g. `DocumentRendering/SmartHopper.DocumentRendering.dll`) must be both shipped and covered by `tools/Calculate-ProviderHashes.ps1`, or they fail trust verification at runtime in released packages with no CI error. Verify by inspecting the built zip/Yak contents.
- Pre-release versioning: first compilation of a stage is bare (`2.0.2-alpha`); `.N` suffixes only appear from the second run onward (`.2`, `.3`). Never produce `.1`. See `docs/ci/branching-and-releases.md`.
