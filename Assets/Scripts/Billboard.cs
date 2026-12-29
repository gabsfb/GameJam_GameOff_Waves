using UnityEngine;

public class Billboard : MonoBehaviour
{
    Camera view;
    void LateUpdate()
    {
        if (!view) view = Camera.main;
        if (view) transform.rotation = view.transform.rotation;
    }
}
