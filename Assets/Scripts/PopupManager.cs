using UnityEngine;
using System.Collections.Generic;
using System.Collections;

public class PopupManager : MonoBehaviour
{
    public static PopupManager Instance { get; private set; }
    
    [SerializeField] private GameObject popupPrefab;
    [SerializeField] private int poolSize = 10;
    
    private Queue<Popup> popupPool = new Queue<Popup>();

    private void Awake()
    {
        // Singleton pattern implementation
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        InitializePopupPool();
    }
    
    private void InitializePopupPool()
    {
        for (int i = 0; i < poolSize; i++)
        {
            GameObject popupObj = Instantiate(popupPrefab, transform);
            Popup popup = popupObj.GetComponent<Popup>();
            popup.SetPopupManager(this);
            popupObj.SetActive(false);
            popupPool.Enqueue(popup);
        }
    }
    
    public void TriggerPopup(string message, Transform worldPos, Vector3 offset = default)
    {
        if (popupPool.Count > 0)
        {
            Popup popup = popupPool.Dequeue();
            popup.gameObject.SetActive(true);
            popup.transform.SetParent(null);
            popup.SetMessage(message);
            
            // Calcular la posición final con offset (sin crear objetos en memoria)
            Vector3 finalPosition = worldPos.position + offset;
            popup.ShowPopup(finalPosition);
        }
        else
        {
            // Si no hay popups disponibles, crear uno nuevo dinámicamente
            GameObject popupObj = Instantiate(popupPrefab, transform);
            Popup popup = popupObj.GetComponent<Popup>();
            popup.SetPopupManager(this);
            
            popup.gameObject.SetActive(true);
            popup.transform.SetParent(null);
            popup.SetMessage(message);
            
            // Calcular la posición final con offset
            Vector3 finalPosition = worldPos.position + offset;
            popup.ShowPopup(finalPosition);
        }
    }
    
    public void ReturnPopupToPool(Popup popup)
    {
        popup.transform.SetParent(transform);
        popup.gameObject.SetActive(false);
        popupPool.Enqueue(popup);
    }
}
