using UnityEngine;
using System.Collections;

public class SlidePanel : MonoBehaviour
{
    [Header("Panel Positions")]
    [SerializeField] private Vector2 enablePos;
    [SerializeField] private Vector2 disablePos;
    
    [Header("Animation Settings")]
    [SerializeField] private float animTime = 0.3f;
    
    private RectTransform rectTransform;
    private Coroutine currentAnimation;
    
    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        
        if(rectTransform == null)
        {
            Debug.LogError("SlidePanel: No RectTransform found on this GameObject!");
        }
    }
    
    public void EnablePanel()
    {
        if(rectTransform != null)
        {
            AnimateToPosition(enablePos);
        }
    }
    
    public void DisablePanel()
    {
        if(rectTransform != null)
        {
            AnimateToPosition(disablePos);
        }
    }
    
    private void AnimateToPosition(Vector2 targetPosition)
    {
        // Detener animación anterior si existe
        if(currentAnimation != null)
        {
            StopCoroutine(currentAnimation);
        }
        
        currentAnimation = StartCoroutine(AnimatePositionCoroutine(targetPosition));
    }
    
    private IEnumerator AnimatePositionCoroutine(Vector2 targetPosition)
    {
        Vector2 startPosition = rectTransform.anchoredPosition;
        float elapsedTime = 0f;
        
        while(elapsedTime < animTime)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / animTime;
            
            // Usar Lerp suavizado (ease out)
            t = Mathf.SmoothStep(0f, 1f, t);
            
            rectTransform.anchoredPosition = Vector2.Lerp(startPosition, targetPosition, t);
            
            yield return null;
        }
        
        // Asegurar posición final exacta
        rectTransform.anchoredPosition = targetPosition;
        currentAnimation = null;
    }
}
