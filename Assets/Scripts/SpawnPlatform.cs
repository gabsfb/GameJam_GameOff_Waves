using UnityEngine;

public class SpawnPlatform : MonoBehaviour
{
    [SerializeField] private GameObject platformVFX;

    public void EnablePlatform()
    {
        if(platformVFX != null)
        {
            platformVFX.SetActive(true);
        }
    }

    public void DisablePlatform()
    {
        if(platformVFX != null)
        {
            platformVFX.SetActive(false);
        }
    }
}
