using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace Lilly.GravshipSmallFootprint
{
    public class BuildingSelectionWindow : Window
    {
        private const float IconSize = 80f;
        private const float TileWidth = 108f;
        private const float TileHeight = 128f;
        private const float RowHeight = 30f;
        private const string AllModesKey = "__ALL_MODS__";
        private const string AllCategoriesKey = "__ALL_CATEGORIES__";
        private const string NoCategoryKey = "__NO_CATEGORY__";

        private readonly SmallFootprintSettings settings;
        private readonly Action saveSettings;
        private readonly HashSet<string> workingSelection;
        private bool workingHideOriginalOneTileStructures;

        private List<ThingDef> candidateDefinitions = new List<ThingDef>();
        private string selectedMode = AllModesKey;
        private string selectedCategory = AllCategoriesKey;
        private string searchText = string.Empty;

        private Vector2 modeScroll;
        private Vector2 categoryScroll;
        private Vector2 structureScroll;

        public BuildingSelectionWindow(SmallFootprintSettings settings, Action saveSettings)
        {
            this.settings = settings;
            this.saveSettings = saveSettings;
            workingSelection = new HashSet<string>(settings.GetSelectedDefNames(), StringComparer.Ordinal);
            workingHideOriginalOneTileStructures = settings.HideOriginalOneTileStructures;

            doCloseX = true;
            doCloseButton = false;
            closeOnClickedOutside = false;
            absorbInputAroundWindow = true;
            resizeable = true;
        }

        public override Vector2 InitialSize
        {
            get
            {
                return new Vector2(
                    Mathf.Min(1480f, UI.screenWidth * 0.92f),
                    Mathf.Min(920f, UI.screenHeight * 0.90f));
            }
        }

        public override void PreOpen()
        {
            base.PreOpen();
            candidateDefinitions = SmallFootprintRuntime.GetSelectableDefinitions();
        }

        public override void DoWindowContents(Rect inRect)
        {
            Widgets.Label(new Rect(inRect.x + 4f, inRect.y + 2f, inRect.width - 8f, 30f),
                "구조물 선택 및 관리 — 아이콘 미리보기 80 × 80 px");

            float footerHeight = 42f;
            float bodyTop = inRect.y + 38f;
            float bodyHeight = inRect.height - 38f - footerHeight;
            float columnGap = 8f;
            float modeWidth = Mathf.Clamp(inRect.width * 0.17f, 175f, 225f);
            float categoryWidth = Mathf.Clamp(inRect.width * 0.17f, 175f, 225f);
            float structureWidth = inRect.width - modeWidth - categoryWidth - columnGap * 2f;

            Rect modeRect = new Rect(inRect.x, bodyTop, modeWidth, bodyHeight);
            Rect categoryRect = new Rect(modeRect.xMax + columnGap, bodyTop, categoryWidth, bodyHeight);
            Rect structureRect = new Rect(categoryRect.xMax + columnGap, bodyTop, structureWidth, bodyHeight);

            DrawModeColumn(modeRect);
            DrawCategoryColumn(categoryRect);
            DrawStructureColumn(structureRect);

            float footerY = inRect.yMax - footerHeight + 4f;
            int selectedCount = workingSelection.Count;
            Widgets.CheckboxLabeled(
                new Rect(inRect.x + 4f, footerY, 260f, 32f),
                "원래 1칸 구조물 숨기기",
                ref workingHideOriginalOneTileStructures);

            Widgets.Label(new Rect(inRect.x + 270f, footerY + 4f, inRect.width - 500f, 28f),
                "선택됨: " + selectedCount + "개 (숨긴 구조물 포함)");

            if (Widgets.ButtonText(new Rect(inRect.xMax - 222f, footerY, 104f, 32f), "취소"))
            {
                Close();
            }

            if (Widgets.ButtonText(new Rect(inRect.xMax - 108f, footerY, 104f, 32f), "저장"))
            {
                settings.SetSelectedDefNames(workingSelection);
                settings.HideOriginalOneTileStructures = workingHideOriginalOneTileStructures;
                if (saveSettings != null)
                {
                    saveSettings();
                }
                Close();
            }
        }

        private void DrawModeColumn(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            Widgets.Label(new Rect(rect.x + 8f, rect.y + 6f, rect.width - 16f, 24f), "모드 목록");

            List<ThingDef> modeDefinitions = GetDefinitionsAfterVisibilityFilter();
            List<string> modes = modeDefinitions
                .Select(SmallFootprintRuntime.GetSourceName)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ToList();
            modes.Insert(0, AllModesKey);

            DrawStringList(
                new Rect(rect.x + 6f, rect.y + 34f, rect.width - 12f, rect.height - 40f),
                modes,
                value => value == AllModesKey
                    ? "전체 모드 (" + modeDefinitions.Count + ")"
                    : value + " (" + CountForMode(value) + ")",
                selectedMode,
                value =>
                {
                    selectedMode = value;
                    selectedCategory = AllCategoriesKey;
                    categoryScroll = Vector2.zero;
                    structureScroll = Vector2.zero;
                },
                ref modeScroll);
        }

        private void DrawCategoryColumn(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            Widgets.Label(new Rect(rect.x + 8f, rect.y + 6f, rect.width - 16f, 24f), "카테고리 목록");

            List<string> categories = GetCategoryKeys();
            DrawStringList(
                new Rect(rect.x + 6f, rect.y + 34f, rect.width - 12f, rect.height - 40f),
                categories,
                value => GetCategoryLabel(value) + " (" + CountForCategory(value) + ")",
                selectedCategory,
                value =>
                {
                    selectedCategory = value;
                    structureScroll = Vector2.zero;
                },
                ref categoryScroll);
        }

        private void DrawStringList(
            Rect scrollRect,
            IList<string> values,
            Func<string, string> labelFor,
            string selectedValue,
            Action<string> onClick,
            ref Vector2 scrollPosition)
        {
            float viewHeight = Mathf.Max(scrollRect.height, values.Count * RowHeight);
            Rect viewRect = new Rect(0f, 0f, scrollRect.width - 16f, viewHeight);
            Widgets.BeginScrollView(scrollRect, ref scrollPosition, viewRect);

            for (int i = 0; i < values.Count; i++)
            {
                Rect rowRect = new Rect(0f, i * RowHeight, viewRect.width, RowHeight - 2f);
                bool isSelected = values[i] == selectedValue;
                Widgets.DrawOptionBackground(rowRect, isSelected);
                Widgets.DrawHighlightIfMouseover(rowRect);

                TextAnchor oldAnchor = Text.Anchor;
                bool oldWordWrap = Text.WordWrap;
                Text.Anchor = TextAnchor.MiddleLeft;
                Text.WordWrap = false;
                Widgets.LabelEllipses(rowRect.ContractedBy(5f), labelFor(values[i]));
                Text.Anchor = oldAnchor;
                Text.WordWrap = oldWordWrap;

                if (Widgets.ButtonInvisible(rowRect, true))
                {
                    onClick(values[i]);
                }
            }

            Widgets.EndScrollView();
        }

        private void DrawStructureColumn(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            Widgets.Label(new Rect(rect.x + 8f, rect.y + 6f, 130f, 24f), "구조물 선택");

            Rect searchRect = new Rect(rect.x + 142f, rect.y + 4f, rect.width - 150f, 28f);
            searchText = Widgets.TextField(searchRect, searchText ?? string.Empty);

            List<ThingDef> visibleDefinitions = GetFilteredDefinitions();
            int visibleSelectedCount = visibleDefinitions.Count(def => workingSelection.Contains(def.defName));
            float toolbarY = rect.y + 36f;

            Widgets.Label(new Rect(rect.x + 8f, toolbarY + 4f, 160f, 24f),
                "검색 결과 " + visibleDefinitions.Count + "개 / 선택 " + visibleSelectedCount + "개");

            if (Widgets.ButtonText(new Rect(rect.xMax - 230f, toolbarY, 108f, 28f), "목록 전체 선택"))
            {
                foreach (ThingDef def in visibleDefinitions)
                {
                    workingSelection.Add(def.defName);
                }
            }

            if (Widgets.ButtonText(new Rect(rect.xMax - 116f, toolbarY, 108f, 28f), "목록 전체 해제"))
            {
                foreach (ThingDef def in visibleDefinitions)
                {
                    workingSelection.Remove(def.defName);
                }
            }

            Rect scrollRect = new Rect(
                rect.x + 6f,
                toolbarY + 32f,
                rect.width - 12f,
                rect.height - 76f);

            if (visibleDefinitions.Count == 0)
            {
                Widgets.Label(new Rect(scrollRect.x + 8f, scrollRect.y + 12f, scrollRect.width - 16f, 28f),
                    "조건에 맞는 구조물이 없습니다.");
                return;
            }

            int columns = Mathf.Max(1, Mathf.FloorToInt((scrollRect.width - 18f) / TileWidth));
            int rows = Mathf.CeilToInt((float)visibleDefinitions.Count / columns);
            Rect viewRect = new Rect(0f, 0f, columns * TileWidth, rows * TileHeight);

            Widgets.BeginScrollView(scrollRect, ref structureScroll, viewRect);

            for (int i = 0; i < visibleDefinitions.Count; i++)
            {
                ThingDef def = visibleDefinitions[i];
                int column = i % columns;
                int row = i / columns;
                Rect tileRect = new Rect(column * TileWidth + 2f, row * TileHeight + 2f, TileWidth - 5f, TileHeight - 5f);
                DrawStructureTile(tileRect, def);
            }

            Widgets.EndScrollView();
        }

        private void DrawStructureTile(Rect tileRect, ThingDef def)
        {
            bool selected = workingSelection.Contains(def.defName);
            Widgets.DrawOptionBackground(tileRect, selected);
            Widgets.DrawHighlightIfMouseover(tileRect);

            Rect iconRect = new Rect(
                tileRect.x + (tileRect.width - IconSize) / 2f,
                tileRect.y + 7f,
                IconSize,
                IconSize);

            Texture2D icon = def.uiIcon;
            if (icon == null)
            {
                icon = BaseContent.BadTex;
            }

            Color oldColor = GUI.color;
            GUI.color = def.uiIconColor;
            Widgets.DrawTextureFitted(iconRect, icon, 1f);
            GUI.color = oldColor;

            Widgets.CheckboxDraw(tileRect.xMax - 24f, tileRect.y + 3f, selected, false, 20f, null, null);

            TextAnchor oldAnchor = Text.Anchor;
            GameFont oldFont = Text.Font;
            bool oldWordWrap = Text.WordWrap;
            Text.Anchor = TextAnchor.MiddleCenter;
            Text.Font = GameFont.Tiny;
            Text.WordWrap = false;
            Rect labelRect = new Rect(tileRect.x + 3f, tileRect.y + 91f, tileRect.width - 6f, 29f);
            Widgets.LabelEllipses(labelRect, def.LabelCap.ToString());
            Text.Anchor = oldAnchor;
            Text.Font = oldFont;
            Text.WordWrap = oldWordWrap;

            TooltipHandler.TipRegion(tileRect,
                def.LabelCap.ToString() + "\n" + def.defName + "\n" + SmallFootprintRuntime.GetSourceName(def));

            if (Widgets.ButtonInvisible(tileRect, true))
            {
                if (selected)
                {
                    workingSelection.Remove(def.defName);
                }
                else
                {
                    workingSelection.Add(def.defName);
                }
            }
        }

        private List<ThingDef> GetDefinitionsAfterVisibilityFilter()
        {
            if (!workingHideOriginalOneTileStructures)
            {
                return candidateDefinitions;
            }

            return candidateDefinitions
                .Where(def => !SmallFootprintRuntime.WasOriginallyOneTile(def))
                .ToList();
        }

        private List<ThingDef> GetFilteredDefinitions()
        {
            IEnumerable<ThingDef> query = GetDefinitionsAfterVisibilityFilter();

            if (selectedMode != AllModesKey)
            {
                query = query.Where(def => string.Equals(
                    SmallFootprintRuntime.GetSourceName(def),
                    selectedMode,
                    StringComparison.OrdinalIgnoreCase));
            }

            if (selectedCategory == NoCategoryKey)
            {
                query = query.Where(def => def.designationCategory == null);
            }
            else if (selectedCategory != AllCategoriesKey)
            {
                query = query.Where(def => def.designationCategory != null
                    && def.designationCategory.defName == selectedCategory);
            }

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                string search = searchText.Trim();
                query = query.Where(def =>
                    def.LabelCap.ToString().IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
                    || def.defName.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0);
            }

            return query.ToList();
        }

        private List<string> GetCategoryKeys()
        {
            IEnumerable<ThingDef> query = GetDefinitionsAfterVisibilityFilter();

            if (selectedMode != AllModesKey)
            {
                query = query.Where(def => string.Equals(
                    SmallFootprintRuntime.GetSourceName(def),
                    selectedMode,
                    StringComparison.OrdinalIgnoreCase));
            }

            List<string> keys = query
                .Select(def => def.designationCategory == null ? NoCategoryKey : def.designationCategory.defName)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(key => GetCategoryLabel(key), StringComparer.OrdinalIgnoreCase)
                .ToList();

            keys.Insert(0, AllCategoriesKey);
            return keys;
        }

        private string GetCategoryLabel(string key)
        {
            if (key == AllCategoriesKey)
            {
                return "전체 카테고리";
            }

            if (key == NoCategoryKey)
            {
                return "미분류";
            }

            ThingDef match = candidateDefinitions.FirstOrDefault(def =>
                def.designationCategory != null && def.designationCategory.defName == key);

            return match == null ? key : match.designationCategory.LabelCap.ToString();
        }

        private int CountForMode(string mode)
        {
            return GetDefinitionsAfterVisibilityFilter().Count(def => string.Equals(
                SmallFootprintRuntime.GetSourceName(def),
                mode,
                StringComparison.OrdinalIgnoreCase));
        }

        private int CountForCategory(string category)
        {
            IEnumerable<ThingDef> query = GetDefinitionsAfterVisibilityFilter();

            if (selectedMode != AllModesKey)
            {
                query = query.Where(def => string.Equals(
                    SmallFootprintRuntime.GetSourceName(def),
                    selectedMode,
                    StringComparison.OrdinalIgnoreCase));
            }

            if (category == AllCategoriesKey)
            {
                return query.Count();
            }

            if (category == NoCategoryKey)
            {
                return query.Count(def => def.designationCategory == null);
            }

            return query.Count(def => def.designationCategory != null
                && def.designationCategory.defName == category);
        }
    }
}
