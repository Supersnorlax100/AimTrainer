using System;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;

public class InventoryUIScript : MonoBehaviour
{
    [SerializeField] TMP_Text score;
    [SerializeField] TMP_Text time;

    [SerializeField] ItemBoxScript[] itemBoxes;

    [SerializeField] EquipedAttBoxScript[] equipedAttBoxes;
    ItemBoxScript[,] attachmentSlots = new ItemBoxScript[,]
    {{null, null},
    {null, null},
    {null, null},
    {null, null},
    {null, null},
    {null, null}};

    public GameObject[] attachmentImages;
    public GameObject[] gripImages;
    [SerializeField] TMP_Text attachmentName; // att stats att name
    [SerializeField] TMP_Text[] hoveredAttStats;
    [SerializeField] TMP_Text[] equipedAttStats;
    [SerializeField] GameObject trashTextObj;

    [SerializeField] TMP_Text[] playerStats;

    Attachment hovereredAtt;

    bool madeLists;

    void Update()
    {
        if (hovereredAtt && Input.GetKeyDown("t"))
        {
            InventoryManager.instance.DeleteAttachment(hovereredAtt);
            UpdateUI();
            HoverStats(null);
        }
    }

    void OnEnable()
    {
        if (madeLists) UpdateUI();
    }

    public void MakeLists()
    {
        int j = 0;
        for (int i = 0; i < itemBoxes.Length; i++)
        {
            attachmentSlots[j,0] = itemBoxes[i];
            i++;
            attachmentSlots[j,1] = itemBoxes[i];
            j++;
        }
        madeLists = true;
    }

    public void AutoHide()
    {
        MakeLists();
        UpdateUI();
        // other versions may want to wait a frame before hiding
        gameObject.SetActive(false);
    }

    public void EquipAttachment(Attachment attachment)
    {
        InventoryManager.instance.EquipAttachment(attachment);
        UpdateUI();
    }

    public void UnequipAttachment(Attachment attachment)
    {
        InventoryManager.instance.UnequipAttachment(attachment);
        UpdateUI();
    }

    public void UpdateUI()
    {
        score.text = GameManager.instance.score.ToString();
        // Handel time text
        int minutes = 0;
        int seconds = 0;
        int centiseconds = 0;
        {
            int _time = GameManager.instance.curTime;

            if (_time >= 100)
            {
                seconds = Mathf.FloorToInt(_time/100);
                centiseconds = _time - (seconds * 100);
            }
            if (seconds >= 60)
            {
                minutes = Mathf.FloorToInt(seconds/60);
            }
            seconds -= minutes * 60;
        }
        time.text = string.Format("{0:00}:{1:00}:{2:00}", minutes, seconds, centiseconds);
        
        // EquipedUI
        for (int i = 0; i < Enum.GetNames(typeof(AttachmentType)).Length - 1 ; i++) // because null value at 0 in enum
        {
            equipedAttBoxes[i].attachment = InventoryManager.instance.equipedAttachments[i];
            equipedAttBoxes[i].inventoryScript = this;
            equipedAttBoxes[i].UpdateUI();
        }

        // Attachment Slots
        for (int i = 1; i < attachmentSlots?.GetLength(0) + 1; i++)
        {
            if ((AttachmentType)i == AttachmentType.NONE) continue; // Insurance
            attachmentSlots[i-1, 0].attachment = InventoryManager.instance.GetAttachmentsOfType((AttachmentType)i)[0];
            attachmentSlots[i-1, 1].attachment = InventoryManager.instance.GetAttachmentsOfType((AttachmentType)i)[1];
        }
        foreach (ItemBoxScript itemBox in attachmentSlots)
        {
            itemBox.inventoryScript = this;
            itemBox.UpdateUI();
        }

        UpdatePlayerStatsUI();
    }

    public void HoverStats(Attachment attachment)
    {
        hovereredAtt = attachment;
        // Will 'hide' all text if null
        if (attachment == null)
        {
            trashTextObj.SetActive(false);
            attachmentName.text = "";
            foreach (TMP_Text text in hoveredAttStats)
            {
                text.text = "";
            }    
            foreach (TMP_Text text in equipedAttStats)
            {
                text.text = "";
            }
            return;
        }

        attachmentName.text = attachment.attachmentName;
        trashTextObj.SetActive(true);
        for (int i = 0; i < attachment.modifiers.Count; i++)
        {
            // Debug.Log("i: " + i );
            Modifier curMod = attachment.modifiers[i];
            if (attachment.modifiers[i] == null) 
            {
                hoveredAttStats[i].text = "";   
                return;
            }
            // if returns value as a percentage
            if (InventoryManager.instance.IsModTypePercentage(curMod.type))
            {
                hoveredAttStats[i].text = "+" + curMod.value.ToString() + "% " + curMod.type.ToString();
            }
            else hoveredAttStats[i].text = "+" + curMod.value.ToString() + " " + curMod.type.ToString();
        }
        Attachment equipedAtt = InventoryManager.instance.equipedAttachments[(int)attachment.type-1];
        if (equipedAtt == null)
        {
            return;
        }
        for (int i = 0; i < InventoryManager.instance.equipedAttachments[(int)attachment.type-1].modifiers.Count; i++)
        {
            
            Modifier curMod = equipedAtt.modifiers[i];
            if (equipedAtt == null || curMod == null) 
            {
                equipedAttStats[i].text = "";
                return;
            }
            // equipedAttStats[i].text = "+" + curMod.value.ToString() + " " + curMod.type.ToString();
            // These ifs add the + or - green/red for the att that is being hovered compared to the equiped
            if (attachment.modifiers[i].value == curMod.value)
            {
                // Debug.Log("equal");
                return;
            }
            if (attachment.modifiers[i].value > curMod.value)
            {
                if (InventoryManager.instance.IsModTypePercentage(curMod.type))
                {
                    equipedAttStats[i].text = "+" + Mathf.Round(attachment.modifiers[i].value - curMod.value).ToString() + "%";
                    equipedAttStats[i].color = Color.green; 
                    return;
                }
                equipedAttStats[i].text = "+" + (Mathf.Round((attachment.modifiers[i].value - curMod.value) * 100)/100).ToString();
                equipedAttStats[i].color = Color.green;   
            }
            else 
            {
                if (InventoryManager.instance.IsModTypePercentage(curMod.type))
                {
                    equipedAttStats[i].text = "-" + Mathf.Round(curMod.value - attachment.modifiers[i].value).ToString() + "%";
                    equipedAttStats[i].color = Color.red; 
                    return;
                }
                equipedAttStats[i].text = "-" + (Math.Round((curMod.value - attachment.modifiers[i].value) * 100)/100).ToString();
                equipedAttStats[i].color = Color.red; 
            }
        }
    }

    public void UpdatePlayerStatsUI()
    {
        // Ensure Assignment in order of player stats array
        for (int i = 0; i < playerStats.Length; i++)
        {
            if (InventoryManager.instance.IsModTypePercentage((ModifierType)i))
            {
                playerStats[i].text = GameManager.instance.playerStats[i].ToString() + "%";
            }
            else playerStats[i].text = GameManager.instance.playerStats[i].ToString();
        }
    }
}
