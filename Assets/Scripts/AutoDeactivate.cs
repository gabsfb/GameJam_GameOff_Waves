using UnityEngine;
using System.Collections;

public class AutoDeactivate : MonoBehaviour
{
    [SerializeField] private float lifeTime = 3f;
    [SerializeField] private bool destroy = false;
    
    void OnEnable()
    {
        StartCoroutine(DeactivateAfterTime());
    }
    
    private IEnumerator DeactivateAfterTime()
    {
        yield return new WaitForSeconds(lifeTime);
        
        if(destroy)
            Destroy(gameObject);
        else
            gameObject.SetActive(false);
    }
}
