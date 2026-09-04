#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class Room3CalendarExitBatchTest
{
    [MenuItem("Tools/Room 3/Run Calendar Exit Test")]
    public static void Run()
    {
        int exitCode = 0;
        try
        {
            RunAssertionsOnly();
        }
        catch (Exception exception)
        {
            exitCode = 1;
            Debug.LogException(exception);
        }

        if (Application.isBatchMode)
            EditorApplication.Exit(exitCode);
    }

    public static void RunAssertionsOnly()
    {
        CleanupTransientObjects();
        EnsureEventSystem();
        VerifyClosedExitRefusesAndCalendarWraps();
        CleanupTransientObjects();
        EnsureEventSystem();
        VerifyCorrectCalendarOpensExitAndUseIsIdempotentWithoutOtherGates();
        CleanupTransientObjects();
        Debug.Log("[Room3CalendarExitBatchTest] PASS - ROOM3 calendar controls and exit path verified through View hotspots/buttons.");
    }

    private static void VerifyClosedExitRefusesAndCalendarWraps()
    {
        Room3ImageLibrary library = ScriptableObject.CreateInstance<Room3ImageLibrary>();
        library.overview = MakeSprite("overview", Color.black);
        library.rightWall = MakeSprite("right", Color.gray);
        library.calendarBlank = MakeSprite("calendar-blank", Color.blue);

        GameObject root = new GameObject("Room3CalendarExit_View");
        FakeInventory inventory = new FakeInventory();
        Room3GameController controller = new Room3GameController(inventory);
        Room3View view = root.AddComponent<Room3View>();
        view.Initialize(controller, null, library);

        Require(!view.ActivateHotspot("GoExitDoor"), "Overview retained a separate exit-door navigation hotspot.");
        Require(view.ActivateHotspot("GoRightWall"), "RightWall navigation failed.");
        Require(view.CurrentSurface == Room3ViewSurface.RightWall && view.HistoryDepth == 1, "RightWall navigation/history failed.");
        Require(view.ExitFormulaText == "yyyy + mm + dd" && !view.ExitFormulaText.Contains("2044"), "Exit formula was not exact or disclosed an answer.");
        Require(!controller.Rules.IsExitOpen && !controller.Rules.IsExitUsed, "Exit started open/used unexpectedly.");
        Require(view.ActivateHotspot("UseExitDoor"), "RightWall exit-door hotspot did not fire.");
        Require(!controller.Rules.IsExitUsed && view.MessageText.Contains("아직"), "Closed exit use did not visibly refuse without completion.");

        Require(view.ActivateHotspot("GoCalendar"), "RightWall calendar hotspot did not navigate.");
        Require(view.CurrentSurface == Room3ViewSurface.Calendar && view.HistoryDepth == 2, "Calendar navigation/history failed.");
        Require(view.CurrentBackgroundSprite == library.calendarBlank, "Calendar did not use calendarBlank background.");
        Require(!view.IsCalendarDevicePlaceholderVisible, "Supplied blank calendar art incorrectly showed an extra device placeholder.");
        Require(view.AreCalendarDigitsSevenSegment, "Calendar digits were not rendered as eight seven-segment digital displays.");
        Require(view.CurrentCalendarValue.Equals(new Room3CalendarValue(2019, 5, 17)) && view.RenderedCalendarValue == "2019 / 05 / 17",
            "Initial calendar rendering was not 2019 / 05 / 17.");

        view.GetCalendarPreviousButton(7).onClick.Invoke();
        Require(view.CurrentCalendarValue.Day == 16 && view.RenderedCalendarValue == "2019 / 05 / 16",
            "Day-one digit previous control did not update its visible slot independently.");
        view.GetCalendarNextButton(7).onClick.Invoke();
        Require(view.CurrentCalendarValue.Day == 17, "Day-one digit did not return to the initial value.");

        view.GetCalendarPreviousButton(4).onClick.Invoke();
        Require(view.CurrentCalendarValue.Equals(new Room3CalendarValue(2019, 5, 17)) && view.RenderedCalendarValue == "2019 / 95 / 17",
            "Invalid digit input mutated the last valid calendar value or failed to remain visible.");
        view.GetCalendarNextButton(4).onClick.Invoke();
        Require(view.RenderedCalendarValue == "2019 / 05 / 17", "Month-ten digit did not wrap back to zero.");
        Require(!controller.Rules.IsExitOpen && !view.MessageText.Contains("2019/05/20") && !view.MessageText.Contains("20"),
            "Creation/wrong in-range date opened exit or disclosed the answer.");

        Require(view.NavigateBack() && view.CurrentSurface == Room3ViewSurface.RightWall, "Back from Calendar did not return to RightWall.");
        UnityEngine.Object.DestroyImmediate(root);
        UnityEngine.Object.DestroyImmediate(library);
    }

    private static void VerifyCorrectCalendarOpensExitAndUseIsIdempotentWithoutOtherGates()
    {
        Room3ImageLibrary library = ScriptableObject.CreateInstance<Room3ImageLibrary>();
        library.overview = MakeSprite("overview", Color.black);
        library.rightWall = MakeSprite("right", Color.gray);
        library.calendarBlank = MakeSprite("calendar-blank", Color.blue);
        library.openExit = MakeSprite("open-exit", Color.green);

        GameObject root = new GameObject("Room3CalendarExit_OpenView");
        FakeInventory inventory = new FakeInventory();
        Room3GameController controller = new Room3GameController(inventory);
        Room3View view = root.AddComponent<Room3View>();
        view.Initialize(controller, null, library);

        Require(!controller.Rules.IsNoticeAcquired && !controller.Rules.IsMirrorCleaned && !controller.Rules.IsFaceMatchEstablished,
            "Non-gating test did not start without notice/mirror evidence.");
        Require(view.ActivateHotspot("GoRightWall") && view.ActivateHotspot("GoCalendar"), "Could not reach Calendar through player hotspots.");
        view.GetCalendarNextButton(6).onClick.Invoke();
        view.GetCalendarNextButton(7).onClick.Invoke();
        view.GetCalendarNextButton(7).onClick.Invoke();
        Require(!controller.Rules.IsExitOpen && view.CurrentCalendarValue.Equals(new Room3CalendarValue(2019, 5, 29)),
            "Wrong boundary date opened exit.");
        view.GetCalendarNextButton(7).onClick.Invoke();
        Require(controller.Rules.IsExitOpen && view.CurrentCalendarValue.Equals(new Room3CalendarValue(2019, 5, 20)),
            "Exact 2019/05/20 did not auto-open exit.");
        Require(!view.MessageText.Contains("2019/05/20"), "Open feedback disclosed the exact answer.");
        view.GetCalendarNextButton(7).onClick.Invoke();
        Require(controller.Rules.IsExitOpen && view.CurrentCalendarValue.Day == 21, "Later digit adjustment relocked the already-open exit.");
        Require(!view.MessageText.Contains("문이 열리는 소리"), "Later adjustment replayed one-time exit-opening feedback.");

        Require(view.NavigateBack() && view.CurrentSurface == Room3ViewSurface.RightWall, "Back from Calendar failed after open.");
        Require(!view.ActivateHotspot("GoExitDoor"), "Separate ExitDoor navigation remained reachable after calendar open.");
        Require(view.ExitFormulaText == "yyyy + mm + dd", "Exit formula was not preserved in the unified RightWall flow.");
        Require(!controller.Rules.IsExitUsed && !view.WasExitCompletionObserved, "Exit completion was observed before use.");

        Require(view.ActivateHotspot("UseExitDoor"), "RightWall exit use hotspot did not fire.");
        Require(controller.Rules.IsExitUsed && view.WasExitCompletionObserved && view.MessageText == "ROOM3 완료. ROOM4 전환 지점입니다.",
            "Open exit use did not complete with exact ROOM4 transition text.");
        Require(!controller.Rules.IsNoticeAcquired && !controller.Rules.IsMirrorCleaned && !controller.Rules.IsFaceMatchEstablished,
            "Calendar/exit path unexpectedly required or mutated notice/mirror facts.");
        bool openAfterFirstUse = controller.Rules.IsExitOpen;
        Require(view.ActivateHotspot("UseExitDoor"), "RightWall repeat exit use hotspot did not fire.");
        Require(controller.Rules.IsExitUsed && controller.Rules.IsExitOpen == openAfterFirstUse && view.WasExitCompletionObserved &&
                view.MessageText.Contains("ROOM3") && view.MessageText.Contains("ROOM4"),
            "Repeat exit use relocked, duplicated transition state, or lacked reinspection feedback.");
        Require(inventory.Count == 0, "Calendar/exit path changed inventory despite no item requirements.");

        UnityEngine.Object.DestroyImmediate(root);
        UnityEngine.Object.DestroyImmediate(library);
    }

    private sealed class FakeInventory : IInventoryAccess
    {
        private readonly HashSet<InventoryItemType> items = new HashSet<InventoryItemType>();
        public int Count => items.Count;
        public bool HasItem(InventoryItemType type) => items.Contains(type);
        public bool AddItemOnce(InventoryItemType type, Sprite sprite) => items.Add(type);
        public bool TryRemoveItem(InventoryItemType type) => items.Remove(type);
        public bool TryReplacePair(InventoryItemType first, InventoryItemType second, InventoryItemType replacement, Sprite replacementSprite) => false;
        public bool TrySelectItem(InventoryItemType type) => HasItem(type);
        public bool TryGetSelectedItem(out InventoryItemType type)
        {
            type = default(InventoryItemType);
            return false;
        }
        public void ClearSelection() { }
    }

    private static Sprite MakeSprite(string name, Color color)
    {
        Texture2D texture = new Texture2D(2, 2);
        texture.SetPixels(new[] { color, color, color, color });
        texture.Apply();
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, 2f, 2f), new Vector2(.5f, .5f));
        sprite.name = name;
        return sprite;
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null)
        {
            if (EventSystem.current.GetComponent<InputSystemUIInputModule>() == null)
                EventSystem.current.gameObject.AddComponent<InputSystemUIInputModule>();
            return;
        }
        GameObject eventSystemObject = new GameObject("Room3CalendarExitEventSystem");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<InputSystemUIInputModule>();
    }

    private static void CleanupTransientObjects()
    {
        foreach (Room3View view in UnityEngine.Object.FindObjectsByType<Room3View>(FindObjectsSortMode.None))
            UnityEngine.Object.DestroyImmediate(view.gameObject);
        foreach (EventSystem eventSystem in UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None))
            UnityEngine.Object.DestroyImmediate(eventSystem.gameObject);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
#endif
