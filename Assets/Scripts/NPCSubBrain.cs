using UnityEngine;
using TMPro;

public class NPCSubBrain : DefenseTower
{
    [Min(0)] public int regularCount = 4, tankCount;
    protected override int Regulars => regularCount;
    protected override int Tanks => tankCount;
    public override bool IsMain => false;
    [SerializeField] DoorWay doorWay;
    [SerializeField] GameObject crystalMesh, placementBlocker;
    [SerializeField] Collider crystalCollider;
    [SerializeField] TMP_Text counterText, labelText;
    int shown = -1;

    protected override void SetOnline(bool online)
    {
        if (doorWay)
        {
            if (online) doorWay.EnableDoorway();
            else doorWay.DisableDoorway();
        }
        if (crystalMesh) crystalMesh.SetActive(online);
        if (placementBlocker) placementBlocker.SetActive(online);
        if (crystalCollider) crystalCollider.enabled = online;
        if (labelText) labelText.text = !online ? "REBUILD" :
            weapon == Weapon.None ? "GUARD" : weapon.ToString();
        if (counterText) counterText.text = "";
        shown = -1;
    }

    protected override void Update()
    {
        base.Update();
        if (!game || Alive || !counterText) return;
        int seconds = Mathf.CeilToInt(game.RebuildAt - game.Elapsed);
        if (shown == seconds) return;
        shown = seconds;
        counterText.text = seconds.ToString();
    }
}
