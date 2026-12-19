using System.Linq;
using UnityEngine;
using Verse;

namespace Lilly.GravshipSmallFootprint
{
    public class SmallFootprintMod : Mod
    {
        private readonly SmallFootprintSettings settings;
        private string additionalGraphicScalePercentBuffer;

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

            Widgets.Label(new Rect(x, y, width, 26f), "이미지 크기 설정");
            y += 30f;

            Widgets.Label(new Rect(x + 12f, y, 190f, 28f), "이미지 추가 확대 비율");
            int additionalScalePercent = settings.AdditionalGraphicScalePercent;
            Widgets.TextFieldNumeric<int>(
                new Rect(x + 205f, y, 72f, 28f),
                ref additionalScalePercent,
                ref additionalGraphicScalePercentBuffer,
                0f,
                500f);

            if (additionalScalePercent != settings.AdditionalGraphicScalePercent)
            {
                settings.AdditionalGraphicScalePercent = additionalScalePercent;
                WriteSettings();
            }

            Widgets.Label(new Rect(x + 283f, y, 24f, 28f), "%");
            Widgets.Label(new Rect(x + 315f, y, width - 315f, 28f), "0% = 1×1 / 100% = 2×2");
            y += 34f;

            Widgets.Label(new Rect(x + 12f, y, width - 12f, 24f), "• 선택한 구조물의 실제 점유 공간: 1 × 1 (확대하지 않음)");
            y += 24f;
            Widgets.Label(new Rect(x + 12f, y, width - 12f, 24f), "• 이미지 기준 크기: 1 × 1, 입력한 비율만큼 가로·세로 확대");
            y += 24f;
            Widgets.Label(new Rect(x + 12f, y, width - 12f, 24f), "• 상호작용 지점: 1 × 1 구조물 주변으로 자동 보정");
            y += 36f;

            GUI.color = new Color(1f, 0.82f, 0.35f);
            Widgets.Label(new Rect(x, y, width, 42f), "이미지 확대 설정과 구조물 선택 변경은 저장 후 게임을 재시작하면 적용됩니다.");
            GUI.color = Color.white;
        }
    }
}
