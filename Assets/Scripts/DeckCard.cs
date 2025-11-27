using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DeckCard : MonoBehaviour
{
    [SerializeField] private MonsterData monsterData;
    [SerializeField] private bool isSelected;
    [SerializeField] private Image cardImage;
    [SerializeField] private TMP_Text costText;
    [SerializeField] private TMP_Text dmgText;
    [SerializeField] private TMP_Text hpText;

    private IPlaceable currentPlaceableObject;

    [SerializeField] private GameObject cancelButton;
    [SerializeField] private GameObject blockedOverlay;
    [SerializeField] private TMP_Text unblockLevelText;

    [SerializeField] private bool isUnblocked;//debug purposes
    
    void Awake()
    {
        if (monsterData != null)
        {
            Debug.Log("DeckCard initialized with monster: " + monsterData.name);
        }
        else
        {
            Debug.LogWarning("DeckCard has no MonsterData assigned.");
        }

        if (monsterData != null)
        {
            if(cardImage != null) cardImage.sprite = monsterData.Icon;
            if(costText != null) costText.text = monsterData.Cost.ToString();
            if(dmgText != null) dmgText.text = monsterData.AttackDamage.ToString();
            if(hpText != null) hpText.text = monsterData.HealthPoints.ToString();
        }

        if(cancelButton != null)
        {
            cancelButton.SetActive(false);
        }
        
    }

    void Start()
    {
        //Handle Active Card or Not and suscribe to CanvasManager events
        if(CanvasManager.Instance != null)
        {
            int currentEnergy = CanvasManager.Instance.GetCurrentEnergy();
            SetCardActiveState(currentEnergy); 

            int currentLevel = CanvasManager.Instance.GetCurrentLevel();
            SetBlockedCardState(currentLevel);
        }
    }

    void OnEnable()
    {
        CanvasManager.OnEnergyChanged += SetCardActiveState;
        CanvasManager.OnLevelUp += SetBlockedCardState;
    }

    void OnDisable()
    {
        CanvasManager.OnEnergyChanged -= SetCardActiveState;
        CanvasManager.OnLevelUp -= SetBlockedCardState;
    }

    public void OnButtonClick()
    {
        if(isSelected)
        {
            if(currentPlaceableObject != null)
            {
                currentPlaceableObject.OnPlaced -= HandleObjectPlaced;
                Destroy(((MonoBehaviour)currentPlaceableObject).gameObject);
                currentPlaceableObject = null;
            }
            DeselectCard();
        }
        else
        {
            SelectCard();
        }
    }
    private void SelectCard()
    {
        isSelected = true;
        if(cancelButton != null)
        {
            cancelButton.SetActive(true);
        }

        GameObject obj = Instantiate(monsterData.MonsterPrefab); //CAMBIAR POR CardData.ObjPrefab?
        currentPlaceableObject = obj.GetComponent<IPlaceable>();
        
        if (currentPlaceableObject != null)
        {
            currentPlaceableObject.EnablePlacingState();
            currentPlaceableObject.OnPlaced += HandleObjectPlaced;
        }
        

    }
    private void DeselectCard()
    {
        isSelected = false;

        if(cancelButton != null)
        {
            cancelButton.SetActive(false);
        }
        
    }
    private void HandleObjectPlaced()
    {
        if(currentPlaceableObject != null)
        {
            currentPlaceableObject.OnPlaced -= HandleObjectPlaced;
            currentPlaceableObject.InitiateValues(monsterData);
            CanvasManager.Instance.ObjectPlaced(monsterData);
            
            Transform objectTransform = ((MonoBehaviour)currentPlaceableObject).transform;
            PopupManager.Instance.TriggerPopup($"-{monsterData.Cost} Energy", objectTransform, new Vector3(0, 2, 0));
            
            currentPlaceableObject = null;
    
        }
        DeselectCard();
    }
    


    private void SetCardActiveState(int currentEnergy)
    {
        if(monsterData != null && costText != null)
        {
            if(currentEnergy >= monsterData.Cost)
            {
                //Activate Card
                costText.color = Color.white;
                GetComponent<Button>().interactable = true;
            }
            else
            {
                //Deactivate Card
                costText.color = Color.red;
                GetComponent<Button>().interactable = false;
            }
        }
    }

    private void SetBlockedCardState(int currentLevel)
    {
        if(monsterData != null && monsterData.Level <= currentLevel)
        {
            if(blockedOverlay != null)
            {
                blockedOverlay.SetActive(false);
            }
            GetComponent<Button>().interactable = true;

            isUnblocked = true; //DEBUG PURPOSES
        }
        else
        {
            if(blockedOverlay != null)
            {
                blockedOverlay.SetActive(true);
            }
            if(unblockLevelText != null)
            {
                unblockLevelText.text = $"Unlocks at Level {monsterData.Level}";
            }
            GetComponent<Button>().interactable = false;

            isUnblocked = false; //DEBUG PURPOSES
            
        }
    }

}
