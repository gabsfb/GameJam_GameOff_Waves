using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class DeckCard : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
{
    public Button button;
    public Image art, frame;
    public Text title, cost;
    public GameObject badge, padlock;
    public CanvasGroup group;
    public Color focusColor = new(.41f,1,.76f);
    public Color normalColor = new(.18f,.27f,.35f);
    public MonsterData Data { get; private set; }
    CanvasManager owner;
    bool source, special;
    int index;
    bool dragging;

    public void Bind(CanvasManager hud, MonsterData card, bool library, bool ability, int slot, bool locked)
    {
        owner = hud;
        Data = card;
        source = library;
        special = ability;
        index = slot;
        art.enabled = card;
        art.sprite = card ? card.Icon : null;
        title.text = locked && !card ? "Locked" : card ? card.Name : "+";
        badge.SetActive(card);
        cost.text = card ? card.Cost.ToString() : "";
        padlock.SetActive(locked);
        group.alpha = locked ? .52f : 1;
        button.interactable = library || !locked;
        button.onClick.RemoveListener(Click);
        button.onClick.AddListener(Click);
        Highlight(false);
    }

    public void Highlight(bool selected) => frame.color = selected ? focusColor : normalColor;
    void Click()
    {
        if (source) owner.Inspect(Data);
        else owner.UseSlot(special,index,Data);
    }

    public void OnBeginDrag(PointerEventData e)
    {
        dragging = source && owner.BeginCardDrag(Data,e.position);
        if (!dragging && source) GetComponentInParent<ScrollRect>()?.OnBeginDrag(e);
    }
    public void OnDrag(PointerEventData e)
    {
        if (dragging) owner.MoveCard(e.position);
        else if (source) GetComponentInParent<ScrollRect>()?.OnDrag(e);
    }
    public void OnEndDrag(PointerEventData e)
    {
        if (dragging) owner.EndCardDrag();
        else if (source) GetComponentInParent<ScrollRect>()?.OnEndDrag(e);
        dragging = false;
    }
    public void OnDrop(PointerEventData e)
    {
        if (!source) owner.Drop(special,index);
    }
}
