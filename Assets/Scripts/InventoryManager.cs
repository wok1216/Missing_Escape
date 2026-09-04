using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public enum InventoryItemType
{
    TornNewspaper,
    TornPiece,
    WholeNewspaper,
    Phone,
    USB,
    Newspaper,
    PhotoFragment,
    OldMetalHook = 7,
    SinkPhoto1 = 8,
    SinkPhoto2 = 9,
    SinkPhoto3 = 10,
    SinkPhoto4 = 11,
    RightOldPhotoFragment = 12,
    Room3LetterL,
    Room3LetterB,
    Room3LetterU,
    Room3LetterM,
    CombinedOldPhoto,
    CleanTissue,
    StudentInterviewNotice,
    InterviewRecord,
    BetrayalNote,
    StudentId
}

// Inventory must claim pointer-down before room views evaluate the same frame.
[DefaultExecutionOrder(-1000)]
public class InventoryManager : MonoBehaviour, IInventoryAccess, IInventoryCombinationPolicyRegistry
{
    private sealed class InventoryEntry
    {
        public InventoryItemType type;
        public Sprite sprite;
    }

    private struct PresentationOverride
    {
        public object owner;
        public InventoryItemPresentation presentation;
    }

    private struct CombinationPolicyRegistration
    {
        public object owner;
        public IInventoryCombinationPolicy policy;
    }

    public static InventoryManager Instance { get; private set; }

    public event Action<InventoryItemType> ItemAdded;
    public event Action<InventoryItemType> ItemCombined;
    public event Action<InventoryItemType> ItemUsed;
    // ROOM1/5 compatibility name. Both event surfaces intentionally share one activation stream.
    public event Action<InventoryItemType> ItemActivated
    {
        add => ItemUsed += value;
        remove => ItemUsed -= value;
    }
    public event Action<InventoryItemType, Vector2> ItemDragReleased;

    [Header("완성 신문 설정 (비워두면 이름으로 자동 탐색)")]
    public SpriteRenderer wholeNewspaperRenderer;

    private const int Columns = 8;
    private const int Rows = 2;
    private const int SlotCount = Columns * Rows;
    private static readonly Vector2 UiReferenceResolution = new Vector2(1536f, 1024f);
    private static readonly Vector2 InventoryPanelSize = new Vector2(1450f, 320f);

    private readonly List<InventoryEntry> items = new List<InventoryEntry>();
    private readonly List<Image> slotBackgrounds = new List<Image>();
    private readonly List<Image> slotIcons = new List<Image>();
    private readonly List<Text> slotLabels = new List<Text>();
    private readonly Dictionary<InventoryItemType, PresentationOverride> presentationOverrides =
        new Dictionary<InventoryItemType, PresentationOverride>();
    private readonly List<CombinationPolicyRegistration> combinationPolicies =
        new List<CombinationPolicyRegistration>();

    private int selectedIndex = -1;
    private Sprite wholeNewspaperSprite;
    private RectTransform inventoryButtonRect;
    private GameObject inventoryPanel;
    private Font uiFont;
    private CanvasScaler canvasScaler;
    private GridLayoutGroup slotGrid;
    private Text hoverText;
    private GameObject cardPanel;
    private Text cardTitle;
    private Text cardDescription;
    private Text cardDetail;
    private RectTransform confirmButtonRect;
    private RectTransform useButtonRect;
    private RectTransform cancelButtonRect;
    private RectTransform backButtonRect;
    private bool cardOpen;
    private bool detailOpen;
    private bool hoverVisible;
    private int cardIndex = -1;
    private int consumedPointerDownFrame = -1;
    private int dragSlotIndex = -1;
    private bool itemDragActive;
    private GameObject dragGhost;
    private Image dragGhostIcon;
    private Text dragGhostLabel;
    private int dragReleaseCount;

    public bool IsOpen => inventoryPanel != null && inventoryPanel.activeSelf;
    public bool IsCardOpen => IsOpen && cardOpen && !detailOpen;
    public bool IsDetailOpen => IsOpen && detailOpen;
    public bool IsItemPreviewOpen => IsCardOpen || IsDetailOpen;
    public bool IsHoverVisible => IsOpen && hoverVisible;
    public bool ConsumedPointerDownThisFrame => consumedPointerDownFrame == Time.frameCount;
    public bool IsDraggingItem => itemDragActive;
    public bool DragGhostVisible => dragGhost != null && dragGhost.activeSelf;
    public int DragReleaseCount => dragReleaseCount;
    public InventoryItemType DraggedItemType => itemDragActive && dragSlotIndex >= 0 && dragSlotIndex < items.Count
        ? items[dragSlotIndex].type
        : default(InventoryItemType);
    public int ItemCount => items.Count;
    public int SlotCapacity => slotBackgrounds.Count;
    public int SlotColumns => slotGrid != null ? slotGrid.constraintCount : 0;
    public int SlotRows => SlotColumns > 0 ? SlotCapacity / SlotColumns : 0;
    public Vector2 ReferenceResolution => canvasScaler != null
        ? canvasScaler.referenceResolution
        : Vector2.zero;
    public Vector2 PanelSize => inventoryPanel != null
        ? inventoryPanel.GetComponent<RectTransform>().sizeDelta
        : Vector2.zero;
    public bool IsBottomAnchored
    {
        get
        {
            if (inventoryPanel == null)
                return false;

            RectTransform rect = inventoryPanel.GetComponent<RectTransform>();
            return rect.anchorMin.y == 0f && rect.anchorMax.y == 0f && rect.pivot.y == 0f;
        }
    }
    public bool SlotIconsPreserveAspect => slotIcons.Count == SlotCount &&
        slotIcons.TrueForAll(icon => icon != null && icon.preserveAspect);
    public InventoryItemType CurrentCardType => HasValidCardIndex
        ? items[cardIndex].type
        : default(InventoryItemType);
    public InventoryItemPresentation CurrentCardPresentation => GetItemPresentation(CurrentCardType);

    private bool HasValidCardIndex => cardIndex >= 0 && cardIndex < items.Count;

    public InventoryItemPresentation GetItemPresentation(InventoryItemType type)
    {
        if (!presentationOverrides.TryGetValue(type, out PresentationOverride overrideValue))
            return InventoryItemPresentationCatalog.Get(type);

        if (overrideValue.owner is UnityEngine.Object unityOwner && unityOwner == null)
        {
            presentationOverrides.Remove(type);
            return InventoryItemPresentationCatalog.Get(type);
        }

        return overrideValue.presentation;
    }

    public void SetPresentationOverride(
        object owner,
        InventoryItemType type,
        InventoryItemPresentation presentation)
    {
        if (owner == null)
            throw new ArgumentNullException(nameof(owner));

        presentationOverrides[type] = new PresentationOverride { owner = owner, presentation = presentation };
        RefreshPresentationAfterPolicyChange();
    }

    public bool ClearPresentationOverride(object owner, InventoryItemType type)
    {
        if (owner == null ||
            !presentationOverrides.TryGetValue(type, out PresentationOverride overrideValue) ||
            !ReferenceEquals(overrideValue.owner, owner))
            return false;

        presentationOverrides.Remove(type);
        RefreshPresentationAfterPolicyChange();
        return true;
    }

    public bool RegisterCombinationPolicy(object owner, IInventoryCombinationPolicy policy)
    {
        if (owner == null)
            throw new ArgumentNullException(nameof(owner));
        if (policy == null)
            throw new ArgumentNullException(nameof(policy));

        PruneDestroyedCombinationPolicyOwners();
        if (FindCombinationPolicyIndex(owner) >= 0)
            return false;

        combinationPolicies.Add(new CombinationPolicyRegistration { owner = owner, policy = policy });
        return true;
    }

    public bool ReplaceCombinationPolicy(object owner, IInventoryCombinationPolicy policy)
    {
        if (owner == null)
            throw new ArgumentNullException(nameof(owner));
        if (policy == null)
            throw new ArgumentNullException(nameof(policy));

        PruneDestroyedCombinationPolicyOwners();
        int index = FindCombinationPolicyIndex(owner);
        if (index < 0)
            return false;

        combinationPolicies[index] = new CombinationPolicyRegistration { owner = owner, policy = policy };
        return true;
    }

    public bool UnregisterCombinationPolicy(object owner)
    {
        if (owner == null)
            throw new ArgumentNullException(nameof(owner));

        PruneDestroyedCombinationPolicyOwners();
        int index = FindCombinationPolicyIndex(owner);
        if (index < 0)
            return false;

        combinationPolicies.RemoveAt(index);
        return true;
    }

    public int CombinationPolicyCount
    {
        get
        {
            PruneDestroyedCombinationPolicyOwners();
            return combinationPolicies.Count;
        }
    }

    public static InventoryManager GetOrCreate()
    {
        if (Instance != null)
            return Instance;

        InventoryManager existingManager = FindFirstObjectByType<InventoryManager>();
        if (existingManager != null)
            return existingManager;

        GameObject managerObject = new GameObject("InventoryManager");
        return managerObject.AddComponent<InventoryManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        uiFont = CreateRuntimeFont();
        FindAndHideWholeNewspaper();
        EnsureDefaultCombinationPolicies();
        CreateInventoryUI();
        RefreshUI();
    }

    private void OnDestroy()
    {
        if (ReferenceEquals(Instance, this))
            Instance = null;
    }

    private void Update()
    {
        if (Pointer.current == null)
            return;

        Vector2 pointerPosition = Pointer.current.position.ReadValue();
        UpdatePointerHover(pointerPosition);

        if (itemDragActive)
            UpdateDragGhost(pointerPosition);

        if (Pointer.current.press.wasPressedThisFrame)
            ProcessPointerDown(pointerPosition);

        if (Pointer.current.press.wasReleasedThisFrame)
            ProcessPointerRelease(pointerPosition);
    }

    public bool ProcessPointerDown(Vector2 screenPosition)
    {
        if (inventoryButtonRect != null &&
            RectTransformUtility.RectangleContainsScreenPoint(inventoryButtonRect, screenPosition))
        {
            MarkPointerDownConsumed();
            if (IsOpen)
                Close();
            else
                Open();
            return true;
        }

        if (!IsOpen)
            return false;

        MarkPointerDownConsumed();

        if (detailOpen && Contains(backButtonRect, screenPosition))
        {
            BackFromDetail();
            return true;
        }

        if (cardOpen)
        {
            if (Contains(useButtonRect, screenPosition))
            {
                UseCardItem();
                return true;
            }
            if (Contains(confirmButtonRect, screenPosition))
            {
                ConfirmCard();
                return true;
            }
            if (Contains(cancelButtonRect, screenPosition))
            {
                CancelCard();
                return true;
            }
        }

        for (int i = 0; i < slotBackgrounds.Count; i++)
        {
            if (!RectTransformUtility.RectangleContainsScreenPoint(
                    slotBackgrounds[i].rectTransform, screenPosition))
                continue;

            if (i < items.Count)
                BeginItemDrag(i, screenPosition);
            return true;
        }

        if (IsPointerOverInventory(screenPosition))
            return true;

        Close();
        return true;
    }

    private void MarkPointerDownConsumed()
    {
        consumedPointerDownFrame = Time.frameCount;
    }

    public bool BeginItemDragFromSlot(int slotIndex, Vector2 screenPosition)
    {
        if (!IsOpen || slotIndex < 0 || slotIndex >= items.Count)
            return false;

        BeginItemDrag(slotIndex, screenPosition);
        return true;
    }

    public bool CancelItemDrag()
    {
        if (!itemDragActive)
            return false;

        EndItemDrag(false, Vector2.zero);
        return true;
    }

    public bool ReleaseItemDrag(Vector2 screenPosition)
    {
        if (!itemDragActive)
            return false;

        EndItemDrag(true, screenPosition);
        return true;
    }

    private void ProcessPointerRelease(Vector2 screenPosition)
    {
        if (!itemDragActive)
            return;

        if (IsPointerOverInventory(screenPosition))
        {
            int releasedSlot = dragSlotIndex;
            EndItemDrag(false, screenPosition);
            if (releasedSlot >= 0 && releasedSlot < items.Count)
                SelectSlot(releasedSlot);
            return;
        }

        EndItemDrag(true, screenPosition);
    }

    private void BeginItemDrag(int slotIndex, Vector2 screenPosition)
    {
        if (slotIndex < 0 || slotIndex >= items.Count)
            return;

        MarkPointerDownConsumed();
        dragSlotIndex = slotIndex;
        itemDragActive = true;
        selectedIndex = slotIndex;
        DismissTransientPresentation();
        EnsureDragGhost();
        InventoryEntry entry = items[slotIndex];
        dragGhostIcon.sprite = entry.sprite;
        dragGhostIcon.enabled = entry.sprite != null;
        dragGhostLabel.text = GetItemPresentation(entry.type).DisplayName;
        dragGhost.SetActive(true);
        UpdateDragGhost(screenPosition);
        RefreshUI();
    }

    private void EndItemDrag(bool notifyRelease, Vector2 screenPosition)
    {
        if (!itemDragActive)
            return;

        InventoryItemType type = DraggedItemType;
        itemDragActive = false;
        dragSlotIndex = -1;
        if (dragGhost != null)
            dragGhost.SetActive(false);
        RefreshUI();

        if (notifyRelease)
        {
            dragReleaseCount++;
            ItemDragReleased?.Invoke(type, screenPosition);
        }
    }

    private void EnsureDragGhost()
    {
        if (dragGhost != null)
            return;

        Transform canvasTransform = inventoryButtonRect != null ? inventoryButtonRect.parent : transform;
        dragGhost = CreatePanel(canvasTransform, "ItemDragGhost", new Vector2(190f, 82f), new Color(.05f, .04f, .03f, .86f));
        Image panelImage = dragGhost.GetComponent<Image>();
        panelImage.raycastTarget = false;
        RectTransform ghostRect = dragGhost.GetComponent<RectTransform>();
        ghostRect.pivot = new Vector2(0f, 1f);
        ghostRect.SetAsLastSibling();

        GameObject iconObject = new GameObject("Icon");
        iconObject.transform.SetParent(ghostRect, false);
        RectTransform iconRect = iconObject.AddComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0f, .5f);
        iconRect.anchorMax = new Vector2(0f, .5f);
        iconRect.pivot = new Vector2(0f, .5f);
        iconRect.anchoredPosition = new Vector2(10f, 0f);
        iconRect.sizeDelta = new Vector2(58f, 58f);
        dragGhostIcon = iconObject.AddComponent<Image>();
        dragGhostIcon.preserveAspect = true;
        dragGhostIcon.raycastTarget = false;

        dragGhostLabel = CreateText(ghostRect, "Label", string.Empty, 18, TextAnchor.MiddleLeft);
        dragGhostLabel.rectTransform.anchorMin = new Vector2(0f, 0f);
        dragGhostLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
        dragGhostLabel.rectTransform.offsetMin = new Vector2(76f, 0f);
        dragGhostLabel.rectTransform.offsetMax = new Vector2(-8f, 0f);
        dragGhostLabel.raycastTarget = false;
        dragGhost.SetActive(false);
    }

    private void UpdateDragGhost(Vector2 screenPosition)
    {
        if (dragGhost == null)
            return;

        RectTransform rect = dragGhost.GetComponent<RectTransform>();
        rect.position = screenPosition + new Vector2(18f, -18f);
        rect.SetAsLastSibling();
    }

    public void Open()
    {
        EnsureInventoryUiCreated();
        if (inventoryPanel != null)
            inventoryPanel.SetActive(true);
        RefreshUI();
    }

    public void Close()
    {
        if (inventoryPanel != null)
            inventoryPanel.SetActive(false);
        DismissTransientPresentation();
    }

    public void OpenInventory() => Open();

    public void CloseInventory() => Close();

    public bool PreviewItem(InventoryItemType type) => OpenCardForOwnedItem(type);

    public bool OpenItem(InventoryItemType type)
    {
        if (!OpenCardForOwnedItem(type))
            return false;

        InventoryItemPresentation presentation = CurrentCardPresentation;
        if (presentation.Action == InventoryCardAction.Use)
            UseCardItem();
        else
            ConfirmCard();
        return true;
    }

    public void CloseItemPreview() => CancelCard();

    public bool OpenCardForOwnedItem(InventoryItemType type)
    {
        int index = items.FindIndex(entry => entry.type == type);
        if (index < 0)
            return false;

        Open();
        SelectSlot(index);
        return true;
    }

    public void ConfirmCard()
    {
        if (!IsCardOpen || !HasValidCardIndex)
            return;

        InventoryItemPresentation presentation = CurrentCardPresentation;
        if (presentation.Action == InventoryCardAction.Read)
        {
            InventoryItemType type = CurrentCardType;
            Close();
            ItemUsed?.Invoke(type);
            return;
        }

        detailOpen = true;
        cardOpen = false;
        RefreshCardPresentation();
    }

    public void UseCardItem()
    {
        if (!IsCardOpen || !HasValidCardIndex)
            return;

        InventoryItemPresentation presentation = CurrentCardPresentation;
        InventoryItemType type = CurrentCardType;
        if (presentation.Action == InventoryCardAction.Combine && TryGetPhotoFragmentCounterpart(type, out InventoryItemType counterpart))
        {
            InventoryCombinationResult result = TryApplyCombinationPolicies(type, counterpart);
            if (result.IsSuccess)
            {
                Debug.Log($"인벤토리에서 아이템을 조합했습니다: {result.ReplacementType}", this);
                ItemCombined?.Invoke(result.ReplacementType);
            }
            else if (cardDescription != null)
            {
                cardDescription.text = "다른 사진 조각을 소지하고 앨범의 빈 사진 자리를 먼저 확인해야 한다.";
            }
            return;
        }

        if (presentation.Action != InventoryCardAction.Use || type != InventoryItemType.Phone)
            return;

        Close();
        ItemUsed?.Invoke(type);
    }

    private static bool TryGetPhotoFragmentCounterpart(InventoryItemType type, out InventoryItemType counterpart)
    {
        if (type == InventoryItemType.PhotoFragment)
        {
            counterpart = InventoryItemType.RightOldPhotoFragment;
            return true;
        }
        if (type == InventoryItemType.RightOldPhotoFragment)
        {
            counterpart = InventoryItemType.PhotoFragment;
            return true;
        }

        counterpart = default(InventoryItemType);
        return false;
    }

    public void CancelCard()
    {
        cardOpen = false;
        detailOpen = false;
        cardIndex = -1;
        RefreshCardPresentation();
    }

    public void BackFromDetail()
    {
        if (!IsDetailOpen || !HasValidCardIndex)
            return;

        detailOpen = false;
        cardOpen = true;
        RefreshCardPresentation();
    }

    public InventoryItemPresentation ShowHover(InventoryItemType type)
    {
        InventoryItemPresentation presentation = GetItemPresentation(type);
        hoverVisible = HasItem(type);
        if (hoverText != null)
        {
            hoverText.text = hoverVisible
                ? $"{presentation.DisplayName}  ·  {presentation.ShortDescription}"
                : string.Empty;
            hoverText.gameObject.SetActive(hoverVisible);
        }
        return presentation;
    }

    public void ClearHover()
    {
        hoverVisible = false;
        if (hoverText != null)
        {
            hoverText.text = string.Empty;
            hoverText.gameObject.SetActive(false);
        }
    }

    public string GetSlotDisplayName(InventoryItemType type)
    {
        return GetItemPresentation(type).DisplayName;
    }

    public bool IsPointerOverInventory(Vector2 screenPosition)
    {
        if (inventoryButtonRect != null &&
            RectTransformUtility.RectangleContainsScreenPoint(inventoryButtonRect, screenPosition))
            return true;

        if (!IsOpen || inventoryPanel == null)
            return false;

        RectTransform panelRect = inventoryPanel.GetComponent<RectTransform>();
        return RectTransformUtility.RectangleContainsScreenPoint(panelRect, screenPosition);
    }

    public bool AddItem(InventoryItemType type, Sprite sprite)
    {
        if (items.Count >= SlotCount)
        {
            Debug.LogWarning("인벤토리가 가득 찼습니다!", this);
            return false;
        }

        items.Add(new InventoryEntry { type = type, sprite = sprite });
        selectedIndex = -1;
        DismissTransientPresentation();
        RefreshUI();
        Debug.Log($"인벤토리에 추가: {type}", this);
        ItemAdded?.Invoke(type);
        return true;
    }

    public bool HasItem(InventoryItemType type)
    {
        return items.Exists(entry => entry.type == type);
    }

    public bool AddItemOnce(InventoryItemType type, Sprite sprite)
    {
        if (HasItem(type))
            return false;
        return AddItem(type, sprite);
    }

    public bool RemoveItem(InventoryItemType type) => TryRemoveItem(type);

    public bool TryRemoveItem(InventoryItemType type)
    {
        int foundIndex = -1;
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i].type != type)
                continue;

            if (foundIndex >= 0)
                return false;

            foundIndex = i;
        }

        if (foundIndex < 0)
            return false;

        items.RemoveAt(foundIndex);
        RepairPresentationIndicesAfterRemoval(foundIndex);
        DismissTransientPresentation();
        RefreshUI();
        return true;
    }

    public bool TryReplacePair(
        InventoryItemType first,
        InventoryItemType second,
        InventoryItemType replacement,
        Sprite replacementSprite)
    {
        if (first == second || replacement == first || replacement == second || items.Count > SlotCount)
            return false;

        int firstIndex = -1;
        int secondIndex = -1;
        int firstCount = 0;
        int secondCount = 0;
        for (int i = 0; i < items.Count; i++)
        {
            InventoryItemType current = items[i].type;
            if (current == replacement)
                return false;
            if (current == first)
            {
                firstCount++;
                firstIndex = i;
            }
            else if (current == second)
            {
                secondCount++;
                secondIndex = i;
            }
        }

        if (firstCount != 1 || secondCount != 1 || firstIndex < 0 || secondIndex < 0)
            return false;

        int higherIndex = Mathf.Max(firstIndex, secondIndex);
        int lowerIndex = Mathf.Min(firstIndex, secondIndex);
        items.RemoveAt(higherIndex);
        items.RemoveAt(lowerIndex);
        items.Add(new InventoryEntry { type = replacement, sprite = replacementSprite });

        selectedIndex = -1;
        RepairPresentationIndicesAfterPairReplacement(lowerIndex, higherIndex);
        ClearTransientPresentationWithoutRefresh();
        RefreshUI();
        return true;
    }

    public bool TrySelectItem(InventoryItemType type)
    {
        int index = items.FindIndex(entry => entry.type == type);
        if (index < 0)
            return false;

        selectedIndex = index;
        RefreshUI();
        return true;
    }

    public bool TryGetSelectedItem(out InventoryItemType type)
    {
        if (selectedIndex >= 0 && selectedIndex < items.Count)
        {
            type = items[selectedIndex].type;
            return true;
        }

        type = default(InventoryItemType);
        return false;
    }

    public void ClearSelection()
    {
        selectedIndex = -1;
        RefreshUI();
    }

    private void RepairPresentationIndicesAfterRemoval(int removedIndex)
    {
        if (selectedIndex == removedIndex)
            selectedIndex = -1;
        else if (selectedIndex > removedIndex)
            selectedIndex--;

        if (cardIndex == removedIndex)
        {
            cardIndex = -1;
            cardOpen = false;
            detailOpen = false;
        }
        else if (cardIndex > removedIndex)
        {
            cardIndex--;
        }

        if (dragSlotIndex == removedIndex)
        {
            itemDragActive = false;
            dragSlotIndex = -1;
            if (dragGhost != null)
                dragGhost.SetActive(false);
        }
        else if (dragSlotIndex > removedIndex)
        {
            dragSlotIndex--;
        }
    }

    private void RepairPresentationIndicesAfterPairReplacement(int lowerRemovedIndex, int higherRemovedIndex)
    {
        cardIndex = -1;
        cardOpen = false;
        detailOpen = false;
        if (dragSlotIndex == lowerRemovedIndex || dragSlotIndex == higherRemovedIndex)
        {
            itemDragActive = false;
            dragSlotIndex = -1;
            if (dragGhost != null)
                dragGhost.SetActive(false);
        }
        else if (dragSlotIndex > higherRemovedIndex)
        {
            dragSlotIndex -= 2;
        }
        else if (dragSlotIndex > lowerRemovedIndex)
        {
            dragSlotIndex--;
        }
    }

    private void SelectSlot(int index)
    {
        if (index < 0 || index >= items.Count)
            return;

        if (selectedIndex >= 0 && selectedIndex != index)
        {
            InventoryCombinationResult combination = TryApplyCombinationPolicies(
                items[selectedIndex].type,
                items[index].type);
            if (combination.IsSuccess)
            {
                Debug.Log($"인벤토리에서 아이템을 조합했습니다: {combination.ReplacementType}", this);
                ItemCombined?.Invoke(combination.ReplacementType);
                return;
            }
        }

        selectedIndex = index;
        cardIndex = index;
        cardOpen = true;
        detailOpen = false;
        RefreshUI();
        RefreshCardPresentation();
    }

    private InventoryCombinationResult TryApplyCombinationPolicies(
        InventoryItemType first,
        InventoryItemType second)
    {
        EnsureDefaultCombinationPolicies();
        PruneDestroyedCombinationPolicyOwners();
        for (int i = 0; i < combinationPolicies.Count; i++)
        {
            InventoryCombinationResult result = combinationPolicies[i].policy.TryCombine(this, first, second);
            if (result.Status != InventoryCombinationStatus.NotHandled)
                return result;
        }

        return InventoryCombinationResult.NotHandled();
    }

    public Sprite ResolveWholeNewspaperSprite()
    {
        if (wholeNewspaperSprite == null)
            FindAndHideWholeNewspaper();
        return wholeNewspaperSprite;
    }

    private void EnsureDefaultCombinationPolicies()
    {
        PruneDestroyedCombinationPolicyOwners();
        if (FindCombinationPolicyIndex(this) < 0)
            combinationPolicies.Insert(0, new CombinationPolicyRegistration
            {
                owner = this,
                policy = new Room1NewspaperCombinationPolicy(ResolveWholeNewspaperSprite)
            });
    }

    private void FindAndHideWholeNewspaper()
    {
        if (wholeNewspaperRenderer == null)
        {
            GameObject wholeNewspaper = GameObject.Find("Whole_newspaper");
            if (wholeNewspaper != null)
                wholeNewspaperRenderer = wholeNewspaper.GetComponent<SpriteRenderer>();
        }

        if (wholeNewspaperRenderer == null)
            return;

        wholeNewspaperSprite = wholeNewspaperRenderer.sprite;
        wholeNewspaperRenderer.gameObject.SetActive(false);
    }

    private void EnsureInventoryUiCreated()
    {
        if (inventoryPanel != null && slotBackgrounds.Count == SlotCount)
            return;
        if (uiFont == null)
            uiFont = CreateRuntimeFont();
        CreateInventoryUI();
    }

    private void CreateInventoryUI()
    {
        GameObject canvasObject = new GameObject("InventoryCanvas");
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        canvasScaler = canvasObject.AddComponent<CanvasScaler>();
        canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasScaler.referenceResolution = UiReferenceResolution;
        canvasScaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        inventoryPanel = CreatePanel(canvasObject.transform, "InventoryWindow",
            InventoryPanelSize, new Color(0.035f, 0.035f, 0.045f, 0.97f));
        RectTransform panelRect = inventoryPanel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0f);
        panelRect.anchorMax = new Vector2(0.5f, 0f);
        panelRect.pivot = new Vector2(0.5f, 0f);
        panelRect.anchoredPosition = new Vector2(0f, 18f);

        GameObject gridObject = new GameObject("SlotGrid");
        gridObject.transform.SetParent(panelRect, false);
        RectTransform gridRect = gridObject.AddComponent<RectTransform>();
        gridRect.anchorMin = new Vector2(0f, 0.5f);
        gridRect.anchorMax = new Vector2(0f, 0.5f);
        gridRect.pivot = new Vector2(0f, 0.5f);
        gridRect.anchoredPosition = new Vector2(24f, -18f);
        gridRect.sizeDelta = new Vector2(1008f, 224f);
        slotGrid = gridObject.AddComponent<GridLayoutGroup>();
        slotGrid.cellSize = new Vector2(116f, 104f);
        slotGrid.spacing = new Vector2(10f, 10f);
        slotGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        slotGrid.constraintCount = Columns;

        for (int i = 0; i < SlotCount; i++)
            CreateSlot(gridRect, i);

        hoverText = CreateText(panelRect, "HoverMetadata", string.Empty, 20, TextAnchor.MiddleLeft);
        RectTransform hoverRect = hoverText.rectTransform;
        hoverRect.anchorMin = new Vector2(0f, 1f);
        hoverRect.anchorMax = new Vector2(0f, 1f);
        hoverRect.pivot = new Vector2(0f, 1f);
        hoverRect.anchoredPosition = new Vector2(28f, -12f);
        hoverRect.sizeDelta = new Vector2(1000f, 38f);
        hoverText.gameObject.SetActive(false);

        CreateCard(panelRect);
        CreateInventoryButton(canvasObject.transform);
        inventoryPanel.SetActive(false);
    }

    private void CreateSlot(RectTransform gridRect, int index)
    {
        GameObject slotObject = CreatePanel(gridRect, $"Slot {index + 1}",
            new Vector2(116f, 104f), NormalSlotColor());
        Image background = slotObject.GetComponent<Image>();
        slotBackgrounds.Add(background);

        GameObject iconObject = new GameObject("Icon");
        iconObject.transform.SetParent(slotObject.transform, false);
        RectTransform iconRect = iconObject.AddComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.5f, 1f);
        iconRect.anchorMax = new Vector2(0.5f, 1f);
        iconRect.pivot = new Vector2(0.5f, 1f);
        iconRect.anchoredPosition = new Vector2(0f, -5f);
        iconRect.sizeDelta = new Vector2(74f, 70f);
        Image icon = iconObject.AddComponent<Image>();
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        icon.enabled = false;
        slotIcons.Add(icon);

        Text label = CreateText(slotObject.transform, "DisplayName", string.Empty, 15,
            TextAnchor.MiddleCenter);
        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = new Vector2(0f, 0f);
        labelRect.anchorMax = new Vector2(1f, 0f);
        labelRect.pivot = new Vector2(0.5f, 0f);
        labelRect.anchoredPosition = new Vector2(0f, 3f);
        labelRect.sizeDelta = new Vector2(-6f, 27f);
        label.raycastTarget = false;
        slotLabels.Add(label);
    }

    private void CreateCard(RectTransform parent)
    {
        cardPanel = CreatePanel(parent, "ItemCard", new Vector2(370f, 280f),
            new Color(0.11f, 0.11f, 0.14f, 1f));
        RectTransform rect = cardPanel.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = new Vector2(-20f, 0f);

        cardTitle = CreateText(rect, "Title", string.Empty, 27, TextAnchor.UpperLeft);
        Position(cardTitle.rectTransform, new Vector2(18f, -16f), new Vector2(334f, 42f));
        cardDescription = CreateText(rect, "Description", string.Empty, 19, TextAnchor.UpperLeft);
        Position(cardDescription.rectTransform, new Vector2(18f, -64f), new Vector2(334f, 82f));
        cardDetail = CreateText(rect, "Detail", string.Empty, 18, TextAnchor.UpperLeft);
        Position(cardDetail.rectTransform, new Vector2(18f, -65f), new Vector2(334f, 145f));

        confirmButtonRect = CreateActionButton(rect, "Confirm", "확인", new Vector2(18f, 18f));
        useButtonRect = CreateActionButton(rect, "Use", "사용", new Vector2(130f, 18f));
        cancelButtonRect = CreateActionButton(rect, "Cancel", "취소", new Vector2(242f, 18f));
        backButtonRect = CreateActionButton(rect, "Back", "뒤로", new Vector2(242f, 18f));
        cardPanel.SetActive(false);
    }

    private void CreateInventoryButton(Transform canvasTransform)
    {
        GameObject buttonObject = CreatePanel(canvasTransform, "InventoryButton",
            new Vector2(104f, 104f), new Color(0.12f, 0.12f, 0.15f, 0.96f));
        inventoryButtonRect = buttonObject.GetComponent<RectTransform>();
        inventoryButtonRect.anchorMin = new Vector2(1f, 1f);
        inventoryButtonRect.anchorMax = new Vector2(1f, 1f);
        inventoryButtonRect.pivot = new Vector2(1f, 1f);
        inventoryButtonRect.anchoredPosition = new Vector2(-34f, -34f);

        CreateIconPart(buttonObject.transform, "BagBody", new Vector2(58f, 50f),
            new Vector2(0f, -8f), new Color(0.87f, 0.68f, 0.2f, 1f));
        CreateIconPart(buttonObject.transform, "BagHandle", new Vector2(30f, 15f),
            new Vector2(0f, 24f), new Color(0.87f, 0.68f, 0.2f, 1f));
        CreateIconPart(buttonObject.transform, "BagStripe", new Vector2(58f, 8f),
            new Vector2(0f, -2f), new Color(0.98f, 0.9f, 0.56f, 1f));
        buttonObject.transform.SetAsLastSibling();
    }

    private void UpdatePointerHover(Vector2 pointerPosition)
    {
        if (!IsOpen)
            return;

        for (int i = 0; i < items.Count && i < slotBackgrounds.Count; i++)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(
                    slotBackgrounds[i].rectTransform, pointerPosition))
            {
                ShowHover(items[i].type);
                return;
            }
        }

        ClearHover();
    }

    private void RefreshUI()
    {
        for (int i = 0; i < SlotCount; i++)
        {
            bool hasItem = i < items.Count;
            Sprite sprite = hasItem ? items[i].sprite : null;
            slotIcons[i].enabled = sprite != null;
            slotIcons[i].sprite = sprite;
            slotLabels[i].text = hasItem
                ? GetItemPresentation(items[i].type).DisplayName
                : string.Empty;
            slotBackgrounds[i].color = i == selectedIndex ? SelectedSlotColor() : NormalSlotColor();
        }
    }

    private void RefreshPresentationAfterPolicyChange()
    {
        if (slotLabels.Count == SlotCount)
            RefreshUI();
        RefreshCardPresentation();
    }

    private void RefreshCardPresentation()
    {
        if (cardPanel == null)
            return;

        bool visible = IsOpen && HasValidCardIndex && (cardOpen || detailOpen);
        cardPanel.SetActive(visible);
        if (!visible)
            return;

        InventoryItemPresentation presentation = CurrentCardPresentation;
        cardTitle.text = presentation.DisplayName;
        cardDescription.text = presentation.ShortDescription;
        cardDescription.gameObject.SetActive(cardOpen);
        cardDetail.text = presentation.DetailDescription;
        cardDetail.gameObject.SetActive(detailOpen);
        confirmButtonRect.gameObject.SetActive(cardOpen);
        bool showSecondaryAction = cardOpen &&
            (presentation.Action == InventoryCardAction.Use || presentation.Action == InventoryCardAction.Combine);
        useButtonRect.gameObject.SetActive(showSecondaryAction);
        Text secondaryActionLabel = useButtonRect.GetComponentInChildren<Text>();
        if (secondaryActionLabel != null)
            secondaryActionLabel.text = presentation.Action == InventoryCardAction.Combine ? "조합" : "사용";
        cancelButtonRect.gameObject.SetActive(cardOpen);
        backButtonRect.gameObject.SetActive(detailOpen);
    }

    private void DismissTransientPresentation()
    {
        ClearTransientPresentationWithoutRefresh();
        RefreshCardPresentation();
    }

    private void ClearTransientPresentationWithoutRefresh()
    {
        cardOpen = false;
        detailOpen = false;
        cardIndex = -1;
        ClearHover();
    }

    private int FindCombinationPolicyIndex(object owner)
    {
        for (int i = 0; i < combinationPolicies.Count; i++)
        {
            if (ReferenceEquals(combinationPolicies[i].owner, owner))
                return i;
        }

        return -1;
    }

    private void PruneDestroyedCombinationPolicyOwners()
    {
        for (int i = combinationPolicies.Count - 1; i >= 0; i--)
        {
            if (combinationPolicies[i].owner is UnityEngine.Object unityOwner && unityOwner == null)
                combinationPolicies.RemoveAt(i);
        }
    }

    private static bool Contains(RectTransform rect, Vector2 position)
    {
        return rect != null && rect.gameObject.activeSelf &&
            RectTransformUtility.RectangleContainsScreenPoint(rect, position);
    }

    private static GameObject CreatePanel(Transform parent, string name, Vector2 size, Color color)
    {
        GameObject panel = new GameObject(name);
        panel.transform.SetParent(parent, false);
        RectTransform rect = panel.AddComponent<RectTransform>();
        rect.sizeDelta = size;
        Image image = panel.AddComponent<Image>();
        image.color = color;
        return panel;
    }

    private Text CreateText(
        Transform parent, string name, string value, int fontSize, TextAnchor alignment)
    {
        GameObject textObject = new GameObject(name);
        textObject.transform.SetParent(parent, false);
        RectTransform rect = textObject.AddComponent<RectTransform>();
        Text text = textObject.AddComponent<Text>();
        text.font = uiFont;
        text.text = value;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        return text;
    }

    private static void Position(RectTransform rect, Vector2 topLeft, Vector2 size)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = topLeft;
        rect.sizeDelta = size;
    }

    private RectTransform CreateActionButton(
        Transform parent, string name, string label, Vector2 position)
    {
        GameObject button = CreatePanel(parent, name, new Vector2(102f, 44f),
            new Color(0.28f, 0.24f, 0.12f, 1f));
        RectTransform rect = button.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(0f, 0f);
        rect.anchoredPosition = position;
        Text text = CreateText(rect, "Label", label, 20, TextAnchor.MiddleCenter);
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = Vector2.zero;
        text.rectTransform.offsetMax = Vector2.zero;
        text.raycastTarget = false;
        return rect;
    }

    private static void CreateIconPart(
        Transform parent, string name, Vector2 size, Vector2 position, Color color)
    {
        GameObject part = CreatePanel(parent, name, size, color);
        RectTransform rect = part.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        part.GetComponent<Image>().raycastTarget = false;
    }

    private static Font CreateRuntimeFont()
    {
        string[] preferredFonts =
        {
            "Apple SD Gothic Neo",
            "Malgun Gothic",
            "Noto Sans CJK KR",
            "Arial Unicode MS",
            "Arial"
        };

        return Font.CreateDynamicFontFromOSFont(preferredFonts, 32);
    }

    private static Color NormalSlotColor()
    {
        return new Color(0.22f, 0.22f, 0.25f, 0.95f);
    }

    private static Color SelectedSlotColor()
    {
        return new Color(0.8f, 0.63f, 0.18f, 1f);
    }
}
