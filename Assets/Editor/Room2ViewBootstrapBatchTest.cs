#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

public static class Room2ViewBootstrapBatchTest
{
    [MenuItem("Tools/Room 2/Run View Bootstrap Test")]
    public static void Run()
    {
        int exitCode = 0;
        try
        {
            Room2ImageLibraryBuilder.Rebuild();
            EditorSceneManager.OpenScene("Assets/Scenes/Room2.unity");
            SceneManager.SetActiveScene(SceneManager.GetSceneByName("Room2"));
            Room2Bootstrap.EnsureForActiveScene();

            Room2View bootstrappedView = UnityEngine.Object.FindFirstObjectByType<Room2View>();
            Require(bootstrappedView != null && bootstrappedView.CurrentSurface == Room2ViewSurface.Overview,
                "ROOM2 bootstrap did not create an overview View.");
            Require(UnityEngine.Object.FindFirstObjectByType<Camera>() != null,
                "ROOM2 standalone scene still reports that Display 1 has no rendering camera.");
            FakeInventoryAccess standaloneInventory = new FakeInventoryAccess();
            Room2Bootstrap.SeedRoom1CarryoverForStandaloneStart(
                standaloneInventory, Resources.Load<Room1ImageLibrary>("Room1ImageLibrary"));
            Require(standaloneInventory.HasItem(InventoryItemType.Phone) &&
                    standaloneInventory.HasItem(InventoryItemType.USB) &&
                    standaloneInventory.HasItem(InventoryItemType.Newspaper) &&
                    standaloneInventory.HasItem(InventoryItemType.PhotoFragment),
                "ROOM2 standalone start did not define the ROOM1 carryover inventory.");
            EventSystem roomEventSystem = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
            Require(roomEventSystem != null && roomEventSystem.GetComponent<InputSystemUIInputModule>() != null,
                "ROOM2 player-facing buttons had no Input System EventSystem.");
            Require(UnityEngine.Object.FindFirstObjectByType<Room1ImageNavigationUI>() == null,
                "ROOM2 incorrectly created ROOM1's magnifier View.");
            Room2PlayerNavigationViewTest.RunAssertionsOnly();
        }
        catch (Exception exception)
        {
            exitCode = 1;
            Debug.LogException(exception);
        }

        if (Application.isBatchMode)
            EditorApplication.Exit(exitCode);
    }

    private sealed class FakeInventoryAccess : IInventoryAccess
    {
        private readonly HashSet<InventoryItemType> items = new HashSet<InventoryItemType>();
        public bool HasItem(InventoryItemType type) => items.Contains(type);
        public bool AddItemOnce(InventoryItemType type, Sprite sprite) => items.Add(type);
        public bool TryRemoveItem(InventoryItemType type) => items.Remove(type);
        public bool TryReplacePair(
            InventoryItemType first,
            InventoryItemType second,
            InventoryItemType replacement,
            Sprite replacementSprite) => false;
        public bool TrySelectItem(InventoryItemType type) => HasItem(type);
        public bool TryGetSelectedItem(out InventoryItemType type)
        {
            type = default(InventoryItemType);
            return false;
        }
        public void ClearSelection() { }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
#endif
