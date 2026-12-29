using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SiegeCampaign : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public int id;
        public string title, scenePath;
        [TextArea] public string description;
        public Texture2D thumbnail;
        public bool published;
        public bool requirePrevious = true;
        public int prerequisite;
        public string requiredEvent, rewardEvent;
    }
    public List<Entry> levels = new();
    public int nextId = 1;
    static SiegeCampaign cached;
    public static SiegeCampaign Shared => cached ? cached : cached = Resources.Load<SiegeCampaign>("SiegeCampaign");
    public Entry Find(int id) => levels.Find(x=>x.id==id);
    public static bool Cleared(int id) => id<=0 || PlayerPrefs.GetInt("Siege.Clear."+id)==1;
    public static bool HasEvent(string key) => !string.IsNullOrWhiteSpace(key) && PlayerPrefs.GetInt("Siege.Event."+key.Trim())==1;
    public static void GrantEvent(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return;
        PlayerPrefs.SetInt("Siege.Event."+key.Trim(),1);
        PlayerPrefs.Save();
    }
    public static bool Unlocked(int id,string key) =>
        (id>0 ? Cleared(id) : string.IsNullOrWhiteSpace(key)) || HasEvent(key);

    public static string Requirement(MonsterData card)
    {
        bool secret=!string.IsNullOrWhiteSpace(card.unlockEvent);
        if (card.unlockAfterLevel<=0) return "Secret reward\n";
        return "Clear level "+card.unlockAfterLevel+(secret ? " or find the secret" : "")+".\n";
    }

    public void Complete(int id)
    {
        PlayerPrefs.SetInt("Siege.Clear."+id,1);
        GrantEvent(Find(id)?.rewardEvent);
        PlayerPrefs.Save();
    }

    public bool Available(Entry entry)
    {
        if (!entry.published) return false;
        if (Cleared(entry.id)) return true;
        if (!Cleared(entry.prerequisite) || (!string.IsNullOrWhiteSpace(entry.requiredEvent) && !HasEvent(entry.requiredEvent))) return false;
        if (entry.requirePrevious)
            for(int i=levels.IndexOf(entry)-1;i>=0;i--)
                if(levels[i].published) return Cleared(levels[i].id);
        return true;
    }

    public void PlayNext()
    {
        var entry=levels.Find(e=>Available(e) && !Cleared(e.id)) ?? levels.Find(Available);
        if (entry==null) { Debug.LogError("No unlocked campaign scene in build."); return; }
        int index=SceneUtility.GetBuildIndexByScenePath(entry.scenePath);
        if(index<0)
        {
            Debug.LogError("Publish the campaign scene in the Level Editor: "+entry.scenePath);
            return;
        }
        SceneManager.LoadScene(index);
    }
}
