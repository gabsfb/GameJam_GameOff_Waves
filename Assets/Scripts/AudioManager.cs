using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }
    [SerializeField] AudioSource sfx;
    [SerializeField] AudioClip bugAttackSound;

    void Awake()
    {
        if (Instance && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
    }

    public void PlayBugAttack()
    {
        if (sfx && bugAttackSound) sfx.PlayOneShot(bugAttackSound);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
