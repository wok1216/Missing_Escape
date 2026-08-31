using UnityEngine;

public interface IRoom1View
{
    void HideCollectible(InventoryItemType type);
    void SetDrawerOpened(bool opened);
    void SetDoorUnlocked(bool unlocked);
    void ShowMessage(string message);
    void ShowNewspaper();
    void ShowPhone(bool alreadyUnlocked);
    void ShowPhoneHome();
    void ShowRoomClear();
}
