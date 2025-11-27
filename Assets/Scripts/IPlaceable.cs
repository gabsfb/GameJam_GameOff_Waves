using System;

public interface IPlaceable
{
    event Action OnPlaced;
    
    void EnableActiveState();
    void EnablePlacingState();

    void InitiateValues(MonsterData data);

    void PlaceObject();
    
}