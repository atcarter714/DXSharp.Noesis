# Dependencies

Exact direct versions live in Directory.Packages.props. Noesis.GUI 4.0.1.18263 and Noesis.App 4.0.1 preserve the rev7 combination; DXSharp.Core is pinned to 0.4.0-preview.5. The managed build and interactive D3D12 smoke tests qualify the new baseline. Do not silently mix native Noesis binaries from separate distributions into NuGet build output.

Record vendor archive hashes and file versions when evaluating an SDK upgrade. Compare actual managed/native build identity and validate Studio independently. Lock transitive versions after the first successful restore; lockfiles from the original private feed are not applicable. Review package license terms before distributing editor binaries or sample executables.

During this baseline migration, CI resolves the published packages and uploads `preview5-lockfiles` before building in locked mode. Commit those generated lockfiles before merging; do not manually substitute package content hashes. Once refreshed, CI should restore directly in locked mode.
