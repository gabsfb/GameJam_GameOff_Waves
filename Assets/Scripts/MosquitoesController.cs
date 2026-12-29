using UnityEngine;

// The card buys the formation once. Each child fights independently.
public class MosquitoesController : MonoBehaviour
{
    void LateUpdate()
    {
        if (transform.childCount == 0) Destroy(gameObject);
    }
}
