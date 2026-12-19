using System.Linq;
using UnityEngine;
using Verse;

namespace Lilly.GravshipSmallFootprint
{
    public class SmallFootprintMod : Mod
    {
        private readonly SmallFootprintSettings settings;

        public SmallFootprintMod(ModContentPack content) : base(content)
        {
            settings = GetSettings<SmallFootprintSettings>();
            settings.InitializeDefaultsIfNeeded();

            // 모든 모드의 Def 로드가 끝난 뒤, 원래 크기를 기록하고 선택 항목을 적용한다.
            LongEventHandler.ExecuteWhenFinished(() =>
            {
                SmallFootprintRuntime.CaptureOriginalFootprints();
                SmallFootprintRuntime.ApplySelectedDefinitions(settings);
            });
        }

        public override string SettingsCategory()
        {
            return "Small Footprint";
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            float x = inRect.x + 12f;
            float width = inRect.width - 24f;
            float y = inRect.y + 12f;

            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(x, y, width, 34f), "Small Footprint");
            Text.Font = GameFont.Small;
            y += 42f;

            var definitions = SmallFootprintRuntime.GetSelectableDefinitions();
            int totalStructures = definitions.Count;
            int selectedStructures = definitions.Count(def => settings.IsSelected(def.defName));

            Widgets.Label(new Rect(x, y, width, 28f),
                "선택된 구조물: " + selectedStructures + "개 / 검색 가능한 구조물: " + totalStructures + "개");
            y += 36f;

            if (Widgets.ButtonText(new Rect(x, y, 230f, 36f), "구조물 선택 및 관리..."))
            {
                Find.WindowStack.Add(new BuildingSelectionWindow(settings, WriteSettings));
            }

            y += 48f;
            Widgets.DrawLineHorizontal(x, y, width);
            y += 14f;

            Widgets.Label(new Rect(x, y, width, 26f), "적용 설정");
            y += 28f;
            Widgets.Label(new Rect(x + 12f, y, width - 12f, 24f), "• 선택한 구조물의 점유 공간: 1 × 1");
            y += 24f;
            Widgets.Label(new Rect(x + 12f, y, width - 12f, 24f), "• 그래픽 표시 크기: 1 × 1 (VoidMonolith는 기존 1.2 × 1.2 유지)");
            y += 24f;
            Widgets.Label(new Rect(x + 12f, y, width - 12f, 24f), "• 상호작용 지점: 1 × 1 구조물 주변으로 자동 보정");
            y += 36f;

            GUI.color = new Color(1f, 0.82f, 0.35f);
            Widgets.Label(new Rect(x, y, width, 42f), "설정 변경은 저장 후 게임을 재시작하면 적용됩니다.");
            GUI.color = Color.white;
        }
    }
}
