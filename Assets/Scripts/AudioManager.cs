using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }
    
    [Header("Audio Sources")]
    [SerializeField] private AudioSource sfx;
    [SerializeField] private AudioSource musica;
    
    [Header("Audio Clips")]
    [SerializeField] private AudioClip firstSound;
    [SerializeField] private AudioClip bugAttackSound;
    [SerializeField] private AudioClip soldierShotSound;
    

    
    void Awake()
    {
        // Implementar patrón Singleton persistente
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }
    
    public void Play(string _soundName)
    {
        if (_soundName == "First" && firstSound != null && sfx != null)
        {
            sfx.PlayOneShot(firstSound);
        }
        if (_soundName == "BugAttack" && bugAttackSound != null && sfx != null)
        {
            sfx.PlayOneShot(bugAttackSound);
        }
        if (_soundName == "SoldierShot" && soldierShotSound != null && sfx != null)
        {
            sfx.PlayOneShot(soldierShotSound);
        }
    }
    
    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
