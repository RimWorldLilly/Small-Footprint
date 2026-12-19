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
        private static bool originalFootprintsCaptured;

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

            foreach (ThingDef def in GetSelectableDefinitions())
            {
                if (def.size.x == 1 && def.size.z == 1)
                {
                    OriginalOneTileDefNames.Add(def.defName);
                }
            }

            originalFootprintsCaptured = true;
            Log.Message("[Small Footprint] 원래 1x1 구조물 " + OriginalOneTileDefNames.Count + "개를 식별했습니다.");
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
                    // 0%는 정확히 1x1이며, 추가 확대는 이미지에만 적용한다.
                    def.graphicData.drawSize = new Vector2(graphicScale, graphicScale);
                    RefreshGraphic(def);
                }

                if (def.hasInteractionCell)
                {
                    def.interactionCellOffset = CorrectInteractionOffset(def);
                }

                appliedCount++;
            }

            Log.Message("[Small Footprint] 적용 완료: " + appliedCount + "개 구조물의 점유 크기를 1x1로 설정하고 그래픽을 "
                + graphicScale.ToString("0.##") + "x 확대했습니다.");
            return appliedCount;
        }

        private static IntVec3 CorrectInteractionOffset(ThingDef def)
        {
            IntVec3 offset = def.interactionCellOffset;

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
                // GraphicData 내부 캐시를 비워 새 drawSize로 그래픽을 다시 만들게 한다.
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
