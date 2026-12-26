# Changelog

All notable changes to **TeklaSteelStair** will be documented in this file.

## [1.3.1] - 2026-12-26

### Fixed
- **Railing on stairs whose stringers sit under the treads (set in from the edge).** The automatic mount did not see such a stringer and hung the posts on two thin plates that met nothing between the flanges of an I-section. Existing railings change when the stair is modified; check them before issuing drawings.
  - A horizontal arm of the post section now runs from the stringer web to the post, and the post ends at the arm. Flat bar posts get an upright plate instead.
  - Posts are evenly spaced; they were 750 and 1000 mm by turns.
  - The bottom post moves in until the stringer end is high enough for its arm or plate.
- Side-mounted posts at a landing stand where the handrail bends, and the mid rails bend at the same post. No short rail pieces are left beside it.
- Mid rails on a landing keep the same distance below the handrail as on the flight, up to a lowest gap of 500 mm.
- Side plates on I-section stringers are welded; the web is out of reach for bolts through the flange tips.
- Real widths and heights of IPE, HEA, HEB, UPN and UPE sections are used. They were estimated (UPN200 as 100 instead of 75 mm wide), which left gaps at mounts and supports.

## [1.3.0] - 2026-12-26

### Added
- **Railing without a stair (`SteelRailing`), installed with SteelStairPro:** a separate component for platforms, balconies, floor openings and ramps. Pick the points along the floor edge in order and finish with the middle button. Posts, mounts, infill, corners and presets are those of the stair railing.
  - The floor can lie left or right of the picking direction; corners may have any angle from 40 degrees and edges may slope up to 50 degrees.
  - *Close line* carries the railing around an opening or a platform without a start and an end.
  - *Floor finish* measures the heights from the finished floor when the picked level is the bare slab.
  - *Wall handrail only* gives a handrail on wall brackets.
  - It has its own saved settings; the stair dialog keeps its own.
- **Failures are reported, both plugins:** bolt or hole groups, end cuts and welds that Tekla refused, and a bolt standard that had to be replaced, are named in the status line and the log. They were silent before.

### Changed
- The status line follows the dialog language; it was always Turkish.

### Fixed
- Step-mounted balusters on U stairs with base plates could run into the next step by up to 15 mm.
- Railing base plates at a corner keep clear of each other also when the plate is wide. Post positions next to a corner can change when such a stair is modified.

## [1.2.1] - 2026-12-26

### Fixed
- Applying a railing preset switched both sides on. It now keeps the chosen side, so a one-sided railing stays one-sided.

## [1.2.0] - 2026-12-26

### Added
- **Live preview, both plugins:** the right side of the dialog shows the stair with the entered values before anything is created: 3D, side and plan views, drag to rotate, right-drag to pan, wheel to zoom, double-click to fit. It is drawn from the same calculation as the model. The panel can be closed; the choice is remembered.
- **Notices while typing:** errors and warnings of the stair appear under the preview, in the dialog language.

### Fixed
- Group titles lost their "&" and the riser recommendation was cut off.

## [1.1.0] - 2026-12-25

### Added
- **First riser (screed allowance), both plugins:** when the stair is erected before the screed is poured, enter its thickness on the Geometry tab. The lower point is the existing slab, stringers, base plates and columns stand on it, the first riser is higher by that amount and the remaining rise is divided equally. 0 (default) changes nothing.
- **Side-Mounted (Welded, No Plate)** railing mount. "Automatic" uses it on box stringers, where bolts cannot be tightened.
- A notice when a railing post has nothing behind it to connect to.

### Changed
- **SteelStairPro railing geometry rewritten. Existing railings change when the stair is modified; check them before issuing drawings.**
  - Every post foot is placed against the part that really carries it (stringer, tread or landing edge). Side plates touch both the stringer and the post, base plates lie on the tread, and wider gaps are bridged with plates.
  - Handrail, mid rails, balusters, panels and post heights share one height calculation. Rails are cut between posts and mitred at turns.
  - Posts no longer stand at corners, across the flight/landing joint or in the next tread; posts on treads stand at mid-tread.
  - U stairs: with a narrow well the inner railing moves onto the treads, with a wide well the landing edge is guarded.
  - Bolts are created only where the plate and the part behind it can take them, with an edge distance of at least 1.2 hole diameters. Box sections are welded.
  - On plate stringers with winders the railing is side-mounted; the flat top of the outer plate would cut through a sloping rail.
  - Flat bar and rectangular sections are measured after creation and turned if their wide face points the wrong way.
- New stairs start with a 120 mm wide railing plate, 100 mm vertical bolt spacing and P25*25*2 panel frames. The five railing presets were corrected.

## [1.0.2] - 2026-12-25

### Fixed
- **Winder stairs (90° with 3 or 4 winders) were one tread short:** the last rise at the top was twice the normal height. The missing tread is now created. Existing winder stairs change when they are modified; check them before issuing drawings.
- **Blank or invalid fields no longer stop the stair.** Empty profiles, materials, sizes and unselected lists get usable default values, so a stair appears and can be adjusted from the dialog. Points picked at the same level give a 3000 mm high stair with a notice, and picking the upper point first works too.
- **Left and right stringers shared part tags (Dualcoque):** holes and bolts of one side's base plate, end plate or angle could go to the plate on the other side.
- **Handrail on the second flight** started one rise too low after a mid-landing and was not parallel to the flight. It now follows the pitch line wherever the landing has room (straight landings and the outer side of turns). With a top tread at floor level the handrail now levels out at the last nosing.
- **U-stair with the landing back left open:** the outer railing ran straight across both flights. It now ends at the back corner and starts again on the other side.
- **Right-turn winders:** radial stiffeners lay on top of each other and the front lip of bent-plate treads was on the wrong edge.
- **Deep landing frames:** the stringer was no longer parallel to the flight when the landing frame is more than one rise deeper than the tread. The slope is now kept and the tread supports reach the horizontal part.
- **Sawtooth plate stringers:** some top end styles produced a self-crossing or zero-width outline.
- **"Going from distance"** now accounts for the mid-landing length. Turning stairs use the entered going and say so.
- Bolt and post spacings such as `62,5` are read as 62.5, not as 62 and 5.
- Clearing a bolt delete list, post spacing list or mid-rail height list now stays cleared, and never takes over the list of another stair.

### Changed
- Landing and winder stairs with too few risers are refused with the required minimum instead of being built above floor level.
- If Tekla cannot create some parts, the status line names their profile and material.

## [1.0.1] - 2026-12-22

### Fixed
- **Separate tread assemblies in SteelStair (V1):** the `StairInstaller.exe` published with v1.0.0 was built before the final assembly fix, so treads and landings of an existing stair could stay in one assembly after **Modify**. This release ships the corrected plugin: each tread, landing, column and stringer gets its own assembly. SteelStairPro already contained the fix.

### Changed
- Build scripts stop early when the previous installer is open, and `tools/verify-release.ps1` checks that both installers contain the current sources before a release.

## [1.0.0] - 2026-12-22

### Added
- **SteelStair (V1)** and **SteelStairPro (V2)** independent Tekla Open API plugins (`[Plugin("SteelStair")]` & `[Plugin("SteelStairPro")]`).
- **StairCore / StairProCore** multi-targeted (`net40;net48;net8.0`) geometry engine with 183 xUnit unit tests.
- **10 Stair Layouts:** Straight, Straight with Mid-Landing, 90° Landing (L/R), 90° 3-Winder (L/R), 90° 4-Winder (L/R), 180° Landing (L/R), with Bottom or Top point anchor modes.
- **Stringer & Tread Systems:** Monocoque, Dualcoque, Plate Straight, Plate Sawtooth stringers; Framed-with-stiffeners and U-bent plate treads; configurable per-tread assembly modes.
- **Railing System (SteelStairPro V2):** Configurable handrail, posts, mounting details, and infill styles (rails, vertical pickets, panels) across 3 dedicated tabs.
- **Bilingual UI (EN/TR):** WinForms dialog with custom image dropdowns, dynamic CAD schematic previews, and persistent user defaults (`UserDefaultsStore`).
- **Universal Installers (`StairInstaller.exe` & `SteelStairProInstaller.exe`):** Pre-built support for Tekla Structures `19.0`, `2023.0`, `2025.0`, `2026.0` plus `DynamicPluginBuilder` runtime compilation for intermediate versions (`v19.0` – `2026+`).
- Open-source repository structure, CI workflow, MIT License, and bilingual documentation.
