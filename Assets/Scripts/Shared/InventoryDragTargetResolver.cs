using System;
using System.Collections.Generic;

public sealed class InventoryDragTargetResolver<TItem, TBounds, TTarget>
{
    private readonly List<InventoryDragTarget<TItem, TBounds, TTarget>> targets = new List<InventoryDragTarget<TItem, TBounds, TTarget>>();

    public IReadOnlyList<InventoryDragTarget<TItem, TBounds, TTarget>> Targets => targets;

    public void Register(string id, TBounds bounds, TTarget target, Func<bool> isActive, Func<TItem, bool> isCompatible)
    {
        if (string.IsNullOrEmpty(id))
            throw new ArgumentException("A drag target id is required.", nameof(id));
        if (isActive == null)
            throw new ArgumentNullException(nameof(isActive));
        if (isCompatible == null)
            throw new ArgumentNullException(nameof(isCompatible));

        if (FindById(id) != null)
            throw new InvalidOperationException("A drag target with id '" + id + "' is already registered.");

        targets.Add(new InventoryDragTarget<TItem, TBounds, TTarget>(id, bounds, target, isActive, isCompatible));
    }

    public bool IsActiveAndCompatible(string id, TItem item)
    {
        InventoryDragTarget<TItem, TBounds, TTarget> target = FindById(id);
        return target != null && target.IsActive && target.IsCompatible(item);
    }

    public IReadOnlyList<InventoryDragTarget<TItem, TBounds, TTarget>> GetCompatibleActiveTargets(TItem item)
    {
        List<InventoryDragTarget<TItem, TBounds, TTarget>> compatible = new List<InventoryDragTarget<TItem, TBounds, TTarget>>();
        foreach (InventoryDragTarget<TItem, TBounds, TTarget> target in targets)
            if (target.IsActive && target.IsCompatible(item))
                compatible.Add(target);
        return compatible;
    }

    public bool ContainsActiveTarget(Func<TBounds, bool> contains)
    {
        if (contains == null)
            throw new ArgumentNullException(nameof(contains));

        foreach (InventoryDragTarget<TItem, TBounds, TTarget> target in targets)
            if (target.IsActive && contains(target.Bounds))
                return true;
        return false;
    }

    public bool TryResolve(TItem item, Func<TBounds, bool> contains, out TTarget resolvedTarget)
    {
        if (contains == null)
            throw new ArgumentNullException(nameof(contains));

        foreach (InventoryDragTarget<TItem, TBounds, TTarget> target in targets)
        {
            if (!target.IsActive || !target.IsCompatible(item))
                continue;
            if (!contains(target.Bounds))
                continue;

            resolvedTarget = target.Target;
            return true;
        }

        resolvedTarget = default(TTarget);
        return false;
    }

    private InventoryDragTarget<TItem, TBounds, TTarget> FindById(string id)
    {
        foreach (InventoryDragTarget<TItem, TBounds, TTarget> target in targets)
            if (target.Id == id)
                return target;
        return null;
    }
}

public sealed class InventoryDragTarget<TItem, TBounds, TTarget>
{
    private readonly Func<bool> isActive;
    private readonly Func<TItem, bool> isCompatible;

    public InventoryDragTarget(string id, TBounds bounds, TTarget target, Func<bool> isActive, Func<TItem, bool> isCompatible)
    {
        Id = id;
        Bounds = bounds;
        Target = target;
        this.isActive = isActive ?? throw new ArgumentNullException(nameof(isActive));
        this.isCompatible = isCompatible ?? throw new ArgumentNullException(nameof(isCompatible));
    }

    public string Id { get; private set; }
    public TBounds Bounds { get; private set; }
    public TTarget Target { get; private set; }
    public bool IsActive => isActive();

    public bool IsCompatible(TItem item)
    {
        return isCompatible(item);
    }
}
