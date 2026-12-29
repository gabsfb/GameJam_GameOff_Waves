public class NPCBrain : DefenseTower
{
    public override bool IsMain => true;
    [UnityEngine.Min(0)] public int baseSoldiers = 3, baseTanks = 2;
    protected override int Regulars => baseSoldiers;
    protected override int Tanks => baseTanks;
}
