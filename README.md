# StopCut

Cut manager for TigerStop saw stops: a Windows desktop app (C# WPF, .NET 8) that drives a TigerStop over RS-232
to set cut positions, keeps a preset cut list for each material, and tracks leftovers.

Requires TigerSet enabled on your TigerStop; StopCut uses the official SDK serial protocol.

> StopCut is an independent product and is not affiliated with, sponsored, or endorsed by TigerStop, LLC.
> "TigerStop" is a trademark of TigerStop, LLC and is used here only to say which hardware the app works with.

> **Safety.** This software moves machinery. It is provided "as is", without warranty of any kind (see
> [LICENSE](LICENSE)). You are responsible for safe setup and operation of your saw and stop: keep the
> machine's own guards, interlocks and hardwired emergency stops in place, and never rely on this app for safety.
> Use is subject to the [End User License Agreement](EULA.md), which you accept in the app on first start
> (and can read again under Help > License agreement).

## Run it

Download `StopCut.exe` from the [Releases](../../releases) page and double-click it. It is self-contained: no Visual Studio and no .NET install needed.
Windows SmartScreen may warn the first time because the exe is unsigned; choose "More info", then "Run anyway".

## Rebuild without Visual Studio

Install the .NET 8 SDK, then from this folder run:

```
dotnet publish StopCut/StopCut.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o release
```

Data is saved to `%AppData%\StopCut\data.json` (data from older versions in `%AppData%\TigerStop` is copied over on first start).

## How it works

- **Units**: Settings > Units switches between inches and millimeters. Switching converts every saved
  length. The amp's own units (its MMEnable setting) are read when you connect, and positions are converted both ways.
- **Manual cut**: touch-screen page with the current position, a big number pad, GO, HOME and STOP.
- **Cut lists**: add a material (stock length, kerf, end trim, minimum leftover length to keep),
  then add the parts it needs: label, length and quantity. Each material keeps its own list.
- **Jobs**: every cut line belongs to a job. Pick the job at the top of the Cut lists and Cutting tabs to see,
  plan and cut just that job; "All jobs" shows everything. Quantities are never merged across jobs.
- **Import CSV** (cut lists tab): reads a parts list CSV export (no header; dimensions "L X W X T" in mm,
  material code and description, quantity in the last column). Parts are grouped by material, missing materials are
  created (stock length taken from descriptions like "19x38x2438mm"), and a summary is shown before anything is added. The job name is the file name, e.g. "12345 EXAMPLE.csv" becomes job "12345 EXAMPLE".
- **Jobs folder** (Settings > Jobs folder...): every time the app starts it loads each CSV in that folder that is new
  or has changed since it was last loaded, with no questions asked. A changed file replaces that job's cut lines (done
  counts are kept for parts still in the file). "Update from folder" (Settings menu and Cut lists tab) rescans now.
- **Material library** (Settings menu): add, edit and delete materials (code, name, stock length, kerf, end trim,
  minimum leftover). Deleting a material that cut lines or leftovers still use asks first and lists what goes with it.
- **Now cutting**: the Cutting tab shows the length and part being cut in very large text, the last
  cut below it, and a to-scale drawing of the current stick (trim, pieces, kerfs, leftover) where the piece being cut is orange,
  pieces already cut are green with a check mark, pieces still to cut are grey and the leftover is blue. The material being cut is shown beside NOW CUTTING.
- **Planning**: "Plan material" plans the selected material; "Plan whole job" plans every material of the job, one
  after another, with sticks numbered through the whole plan. "Next material" jumps to the first cut of the next
  material and leaves the rest of the current one in the plan.
- **Leftover popup**: Settings > "Confirm each leftover in a popup". When ticked, every time a cut leaves a
  leftover a popup shows its ID and length, and the next cut is not selected or sent until the operator presses
  "Confirm - leftover marked".
- **Stacking**: tick "Stack 2 sticks for same-size parts" on the Cutting tab and build the plan. Only materials ticked "Can stack" in the Material library are stacked (new materials are ticked by default); the others are planned one stick at a time. Parts needed two or more
  times are planned in pairs on two sticks stacked on top of each other, so one cut makes two parts (the plan's
  Pcs column shows 2). Two leftovers of similar length are stacked first (NOW CUTTING says "STACK LEFTOVERS C2 + C3"),
  then one leftover on top of a new stick ("STACK LEFTOVER C1 + NEW STICK", cuts limited to the leftover's length),
  then two new sticks ("STACK 2 NEW STICKS"). A pair that fits on the remaining single leftovers is cut there instead
  of opening new sticks. An odd part left over is planned as usual, and a
  stacked stick leaves two leftovers, each with its own ID.
- **Recut on the fly**: "Recut" (Cutting tab) marks the selected part as bad and puts a new cut of it first in the
  plan, on the stick in use if it fits, else another planned stick, a free leftover or new stock. "Extra part on the
  fly" adds a one-off part (length and quantity) to the job and cuts it next. Both are logged on the Recuts tab.
- **Safety spacer**: parts shorter than 100 mm are cut with a 300 mm spacer block between the stop and the material.
  The stop moves to part length + 300 mm, the plan marks those cuts, and NOW CUTTING shows "USE 300 mm SPACER" in red.
  Both numbers are set in the Material library (0 turns it off).
- **Leftover IDs**: every leftover gets an ID made of its material's letter and a number (A1, A2 for one material, B1 for the next; letters are set in the Material library, and numbers of used-up leftovers are reused) to write on the physical piece. When cutting
  creates a leftover, its ID is shown in large green text on the Cutting tab. The plan says
  "Use leftover A12" when it uses one.
- **Cutting**: pick a material and press **Build plan**. Leftovers of that material are used first,
  then new stock, longest parts first. Select a cut and press **Send position** to move the stop,
  then **Cut done** after cutting. With "Send next position automatically" on, the next position
  goes out as soon as you mark a cut done.
- **Leftovers**: when every cut on a stick is finished, the source leftover is used up and the
  remainder is saved as a new leftover if it is at least the material's minimum. You can also
  add or delete leftovers by hand.
- **Terminal** (Settings menu): connect to a COM port and watch everything the TigerStop sends, live, as text or hex
  with timestamps. Type raw commands and press Enter or **Send**; the line ending box sets what is added.
- **TigerStop connection** (Settings menu; Connect and Disconnect stay at the top of the main window): pick the COM port and serial settings, connect, and use **Manual move**
  to test. The serial log shows everything sent (TX) and received (RX).

## TigerStop protocol

The app uses the TigerStop Amp 5.x RS-232 command set (Comm Spec 4.0,
https://github.com/TigerStop/TigerStopSDK/wiki/RS-232:-TigerStop-Serial). Tested target: Amp III firmware 5.23.
Commands end with a carriage return (CR).

| Action | Sent | Amp replies |
|---|---|---|
| Move to position | `MG<pos>` | `MGS <target>` when it starts, `MGF` when it arrives |
| Home | `MH` | `MGF` for each of its 3 moves |
| Stop / E-stop | `MS` / `ME` | `MSS` / `MES` |
| Read position | `P` | the position |
| Version (used to detect the amp) | `V` | e.g. `TigerStop Amp III ver = 5.23` |
| Help | `?` | command list |
| Any error | | `X EC=<code> <text>` |

**Find TigerStop** tries every COM port at 57600 (the amp default), 9600, 19200, 38400, 115200 and 230400 baud
(8-N-1, DTR and RTS on) until the amp answers `V`. After Connect, the status turns to "Connected" when the amp answers the version
query or anything else (a move, position or error); some amps answer `V` slowly or not at all, so no answer is
reported as a note, not an error. Positions are in the amp's units (inches unless MMEnable, D44, is on).
**Position offset** in Settings > TigerStop connection is added to every part length for calibration.

## Project layout

```
StopCut/
  Models/        Material, CutItem, Leftover, SerialSettings, AppData
  Services/      TigerStopController (serial port), CutPlanner, DataStore (JSON)
  ViewModels/    MainViewModel, PlannedCut / PlannedBar
  Mvvm/          ObservableObject, RelayCommand
  MainWindow.xaml
```

## Code signing policy

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

Release builds of StopCut.exe are built from this repository by the [Release workflow](.github/workflows/release.yml)
on GitHub Actions, and each release is signed only after it is approved by hand.

Team roles:

- Committers and reviewers: [ArtFather](https://github.com/ArtFather)
- Approvers: [ArtFather](https://github.com/ArtFather)

Every change from someone outside the team (a pull request) is reviewed by a committer before it is merged.

### Privacy

This program will not transfer any information to other networked systems unless specifically requested by the
user or the person installing or operating it. StopCut talks only to the TigerStop amp over a local serial (COM)
port and keeps its data in files on your computer.

## License

[MIT](LICENSE), plus the [End User License Agreement and Terms of Use](EULA.md) for using the app with machinery.
