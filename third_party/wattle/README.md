# Private WattleScript build input

The pinned local prerelease package uses the original CLR assembly name. Do not substitute its DLL into an existing Buller Studio binary; rebuild the application.

Upstream revision: e3229a9fd05f91fe73c442b3f1c5796c6c5e4ac7. Apply upstream.patch to that exact upstream source to recover the patched implementation. See manifest.json, package.nuspec, LICENSE and NOTICE beside the package. The prebuilt package is the verified build input; this does not assert compiler byte reproducibility.

Run dotnet restore from the repository root. NuGet.Config maps the private ID to this directory; other dependencies still use NuGet.org.
