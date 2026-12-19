# AI Work Guide

## Overview

- Mod: Small Footprint
- PackageId: Lilly.GravshipSmallFootprint
- Target: RimWorld 1.7
- DLC dependencies: Odyssey and Biotech
- Implementation: C# settings/UI/runtime Def changes. The former XML-only patches have been removed.

## Main behavior

- At first launch, the 37 structures supported by the previous XML patches are selected by default.
- Players can select additional player-buildable structures from all active mods.
- Newly discovered structures are not selected automatically.
- Selected structures receive a 1x1 footprint. Their graphic draw size uses a 1x1 baseline multiplied by the configured additional percentage. At 0% the draw size is 1x1; at 50% it is 1.5x1.5; at 100% it is 2x2. The allowed setting range is 0-500%.
- VoidMonolith now uses the same 1x1 graphic baseline and percentage multiplier as every other selected structure; the old hard-coded 1.2x1.2 exception has been removed.
- The additional graphic scale affects GraphicData.drawSize only. It must never modify ThingDef.size, which remains 1x1 for selected structures.
- Structures with hasInteractionCell keep their original adjacent offset if it is already within one cell. Center or distant offsets are normalized to a neighboring cell while preserving the strongest original direction.
- Settings are stored in SmallFootprintSettings; changes are applied during startup after Def loading. Restart the game after editing the selection or graphic scale.
- The selector's bottom-left checkbox hides structures whose original footprint was 1x1. The filter does not change selection membership.
- SmallFootprintRuntime captures original 1x1 Def names after all Def loading and before applying selected size changes. Do not determine original size from the already-modified ThingDef.size.

## UI

- Main mod options: selected structure count, selector-window entry point, integer additional graphic scale field (0-500%), footprint/graphic-scale summary and restart notice.
- The graphic scale field is labelled "이미지 추가 확대 비율". It uses Widgets.TextFieldNumeric<int>; 0% means 1x1 and 100% means 2x2.
- The setting is persisted through ModSettings and WriteSettings when its parsed value changes.
- Selector window: three columns (source mod, build designation category, structure tiles).
- Each structure tile renders its Def UI icon in an 80x80 pixel square.
- The right column supports label/DefName search and select-all / deselect-all for the currently filtered results.
- Save writes the working selection and hide-original-1x1 filter to ModSettings. Cancel and the close button discard unsaved edits.
- The footer checkbox is labelled "원래 1칸 구조물 숨기기". Filtering only hides tiles and keeps their selected state.

## Files

| Path | Purpose |
|---|---|
| Source/SmallFootprintMod.cs | Mod entry point and main mod-options page |
| Source/SmallFootprintSettings.cs | Default 37 Def names, persistent selection, visibility filter and graphic-scale percentage |
| Source/SmallFootprintRuntime.cs | Candidate discovery, 1x1 footprint/graphic scaling, and interaction-offset correction |
| Source/BuildingSelectionWindow.cs | Three-column structure-selection UI and 80px icon tiles |
| Source/LillyGravshipSmallFootprint.csproj | RimWorld 1.7 / .NET 10 project |
| Build.bat | Relative-path build script |
| About/About.xml | Mod metadata and user-facing feature summary |
| CHANGELOG.txt | Versioned change history |

## Technical notes

- Candidate structures are ThingDefs with ThingCategory.Building that are player-buildable, plus the previously patched VoidMonolith. Frames and blueprints are excluded.
- The source-mod list uses ThingDef.modContentPack.Name; the category list uses designationCategory. Defs without a designation category appear under the uncategorized group.
- Original footprint visibility is based on the captured Def size before this mod changes selected structures. A checkbox filter must not infer original size from the live Def after applying 1x1.
- ThingDef.size controls the footprint; GraphicData.drawSize controls the graphic dimensions. The percentage multiplier must be applied only to drawSize.
- GraphicData.cachedGraphic is invalidated before rebuilding ThingDef.graphic, otherwise an existing cached graphic can keep its previous draw size.
- For interaction-cell structures, the offset is a local Def offset that the game rotates with the placed building. Keep valid 8-way neighboring offsets; normalize offsets farther than one cell to the dominant cardinal axis. A zero offset uses one local forward cell (0,0,1), then the game's normal placement rotation is applied.
- Do not apply settings from the selector window while a map is running. Def footprint changes must be in effect before maps register building occupancy.
- Do not reintroduce the deleted XML patches; doing so would make unchecked structures remain modified independently of saved settings.

## Current limitations / verification

- The 80x80 value defines the UI icon draw rectangle in the selector. Actual texture pixels are scaled to fit inside that square while preserving their aspect ratio.
- This environment can update repository files but cannot run the user's local RimWorld build or test an in-game save. Run the root Build.bat locally and verify the selector UI, each of the 37 defaults, a custom mod building, several percentage values including 0%, 50% and 100%, interaction-cell access, and a saved game reload.
