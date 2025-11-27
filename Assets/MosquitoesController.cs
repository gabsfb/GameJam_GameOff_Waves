using UnityEngine;
using System;
using System.Collections.Generic;
using UnityEngine.EventSystems;

public class MosquitoesController : MonoBehaviour, IPlaceable
{
    public event Action OnPlaced;

    [SerializeField] private MonsterMode currentMode;

    [SerializeField] private List<MonsterController> mosquitoes = new List<MonsterController>();
    
    
    public void EnableActiveState()
    {
        // LA LLAMA CanvasManager.OnStartGame += HandleOnStartGame;
        /*
        CanvasManager.AddActiveMonster(this); // REFACTOR?
            
        boxCollider.enabled = true;
        navMeshAgent.enabled = true;
        detector.gameObject.SetActive(true);

        currentMode = MonsterMode.Enable;
        */

        //SE ACTIVAN INDIVIDUALMENTE LOS MOQUITOS
    }
    public void EnablePlacingState()
    {
       
        currentMode = MonsterMode.Placing;
        /*
        boxCollider.enabled = true;
        
        detector.gameObject.SetActive(false);
        */

        //navMeshAgent.enabled = false;

        for (int i = 0; i < mosquitoes.Count; i++)
        {
            mosquitoes[i].EnablePlacingState();
        }
    }

    public void InitiateValues(MonsterData data)
    {
        /*
        moveSpeed = data.MoveSpeed;

        attackDamage = data.AttackDamage;
        attackSpeed = data.AttackSpeed;
        attackRange = data.AttackRange;

        if(health != null)
            health.SetMaxHealth(data.HealthPoints);

        if(navMeshAgent != null)
            navMeshAgent.speed = data.MoveSpeed;
        */

        for (int i = 0; i < mosquitoes.Count; i++)
        {
            mosquitoes[i].InitiateValues(data);
        }
    }

    public void PlaceObject()
    {
        /*
        OnPlaced?.Invoke();
        
        */

        OnPlaced?.Invoke();

        currentMode = MonsterMode.StandBy;

        Debug.Log("MosquitoesController: PlaceObject called, invoking OnPlaced");

        for (int i = 0; i < mosquitoes.Count; i++)
        {
            mosquitoes[i].enabled = true;
            mosquitoes[i].PlaceObject();
        }
    }

    void Awake()
    {
        for (int i = 0; i < mosquitoes.Count; i++)
        {
            if(mosquitoes[i] != null)
            {
        
                mosquitoes[i].enabled = false;
                
            }
        }
    }

    void Update()
    {
        switch(currentMode)
        {
            case MonsterMode.Placing:
                PlacingMode();
                break;
            case MonsterMode.StandBy:
   
                break;
            case MonsterMode.Enable:

                break;
            case MonsterMode.Dead:

                break;
        }
    }
    private void PlacingMode()
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        
        // Crear un plano en el nivel del NavMesh para obtener posición aproximada
        Plane navMeshPlane = new Plane(Vector3.up, Vector3.zero);
        
        if (navMeshPlane.Raycast(ray, out float distance))
        {
            Vector3 worldPoint = ray.GetPoint(distance);
            
            // Usar NavMesh.SamplePosition para encontrar el punto exacto en la mesh navegable
            if (UnityEngine.AI.NavMesh.SamplePosition(worldPoint, out UnityEngine.AI.NavMeshHit navHit, 5f, UnityEngine.AI.NavMesh.AllAreas))
            {
                // Validar que NO haya objetos bloqueantes en la posición del NavMesh
                int blockPlacementLayer = LayerMask.GetMask("BlockPlacement");
                bool hitBlockingObject = Physics.CheckSphere(navHit.position, 0.5f, blockPlacementLayer);
                
                if (!hitBlockingObject)
                {
                    transform.position = navHit.position;
                    transform.position = new Vector3(transform.position.x, transform.position.y + 0.1f, transform.position.z);
                }
            }
        }

        if (Input.GetMouseButtonDown(0) && !EventSystem.current.IsPointerOverGameObject()) 
        {
            PlaceObject();
        }

    }
    
}

