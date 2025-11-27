using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections;
using System;
using System.Collections.Generic;

public class Item : MonoBehaviour, IPlaceable
{
    [SerializeField] private ItemState currentState = ItemState.Disabled;
    public event Action OnPlaced;

    private Collider itemCollider;

    
    [SerializeField] private float lifeTime = 5f;
    [SerializeField] private int healAmount = 10;
    
    [SerializeField] private List<Health> healthObjectsInRange = new List<Health>();

    private Coroutine activateItemCoroutine;

    [SerializeField] private GameObject placeIndicator;
    [SerializeField] private GameObject activeVFX;

    void Awake()
    {
        itemCollider = GetComponent<Collider>();
        if(itemCollider != null)
        {
            itemCollider.enabled = false;
        }
    }

    void Update()
    {
        // Lógica del ítem basada en su estado
        switch(currentState)
        {
            case ItemState.Disabled:

                break;
            case ItemState.Placing:
                PlacingItem();
                break;
            case ItemState.Active:
                ActivateItem();
                break;
        }
    }

    public void InitiateValues(MonsterData data)
    {
        Debug.Log("Initiate Values N/A to Item");
    }

    void PlacingItem()
    {

        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        
        Plane navMeshPlane = new Plane(Vector3.up, Vector3.zero);
        
        if (navMeshPlane.Raycast(ray, out float distance))
        {
            Vector3 worldPoint = ray.GetPoint(distance);

            if (UnityEngine.AI.NavMesh.SamplePosition(worldPoint, out UnityEngine.AI.NavMeshHit navHit, 5f, UnityEngine.AI.NavMesh.AllAreas))
            {
                transform.position = navHit.position;
            }
        }

        if (Input.GetMouseButtonDown(0) && !EventSystem.current.IsPointerOverGameObject()) 
        {
            PlaceObject();
        }

        
    }

    void ActivateItem()
    {
        
        if(itemCollider != null)
        {
            itemCollider.enabled = true;
        }
        if(activateItemCoroutine == null)
            activateItemCoroutine = StartCoroutine(ActivateItemCoroutine());
    }
    
    private IEnumerator ActivateItemCoroutine()
    {
        float elapsedTime = 0f;
        
        while (elapsedTime < lifeTime)
        {
            // Curar a todos los objetos en rango
            for (int i = healthObjectsInRange.Count - 1; i >= 0; i--)
            {
                if (healthObjectsInRange[i] != null)
                {
                    healthObjectsInRange[i].Heal(healAmount);
                }
                else
                {
                    // Remover referencias nulas
                    healthObjectsInRange.RemoveAt(i);
                }
            }
            
            yield return new WaitForSeconds(0.3f);
            elapsedTime += 0.3f;
        }
        
        Destroy(gameObject);
    }

    public void SetCurrentState(ItemState state)
    {
        currentState = state;
    }
    
    public void EnablePlacingState()
    {
        currentState = ItemState.Placing;

        if(placeIndicator != null)
        {
            placeIndicator.SetActive(true);
        }
        if(activeVFX != null)
        {
            activeVFX.SetActive(false);
        }
    }
    
    public void EnableActiveState()
    {
        currentState = ItemState.Active;
        if(placeIndicator != null)
        {
            placeIndicator.SetActive(false);
        }
        if(activeVFX != null)
        {
            activeVFX.SetActive(true);
        }
        OnPlaced?.Invoke();
    }

    public void PlaceObject()
    {
        EnableActiveState();
    }
    
    private void OnTriggerEnter(Collider other)
    {
 
        if (other.CompareTag("PlayerMinion"))
        {
            Health healthComponent = other.GetComponent<Health>();
            if (healthComponent != null && !healthObjectsInRange.Contains(healthComponent))
            {
                healthObjectsInRange.Add(healthComponent);
            }
        }
    }
    
    private void OnTriggerExit(Collider other)
    {

        if (other.CompareTag("PlayerMinion"))
        {
            Health healthComponent = other.GetComponent<Health>();
            if (healthComponent != null && healthObjectsInRange.Contains(healthComponent))
            {
                healthObjectsInRange.Remove(healthComponent);
            }
        }
    }



}
