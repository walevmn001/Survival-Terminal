using System;
using System.Collections.Generic;
using System.Text;
using SurvivalTerminal.Inventory;
using SurvivalTerminal.Player;
using UnityEngine;
using UnityEngine.UI;

namespace SurvivalTerminal.UI
{
    /// <summary>
    /// Mobile-friendly modal overlay providing the 20-slot Inventory grid (with touch-safe
    /// tap-to-swap/merge), item detail actions, and station-tabbed Crafting list.
    /// </summary>
    public class InventoryCraftingPanelUI : MonoBehaviour
    {
        private class SlotView
        {
            public Image bg;
            public Image icon;
            public Text countText;
            public Text badgeText;
        }

        private class RecipeCardView
        {
            public RecipeSO recipe;
            public Image bg;
            public Image craftBtnImg;
            public Text ingText;
            public Text craftBtnText;
            public Button craftBtn;
        }

        private InventorySystem _inventory;
        private CraftingSystem _crafting;
        private PlayerInteractor _interactor;
        private PlayerVitals _vitals;
        private Font _font;
        private Sprite _roundedSprite;

        private GameObject _rootObj;
        private Text _weightText;
        private Text _detailTitle;
        private Text _detailDesc;
        private Text _swapBtnLabel;
        private Image _swapBtnImage;
        private Text _useBtnLabel;
        private Button _useBtn;
        private Button _dropBtn;
        private Button _swapBtn;
        private Text _stationBadge;
        private RectTransform _recipeContent;

        private readonly SlotView[] _slotViews = new SlotView[InventorySystem.TotalSlots];
        private readonly List<RecipeCardView> _recipeCards = new List<RecipeCardView>();
        private readonly Image[] _tabImages = new Image[3];
        private readonly Text[] _tabLabels = new Text[3];
        private readonly CraftingStationType[] _tabStations =
        {
            CraftingStationType.Hand,
            CraftingStationType.Campfire,
            CraftingStationType.Workbench
        };

        private int _selectedSlotIndex;
        private int _swapSourceIndex = -1;
        private CraftingStationType _activeTab = CraftingStationType.Hand;
        private bool _isOpen;
        private float _refreshTimer;

        public bool IsOpen => _isOpen;
        public event Action<string> OnToast;

        public void Initialize(
            RectTransform safeAreaRoot,
            Font font,
            Sprite roundedSprite,
            InventorySystem inventory,
            CraftingSystem crafting,
            PlayerInteractor interactor,
            PlayerVitals vitals)
        {
            _font = font;
            _roundedSprite = roundedSprite;
            _inventory = inventory;
            _crafting = crafting;
            _interactor = interactor;
            _vitals = vitals;

            BuildUI(safeAreaRoot);

            if (_inventory != null)
            {
                _inventory.OnInventoryChanged += RefreshIfOpen;
            }
            if (_crafting != null)
            {
                _crafting.OnItemCrafted += HandleItemCrafted;
            }

            SetOpen(false);
        }

        private void OnDestroy()
        {
            if (_inventory != null)
            {
                _inventory.OnInventoryChanged -= RefreshIfOpen;
            }
            if (_crafting != null)
            {
                _crafting.OnItemCrafted -= HandleItemCrafted;
            }
        }

        private void Update()
        {
            if (!_isOpen) return;

            _refreshTimer += Time.unscaledDeltaTime;
            if (_refreshTimer >= 0.25f)
            {
                _refreshTimer = 0f;
                RefreshStationBadgeAndRecipes();
                RefreshWeight();
            }
        }

        public void Toggle()
        {
            SetOpen(!_isOpen);
        }

        public void OpenToStation(CraftingStationType station)
        {
            _activeTab = IsSupportedTab(station) ? station : CraftingStationType.Hand;
            SetOpen(true);
            RebuildRecipeCards();
            RefreshAll();
        }

        public void SetOpen(bool open)
        {
            _isOpen = open;
            if (!open)
            {
                _swapSourceIndex = -1;
            }
            if (_rootObj != null)
            {
                _rootObj.SetActive(open);
            }
            if (open)
            {
                RefreshTabHighlights();
                RebuildRecipeCards();
                RefreshAll();
            }
        }

        private void BuildUI(RectTransform parent)
        {
            // Dim backdrop blocker
            var dimGO = new GameObject("InventoryCraftingModal", typeof(RectTransform), typeof(Image));
            dimGO.transform.SetParent(parent, false);
            _rootObj = dimGO;
            var dimRect = dimGO.GetComponent<RectTransform>();
            SurvivalUIPrimitives.Stretch(dimRect);
            var dimImg = dimGO.GetComponent<Image>();
            dimImg.color = new Color(0.01f, 0.03f, 0.06f, 0.62f);

            // Centered modal card (940 x 540 inside 1280 x 720)
            RectTransform card = SurvivalUIPrimitives.CreatePanel(
                "Card", dimRect, _roundedSprite,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(940f, 540f), SurvivalUIPrimitives.PanelDark);

            // Header bar
            var header = SurvivalUIPrimitives.CreateText(
                "Header", card, _font, "TÚI ĐỒ & CHẾ TẠO  ·  MILESTONE M1", 19, FontStyle.Bold,
                SurvivalUIPrimitives.BorderCyan, TextAnchor.MiddleLeft);
            SurvivalUIPrimitives.SetRect(header.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -52f), new Vector2(-130f, -12f));

            var closeBtn = SurvivalUIPrimitives.CreateButton(
                "CloseBtn", card, _roundedSprite, true, _font, "ĐÓNG [X]", 14,
                new Vector2(110f, 38f), SurvivalUIPrimitives.AccentRed, SurvivalUIPrimitives.TextLight,
                () => SetOpen(false), out _, out _);
            var closeRect = closeBtn.GetComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(1f, 1f);
            closeRect.anchorMax = new Vector2(1f, 1f);
            closeRect.pivot = new Vector2(1f, 1f);
            closeRect.anchoredPosition = new Vector2(-18f, -14f);

            // Divider line
            var div = SurvivalUIPrimitives.CreatePanel(
                "HeaderDiv", card, _roundedSprite,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -58f), new Vector2(-36f, 2f), new Color(0.13f, 0.90f, 1.00f, 0.35f));

            BuildInventoryColumn(card);
            BuildCraftingColumn(card);
        }

        private void BuildInventoryColumn(RectTransform card)
        {
            RectTransform left = SurvivalUIPrimitives.CreatePanel(
                "InventoryCol", card, _roundedSprite,
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                new Vector2(18f, -24f), new Vector2(436f, -92f), SurvivalUIPrimitives.PanelBg);

            var title = SurvivalUIPrimitives.CreateText(
                "InvTitle", left, _font, "TÚI ĐỒ (Ô 1–6 = HOTBAR)", 13, FontStyle.Bold,
                SurvivalUIPrimitives.TextLight, TextAnchor.MiddleLeft);
            SurvivalUIPrimitives.SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(0.6f, 1f), new Vector2(14f, -34f), new Vector2(0f, -6f));

            _weightText = SurvivalUIPrimitives.CreateText(
                "WeightTxt", left, _font, "0.0 / 120 kg", 13, FontStyle.Bold,
                SurvivalUIPrimitives.AccentYellow, TextAnchor.MiddleRight);
            SurvivalUIPrimitives.SetRect(_weightText.rectTransform, new Vector2(0.55f, 1f), new Vector2(1f, 1f), new Vector2(0f, -34f), new Vector2(-14f, -6f));

            // 5 columns x 4 rows grid (20 slots)
            var gridGO = new GameObject("SlotsGrid", typeof(RectTransform), typeof(GridLayoutGroup));
            gridGO.transform.SetParent(left, false);
            var gridRect = gridGO.GetComponent<RectTransform>();
            SurvivalUIPrimitives.SetRect(gridRect, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(14f, -330f), new Vector2(-14f, -38f));

            var grid = gridGO.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(74f, 66f);
            grid.spacing = new Vector2(8f, 8f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;

            for (int i = 0; i < InventorySystem.TotalSlots; i++)
            {
                int slotIdx = i;
                var cellGO = new GameObject($"Slot_{i}", typeof(RectTransform), typeof(Image), typeof(Button));
                cellGO.transform.SetParent(gridRect, false);
                var bg = cellGO.GetComponent<Image>();
                bg.sprite = _roundedSprite;
                bg.type = Image.Type.Sliced;
                bg.color = SurvivalUIPrimitives.SlotBg;

                var btn = cellGO.GetComponent<Button>();
                btn.onClick.AddListener(() => OnSlotTapped(slotIdx));

                var iconGO = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconGO.transform.SetParent(cellGO.transform, false);
                var iconImg = iconGO.GetComponent<Image>();
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
                SurvivalUIPrimitives.SetRect(iconImg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-22f, -18f), new Vector2(22f, 26f));

                var badge = SurvivalUIPrimitives.CreateText(
                    "Badge", cellGO.GetComponent<RectTransform>(), _font,
                    i < InventorySystem.HotbarSize ? (i + 1).ToString() : string.Empty,
                    10, FontStyle.Bold, SurvivalUIPrimitives.BorderCyan, TextAnchor.UpperLeft);
                SurvivalUIPrimitives.SetRect(badge.rectTransform, Vector2.zero, Vector2.one, new Vector2(5f, 2f), new Vector2(-4f, -3f));

                var count = SurvivalUIPrimitives.CreateText(
                    "Count", cellGO.GetComponent<RectTransform>(), _font, string.Empty,
                    12, FontStyle.Bold, SurvivalUIPrimitives.TextLight, TextAnchor.LowerRight);
                SurvivalUIPrimitives.SetRect(count.rectTransform, Vector2.zero, Vector2.one, new Vector2(4f, 3f), new Vector2(-5f, -4f));

                _slotViews[i] = new SlotView
                {
                    bg = bg,
                    icon = iconImg,
                    countText = count,
                    badgeText = badge
                };
            }

            // Detail & action bar at bottom of left column
            RectTransform detail = SurvivalUIPrimitives.CreatePanel(
                "ItemDetail", left, _roundedSprite,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 12f), new Vector2(-28f, 102f), new Color(0.03f, 0.06f, 0.11f, 0.92f));

            _detailTitle = SurvivalUIPrimitives.CreateText(
                "DetailTitle", detail, _font, "Chọn một ô vật phẩm", 14, FontStyle.Bold,
                SurvivalUIPrimitives.BorderCyan, TextAnchor.UpperLeft);
            SurvivalUIPrimitives.SetRect(_detailTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -26f), new Vector2(-12f, -6f));

            _detailDesc = SurvivalUIPrimitives.CreateText(
                "DetailDesc", detail, _font, string.Empty, 11, FontStyle.Normal,
                SurvivalUIPrimitives.TextMuted, TextAnchor.UpperLeft);
            _detailDesc.horizontalOverflow = HorizontalWrapMode.Wrap;
            SurvivalUIPrimitives.SetRect(_detailDesc.rectTransform, new Vector2(0f, 0.4f), new Vector2(1f, 1f), new Vector2(12f, 2f), new Vector2(-12f, -26f));

            var btnRow = new GameObject("ActionRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            btnRow.transform.SetParent(detail, false);
            var rowRect = btnRow.GetComponent<RectTransform>();
            SurvivalUIPrimitives.SetRect(rowRect, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(10f, 8f), new Vector2(-10f, 44f));
            var h = btnRow.GetComponent<HorizontalLayoutGroup>();
            h.spacing = 8f;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = true;
            h.childForceExpandHeight = true;

            _useBtn = SurvivalUIPrimitives.CreateButton(
                "UseBtn", rowRect, _roundedSprite, true, _font, "DÙNG / ĐẶT", 12, Vector2.zero,
                SurvivalUIPrimitives.AccentGreen, SurvivalUIPrimitives.TextDark,
                OnUseSelectedClicked, out _useBtnLabel, out _);

            _swapBtn = SurvivalUIPrimitives.CreateButton(
                "SwapBtn", rowRect, _roundedSprite, true, _font, "ĐỔI Ô", 12, Vector2.zero,
                SurvivalUIPrimitives.SlotBg, SurvivalUIPrimitives.TextLight,
                OnSwapModeClicked, out _swapBtnLabel, out _swapBtnImage);

            _dropBtn = SurvivalUIPrimitives.CreateButton(
                "DropBtn", rowRect, _roundedSprite, true, _font, "VỨT", 12, Vector2.zero,
                new Color(0.55f, 0.16f, 0.24f, 0.94f), SurvivalUIPrimitives.TextLight,
                OnDropSelectedClicked, out _, out _);
        }

        private void BuildCraftingColumn(RectTransform card)
        {
            RectTransform right = SurvivalUIPrimitives.CreatePanel(
                "CraftingCol", card, _roundedSprite,
                new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f),
                new Vector2(-18f, -24f), new Vector2(452f, -92f), SurvivalUIPrimitives.PanelBg);

            // Station tabs
            var tabBar = new GameObject("TabBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            tabBar.transform.SetParent(right, false);
            var tabRect = tabBar.GetComponent<RectTransform>();
            SurvivalUIPrimitives.SetRect(tabRect, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -48f), new Vector2(-12f, -10f));
            var h = tabBar.GetComponent<HorizontalLayoutGroup>();
            h.spacing = 8f;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = true;
            h.childForceExpandHeight = true;

            string[] tabNames = { "TAY", "LỬA TRẠI", "BÀN CHẾ" };
            for (int i = 0; i < _tabStations.Length; i++)
            {
                CraftingStationType st = _tabStations[i];
                SurvivalUIPrimitives.CreateButton(
                    $"Tab_{st}", tabRect, _roundedSprite, true, _font, tabNames[i], 12, Vector2.zero,
                    SurvivalUIPrimitives.SlotBg, SurvivalUIPrimitives.TextLight,
                    () => SelectTab(st), out _tabLabels[i], out _tabImages[i]);
            }

            _stationBadge = SurvivalUIPrimitives.CreateText(
                "StationBadge", right, _font, "Chế tay mọi lúc", 12, FontStyle.Bold,
                SurvivalUIPrimitives.AccentGreen, TextAnchor.MiddleLeft);
            SurvivalUIPrimitives.SetRect(_stationBadge.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(14f, -74f), new Vector2(-14f, -52f));

            // Scroll view for recipes (RectMask2D avoids stencil issues on mobile WebGL)
            var scrollGO = new GameObject("RecipeScroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D));
            scrollGO.transform.SetParent(right, false);
            var scrollRectTransform = scrollGO.GetComponent<RectTransform>();
            SurvivalUIPrimitives.SetRect(scrollRectTransform, Vector2.zero, Vector2.one, new Vector2(12f, 12f), new Vector2(-12f, -78f));

            var maskImg = scrollGO.GetComponent<Image>();
            maskImg.color = new Color(0f, 0f, 0f, 0.04f);

            var contentGO = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGO.transform.SetParent(scrollRectTransform, false);
            _recipeContent = contentGO.GetComponent<RectTransform>();
            _recipeContent.anchorMin = new Vector2(0f, 1f);
            _recipeContent.anchorMax = new Vector2(1f, 1f);
            _recipeContent.pivot = new Vector2(0.5f, 1f);
            _recipeContent.anchoredPosition = Vector2.zero;
            _recipeContent.sizeDelta = new Vector2(0f, 0f);

            var vLayout = contentGO.GetComponent<VerticalLayoutGroup>();
            vLayout.spacing = 8f;
            vLayout.padding = new RectOffset(2, 2, 2, 8);
            vLayout.childControlWidth = true;
            vLayout.childControlHeight = false;
            vLayout.childForceExpandWidth = true;
            vLayout.childForceExpandHeight = false;

            var fitter = contentGO.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = scrollGO.GetComponent<ScrollRect>();
            scroll.viewport = scrollRectTransform;
            scroll.content = _recipeContent;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
        }

        private void SelectTab(CraftingStationType station)
        {
            _activeTab = station;
            RefreshTabHighlights();
            RebuildRecipeCards();
            RefreshStationBadgeAndRecipes();
        }

        private void RefreshTabHighlights()
        {
            for (int i = 0; i < _tabStations.Length; i++)
            {
                bool active = _tabStations[i] == _activeTab;
                if (_tabImages[i] != null)
                {
                    _tabImages[i].color = active ? SurvivalUIPrimitives.BorderCyan : SurvivalUIPrimitives.SlotBg;
                }
                if (_tabLabels[i] != null)
                {
                    _tabLabels[i].color = active ? SurvivalUIPrimitives.TextDark : SurvivalUIPrimitives.TextLight;
                }
            }
        }

        private void RebuildRecipeCards()
        {
            if (_recipeContent == null) return;
            for (int i = _recipeContent.childCount - 1; i >= 0; i--)
            {
                Destroy(_recipeContent.GetChild(i).gameObject);
            }
            _recipeCards.Clear();

            if (_crafting == null || _crafting.Recipes == null) return;

            for (int i = 0; i < _crafting.Recipes.Count; i++)
            {
                RecipeSO recipe = _crafting.Recipes[i];
                if (recipe == null || recipe.ResultItem == null || recipe.StationType != _activeTab)
                {
                    continue;
                }

                RectTransform card = SurvivalUIPrimitives.CreatePanel(
                    $"Recipe_{recipe.RecipeId}", _recipeContent, _roundedSprite,
                    Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(0f, 76f), SurvivalUIPrimitives.SlotBg);

                var le = card.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = 76f;

                var iconGO = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconGO.transform.SetParent(card, false);
                var iconImg = iconGO.GetComponent<Image>();
                iconImg.sprite = recipe.ResultItem.Icon;
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
                SurvivalUIPrimitives.SetRect(iconImg.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, -24f), new Vector2(58f, 24f));

                string titleStr = recipe.ResultCount > 1
                    ? $"{recipe.DisplayName} ×{recipe.ResultCount}"
                    : recipe.DisplayName;
                var title = SurvivalUIPrimitives.CreateText(
                    "Title", card, _font, titleStr, 13, FontStyle.Bold,
                    SurvivalUIPrimitives.TextLight, TextAnchor.UpperLeft);
                SurvivalUIPrimitives.SetRect(title.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 1f), new Vector2(68f, 2f), new Vector2(-94f, -8f));

                var ingTxt = SurvivalUIPrimitives.CreateText(
                    "Ing", card, _font, string.Empty, 11, FontStyle.Normal,
                    SurvivalUIPrimitives.TextMuted, TextAnchor.UpperLeft);
                ingTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
                SurvivalUIPrimitives.SetRect(ingTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.58f), new Vector2(68f, 6f), new Vector2(-94f, 0f));

                RecipeSO captured = recipe;
                var craftBtn = SurvivalUIPrimitives.CreateButton(
                    "CraftBtn", card, _roundedSprite, true, _font, "CHẾ", 12,
                    new Vector2(78f, 44f), SurvivalUIPrimitives.AccentOrange, SurvivalUIPrimitives.TextDark,
                    () => OnCraftClicked(captured), out Text btnLabel, out Image btnImg);
                var btnRect = craftBtn.GetComponent<RectTransform>();
                btnRect.anchorMin = new Vector2(1f, 0.5f);
                btnRect.anchorMax = new Vector2(1f, 0.5f);
                btnRect.pivot = new Vector2(1f, 0.5f);
                btnRect.anchoredPosition = new Vector2(-10f, 0f);

                _recipeCards.Add(new RecipeCardView
                {
                    recipe = recipe,
                    bg = card.GetComponent<Image>(),
                    craftBtnImg = btnImg,
                    ingText = ingTxt,
                    craftBtnText = btnLabel,
                    craftBtn = craftBtn
                });
            }
        }

        private void OnSlotTapped(int index)
        {
            if (_inventory == null) return;

            if (_swapSourceIndex >= 0)
            {
                if (_swapSourceIndex != index)
                {
                    _inventory.SwapOrMergeSlots(_swapSourceIndex, index);
                    _selectedSlotIndex = index;
                }
                _swapSourceIndex = -1;
                RefreshAll();
                return;
            }

            _selectedSlotIndex = index;
            if (index < InventorySystem.HotbarSize)
            {
                _inventory.SelectHotbarSlot(index);
            }
            RefreshAll();
        }

        private void OnUseSelectedClicked()
        {
            if (_interactor == null || _inventory == null) return;
            _interactor.TryUseSlot(_selectedSlotIndex);
            RefreshAll();
        }

        private void OnSwapModeClicked()
        {
            if (_swapSourceIndex >= 0)
            {
                _swapSourceIndex = -1;
            }
            else if (_inventory != null && !_inventory.GetSlot(_selectedSlotIndex).IsEmpty)
            {
                _swapSourceIndex = _selectedSlotIndex;
                OnToast?.Invoke("Chọn ô đích để đổi chỗ / gộp");
            }
            RefreshAll();
        }

        private void OnDropSelectedClicked()
        {
            if (_interactor == null) return;
            _interactor.DropSlotItem(_selectedSlotIndex, 1);
            RefreshAll();
        }

        private void OnCraftClicked(RecipeSO recipe)
        {
            if (_crafting == null) return;
            CraftingStationType activeStation = _interactor != null ? _interactor.ActiveStationType : CraftingStationType.Hand;
            _crafting.TryCraft(recipe, activeStation, out string msg);
            if (!string.IsNullOrEmpty(msg))
            {
                OnToast?.Invoke(msg);
            }
            RefreshAll();
        }

        private void HandleItemCrafted(RecipeSO recipe)
        {
            RefreshIfOpen();
        }

        private void RefreshIfOpen()
        {
            if (_isOpen) RefreshAll();
        }

        private void RefreshAll()
        {
            RefreshWeight();
            RefreshSlots();
            RefreshDetailBar();
            RefreshStationBadgeAndRecipes();
        }

        private void RefreshWeight()
        {
            if (_weightText == null || _inventory == null) return;
            float wt = _inventory.TotalWeight;
            float max = _vitals != null ? _vitals.MaxCarryWeight : 120f;
            _weightText.text = $"{wt:0.0} / {max:0} kg";
            _weightText.color = wt >= max
                ? SurvivalUIPrimitives.AccentRed
                : (wt > max * 0.85f ? SurvivalUIPrimitives.AccentOrange : SurvivalUIPrimitives.AccentYellow);
        }

        private void RefreshSlots()
        {
            if (_inventory == null) return;
            for (int i = 0; i < _slotViews.Length; i++)
            {
                SlotView view = _slotViews[i];
                if (view == null) continue;

                InventorySlot slot = _inventory.GetSlot(i);
                bool hasItem = !slot.IsEmpty;

                if (view.icon != null)
                {
                    view.icon.enabled = hasItem && slot.item.Icon != null;
                    if (hasItem) view.icon.sprite = slot.item.Icon;
                }
                if (view.countText != null)
                {
                    view.countText.text = hasItem && slot.count > 1 ? slot.count.ToString() : string.Empty;
                }
                if (view.bg != null)
                {
                    if (i == _swapSourceIndex)
                        view.bg.color = new Color(0.95f, 0.50f, 0.16f, 0.85f);
                    else if (i == _selectedSlotIndex)
                        view.bg.color = new Color(0.13f, 0.52f, 0.66f, 0.92f);
                    else
                        view.bg.color = SurvivalUIPrimitives.SlotBg;
                }
            }
        }

        private void RefreshDetailBar()
        {
            if (_inventory == null) return;
            InventorySlot slot = _inventory.GetSlot(_selectedSlotIndex);

            bool swapping = _swapSourceIndex >= 0;
            if (_swapBtnLabel != null) _swapBtnLabel.text = swapping ? "HỦY ĐỔI" : "ĐỔI Ô";
            if (_swapBtnImage != null)
            {
                _swapBtnImage.color = swapping ? SurvivalUIPrimitives.AccentOrange : SurvivalUIPrimitives.SlotBg;
            }

            if (slot.IsEmpty)
            {
                _detailTitle.text = swapping ? $"Đang đổi ô #{_swapSourceIndex + 1}..." : "Ô trống";
                _detailDesc.text = "Chạm vào vật phẩm để xem mô tả, dùng, đặt trạm hoặc đổi chỗ.";
                _useBtn.interactable = false;
                _dropBtn.interactable = false;
                _swapBtn.interactable = swapping;
                _useBtnLabel.text = "DÙNG / ĐẶT";
                return;
            }

            ItemDataSO item = slot.item;
            _detailTitle.text = $"{item.DisplayName}  ×{slot.count}  ({item.Weight * slot.count:0.0} kg)";
            _detailDesc.text = item.Description;

            bool canUse = item.IsConsumable || item.IsPlaceableStation;
            _useBtn.interactable = canUse;
            _dropBtn.interactable = true;
            _swapBtn.interactable = true;

            if (item.IsPlaceableStation) _useBtnLabel.text = "ĐẶT TRẠM";
            else if (item.IsConsumable) _useBtnLabel.text = "DÙNG NGAY";
            else _useBtnLabel.text = "TRANG BỊ";
        }

        private void RefreshStationBadgeAndRecipes()
        {
            CraftingStationType nearby = _interactor != null ? _interactor.ActiveStationType : CraftingStationType.Hand;

            if (_stationBadge != null)
            {
                if (_activeTab == CraftingStationType.Hand)
                {
                    _stationBadge.text = "● Chế tay mọi lúc";
                    _stationBadge.color = SurvivalUIPrimitives.AccentGreen;
                }
                else if (nearby == _activeTab)
                {
                    _stationBadge.text = $"● ĐANG Ở GẦN {CraftingSystem.GetStationDisplayName(_activeTab).ToUpperInvariant()}";
                    _stationBadge.color = SurvivalUIPrimitives.AccentGreen;
                }
                else
                {
                    _stationBadge.text = $"▲ CẦN ĐỨNG GẦN {CraftingSystem.GetStationDisplayName(_activeTab).ToUpperInvariant()}";
                    _stationBadge.color = SurvivalUIPrimitives.AccentOrange;
                }
            }

            if (_crafting == null || _inventory == null) return;
            var sb = new StringBuilder();
            for (int i = 0; i < _recipeCards.Count; i++)
            {
                RecipeCardView cv = _recipeCards[i];
                sb.Clear();
                if (cv.recipe.Ingredients != null)
                {
                    for (int j = 0; j < cv.recipe.Ingredients.Length; j++)
                    {
                        RecipeIngredient ing = cv.recipe.Ingredients[j];
                        if (ing.item == null) continue;
                        if (sb.Length > 0) sb.Append("  ·  ");
                        int have = _inventory.GetItemCount(ing.item);
                        sb.Append(ing.item.ShortCode.Length > 0 ? ing.item.ShortCode : ing.item.DisplayName);
                        sb.Append(' ');
                        sb.Append(have);
                        sb.Append('/');
                        sb.Append(ing.amount);
                    }
                }
                cv.ingText.text = sb.ToString();

                bool canCraft = _crafting.CanCraft(cv.recipe, nearby, out _);
                cv.craftBtn.interactable = canCraft;
                cv.craftBtnImg.color = canCraft ? SurvivalUIPrimitives.AccentGreen : new Color(0.20f, 0.25f, 0.32f, 0.72f);
                cv.craftBtnText.color = canCraft ? SurvivalUIPrimitives.TextDark : SurvivalUIPrimitives.TextMuted;
            }
        }

        private static bool IsSupportedTab(CraftingStationType station)
        {
            return station == CraftingStationType.Hand ||
                   station == CraftingStationType.Campfire ||
                   station == CraftingStationType.Workbench;
        }
    }
}
