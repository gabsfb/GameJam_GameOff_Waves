using UnityEngine;
using TMPro;
using System.Collections;

public class Popup : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI popupText;
    [SerializeField] private float displayDuration = 1f;
    [SerializeField] private string message;
    [SerializeField] private float scaleAnimationTime = 0.3f;
    [SerializeField] private float upwardSpeed = 2f;
    
    private PopupManager popupManager;
    private Vector3 originalScale;
    private Vector3 startPosition;

    public void SetMessage(string msg)
    {
        message = msg;
    }
    
    public void SetPopupManager(PopupManager manager)
    {
        popupManager = manager;
    }

    public void ShowPopup(Vector3 worldPosition)
    {
        if(message == null || message == "")
        {
            return;
        }
        
        // Guardar escala original y posición inicial
        if (originalScale == Vector3.zero)
        {
            originalScale = transform.localScale;
        }
        
        transform.position = worldPosition;
        startPosition = worldPosition;
        popupText.text = message;
        popupText.gameObject.SetActive(true);
        
        // Iniciar animaciones
        StartCoroutine(ScaleAnimation());
        StartCoroutine(UpwardMovement());
        StartCoroutine(HidePopupAfterDelay());
    }

    private IEnumerator ScaleAnimation()
    {
        float elapsedTime = 0f;
        Vector3 targetScale = originalScale * 3f;
        
        // Empezar desde escala 0
        transform.localScale = Vector3.zero;
        
        // Primera mitad: de 0 a doble escala
        while (elapsedTime < scaleAnimationTime / 2f)
        {
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / (scaleAnimationTime / 2f);
            transform.localScale = Vector3.Lerp(Vector3.zero, targetScale, progress);
            yield return null;
        }
        
        elapsedTime = 0f;
        
        // Segunda mitad: de doble escala a escala original
        while (elapsedTime < scaleAnimationTime / 2f)
        {
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / (scaleAnimationTime / 2f);
            transform.localScale = Vector3.Lerp(targetScale, originalScale, progress);
            yield return null;
        }
        
        // Asegurar que termine en la escala original
        transform.localScale = originalScale;
    }
    
    private IEnumerator UpwardMovement()
    {
        float elapsedTime = 0f;
        float totalDistance = 0f;
        
        while (elapsedTime < displayDuration)
        {
            elapsedTime += Time.deltaTime;
            
            // Calcular velocidad usando curva exponencial e^(-x)
            // Normalizar el tiempo (0 a 1) y multiplicar por factor para controlar la curva
            float normalizedTime = elapsedTime / displayDuration;
            float exponentialFactor = 3f; // Controla qué tan pronunciada es la curva
            float currentSpeed = upwardSpeed * Mathf.Exp(-exponentialFactor * normalizedTime);
            
            // Calcular el movimiento para este frame
            float deltaMovement = currentSpeed * Time.deltaTime;
            totalDistance += deltaMovement;
            
            transform.position = startPosition + Vector3.up * totalDistance;
            yield return null;
        }
    }

    private IEnumerator HidePopupAfterDelay()
    {
        yield return new WaitForSeconds(displayDuration);
        
        // Detener todas las corrutinas de animación
        StopAllCoroutines();
        
        popupText.gameObject.SetActive(false);
        
        // Resetear escala para el próximo uso
        transform.localScale = originalScale;
        
        // Regresar al pool
        if (popupManager != null)
        {
            popupManager.ReturnPopupToPool(this);
        }
    }
}
