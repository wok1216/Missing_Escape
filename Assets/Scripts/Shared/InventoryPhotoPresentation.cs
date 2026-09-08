using System.Collections.Generic;
using UnityEngine;

public partial class InventoryManager
{
    private readonly Dictionary<Sprite, Sprite> croppedPhotoSprites = new Dictionary<Sprite, Sprite>();

    private Sprite NormalizeInventoryPhoto(InventoryItemType type, Sprite source)
    {
        // Left fragment is already tightly sliced. Right fragment's PNG includes a 1536x1024
        // transparent canvas; remove that padding so both fit the same preview/slot height.
        if (type != InventoryItemType.RightOldPhotoFragment || source == null || source.rect.width <= source.rect.height)
            return source;
        if (croppedPhotoSprites.TryGetValue(source, out Sprite cached)) return cached;
        Rect r = source.rect;
        Sprite cropped = Sprite.Create(source.texture,
            new Rect(r.x + r.width * 658f / 1536f, r.y + r.height * 282f / 1024f,
                r.width * 424f / 1536f, r.height * 514f / 1024f),
            new Vector2(.5f, .5f), source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        cropped.name = source.name + "_InventoryContent";
        croppedPhotoSprites.Add(source, cropped);
        return cropped;
    }

    private void DisposeInventoryPhotoSprites()
    {
        foreach (var sprite in croppedPhotoSprites.Values)
        {
            if (Application.isPlaying) Destroy(sprite);
            else DestroyImmediate(sprite);
        }
        croppedPhotoSprites.Clear();
    }
}
