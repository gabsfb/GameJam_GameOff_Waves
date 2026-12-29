using UnityEngine;
using System.Collections.Generic;

public class PopupManager : MonoBehaviour
{
    public static PopupManager Instance { get; private set; }
    [SerializeField] GameObject popupPrefab;
    [SerializeField] int poolSize = 10;
    readonly Queue<Popup> pool = new();

    void Awake()
    {
        Instance = this;
        for (int i = 0; i < poolSize; i++) pool.Enqueue(Create());
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    Popup Create()
    {
        var popup = Instantiate(popupPrefab,transform).GetComponent<Popup>();
        popup.SetPopupManager(this);
        popup.gameObject.SetActive(false);
        return popup;
    }

    public void TriggerPopup(string message, Transform target, Vector3 offset = default)
    {
        var popup = pool.Count > 0 ? pool.Dequeue() : Create();
        popup.gameObject.SetActive(true);
        popup.SetMessage(message);
        popup.ShowPopup(target.position+offset);
    }

    public void ReturnPopupToPool(Popup popup)
    {
        popup.gameObject.SetActive(false);
        pool.Enqueue(popup);
    }
}
