using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class Room3NavigationSurface
{
    private sealed class Hotspot
    {
        public Room3ViewSurface Surface;
        public string Id;
        public Button Button;
        public Image Highlight;
        public Func<bool> Enabled;
        public Action Action;
    }

    private readonly RectTransform imageFrame;
    private readonly Text hintText;
    private readonly Func<bool> canProcessAction;
    private readonly Func<Room3ViewSurface, string> defaultHint;
    private readonly Action<string, Room3ViewSurface, RectTransform, Func<bool>> registerDropTarget;
    private readonly List<Hotspot> hotspots = new List<Hotspot>();
    private readonly ContextualImageSurface<Room3ViewSurface, RectTransform> contextualSurface;

    public Room3NavigationSurface(
        RectTransform imageFrame,
        Text hintText,
        Func<bool> interactionBlocked,
        Func<bool> canProcessAction,
        Func<Room3ViewSurface, string> defaultHint,
        Action<string, Room3ViewSurface, RectTransform, Func<bool>> registerDropTarget)
    {
        this.imageFrame = imageFrame ?? throw new ArgumentNullException(nameof(imageFrame));
        this.hintText = hintText ?? throw new ArgumentNullException(nameof(hintText));
        this.canProcessAction = canProcessAction ?? throw new ArgumentNullException(nameof(canProcessAction));
        this.defaultHint = defaultHint ?? throw new ArgumentNullException(nameof(defaultHint));
        this.registerDropTarget = registerDropTarget ?? throw new ArgumentNullException(nameof(registerDropTarget));
        contextualSurface = new ContextualImageSurface<Room3ViewSurface, RectTransform>(
            interactionBlocked ?? throw new ArgumentNullException(nameof(interactionBlocked)));
        contextualSurface.SetHighlightClearer(ClearHighlightById);
    }

    public Room3ViewSurface CurrentSurface => contextualSurface.CurrentSurface;
    public int HistoryDepth => contextualSurface.HistoryDepth;
    public bool CanGoBack => contextualSurface.CanGoBack;

    public IReadOnlyList<string> ActiveHotspotIds
    {
        get
        {
            List<string> active = new List<string>();
            foreach (ContextualImageHotspot<Room3ViewSurface, RectTransform> hotspot in contextualSurface.ActiveHotspots)
                active.Add(hotspot.Id);
            return active;
        }
    }

    public void Register(Room3ViewSurface surface, string id, float x, float y, float width, float height, string hint, Action action, Func<bool> enabled = null)
    {
        if (string.IsNullOrEmpty(id)) throw new ArgumentException("Hotspot id is required.", nameof(id));
        if (action == null) throw new ArgumentNullException(nameof(action));

        GameObject go = new GameObject("Hotspot_" + surface + "_" + id,
            typeof(RectTransform), typeof(Image), typeof(Button), typeof(EventTrigger));
        go.transform.SetParent(imageFrame, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        SetPixelRect(rect, x, y, width, height);
        Image image = go.GetComponent<Image>();
        image.color = Color.clear;
        image.raycastTarget = true;
        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.None;

        Hotspot hotspot = new Hotspot
        {
            Surface = surface,
            Id = id,
            Button = button,
            Highlight = image,
            Enabled = enabled,
            Action = action
        };
        button.onClick.AddListener(() =>
        {
            if (IsActive(hotspot) && canProcessAction())
                hotspot.Action();
        });
        contextualSurface.RegisterHotspot(new ContextualImageHotspot<Room3ViewSurface, RectTransform>(
            hotspot.Surface, hotspot.Id, rect, hotspot.Enabled, hotspot.Action, hotspot));

        EventTrigger trigger = go.GetComponent<EventTrigger>();
        EventTrigger.Entry enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ =>
        {
            if (!IsActive(hotspot)) return;
            image.color = Color.clear; // Invisible field hit region; do not darken clue artwork.
            hintText.text = string.Empty;
            hintText.gameObject.SetActive(false);
        });
        trigger.triggers.Add(enter);
        EventTrigger.Entry exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exit.callback.AddListener(_ =>
        {
            image.color = Color.clear;
            hintText.text = string.Empty;
            hintText.gameObject.SetActive(false);
        });
        trigger.triggers.Add(exit);

        hotspots.Add(hotspot);
        registerDropTarget(hotspot.Id, hotspot.Surface, rect, hotspot.Enabled);
    }

    public void Navigate(Room3ViewSurface surface, bool remember)
    {
        contextualSurface.Navigate(surface, remember);
    }

    public bool GoBack()
    {
        return contextualSurface.GoBack();
    }

    public bool Activate(string id)
    {
        for (int index = hotspots.Count - 1; index >= 0; index--)
        {
            Hotspot hotspot = hotspots[index];
            if (hotspot.Id != id || !IsActive(hotspot)) continue;
            hotspot.Action();
            return true;
        }
        return false;
    }

    public Button GetButton(string id)
    {
        Hotspot hotspot = Find(id);
        return hotspot != null ? hotspot.Button : null;
    }

    public RectTransform GetRect(string id)
    {
        Hotspot hotspot = Find(id);
        return hotspot != null ? hotspot.Button.GetComponent<RectTransform>() : null;
    }

    public bool IsActive(string id)
    {
        Hotspot hotspot = Find(id);
        return hotspot != null && IsActive(hotspot);
    }

    public bool HasVisibleHighlight()
    {
        foreach (Hotspot hotspot in hotspots)
            if (hotspot.Highlight != null && hotspot.Highlight.color.a > .01f)
                return true;
        return false;
    }

    public void Refresh()
    {
        foreach (Hotspot hotspot in hotspots)
        {
            hotspot.Button.gameObject.SetActive(IsActive(hotspot));
            hotspot.Highlight.color = Color.clear;
        }
    }

    public void ClearHighlights()
    {
        contextualSurface.ClearHighlights();
    }

    private bool IsActive(Hotspot hotspot)
    {
        foreach (ContextualImageHotspot<Room3ViewSurface, RectTransform> registered in contextualSurface.AllHotspots)
            if (ReferenceEquals(registered.Metadata, hotspot))
                return contextualSurface.IsHotspotActive(registered);
        return false;
    }

    private Hotspot Find(string id)
    {
        foreach (Hotspot hotspot in hotspots)
            if (hotspot.Id == id)
                return hotspot;
        return null;
    }

    private void ClearHighlightById(string id)
    {
        foreach (Hotspot hotspot in hotspots)
            if (hotspot.Id == id)
            {
                hotspot.Highlight.color = Color.clear;
                return;
            }
    }

    private static void SetPixelRect(RectTransform rect, float x, float y, float width, float height)
    {
        const float imageWidth = 1536f;
        const float imageHeight = 1024f;
        rect.anchorMin = new Vector2(x / imageWidth, 1f - (y + height) / imageHeight);
        rect.anchorMax = new Vector2((x + width) / imageWidth, 1f - y / imageHeight);
        rect.pivot = new Vector2(.5f, .5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
