using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Verse;

namespace Lilly.GravshipSmallFootprint
{
    public static class SmallFootprintRuntime
    {
        private const string VoidMonolithDefName = "VoidMonolith";
        private static readonly FieldInfo CachedGraphicField =
            typeof(GraphicData).GetField("cachedGraphic", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly HashSet<string> OriginalOneTileDefNames = new HashSet<string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, OriginalGraphicSettings> OriginalGraphicSettingsByDefName =
            new Dictionary<string, OriginalGraphicSettings>(StringComparer.Ordinal);
        private static bool originalFootprintsCaptured;

        private sealed class OriginalGraphicSettings
        {
            public Vector2 DrawSize;
            public Vector3 DrawOffset;
            public Vector3? DrawOffsetNorth;
            public Vector3? DrawOffsetEast;
            public Vector3? DrawOffsetSouth;
            public Vector3? DrawOffsetWest;
        }

        public static List<ThingDef> GetSelectableDefinitions()
        {
            return DefDatabase<ThingDef>.AllDefsListForReading
                .Where(IsSelectableBuilding)
                .OrderBy(GetSourceName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(def => def.designationCategory == null ? string.Empty : def.designationCategory.LabelCap.ToString(), StringComparer.OrdinalIgnoreCase)
                .ThenBy(def => def.LabelCap.ToString(), StringComparer.OrdinalIgnoreCase)
                .ThenBy(def => def.defName, StringComparer.Ordinal)
                .ToList();
        }

        public static void CaptureOriginalFootprints()
        {
            if (originalFootprintsCaptured)
            {
                return;
            }

            OriginalOneTileDefNames.Clear();
            OriginalGraphicSettingsByDefName.Clear();

            foreach (ThingDef def in GetSelectableDefinitions())
            {
                if (def.size.x == 1 && def.size.z == 1)
                {
                    OriginalOneTileDefNames.Add(def.defName);
                }

                if (def.graphicData != null)
                {
                    GraphicData graphicData = def.graphicData;
                    OriginalGraphicSettingsByDefName[def.defName] = new OriginalGraphicSettings
                    {
                        DrawSize = graphicData.drawSize,
                        DrawOffset = graphicData.drawOffset,
                        DrawOffsetNorth = graphicData.drawOffsetNorth,
                        DrawOffsetEast = graphicData.drawOffsetEast,
                        DrawOffsetSouth = graphicData.drawOffsetSouth,
                        DrawOffsetWest = graphicData.drawOffsetWest
                    };
                }
            }

            originalFootprintsCaptured = true;
            Log.Message("[Small Footprint] 원래 1x1 구조물 " + OriginalOneTileDefNames.Count
                + "개와 그래픽 오프셋 " + OriginalGraphicSettingsByDefName.Count + "개의 원본 정보를 기록했습니다.");
        }

        public static bool WasOriginallyOneTile(ThingDef def)
        {
            if (def == null)
            {
                return false;
            }

            if (!originalFootprintsCaptured)
            {
                CaptureOriginalFootprints();
            }

            return OriginalOneTileDefNames.Contains(def.defName);
        }

        public static bool IsSelectableBuilding(ThingDef def)
        {
            if (def == null || def.category != ThingCategory.Building || def.IsFrame || def.IsBlueprint)
            {
                return false;
            }

            // 메뉴에 나오지 않는 일반 비건축물은 제외하되 기존 XML 대상인 공허 모노리스는 유지한다.
            return def.BuildableByPlayer || def.defName == VoidMonolithDefName;
        }

        public static string GetSourceName(ThingDef def)
        {
            return def == null || def.modContentPack == null
                ? "알 수 없는 모드"
                : def.modContentPack.Name;
        }

        public static int ApplySelectedDefinitions(SmallFootprintSettings settings)
        {
            if (settings == null)
            {
                return 0;
            }

            if (!originalFootprintsCaptured)
            {
                CaptureOriginalFootprints();
            }

            List<ThingDef> definitions = GetSelectableDefinitions();
            int appliedCount = 0;
            float graphicScale = 1f + settings.AdditionalGraphicScalePercent / 100f;

            foreach (ThingDef def in definitions)
            {
                if (!settings.IsSelected(def.defName))
                {
                    continue;
                }

                def.size = new IntVec2(1, 1);

                if (def.graphicData != null)
                {
                    Vector2 targetDrawSize = new Vector2(graphicScale, graphicScale);
                    ApplyGraphicScaleAndOffsets(def, targetDrawSize);
                    RefreshGraphic(def);
                }

                if (def.hasInteractionCell)
                {
                    def.interactionCellOffset = CorrectInteractionOffset(def.interactionCellOffset);
                }

                // 일부 다중 상호작용 건물은 hasInteractionCell 대신 오프셋 목록을 사용한다.
                if (def.multipleInteractionCellOffsets != null && def.multipleInteractionCellOffsets.Count > 0)
                {
                    List<IntVec3> correctedOffsets = def.multipleInteractionCellOffsets
                        .Select(CorrectInteractionOffset)
                        .Distinct()
                        .ToList();

                    def.multipleInteractionCellOffsets.Clear();
                    def.multipleInteractionCellOffsets.AddRange(correctedOffsets);
                }

                appliedCount++;
            }

            // RimWorld는 건물 본체와 별도로 Blueprint/설치 Blueprint/Frame Def를 만들면서
            // 생성 당시의 원래 크기를 복사한다. 본체만 변경하면 배치/건설 중에는 이전
            // 크기의 OccupiedRect가 사용되므로 연결된 보조 Def도 함께 변경한다.
            int adjustedStageDefCount = ApplyBlueprintAndFrameFootprints(settings);

            Log.Message("[Small Footprint] 적용 완료: " + appliedCount
                + "개 구조물 본체 및 " + adjustedStageDefCount
                + "개 청사진/설치 청사진/건설 프레임의 점유 크기를 1x1로 설정했습니다. 그래픽은 "
                + graphicScale.ToString("0.##") + "x 확대했습니다.");
            return appliedCount;
        }

        private static int ApplyBlueprintAndFrameFootprints(SmallFootprintSettings settings)
        {
            int adjustedCount = 0;
            IntVec2 targetSize = new IntVec2(1, 1);

            foreach (ThingDef stageDef in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (!stageDef.IsBlueprint && !stageDef.IsFrame)
                {
                    continue;
                }

                ThingDef buildingDef = stageDef.entityDefToBuild as ThingDef;
                if (buildingDef == null || !settings.IsSelected(buildingDef.defName))
                {
                    continue;
                }

                if (stageDef.size.x == targetSize.x && stageDef.size.z == targetSize.z)
                {
                    continue;
                }

                stageDef.size = targetSize;
                adjustedCount++;
            }

            return adjustedCount;
        }

        private static void ApplyGraphicScaleAndOffsets(ThingDef def, Vector2 targetDrawSize)
        {
            GraphicData graphicData = def.graphicData;
            if (graphicData == null)
            {
                return;
            }

            OriginalGraphicSettings original;
            if (!OriginalGraphicSettingsByDefName.TryGetValue(def.defName, out original))
            {
                // 예외적인 후발 Def에도 안전하게 대응한다.
                original = new OriginalGraphicSettings
                {
                    DrawSize = graphicData.drawSize,
                    DrawOffset = graphicData.drawOffset,
                    DrawOffsetNorth = graphicData.drawOffsetNorth,
                    DrawOffsetEast = graphicData.drawOffsetEast,
                    DrawOffsetSouth = graphicData.drawOffsetSouth,
                    DrawOffsetWest = graphicData.drawOffsetWest
                };
                OriginalGraphicSettingsByDefName[def.defName] = original;
            }

            float scaleX = GetSafeScale(targetDrawSize.x, original.DrawSize.x);
            float scaleZ = GetSafeScale(targetDrawSize.y, original.DrawSize.y);

            graphicData.drawSize = targetDrawSize;

            // drawOffset도 원본 이미지 크기에 비례시켜 축소/확대된 그래픽과 위치를 일치시킨다.
            graphicData.drawOffset = ScaleDrawOffset(original.DrawOffset, scaleX, scaleZ);
            graphicData.drawOffsetNorth = ScaleDrawOffset(original.DrawOffsetNorth, scaleX, scaleZ);
            graphicData.drawOffsetEast = ScaleDrawOffset(original.DrawOffsetEast, scaleX, scaleZ);
            graphicData.drawOffsetSouth = ScaleDrawOffset(original.DrawOffsetSouth, scaleX, scaleZ);
            graphicData.drawOffsetWest = ScaleDrawOffset(original.DrawOffsetWest, scaleX, scaleZ);
        }

        private static float GetSafeScale(float targetSize, float originalSize)
        {
            if (Math.Abs(originalSize) < 0.0001f)
            {
                return 1f;
            }

            return targetSize / originalSize;
        }

        private static Vector3 ScaleDrawOffset(Vector3 offset, float scaleX, float scaleZ)
        {
            return new Vector3(offset.x * scaleX, offset.y, offset.z * scaleZ);
        }

        private static Vector3? ScaleDrawOffset(Vector3? offset, float scaleX, float scaleZ)
        {
            if (!offset.HasValue)
            {
                return null;
            }

            return ScaleDrawOffset(offset.Value, scaleX, scaleZ);
        }

        private static IntVec3 CorrectInteractionOffset(IntVec3 offset)
        {
            // 기존 상호작용 위치가 1x1 건물의 바로 인접한 칸이면 원래 위치를 유지한다.
            if ((offset.x != 0 || offset.z != 0)
                && Math.Abs(offset.x) <= 1
                && Math.Abs(offset.z) <= 1)
            {
                return new IntVec3(offset.x, 0, offset.z);
            }

            // 오프셋이 중심이면 로컬 정면 한 칸을 사용한다. 설치 회전은 게임이 별도로 적용한다.
            if (offset.x == 0 && offset.z == 0)
            {
                return new IntVec3(0, 0, 1);
            }

            // 기존 위치가 여러 칸 떨어져 있으면 가장 큰 축의 방향을 유지하면서 한 칸으로 줄인다.
            if (Math.Abs(offset.x) > Math.Abs(offset.z))
            {
                return new IntVec3(Math.Sign(offset.x), 0, 0);
            }

            return new IntVec3(0, 0, Math.Sign(offset.z));
        }

        private static void RefreshGraphic(ThingDef def)
        {
            if (def.graphicData == null || def.graphicData.graphicClass == null)
            {
                return;
            }

            if (CachedGraphicField == null)
            {
                Log.Warning("[Small Footprint] GraphicData.cachedGraphic 필드를 찾지 못해 그래픽 갱신을 건너뜁니다.");
                return;
            }

            try
            {
                // GraphicData 내부 캐시를 비워 새 drawSize와 drawOffset으로 그래픽을 다시 만들게 한다.
                CachedGraphicField.SetValue(def.graphicData, null);
                def.graphic = def.graphicData.Graphic;
            }
            catch (Exception exception)
            {
                Log.Warning("[Small Footprint] " + def.defName + " 그래픽 갱신 실패: " + exception.Message);
            }
        }
    }
}
