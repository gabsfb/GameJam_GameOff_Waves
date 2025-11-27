using UnityEngine;
using UnityEngine.AI;

public class NavMeshMove : MonoBehaviour
{
    [SerializeField] private Camera cam;
    [SerializeField] private NavMeshAgent agent;
    
    private int frameCounter = 0;
    private Vector3 lastDestination;
    private bool hasDestination = false;

    private void Update()
    {
        if (Input.GetMouseButtonDown(0)) 
        {
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hitInfo))
            {
                lastDestination = hitInfo.point;
                hasDestination = true;
                agent.SetDestination(lastDestination);
            }
        }
        
        //AgentReset();

        DrawSteeringTargetLine();
        
    }
    

    

    
    private void AgentReset()
    {
        frameCounter++;

        if (frameCounter >= 15)
        {
            frameCounter = 0;
            
            if (hasDestination && agent != null)
            {
                agent.velocity = Vector3.zero;
                agent.SetDestination(lastDestination);
                Debug.Log("Agent Reset");
            }
        }
    }


    private void DrawSteeringTargetLine()
    {
        if (agent != null && agent.hasPath)
        {

            Vector3 currentPosition = transform.position;
            
            Vector3 steeringTarget = agent.steeringTarget;
            
            Debug.DrawLine(currentPosition, steeringTarget, Color.red, 0.1f);
            
        }
    }
}
