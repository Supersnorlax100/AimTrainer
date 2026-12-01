using System;
using System.Collections.Generic;
using UnityEngine;

public class InventoryManager : MonoBehaviour
{
    public static InventoryManager instance;
       
    public GameObject inventoryUi;

    public Attachment[] equipedAttachments;

    public Color[] rarityColors;
    // COMMON,
    // UNCOMMON,
    // RARE,
    // EPIC,
    // LEGENDARY
    

    Dictionary<AttachmentType, Attachment[]> inventory = new Dictionary<AttachmentType, Attachment[]>();

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }    
        else
        {
            Destroy(gameObject);
        }
        for (int i = 0; i < Enum.GetNames(typeof(AttachmentType)).Length; i++)
        {
            inventory.Add((AttachmentType)i, new Attachment[]{null,null});
        }
        equipedAttachments = new Attachment[Enum.GetNames(typeof(AttachmentType)).Length];
    }

    public bool IsModTypePercentage(ModifierType modType)
    {
        if (modType == ModifierType.DamageMult || modType == ModifierType.CritMult || modType == ModifierType.CritSize
        || modType == ModifierType.BulletSize || modType == ModifierType.TimeMult || modType == ModifierType.ComboMult)
        {
            return true;
        }
        return false;
    }


    public void AddAttachment(Attachment attachment)
    {
        int freeSlot = CheckInventorySlots(attachment.type);
        if (freeSlot > -1 && freeSlot < 2)
        {
            inventory[attachment.type][freeSlot] = attachment;
        }
        else Debug.LogError("add attachment no slot (should've been checked before called)");
    }

    public void EquipAttachment(Attachment attachment)
    {
        Attachment curEquiped = equipedAttachments[(int)attachment.type];
        if (GetAttachmentSlot(attachment) == -1) // if being equiped from not an item slot (on purchase)
        {
            Debug.Log("outside inventory");
            if (curEquiped)
            {
                Debug.Log("something is cur equiped");
                AddAttachment(curEquiped); 
                UpdateStats(curEquiped, false);
            }
            Debug.Log("equiping new");
            equipedAttachments[(int)attachment.type] = attachment;
            UpdateStats(attachment, true);
            return;
        }
        Debug.Log("inside inventory");
        Attachment toEquip = attachment;
        equipedAttachments[(int)attachment.type] = toEquip;
        inventory[attachment.type][GetAttachmentSlot(attachment)] = null;
        inventory[attachment.type][CheckInventorySlots(attachment.type)] = curEquiped;
        UpdateStats(attachment, true);
        CycleInventory();
    }

    public void CycleInventory()
    {
        for (int i = 0; i < Enum.GetNames(typeof(AttachmentType)).Length; i++)
        {
            Attachment _att1 = inventory[(AttachmentType)i][0];
            Attachment _att2 = inventory[(AttachmentType)i][1];
            if (! _att1)
            {
                inventory[(AttachmentType)i][0] = _att2;
                inventory[(AttachmentType)i][1] = null;
            }
        }
    }

    public void UnequipAttachment(Attachment attachment)
    {
        if (GetEquipedAttachment(attachment.type) != attachment)
        {
            Debug.LogError("Unequip attachment mismatch");
            return;
        }
        int freeSlot = CheckInventorySlots(attachment.type); 
        if (freeSlot > -1 && freeSlot < 2)
        {
            Debug.Log("free slot: " + freeSlot.ToString());
            equipedAttachments[(int)attachment.type] = null;
            AddAttachment(attachment);
            UpdateStats(attachment, false);
        }
        else
        {
            EquipAttachment(inventory[attachment.type][0]);
        }
    }

    public Attachment GetEquipedAttachment(AttachmentType attachmentType)
    {
        return equipedAttachments[(int)attachmentType];
    }

    public Attachment[] GetAttachmentsOfType(AttachmentType attachmentType)
    {
        return inventory[attachmentType];
    }

    public Attachment GetAttachment(AttachmentType attachmentType, int attSlot)
    {
        return inventory[attachmentType][attSlot];
    }

    // public Attachment GetAttachment(Attachment attachment)
    // {
    //     foreach (Attachment _attachment in inventory[attachment.type])
    //     {
    //         if (_attachment == attachment)
    //         {
    //             return _attachment;
    //         }
    //     }
    //     return null;
    // }

    // will return true if the given attachment is equiped
    public bool IsEquipedAttachment(Attachment attachment)
    {
        foreach (Attachment att in equipedAttachments)
        {
            if (att == attachment) return true;
        }
        return false;
    }

    public bool IsInventoryAttachment(Attachment attachment)
    {
        foreach (Attachment[] att in inventory.Values)
        {
            if (att[0] == attachment || att[1] == attachment) return true;
        }
        return false;
    }

    public bool DoesPlayerHaveAttachment(Attachment attachment)
    {
        if (IsEquipedAttachment(attachment) || IsInventoryAttachment(attachment)) return true;

        return false;
    }

    // TODO: make func that gives list of all

    // Good for swapping attachment locations
    public int GetAttachmentSlot(Attachment attachment)
    {
        for (int i = 0; i < inventory[attachment.type].Length; i++)
        {
            if (inventory[attachment.type][i] == attachment) return i;
        }
        return -1;
    }

    // if return -1 // Null
    // return 2 if equip is empty
    public int CheckInventorySlots(AttachmentType attachmentType)
    {
        if (! inventory[attachmentType][0]) return 0;
        else if (! inventory[attachmentType][1]) return 1;
        else if (! equipedAttachments[(int)attachmentType]) return 2;
        
        return -1;
    }

    public void DebugInventory()
    {
        for (int i = 0; i < inventory.Count; i++)
        {
            if (inventory[(AttachmentType)i][0])    Debug.Log((AttachmentType)i + " 0: " + inventory[(AttachmentType)i][0].id);
            if (inventory[(AttachmentType)i][1])    Debug.Log((AttachmentType)i + " 1: " + inventory[(AttachmentType)i][1].id);
        }
    }

    public void UpdateStats(Attachment attachment, bool isEquiping)
    {
        Debug.Log("Update stats");
        if (isEquiping)
        {
            for (int i = 0; i < attachment.modifiers.Count; i++)
            {
                GameManager.instance.playerStats[(int)attachment.modifiers[i].type] += attachment.modifiers[i].value;
            }
        }
        else
        {
            for (int i = 0; i < attachment.modifiers.Count; i++)
            {
                GameManager.instance.playerStats[(int)attachment.modifiers[i].type] -= attachment.modifiers[i].value;
            }
        }
        GameManager.instance.UpdateStats();
    }

    public void DeleteAttachment(Attachment attachment)
    {
        if (IsInventoryAttachment(attachment))
        {
            int slot = GetAttachmentSlot(attachment);
            inventory[attachment.type][slot] = null;
        }
        else if (IsEquipedAttachment(attachment))
        {
            for (int i = 0; i < equipedAttachments.Length; i++)
            {
                if (equipedAttachments[i] == attachment) equipedAttachments[i] = null;
            }
        }
    }
}
