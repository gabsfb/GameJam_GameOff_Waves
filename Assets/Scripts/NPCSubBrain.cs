using UnityEngine;
using System.Collections.Generic;
using TMPro;
public class NPCSubBrain : MonoBehaviour
{
    private Health health;
    [SerializeField] private List<NPCSoldier> soldiers = new List<NPCSoldier>();

    [SerializeField] private DoorWay doorWay;
    private List<Vector3> soldierPositions;
    
    [Header("Damage Boost System")]
    [SerializeField] private float damageBoost = 3f;
    [SerializeField] private float baseDamageBoost = 5f;
    [SerializeField] private int rebuildTurnCount = 5;
    [SerializeField] private int increaseDamageBoostEveryNTurns = 3;
    private int turnCounter = 0;

    private float currentDamageBoost = 0f;

    private bool isAlive = true;
    [SerializeField] private GameObject crystalMesh;
    [SerializeField] private Collider crystalCollider;
    [SerializeField] private GameObject placementBlocker;
    
    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI counterText;
    [SerializeField] private TextMeshProUGUI labelText;



    
    void Awake()
    {
        health = GetComponent<Health>();

        soldierPositions = new List<Vector3>();

        foreach(var soldier in soldiers)
        {
            if(soldier != null)
            {
                soldierPositions.Add(soldier.transform.position);
            }
        }
        currentDamageBoost = baseDamageBoost;    

        if(crystalMesh != null ) crystalMesh.SetActive(true);
        if(crystalCollider != null) crystalCollider.enabled = true;
        if(placementBlocker != null) placementBlocker.SetActive(true);


        if(counterText != null)
            counterText.text = (increaseDamageBoostEveryNTurns - (turnCounter % increaseDamageBoostEveryNTurns)).ToString();
        if(labelText != null)
            labelText.text = "+" + currentDamageBoost + " DMG";

        
    }

    void Start()
    {
        if(health != null)
        {
            health.OnDeath += HandleOnDeath;
        }
        
        CanvasManager.OnPrepareTurn += HandleOnPrepareTurn;
        CanvasManager.OnEndOfTurn += HandleOnEndOfTurn;

        if(doorWay != null) doorWay.EnableDoorway();
    }
    
    void OnDestroy()
    {

        CanvasManager.OnPrepareTurn -= HandleOnPrepareTurn;
        CanvasManager.OnEndOfTurn += HandleOnEndOfTurn;
    }
    
    private void HandleOnEndOfTurn()
    {
        /*
        If is Alive 
            DisableDoorway
            RebakeNavMesh? o ponerle mesh modifier al doorway

        
        */
        if(isAlive && doorWay != null)
            doorWay.DisableDoorway();

    }
    
    private void HandleOnPrepareTurn()
    {
        turnCounter++;
        if(isAlive) 
        {
            // Renable doorway (& rebake?) --------------------------------------------------------------

            if(doorWay != null) doorWay.EnableDoorway();

            //Debug.Log($"NPCSubBrain {gameObject.name}: Turn {turnCounter}");

            if(turnCounter % increaseDamageBoostEveryNTurns == 0)
            {
                IncreaseDamageBoost();
            }
            
            // Update UI texts for alive state
            if(counterText != null)
                counterText.text = (increaseDamageBoostEveryNTurns - (turnCounter % increaseDamageBoostEveryNTurns)).ToString();
            if(labelText != null)
                labelText.text = "+" + currentDamageBoost + " DMG";
        }
        else
        {
            if(turnCounter % rebuildTurnCount == 0)
            {
                RebuildCrystal();
            }
            
            // Update UI texts for dead state
            if(counterText != null)
                counterText.text = (rebuildTurnCount - (turnCounter % rebuildTurnCount)).ToString();
            if(labelText != null)
                labelText.text = "Revive";
        }
        
    }

    
    private void RebuildCrystal()
    {
        if(health != null && !isAlive)
        {
            health.Revive();
            isAlive = true;
            turnCounter = 0;

            if(crystalMesh != null ) crystalMesh.SetActive(isAlive);

            if(crystalCollider != null) crystalCollider.enabled = isAlive;

            if(placementBlocker != null) placementBlocker.SetActive(true);

        }
    }
    
    private void IncreaseDamageBoost()
    {
        currentDamageBoost += damageBoost;
        //Debug.Log($"NPCSubBrain {gameObject.name}: Damage boost increased to {currentDamageBoost}");
        
        // Aplicar el boost a todos los soldados actuales
        ApplyDamageBoostToAllSoldiers();
    }
    
    private void ApplyDamageBoostToAllSoldiers()
    {
        foreach(var soldier in soldiers)
        {
            if(soldier != null)
            {
                soldier.AddDamageBoost(damageBoost);
                //Debug.Log($"NPCSubBrain: Applied {damageBoost} damage boost to {soldier.name}");
            }
        }
    }

    private void HandleOnDeath()
    {
        // Reiniciar el damage boost cuando muere
        ResetDamageBoost();
        isAlive = false;

        if(doorWay != null) doorWay.DisableDoorway();

        if(crystalMesh != null ) crystalMesh.SetActive(isAlive);

        if(crystalCollider != null) crystalCollider.enabled = isAlive;

        if(counterText != null)
            counterText.text = rebuildTurnCount.ToString();
        if(labelText != null)
            labelText.text = "Revive";
        

        if(placementBlocker != null) placementBlocker.SetActive(false);
        //g($"NPCSubBrain placementBlocker: set false");

        
        CanvasManager.Instance.OnCrystalDeath();

    }
    
    private void ResetDamageBoost()
    {
        currentDamageBoost = 0f;
        turnCounter = 0;
        //Debug.Log($"NPCSubBrain {gameObject.name}: Damage boost reset to 0");
        
        // Resetear el damage boost de todos los soldados
        foreach(var soldier in soldiers)
        {
            if(soldier != null)
            {
                soldier.ResetDamageBoost();
            }
        }
    }

    public int GetMissingSoldiersCount()
    {
        int count = 0;
        for(int i = 0; i < soldiers.Count; i++)
        {
            if(soldiers[i] == null)
            {
                count++;
            }
        }
        Debug.Log($"NPCSubBrain {gameObject.name}: Missing soldiers count: {count}");
        return count;
    }
    
    public void ReassignSoldier(NPCSoldier soldier, Vector3 originalPosition)
    {
        if(soldier == null)
        {
            //Debug.LogWarning("NPCSubBrain: Trying to reassign null soldier");
            return;
        }
        
        for(int i = 0; i < soldiers.Count; i++)
        {
            if(soldiers[i] == null)
            {
                soldiers[i] = soldier;
                
                if(i < soldierPositions.Count)
                {
                    soldier.SetPosition(soldierPositions[i]);
                }
                else
                {
                    //Debug.LogWarning($"NPCSubBrain: No position available for soldier at index {i}");
                }
                
                // Aplicar el boost de daño actual al nuevo soldado
                if(currentDamageBoost > 0)
                {
                    soldier.SetDamageBoost(currentDamageBoost);
                    //Debug.Log($"NPCSubBrain: Applied current damage boost ({currentDamageBoost}) to reassigned soldier {soldier.name}");
                }
                
                return;
            }
        }
        
        //Debug.LogWarning("NPCSubBrain: No null spaces available to reassign soldier");
    }


    
}
