using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class ShopUpgradeScript : MonoBehaviour
{
    public Attachment attachment;
    
    [SerializeField] TMP_Text priceText;
    [SerializeField] TMP_Text attachmentName;

    [SerializeField] Image background;
    
    [SerializeField] GameObject statContainer;
    [SerializeField] GameObject statBox;
    [SerializeField] GameObject markout;
    
    void Start()
    {
        foreach (Modifier mod in attachment.modifiers)
        {
            GameObject _statBox = Instantiate(statBox, statContainer.transform);
            if (InventoryManager.instance.IsModTypePercentage(mod.type))
            {
                _statBox.GetComponent<StatBoxScript>().statName.text = "+" + mod.value.ToString() + "% " + mod.type.ToString();
            }
            else _statBox.GetComponent<StatBoxScript>().statName.text = "+" + mod.value.ToString() + " " + mod.type.ToString();
        }
        attachmentName.text = attachment.attachmentName;
        priceText.text = attachment.price.ToString();

        background.color = InventoryManager.instance.rarityColors[(int)attachment.rarity-1];
    }

    public void Purchase()
    {
        // shopmanager aslo checks if it can purchase, the purpose here is so the shopUpgrade can show markout without needing the shop manager to have a reference to it
        if (ShopManager.instance.CanPurchase(attachment, false))
        {
            markout.SetActive(true);
            GetComponentInChildren<Button>().enabled = false;
        }
        // since manager still checks anyway, we run the function
        ShopManager.instance.Purchase(attachment);
    }
}
