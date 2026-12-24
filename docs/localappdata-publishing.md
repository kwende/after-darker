# Publish from Visual Studio to LocalAppData

Both applications have a checked-in **LocalAppData** folder-publish profile.
No administrator session, installer, System32 copy or package feed is required.
The profiles publish Release / Windows x64 / framework-dependent applications.

### System32 deployment for Ocuvera

For a System32 installation use Ocuvera's **SingleFileScr** profile. Copy only
the resulting `ocuvera.scr` to System32 and select it in Screen Saver Settings.
The self-contained .NET bundle extracts its native libraries into the user's
bundle cache. Managed startup needs no directory change. Ocuvera reads the
original-module directory from its usual per-user settings. Verify with
`tools/verify-after-dark-installation.ps1 -ExecutablePath "$env:WINDIR\System32\ocuvera.scr"`
from the Ocuvera checkout. See [the installed Lasers playback result](current-status.md#november-14-original-lasers-played-inside-ocuveras-system32-single-file-saver).

### November 1 registration correction

Ocuvera's current destination is `%LOCALAPPDATA%\ADToast\adtoast.scr`.
The previously published `%LOCALAPPDATA%\OcuveraToasters\ocuvera.scr` was not
what Windows actually launched. Do not verify selection from the registry alone:
inspect the path of the process launched by Windows, and check a fresh AD discovery log.

On the investigated machine, `desk.cpl,InstallScreenSaver` and the settings dialog
rewrote the application path to `OCUVER~1`. That short directory resolved to
`ocuvera-screensaver` (the settings directory), not `OcuveraToasters` (the application).
Both directories were reported with the same short alias. The dialog selected the
old System32 `ocuvera.scr` by the familiar name; a distinct filename instead showed
None when its generated path did not exist. These are local observations, not a
claim that all Windows systems have duplicate aliases.

The complete verified installation was copied to ADToast and its apphost copied
to adtoast.scr. Both names fit 8.3 limits and avoid this directory-alias conversion
and the old executable's name. The LocalAppData profile and native-check script
now target that location. The owner settings remain in `ocuvera-screensaver`.

Installation was performed with the following command (the actual path here has
no spaces; this legacy entry point stored literal quotes when quotes were supplied):

```powershell
$saver = Join-Path $env:LOCALAPPDATA 'ADToast\adtoast.scr'
& "$env:WINDIR\System32\rundll32.exe" desk.cpl,InstallScreenSaver $saver
```

The Windows settings preview then launched that exact path with `/s`, and the
fresh log reported 18 supported originals. The installed native check passed
AX=12 and hook stop/resume. Active=1, timeout=600 and secure-resume=1 were preserved.
This proves Windows preview selection, not yet a subsequent unattended idle launch.
Do not claim the latter without observing its process path. No scheduler changes
were made and the old installations were retained.

| Project | Destination | Executable |
| --- | --- | --- |
| AfterDarker.Wpf | `%LOCALAPPDATA%\AfterDarker` | `AfterDarker.Wpf.exe` |
| Ocuvera `screensaver` | `%LOCALAPPDATA%\ADToast` | `adtoast.scr` |

## Use it

1. Install Visual Studio's .NET desktop workload and the .NET 10 Windows Desktop
   runtime/SDK. The **Desktop development with C++** workload supplies `editbin`
   for the existing Unicorn compatibility step.
2. On each machine, keep `after-darker` and `ocuvera-toasters` as sibling checkouts.
   For another layout, set the Ocuvera MSBuild property `AfterDarkerRoot` to the
   After Darker checkout, for example through an untracked project `.user` file.
3. Right-click the executable project in Visual Studio, select **Publish**,
   choose **LocalAppData**, then **Publish**. If the profile is not selected
   automatically, select the existing `Properties/PublishProfiles/LocalAppData.pubxml`.
4. Run the executable from the destination above. Stop any running copy before
   republishing, since Windows can lock loaded files.

The `.scr` is the screensaver executable; After Darker's WPF app remains a
standalone player. Select the installed `adtoast.scr` as your Windows screensaver
once (its Explorer **Install** context-menu action opens screensaver settings).
Publishing does not change the selected screensaver, idle timeout or lock settings.
The user can apply those settings separately; no registry mutation is hidden in a build.

Equivalent CLI commands, each from its own repository root:

```powershell
# After Darker
dotnet publish src/AfterDarker.Wpf/AfterDarker.Wpf.csproj -c Release -p:PublishProfile=LocalAppData

# Ocuvera Toasters
dotnet publish screensaver/screensaver.csproj -c Release -p:PublishProfile=LocalAppData
```

Keep AD files in a separate local collection; select them by absolute path in
the standalone player. Neither profile copies proprietary inputs or deletes
the destination wholesale. Ordinary F5 builds remain under the checkout's
`bin` directory; only Publish updates LocalAppData. Native dependencies resolve
beside the installed executable, independent of its working directory.

## What the build does

Runtime's `unicorn.dll` item explicitly copies to both build and publish output.
Ocuvera references Runtime, which references Core and the managed Unicorn binding.
No source is copied into Ocuvera, and installed apps do not need the checkout.

The executable projects explicitly import
[`AfterDarker.UnicornAppHost.targets`](../build/AfterDarker.UnicornAppHost.targets).
Referencing Runtime alone does **not** modify a consumer executable. The imported
targets invoke [`configure-unicorn-apphost.ps1`](../tools/configure-unicorn-apphost.ps1)
against the consuming project's named executable directly in its output directory.
The script rejects the shared `dotnet.exe`, runs `editbin /GUARD:NO`, and checks
that the final PE header's `GUARD_CF` flag is clear. It does not change Windows
mitigation settings. See [the original failure](tutorials.md#dependencies-and-windows-setup).

Build and Publish can produce different apphost files, so each final output is
configured. Ocuvera's `.scr` copy targets explicitly depend on configuration:

```text
generate executable -> configure that executable -> copy identical bytes to .scr
```

This ordering prevents a freshly generated, unconfigured executable from
replacing the working `.scr`. The earlier restricted tutorial/test build script
remains in place for those hosts. Single-file publishing is not required and
was not revalidated in this change.

## Installed-process diagnostic

From the Ocuvera checkout:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools/verify-after-dark-installation.ps1
```

This launches the installed `.scr` directly with `--verify-after-dark`, from a
temporary working directory, without opening screensaver windows. It executes
source-owned 16-bit instructions, stops before ADD through a native code hook,
resumes and checks AX=12. It writes a uniquely named JSON report in the user's
temporary directory and fails on a bad exit/result or a 20-second timeout.

The script uses `UseShellExecute=false` intentionally. During verification,
shell association launching of `.scr` substituted `/S` for the diagnostic
arguments and started normal playback. Direct process creation preserves the
arguments and tests the exact installed executable. An unmanaged fail-fast may
leave no JSON report; the exit status/missing report is still a failed check.

## Verified October 4, 2026

- Both LocalAppData profiles published successfully on the current machine.
- Core, Runtime, managed Unicorn and the verified native DLL reached the consumer
  directory. Ocuvera's `.exe` and `.scr` were byte-identical with CFG disabled.
- The installed `.scr` diagnostic passed: x64 process, hook stop/resume and AX=12.
- The published WPF player ran private Spheres from another working directory;
  frame readback, stop/restart and close while playing passed, with clean CLOSE/WEP.
- **354 public tests passed**, including the new source-owned execution probe.
- CLI publish used the checked-in Visual Studio profiles. The Visual Studio
  Publish UI itself and the second machine were not exercised.

This records the deployment increment. The subsequent
[original-module integration](ocuvera-integration.md) now supplies the random After
Dark entry, module-folder setting, and awaited rotation/exit. No new Win16 API was
introduced by either increment.
