using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class CanvasManager : MonoBehaviour
{
    [Header("Screens")]
    public GameObject builder, battle, tray, victory, debugPanel;
    public Button monstersTab, specialsTab, ready, start, back, menu;
    public Button unlock, infinite, reset;
    public Text timer, progress, result, instructions;
    public SiegeMap minimap;
    public EnergyMeter meter;
    [Header("Bugsterpedia")]
    public ScrollRect library;
    public DeckCard[] entries;
    public Text heading, stats, description;
    public Image portrait, drag;
    [Header("Slots")]
    public GridLayoutGroup grid;
    public DeckCard[] monsters, specials;
    public Vector2 largeCell = new(146,164);
    public float twoRowScale = .64f;

    GameManager game;
    MonsterData selected, dragged;
    bool editing = true, specialTab;
    float nextStats;

    public void Initialize(GameManager match)
    {
        game = match;
        meter.Bind(game.Energy,game.Rules.energyCap);
        minimap.Bind(game);
        monstersTab.onClick.AddListener(()=>Tab(false));
        specialsTab.onClick.AddListener(()=>Tab(true));
        ready.onClick.AddListener(()=>Edit(false));
        back.onClick.AddListener(()=>Edit(true));
        start.onClick.AddListener(game.Begin);
        menu.onClick.AddListener(()=>SceneManager.LoadScene(0));
        unlock.onClick.AddListener(()=>{game.Deck.DebugUnlock(game.Running); Refresh();});
        infinite.onClick.AddListener(()=>{game.Energy.Unlimited = !game.Energy.Unlimited; Refresh();});
        reset.onClick.AddListener(()=>{
            game.Placement.Cancel();
            game.Deck.ResetOverrides();
            game.Energy.Unlimited = false;
            Refresh();
        });
        debugPanel.SetActive(false);
        EndCardDrag();
        Refresh();
    }

    void Edit(bool value)
    {
        editing = value;
        Refresh();
    }
    void Tab(bool special)
    {
        specialTab = special;
        selected = null;
        RefreshLibrary();
        BindHand();
        library.verticalNormalizedPosition = 1;
    }

    void RefreshLibrary()
    {
        monstersTab.interactable = specialTab;
        specialsTab.interactable = !specialTab;
        var pool = specialTab ? game.Rules.specials : game.Rules.roster;
        int n = 0;
        if (pool != null)
        foreach (var card in pool)
        {
            if (!card || !card.MonsterPrefab || card.Special != specialTab) continue;
            if (n == entries.Length)
            {
                System.Array.Resize(ref entries,n+1);
                entries[n] = Instantiate(entries[0],library.content);
            }
            var entry = entries[n++];
            entry.gameObject.SetActive(true);
            entry.Bind(this,card,true,specialTab,-1,!game.Deck.Unlocked(card));
        }
        for (int i=n;i<entries.Length;i++) entries[i].gameObject.SetActive(false);
        var layout = library.content.GetComponent<GridLayoutGroup>();
        int rows = Mathf.CeilToInt((float)n/layout.constraintCount);
        library.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,rows*(layout.cellSize.y+layout.spacing.y));
        Inspect(n == 0 ? null : selected ? selected : entries[0].Data);
    }

    public void Inspect(MonsterData card)
    {
        selected = card;
        foreach (var entry in entries) entry.Highlight(card && entry.Data == card);
        portrait.enabled = card;
        portrait.sprite = card ? card.Icon : null;
        heading.text = card ? card.Name : "No cards";
        stats.text = description.text = "";
        if (!card) return;
        var item = card.MonsterPrefab.GetComponent<Item>();
        stats.text = item ?
            $"Cost  {card.Cost}      Heal  {item.HealAmount} every 0.3s\nRadius  {item.Radius:0.#}      Duration  {item.Duration:0.#}s" :
            $"Cost   {card.Cost}       HP   {card.HealthPoints}       Damage   {card.AttackDamage}\nSpeed   {card.MoveSpeed}       Attack every   {card.AttackSpeed}s\nRange   {card.AttackRange}       Detection   {card.detectionRadius}";
        description.text = (game.Deck.Unlocked(card) ? "" : SiegeCampaign.Requirement(card)) + card.description;
    }

    public bool BeginCardDrag(MonsterData card,Vector2 position)
    {
        if (!editing || !game.Deck.Unlocked(card)) return false;
        Inspect(card);
        dragged = card;
        drag.sprite = card.Icon;
        drag.gameObject.SetActive(true);
        MoveCard(position);
        return true;
    }
    public void MoveCard(Vector2 point) => drag.transform.position = point;
    public void EndCardDrag()
    {
        dragged = null;
        drag.gameObject.SetActive(false);
    }
    public void Drop(bool special,int index)
    {
        if (editing && dragged && game.Deck.Set(special,index,dragged)) BindHand();
    }
    public void UseSlot(bool special,int index,MonsterData card)
    {
        if (game.Running && card) game.Placement.Select(card);
        else if (editing && card && game.Deck.Set(special,index,null)) BindHand();
    }

    void BindHand()
    {
        int count = 0;
        for (int i=0;i<monsters.Length;i++)
        {
            var slot = monsters[i];
            var card = i < game.Deck.Capacity ? game.Deck.At(false,i) : null;
            bool visible = i < game.Deck.Capacity && (editing || card);
            slot.gameObject.SetActive(visible);
            if (!visible) continue;
            slot.Bind(this,card,false,false,i,false);
            count++;
        }
        float scale = count > 5 ? twoRowScale : 1;
        grid.cellSize = largeCell * scale;
        foreach (var slot in monsters)
            if (slot.gameObject.activeSelf) slot.frame.rectTransform.localScale = Vector3.one * scale;
        for (int i=0;i<specials.Length;i++)
            specials[i].Bind(this,game.Deck.At(true,i),false,true,i,i==1 && !game.Deck.SecondSpecial);
        ready.interactable = game.Deck.Ready;
        instructions.text = specialTab && !game.Deck.SecondSpecial ?
            $"Second slot opens after level {game.Rules.secondSpecialAfterLevel}" : "Drag to equip   /   Click a slot to remove";
    }

    public void Refresh()
    {
        if (game.Running || game.Won) editing = false;
        builder.SetActive(editing);
        battle.SetActive(!editing && !game.Won);
        tray.SetActive(!game.Won);
        victory.SetActive(game.Won);
        start.gameObject.SetActive(!game.Running);
        back.gameObject.SetActive(!game.Running);
        if (game.Won)
        {
            debugPanel.SetActive(false);
            result.text = $"Level {game.Board.levelId} cleared in {Clock()}";
            return;
        }
        unlock.interactable = !game.Deck.UnlockAll;
        infinite.GetComponentInChildren<Text>().text = game.Energy.Unlimited ? "Infinite energy   ON" : "Infinite energy   OFF";
        if (editing) RefreshLibrary();
        BindHand();
        nextStats = 0;
    }

    string Clock() => $"{(int)game.Elapsed/60:00}:{(int)game.Elapsed%60:00}";
    void Update()
    {
        if (!game || game.Won) return;
        if (Input.GetKeyDown(KeyCode.KeypadMultiply) || Input.GetKeyDown(KeyCode.Asterisk) || Input.inputString.Contains("*"))
            debugPanel.SetActive(!debugPanel.activeSelf);
        if (editing) return;
        if (Time.unscaledTime >= nextStats)
        {
            nextStats = Time.unscaledTime+.2f;
            timer.text = Clock();
            int guards = 0;
            foreach (var t in game.Towers) guards += t.Guards.Count;
            progress.text = $"LEVEL   {game.Board.levelId}\n\nTowers down\n{game.Down} / {game.Towers.Length-1}\n\nMonsters   {game.Monsters.Count}\nGuards   {guards}\n+{game.Energy.Rate(game.Down):0.##} /s";
            if (game.Down > 0) progress.text += $"\nRebuild   {Mathf.CeilToInt(game.RebuildAt-game.Elapsed)}s";
        }
        CheckHand(monsters);
        CheckHand(specials);
    }
    void CheckHand(DeckCard[] hand)
    {
        foreach (var slot in hand)
        {
            if (!slot.gameObject.activeSelf || !slot.Data) continue;
            bool canPay = game.Energy.CanPay(slot.Data.Cost);
            slot.button.interactable = game.Running && canPay;
            slot.group.alpha = canPay ? 1 : .45f;
            slot.Highlight(slot.Data == game.Placement.Selected);
        }
    }
}
