# DeskAlive gallery maintenance

The client accepts a maximum of 64 data-only presets in a single 128 KiB packet. A pinned RSA-3072 public key verifies the signature using SHA-256 before parsing. Each entry has a title, author and a strict numeric preset. There are no executable plug-ins or download URLs inside the packet. Manual refresh uses the raw GitHub file on main and rejects older revisions while a valid cache is present. Removing the cache restores the embedded minimum revision.

## Submit a look

Save a .deskalive file in Studio. Inspect the numeric settings before sharing. On the project's GitHub Issues page submit a ZIP containing only your preset, a title and the public name you want credited. Public submissions are voluntary. Avoid personal information, copied artwork or names that imply someone else's endorsement. Do not include a key. Nothing is automatically uploaded.

## Review and sign

1. Work in a private staging directory. Copy only the individual preset data into a fresh .deskalive file. Never run attached files or accept executable code. Check the author's rights, name, language, inappropriate material and visual results. A preset cannot include custom images.
2. Make a list like list.txt with a strictly higher revision. Use one title|author|filename per line. Retain the previous entries you want to keep. Compile the local reviewer after dot-sourcing build.ps1.

       & $compiler /nologo /unsafe /optimize+ /platform:x64 /r:System.Net.Http.dll /r:System.Web.Extensions.dll /out:Curate.exe Curate.cs Gallery.cs Climate.cs Share.cs @scene @assets
       .\Curate.exe inspect community\list.txt

3. Inspect review-N.png, the actual theme in the app and the printed CPU and RAM report. The first pass rejects a process working set over 384 MiB or over 80 ms CPU/frame during 72 synthetic frames at 1080p. These are screening limits only. Check ultrawide and dual displays separately. Accept only reviewed content. Review the exact list again if anything changed.
4. The authorized maintainer runs the following on the signing account after approval.

       .\Curate.exe inspect community\list.txt --approve-reviewed

5. Verify the generated approved.dag with the test suite. Publishing the signed catalog to main is a separate decision. A build embeds the last signed catalog so it can open offline.

The non-exportable key lives in the maintainer's Windows CNG user profile as DeskAlive-Catalog-v1. Keep this account secure. Software running as the same user could request a signature. The init command is for initial provisioning only. Losing this key requires a new client release with a replacement public key. The signing tool is excluded from both installer and portable app. Signing the catalog does not sign the EXE or MSI.
