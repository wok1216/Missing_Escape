#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

public static class GameSaveBatchTest
{
    public static void Run()
    {
        const string key = "GhostGame.Tests.Save.RoundTrip";
        var store = new GameSaveStore(key);
        GameObject testObject = null;
        int result = 0;
        try
        {
            store.Clear();
            var second = new Room2Rules();
            second.CollectHook(); second.TryDrainSinkWithHook(); second.CollectSinkPhotos(); second.InspectPhoto(Room2SinkPhoto.Photo2);
            var copy = new Room2Rules(); copy.RestoreSaveState(second.CaptureSaveState());
            Require(copy.IsSinkDrained && copy.IsPhotoRevealed(Room2SinkPhoto.Photo2) && !copy.IsPhotoRevealed(Room2SinkPhoto.Photo1), "Room2 progress/reveals lost.");

            var third = new Room3Rules();
            var thirdState = third.CaptureSaveState();
            thirdState.tissue = true; thirdState.tissueConsumed = true; thirdState.mirrorClean = true; thirdState.cabinet = true;
            third.RestoreSaveState(thirdState);
            Require(third.IsTissueConsumed && third.IsMirrorCleaned && third.IsCabinetUnlocked && third.IsCabinetLockRetired,
                "Consumed tissue or retired lock was not restored.");
            Require(third.CycleCabinetLock(0, 1).Status == CyclingLockStepStatus.Retired, "Restored solved lock became editable.");
            var initial = new Room3Rules(); initial.CycleCabinetLock(0, 1);
            var initialCopy = new Room3Rules(); initialCopy.RestoreSaveState(initial.CaptureSaveState());
            Require(initialCopy.CabinetLockValues[0] == Room3Rules.CabinetInitialValues[0], "Unfinished lock input should reset.");

            testObject = new GameObject("SaveTestRoom5");
            var fifth = testObject.AddComponent<Room5GameController>();
            fifth.RestoreSaveState(new Room5GameController.SaveState {
                doyunUnlocked = true, openedDoyun = true, lastDesk = 1, desks = new[] { false, true, false, false, false, false } });
            Require(fifth.HasMovedDesk(1) && !fifth.HasMovedDesk(2) && fifth.CanMoveDesks, "Desk history/opened-cabinet prerequisite was lost.");
            var data = new GameSaveData { scene = "Room5", visitedRooms = 22, remainingSeconds = 2876.5f,
                inventory = new[] { InventoryItemType.USB, InventoryItemType.InterviewRecord }, room2 = copy.CaptureSaveState(),
                room3 = third.CaptureSaveState(), room5 = fifth.CaptureSaveState() };
            var fresh = new GameSaveData { scene = "HorrorRoom", visitedRooms = 1, remainingSeconds = 3600,
                inventory = Array.Empty<InventoryItemType>(), room1 = new Room1GameController.SaveState() };
            Require(GameSaveCodec.TryDecode(GameSaveCodec.Encode(fresh), out _), "Unvisited room placeholders must not invalidate a fresh save.");
            string encoded = GameSaveCodec.Encode(data);
            Require(GameSaveCodec.TryDecode(encoded, out var restored) && restored.scene == "Room5" &&
                restored.remainingSeconds == 2876.5f && restored.inventory.Length == 2 && restored.room5.desks[1] &&
                restored.room3.tissueConsumed, "Whole-run save round trip lost state.");
            Require(!GameSaveCodec.TryDecode(encoded.Replace("2876.5", "1.0"), out _), "Damaged payload passed checksum.");
            store.Write(data); data.remainingSeconds = 2800; store.Write(data);
            PlayerPrefs.SetString(key, "broken"); PlayerPrefs.Save();
            Require(store.TryRead(out restored) && restored.remainingSeconds == 2876.5f, "Valid previous save was not recovered.");
            data.schema = 99;
            bool rejected = false;
            try { GameSaveCodec.Encode(data); } catch (ArgumentException) { rejected = true; }
            Require(rejected, "Unsupported schema was accepted.");
            data.schema = 1; data.inventory = new[] { InventoryItemType.USB, InventoryItemType.USB }; rejected = false;
            try { GameSaveCodec.Encode(data); } catch (ArgumentException) { rejected = true; }
            Require(rejected, "Duplicate inventory was accepted.");
            Debug.Log("[GameSaveBatchTest] PASS - rule snapshots, whole-run codec, corruption recovery and validation. Not browser durability or UI input QA.");
        }
        catch (Exception ex) { Debug.LogException(ex); result = 1; }
        finally
        {
            if (testObject != null) UnityEngine.Object.DestroyImmediate(testObject);
            store.Clear();
            if (store.HasData) result = 1;
        }
        EditorApplication.Exit(result);
    }
    private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
}
#endif
