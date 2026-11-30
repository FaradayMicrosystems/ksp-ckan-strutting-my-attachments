# StrutAll

**One-click auto-strut + rigid attachment for every part in the VAB and SPH.**
For KSP **1.12.5**.

Click the orange X-brace button on the stock toolbar in the VAB or SPH. A small window opens:

| Option | Default | Why |
|---|---|---|
| Auto-strut | on, **Grandparent** | Grandparent doesn't re-target as fuel drains (Heaviest does) and doesn't break when the root part stages away (Root does). |
| Rigid attachment | on | Stops joints from flexing. |
| Skip robotic joints + parts below them | on | Strutting across a hinge, piston or rotor locks it solid. |
| Auto-apply to parts I place from now on | off | Off by default so the mod never overwrites a setting you changed by hand. |

Then click **ALL ON** or **ALL OFF**.

Always skipped: the root part's auto-strut (it has no parent to strut to), struts and fuel lines, parts the game won't let auto-strut (`AllowAutoStruts()`), and parts the game has set to a `Force*` auto-strut mode.

To check a single part, turn on *Settings → General → Advanced Tweakables* and right-click the part.

## Install with CKAN

1. Download **`StrutAll.ckan`** from the [latest release](https://github.com/FaradayMicrosystems/ksp-ckan-strutting-my-attachments/releases/latest).
2. In CKAN, choose **File → Install from .ckan…** and pick that file.
3. Click **Apply**. CKAN downloads the release zip, checks its hash, and installs it into `GameData/StrutAll`.

## Manual install

Download `StrutAll-x.y.z.zip` from the release and unzip it into your KSP folder, so you end up with `GameData/StrutAll/Plugins/StrutAll.dll`.

## Building

GitHub Actions builds every push. When you publish a release on GitHub, Actions builds the mod and attaches `StrutAll-x.y.z.zip` and a matching `StrutAll.ckan` to it, with the download size and hashes filled in.

To build locally on Linux or macOS with Mono:

```bash
KSP_MANAGED="/path/to/KSP/KSP_x64_Data/Managed" ./build.sh
./package.sh 0.0.2
```

CI compiles against the stripped public reference assemblies from [KSPModdingLibs/KSPLibs](https://github.com/KSPModdingLibs/KSPLibs), so no game files are stored in this repo.

## Releasing a new version

1. Bump the version in `Source/StrutAll/StrutAll.cs` (the `AssemblyVersion` and `KSPAssembly` lines) and in `GameData/StrutAll/StrutAll.version`.
2. Commit and push.
3. On GitHub, go to **Releases → Draft a new release**, create tag `v0.0.2` on `main`, and click **Publish release**.
4. Wait about a minute. The zip and `StrutAll.ckan` appear on the release.

## License

MIT
