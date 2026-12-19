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
- VoidMonolith uses the same 1x1 graphic baseline and percentage multiplier as every other selected structure.
- The original GraphicData draw size and all draw offsets (general, North, East, South, West) are captured before resizing. Draw offsets are scaled independently on X/Z in proportion to the target draw size. Preserve the original vertical Y offset.
- The additional graphic scale affects GraphicData.drawSize and the matching draw offsets only. It must never modify ThingDef.size, which remains 1x1 for selected structures.
- RimWorld 1.7 generates separate ThingDefs for each building's normal blueprint, install/reinstall blueprint, and construction frame. These generated Defs copy the building's original size during generation. After changing a selected building's own size, also iterate all ThingDefs, find entries where IsBlueprint or IsFrame is true and entityDefToBuild points to the selected building, and set their size to 1x1. This keeps placement, installation/reinstallation, blueprint occupancy, and construction-frame occupancy consistent before the building is completed.
- The main building selector must continue excluding generated blueprint/frame Defs; they inherit selection through their entityDefToBuild relationship and must not become separate user-selectable entries.
- Buildings with hasInteractionCell have their interactionCellOffset normalized to an adjacent cell. Buildings using multipleInteractionCellOffsets have every listed offset normalized as well.
- Ordinary sittable furniture uses occupied cells to find a sitting spot; it does not use interactionCellOffset for normal chair sitting. Do not move a chair's sitting spot using interactionCellOffset.
- Structures with hasInteractionCell keep their original adjacent offset if it is already within one cell. Center or distant offsets are normalized to a neighboring cell while preserving the strongest original direction.
- Settings are stored in SmallFootprintSettings; changes are applied during startup after Def loading. Restart the game after editing the selection or graphic scale.
- The selector's bottom-left checkbox hides structures whose original footprint was 1x1. The filter does not change selection membership.
- SmallFootprintRuntime captures original footprints and GraphicData settings after all Def loading and before applying selected size changes. Never calculate original draw offsets from an already-scaled GraphicData instance.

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
| Source/SmallFootprintRuntime.cs | Candidate discovery, 1x1 size for building/blueprint/install-blueprint/frame Defs, proportional graphic draw-offset scaling, interaction-offset correction |
| Source/BuildingSelectionWindow.cs | Three-column structure-selection UI and 80px icon tiles |
| Source/LillyGravshipSmallFootprint.csproj | RimWorld 1.7 / .NET 10 project |
| Build.bat | Relative-path build script |
| About/About.xml | Mod metadata and user-facing feature summary |
| CHANGELOG.txt | Versioned change history |

## Technical notes

- Candidate structures are ThingDefs with ThingCategory.Building that are player-buildable, plus the previously patched VoidMonolith. Frames and blueprints are excluded.
- The source-mod list uses ThingDef.modContentPack.Name; the category list uses designationCategory. Defs without a designation category appear under the uncategorized group.
- Original footprint visibility is based on the captured Def size before this mod changes selected structures.
- ThingDef.size controls the footprint; GraphicData.drawSize controls the graphic dimensions. The percentage multiplier must be applied only to drawSize.
- GraphicData.drawOffset and drawOffsetNorth/East/South/West are render-position offsets. Scale their X and Z components by target/original drawSize while retaining Y. Capture them before any resize and rebuild GraphicData.cachedGraphic afterwards.
- ThingDefGenerator_Buildings copies the source building size into generated blueprint and frame ThingDefs. Therefore update those generated Defs using their entityDefToBuild reference after applying the selected parent building size. Include both regular and install/reinstall blueprint Defs.
- GenConstruct.CanPlaceBlueprintAt evaluates BuildableDef.Size; blueprint Defs have their own copied size. Frame.DrawAt and frame occupancy also use the frame Def size. Updating only the parent building cannot affect those earlier stages.
- Do not apply settings from the selector window while a map is running. Def footprint changes must be in effect before maps register building occupancy.
- Do not reintroduce the deleted XML patches; doing so would make unchecked structures remain modified independently of saved settings.

## Current limitations / verification

- The 80x80 value defines the UI icon draw rectangle in the selector. Actual texture pixels are scaled to fit inside that square while preserving their aspect ratio.
- This environment can update repository files but cannot run the user's local RimWorld build or test an in-game save. Run the root Build.bat locally and verify the selector UI, each of the 37 defaults, a custom multi-cell building's normal blueprint, install/reinstall blueprint, active construction frame, map occupancy and placement rejection outside the 1x1 tile, graphic scale values, interaction-cell access, and a saved game reload.
