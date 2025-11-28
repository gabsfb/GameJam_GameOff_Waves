using UnityEngine;
using System.Collections.Generic;
using System;
using System.Collections;

public class NPCBrain : MonoBehaviour
{
    public static NPCBrain Instance { get; private set;}
    private Health health;
    public Action OnDie;
    public Action OnEndReparations;


    [SerializeField] private List<NPCSubBrain> MiniBases;
    [SerializeField] private List<NPCSoldier> Soldiers;

    [SerializeField] private GameObject NPCSoldierPrefab;

    [SerializeField] private CameraController cameraController;

    private List<Vector3> soldierPositions;
    
    [SerializeField] private Transform spawnSoldierPosition;

    private Vector3 cameraPosition;

    [SerializeField] private SpawnPlatform spawnPlatform;

    

    void Awake()
    {
        if(Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Inicializar listas solo si son null (para evitar sobrescribir asignaciones del inspector)
        if(MiniBases == null)
            Debug.LogWarning("NPCBrain: MiniBases list not initialized");

        if(Soldiers == null)
            Debug.LogWarning("NPCBrain: Soldiers list not initialized");

        health = GetComponent<Health>();

        soldierPositions = new List<Vector3>();
        foreach(var soldier in Soldiers)
        {
            if(soldier != null)
            {
                soldierPositions.Add(soldier.transform.position);
            }
        }
    }

    void Start()
    {
        if(health != null)
        {
            health.OnDeath += HandleOnDeath;
        }


        
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void HandleEndOfTurn()
    {
        //HANDLE ALL SOLDIERS - OnPrepareTurn INVOKE
    
        StartCoroutine(EndReparationsCoroutine());
    }

    IEnumerator EndReparationsCoroutine()
    {
        cameraPosition = cameraController.transform.position;

        cameraController.HandlePositionByExternal(transform.position);
        
        yield return new WaitForSeconds(1f);
        
        // Esperar a que SpawnMissingSoldiers termine de ejecutarse
        yield return StartCoroutine(SpawnMissingSoldiers());
        yield return new WaitForSeconds(0.3f);
        spawnPlatform.DisablePlatform();
        
        // Distribuir soldiers a los SubBrains
        yield return StartCoroutine(DistributeSoldiersToSubBrains());

        yield return new WaitForSeconds(0.5f);


        cameraController.HandlePositionByExternal(cameraPosition);

        OnEndReparations?.Invoke();
    }

    private IEnumerator SpawnMissingSoldiers()
    {
        for(int i = 0; i < Soldiers.Count; i++)
        {
            var soldier = Soldiers[i];

            if(soldier == null)
            {
                spawnPlatform.EnablePlatform();
                //Debug.Log("NPCBrain: Spawning missing soldier at index " + i);
                GameObject newSoldierObj = Instantiate(NPCSoldierPrefab, spawnSoldierPosition.position, Quaternion.identity);

                Soldiers[i] = newSoldierObj.GetComponent<NPCSoldier>();

                Soldiers[i].SetPosition(soldierPositions[i]);

                // Opcional: Esperar un frame entre cada spawn para mejor rendimiento
                yield return new WaitForSeconds(0.3f);
            }
        }
    }

    private IEnumerator DistributeSoldiersToSubBrains()
    {
        //Debug.Log("NPCBrain: Starting DistributeSoldiersToSubBrains");
        
        // Lista local para almacenar la cantidad de soldiers que necesita cada MiniBases
        List<int> missingSoldiersCount = new List<int>();
        
        // Obtener la cantidad de soldiers que necesita cada MiniBases
        foreach(var miniBase in MiniBases)
        {
            if(miniBase != null)
            {
                int missingCount = miniBase.GetMissingSoldiersCount();
                missingSoldiersCount.Add(missingCount);
                //Debug.Log($"NPCBrain: {miniBase.name} needs {missingCount} soldiers");
            }
            else
            {
                missingSoldiersCount.Add(0);
            }
        }
        
        int soldierIndex = 0;
        
        // Distribuir soldiers a cada MiniBases
        for(int miniBaseIndex = 0; miniBaseIndex < MiniBases.Count; miniBaseIndex++)
        {
            var miniBase = MiniBases[miniBaseIndex];
            int neededSoldiers = missingSoldiersCount[miniBaseIndex];
            
            if(miniBase != null && neededSoldiers > 0)
            {
                //Debug.Log($"NPCBrain: Assigning {neededSoldiers} soldiers to {miniBase.name}");
                
                for(int j = 0; j < neededSoldiers; j++)
                {
                    // Buscar el próximo soldier disponible en la lista
                    while(soldierIndex < Soldiers.Count && Soldiers[soldierIndex] == null)
                    {
                        soldierIndex++;
                    }
                    
                    if(soldierIndex < Soldiers.Count)
                    {
                        NPCSoldier soldierToReassign = Soldiers[soldierIndex];
                        //Debug.Log($"NPCBrain: Reassigning soldier {soldierToReassign.name} to {miniBase.name}");
                        
                        // Remover soldier de NPCBrain (poner como null)
                        Soldiers[soldierIndex] = null;
                        
                        // Reassignar soldier al MiniBases
                        miniBase.ReassignSoldier(soldierToReassign, soldierPositions[soldierIndex]);
                        
                        soldierIndex++;
                        
                        // Esperar un frame entre cada reasignación
                        yield return new WaitForSeconds(0.2f);
                    }
                    else
                    {
                        Debug.LogWarning("NPCBrain: No more soldiers available to reassign");
                        break;
                    }
                }
            }
        }
        
        
    }

    private void HandleOnDeath()
    {
        OnDie?.Invoke();
    }
}
