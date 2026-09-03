using System;
using System.Collections.Generic;

public sealed class ContextualImageHotspot<TSurface, TBounds>
{
    public ContextualImageHotspot(
        TSurface surface,
        string id,
        TBounds boundsReference,
        Func<bool> enabledPredicate,
        Action action,
        object metadata = null)
    {
        Surface = surface;
        Id = id ?? string.Empty;
        BoundsReference = boundsReference;
        EnabledPredicate = enabledPredicate;
        Action = action;
        Metadata = metadata;
    }

    public TSurface Surface { get; }
    public string Id { get; }
    public TBounds BoundsReference { get; }
    public Func<bool> EnabledPredicate { get; }
    public Action Action { get; }
    public object Metadata { get; }
}

public sealed class ContextualImageSurface<TSurface, TBounds>
{
    private readonly List<ContextualImageHotspot<TSurface, TBounds>> hotspots = new List<ContextualImageHotspot<TSurface, TBounds>>();
    private readonly Stack<TSurface> history = new Stack<TSurface>();
    private readonly Func<bool> interactionBlocked;
    private Action<string> clearHighlight;
    private Action refresh;
    private TSurface currentSurface;
    private bool hasCurrentSurface;

    public ContextualImageSurface(Func<bool> interactionBlocked = null)
    {
        this.interactionBlocked = interactionBlocked;
    }

    public TSurface CurrentSurface => currentSurface;
    public bool HasCurrentSurface => hasCurrentSurface;
    public bool CanGoBack => history.Count > 0;
    public int HistoryDepth => history.Count;
    public IReadOnlyList<ContextualImageHotspot<TSurface, TBounds>> AllHotspots => hotspots;
    public IReadOnlyList<ContextualImageHotspot<TSurface, TBounds>> ActiveHotspots => GetActiveHotspots();

    public void SetHighlightClearer(Action<string> clearHighlightById)
    {
        clearHighlight = clearHighlightById;
    }

    public void SetRefreshAction(Action refreshAction)
    {
        refresh = refreshAction;
    }

    public void RegisterHotspot(ContextualImageHotspot<TSurface, TBounds> hotspot)
    {
        if (hotspot == null)
            throw new ArgumentNullException(nameof(hotspot));
        hotspots.Add(hotspot);
    }

    public bool IsHotspotActive(ContextualImageHotspot<TSurface, TBounds> hotspot)
    {
        if (hotspot == null || !hasCurrentSurface || (interactionBlocked != null && interactionBlocked()))
            return false;
        return EqualityComparer<TSurface>.Default.Equals(hotspot.Surface, currentSurface) &&
            (hotspot.EnabledPredicate == null || hotspot.EnabledPredicate());
    }

    public void Navigate(TSurface surface, bool rememberCurrent)
    {
        if (hasCurrentSurface && EqualityComparer<TSurface>.Default.Equals(surface, currentSurface))
        {
            Refresh();
            return;
        }

        if (rememberCurrent && hasCurrentSurface)
            history.Push(currentSurface);

        currentSurface = surface;
        hasCurrentSurface = true;
        Refresh();
    }

    public bool GoBack()
    {
        if (history.Count == 0)
            return false;

        currentSurface = history.Pop();
        hasCurrentSurface = true;
        Refresh();
        return true;
    }

    public void Refresh()
    {
        ClearHighlights();
        refresh?.Invoke();
    }

    public void ClearHighlights()
    {
        if (clearHighlight == null)
            return;

        foreach (ContextualImageHotspot<TSurface, TBounds> hotspot in hotspots)
            clearHighlight(hotspot.Id);
    }

    private IReadOnlyList<ContextualImageHotspot<TSurface, TBounds>> GetActiveHotspots()
    {
        List<ContextualImageHotspot<TSurface, TBounds>> active = new List<ContextualImageHotspot<TSurface, TBounds>>();
        foreach (ContextualImageHotspot<TSurface, TBounds> hotspot in hotspots)
            if (IsHotspotActive(hotspot))
                active.Add(hotspot);
        return active;
    }
}
