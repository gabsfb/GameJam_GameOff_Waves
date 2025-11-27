using UnityEngine;

[CreateAssetMenu(fileName = "LevelExpData", menuName = "Scriptable Objects/LevelExpData")]
public class LevelExpData : ScriptableObject
{
    [SerializeField] private int[] experienceRequired;
    
    public int[] ExperienceRequired => experienceRequired;
}
