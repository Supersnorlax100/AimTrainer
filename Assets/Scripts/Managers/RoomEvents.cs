using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using System.Threading.Tasks;
using UnityEditor;

public class RoomEvents : MonoBehaviour
{
    [SerializeField] RoomEventUiScript rEventUiScript;
    public List<EventForRoom> avalableEvents = new List<EventForRoom>();
    public EventForRoom currentEvent;
    EventMods currentEventMods;

    public void Start()
    {
        int ranIntEvent = Random.Range(0, avalableEvents.Count);
        EventForRoom _currentEvent = new EventForRoom();
        _currentEvent = avalableEvents[ranIntEvent];
        currentEvent = _currentEvent;
        rEventUiScript.MakeUi();
    }


    public void TriggerOption(int optionNumber)
    {
        optionNumber -= 1;
        Cursor.lockState = CursorLockMode.None;
        currentEventMods = currentEvent.eventMods[optionNumber];
        foreach (EventModifier mod in currentEventMods.eventModifier)
        {
           _ = ApplyMod(mod);
        }

    }

    async Task ApplyMod(EventModifier mod)
    {
        switch (mod.type)
        {
            case EventModTypes.Leave:
                EventManager.exitRoom.Invoke();
                break;
            case EventModTypes.STATS:
                Debug.Log("stats");
                if (mod.score)
                {
                    Debug.Log("score");
                    if (mod.posNeg)
                    {
                        Debug.Log("add");
                        GameManager.instance.score += (int)mod.value;
                    }
                    else
                    {
                        GameManager.instance.score -= (int)mod.value;
                        if (GameManager.instance.score < 0)
                        {
                            GameManager.instance.score = 0;
                        }
                    }
                }
                else
                {
                    if (mod.posNeg)
                    {
                        GameManager.instance.playerStats[(int)mod.modifierType] += mod.value;
                    }
                    else
                    {
                        gameObject.GetComponent<GameManager>().playerStats[(int)mod.modifierType] -= mod.value;
                        if (GameManager.instance.playerStats[(int)mod.modifierType] < 0)
                        {
                            GameManager.instance.playerStats[(int)mod.modifierType] = 0;
                        }
                    }
                }
                break;
            case EventModTypes.ITEMS:
                if (mod.givetake)
                {
                    if (mod.item == null)
                    {
                        Attachment item = GameManager.instance.CreateAttachment(mod.rarity, mod.itemType);
                        if (InventoryManager.instance.CheckInventorySlots(item.type) == -1 && InventoryManager.instance.GetEquipedAttachment(item.type) != null)
                        {
                            Debug.Log("inventory full");
                            return;
                        }
                        InventoryManager.instance.EquipAttachment(item);

                    }
                    else
                    {
                            if (InventoryManager.instance.CheckInventorySlots(mod.item.type) == -1 && InventoryManager.instance.GetEquipedAttachment(mod.item.type) != null)
                            {
                                Debug.Log("inventory full");
                                return;
                            }
                            InventoryManager.instance.EquipAttachment(mod.item);
                    }
                }
                else
                {
                    //if (mod.random)
                    //{
                    //    int rand = Random.Range(1, System.Enum.GetValues(typeof(AttachmentType)).Length);
                    //    Attachment[] attachments = InventoryManager.instance.GetAttachmentsOfType((AttachmentType)rand);  // TODO: Make Find Attachment func in InventoryManager and Get all Atchment of one Type and get All attachements of one Rarity, and get All Attachment . , and all thouse with out Equiped to
                    //    int ran2 = Random.Range(0, attachments.Length);
                    //    Attachment attachment = attachments[ran2];
                    //    // TODO: wait till payton finishes the first TODO 
                    //}

                }
                break;
            case EventModTypes.OPTION:
                currentEvent.options[mod.optionIndex] = mod.optionText;
                currentEvent.eventMods[mod.optionIndex] = mod.modifiers;
                rEventUiScript.MakeUi();
                break;
            case EventModTypes.EVENTTEXT:
                currentEvent.eventText = mod.newEventText;
                rEventUiScript.MakeUi();
                break;
            case EventModTypes.EVENT:
                currentEvent = mod.newEvent;
                rEventUiScript.MakeUi();
                break;
            case EventModTypes.SCENES:
                GameManager.instance.isSceneChanging = true;

                await SceneManager.LoadSceneAsync((int)mod.newScene);
                MapManager.instance.currentRoomType = mod.newScene;
                GameManager.instance.isSceneChanging = false;
                EventManager.enterRoom.Invoke();
                GameManager.instance.Pause(false);
                break;
            case EventModTypes.ENEMYMOD:
                if (mod.canBeFound && !GameManager.instance.IsModInList(mod.mod) && !GameManager.instance.IsModUnlocked(mod.mod))
                {
                    GameManager.instance.modScripts.Add(mod.mod);
                }
                if (mod.addTake)
                {
                    if (mod.perm)
                    {
                        GameManager.instance.AddPermanentMod(mod.mod);
                    }
                    else
                    {
                        GameManager.instance.AddTempMod(mod.mod, mod.howManyFlors);
                    }
                }
                else
                {
                    if (mod.perm)
                    {
                        GameManager.instance.RemoveModEveryWear(mod.mod);
                    }
                    else
                    {
                        GameManager.instance.LockMod(mod.mod);
                    }

                }
                break;
            case EventModTypes.TIME:
                if (mod.timeChangePosNeg)
                {
                    GameManager.instance.curTime += (int)mod.timeChange;
                }
                else
                {
                    GameManager.instance.curTime -= (int)mod.timeChange;
                }
                break;

        }
    }
    public bool CheckAvailability(EventMods eventMods)
    {
        foreach (EventModifier mod in eventMods.eventModifier)
        {
            if (mod.type == EventModTypes.TIME)
            {
                if (!mod.timeChangePosNeg && GameManager.instance.curTime < mod.timeChange)
                {
                    return false;
                }
            }
            if (mod.type == EventModTypes.STATS)
            {
                if (mod.score)
                {
                    if (!mod.posNeg && GameManager.instance.score < mod.value)
                    {
                        return false;
                    }
                }
                continue;
            }
        }
        return true;
    }
}
