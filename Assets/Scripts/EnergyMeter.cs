using UnityEngine;
using UnityEngine.UI;

public class EnergyMeter : MonoBehaviour
{
    public Text amount;
    public Image[] fills;
    public Color full = new(.45f,1,.69f);
    public Color charging = new(.45f,1,.69f,.52f);
    EnergyBank bank;
    int shown = -1;
    float last = -1;

    public void Bind(EnergyBank energy, int cap)
    {
        bank = energy;
        var parent = fills[0].transform.parent.parent;
        int authored = fills.Length;
        for (int i = cap; i < authored; i++) fills[i].transform.parent.gameObject.SetActive(false);
        System.Array.Resize(ref fills,cap);
        for (int i = authored; i < cap; i++)
            fills[i] = Instantiate(fills[0].transform.parent,parent).GetChild(0).GetComponent<Image>();
        Update();
    }

    void Update()
    {
        if (bank == null) return;
        float value = bank.Unlimited ? fills.Length : bank.Balance;
        int whole = Mathf.FloorToInt(value);
        if (value != last)
        {
            for (int i = 0; i < fills.Length; i++)
            {
                var fill = fills[i];
                float fraction = Mathf.Clamp01(value-i);
                if (fill.rectTransform.anchorMax.x != fraction)
                    fill.rectTransform.anchorMax = new Vector2(fraction,1);
                fill.color = i < whole ? full : charging;
            }
            last = value;
        }
        int label = bank.Unlimited ? -2 : whole;
        if (shown == label) return;
        shown = label;
        amount.text = bank.Unlimited ? "Unlimited" : $"{whole}/{fills.Length}";
    }
}
