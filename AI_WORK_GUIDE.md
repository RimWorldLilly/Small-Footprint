# AI Work Guide

## Overview
- Mod: Small Footprint
- PackageId: `Lilly.GravshipSmallFootprint`
- Target: RimWorld 1.7 with Odyssey and Biotech
- Implementation: XML Def patches only; no C# assembly.

## Files
- `About/About.xml`: metadata and Odyssey/Biotech dependencies.
- `Patches/Odyssey_OneTileBuildings.xml`: selected Odyssey gravship/orbital structures.
- `Patches/Biotech_OneTileBuildings.xml`: selected Biotech structures.

All patched buildings have `size` and `graphicData.drawSize` set to `(1,1)`. Game-provided texture paths remain in use; this mod does not copy textures. The unrelated administrator database and ancient ruin remains are excluded.
