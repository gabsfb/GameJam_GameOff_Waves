using UnityEngine;
using System.Collections;

public class DoorWay : MonoBehaviour
{
    [SerializeField] private GameObject doorWayObject;
    [SerializeField] private Vector3 closedPosition;
    [SerializeField] private Vector3 openPosition;
    [SerializeField] private float moveSpeed = 2f;
    
    private Coroutine currentMoveCoroutine;
    private bool isDoorEnabled = false;

    public void EnableDoorway()
    {
        if (currentMoveCoroutine != null)
        {
            StopCoroutine(currentMoveCoroutine);
        }
        currentMoveCoroutine = StartCoroutine(MoveDoor(closedPosition));
    }

    public void DisableDoorway()
    {
        if (currentMoveCoroutine != null)
        {
            StopCoroutine(currentMoveCoroutine);
        }
        currentMoveCoroutine = StartCoroutine(MoveDoor(openPosition));
    }

    private IEnumerator MoveDoor(Vector3 targetPosition)
    {
        if (doorWayObject == null)
        {
            yield break;
        }

        Vector3 startPosition = doorWayObject.transform.localPosition;
        float journey = 0f;
        float totalDistance = Vector3.Distance(startPosition, targetPosition);
        
        while (journey <= totalDistance)
        {
            journey += moveSpeed * Time.deltaTime;
            float fractionOfJourney = journey / totalDistance;
            
            doorWayObject.transform.localPosition = Vector3.Lerp(startPosition, targetPosition, fractionOfJourney);
            
            yield return null;
        }
        
        // Ensure we end exactly at the target position
        doorWayObject.transform.localPosition = targetPosition;
        currentMoveCoroutine = null;
    }

}