using UnityEngine;
using TMPro;
using System.Collections;
using System;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class CanvasManager : MonoBehaviour
{
    public static CanvasManager Instance { get; private set; }

    [SerializeField] private NPCBrain BrainMainTarget;
    
    [SerializeField] private GameObject countDownPanel;
    [SerializeField] private TMP_Text countDownText;

    [SerializeField] private TMP_Text energyText;
    [SerializeField] private int currentEnergy = 10;

    [SerializeField] private GameObject PreparingMenu;
    [SerializeField] private GameObject WinMenu;
    [SerializeField] private GameObject CantStartWithoutMonsters;

    [SerializeField] private SlidePanel CardsPanel;
    [SerializeField] private SlidePanel BTNStart;
    
    public static Action OnStartGame;
    public static Action OnPrepareTurn;
    public static Action OnEndOfTurn;
    public static Action<int> OnEnergyChanged;
    public static Action<int> OnLevelUp;

    //GameManager Variables
    [SerializeField] private List<MonsterController> activeMonsters = new List<MonsterController>();


    [SerializeField] private LevelExpData levelExpData;
    [SerializeField] private int currentExperience = 0;
    [SerializeField] private int currentLevel = 1;
    [SerializeField] private Image expFillBar;
    [SerializeField] private TMP_Text levelText;

    [SerializeField] private TMP_Text crystalCounterText;
    [SerializeField] private TMP_Text monsterCounterText;
    [SerializeField] private TMP_Text soldierCounterText;
    [SerializeField] private TMP_Text turnCounterText;
    [SerializeField] private TMP_Text timeScaleText;

    [SerializeField] private int crystalCounter = 0;
    [SerializeField] private int monsterCounter = 0;
    [SerializeField] private int soldierCounter = 0;
    [SerializeField] private int turnCounter = 1;
    [SerializeField] private int turnEnergyGain = 7;





    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        

        if (countDownPanel != null)
        {
            countDownPanel.SetActive(false);
        }

        if (energyText != null)
        {
            energyText.text = currentEnergy.ToString();
        }

        if (PreparingMenu != null)
        {
            PreparingMenu.SetActive(true);
        }

        if (WinMenu != null)
        {
            WinMenu.SetActive(false);
        }

        if(CantStartWithoutMonsters != null)
        {
            CantStartWithoutMonsters.SetActive(false);
        }

        if(monsterCounterText != null)
        {
            monsterCounterText.text = monsterCounter.ToString();
        }
        if(crystalCounterText != null)
        {
            crystalCounterText.text = crystalCounter.ToString();
        }

        if(turnCounterText != null)
        {
            turnCounterText.text = "Waves: " + turnCounter.ToString();
        }

        if(timeScaleText != null)
        {
            timeScaleText.text = "Speed: " + Time.timeScale.ToString("F2") + "x";
        }

        GameManagerInitialize();
    }

    void Start()
    {
        // Buscar todos los objetos con tag "Enemy" y actualizar soldierCounter
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        soldierCounter = enemies.Length;
        
        if(soldierCounterText != null)
        {
            soldierCounterText.text = soldierCounter.ToString();
        }

        GameObject[] crystals = GameObject.FindGameObjectsWithTag("Crystal");
        crystalCounter = crystals.Length + 1;
        
        if(crystalCounterText != null)
        {
            crystalCounterText.text = crystalCounter.ToString();
        }
    }

    public void OnSoliderDeath()
    {
        soldierCounter--;
        if(soldierCounterText != null)
        {
            soldierCounterText.text = soldierCounter.ToString();
        }
    }

    public void OnCrystalDeath()
    {
        crystalCounter--;
        if(crystalCounterText != null)
        {
            crystalCounterText.text = crystalCounter.ToString();
        }
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void OnButton_StartGame()
    {
        GameObject monster = GameObject.FindWithTag("PlayerMinion");
        if(monster != null)
        {
            CantStartWithoutMonsters.SetActive(false);

            if (CardsPanel != null)
                CardsPanel.DisablePanel();
            if (BTNStart != null)
                BTNStart.DisablePanel();

            StartCoroutine(CountDownRoutine(3));
        }
        else
        {
            CantStartWithoutMonsters.SetActive(true);
        }
        
    }

    public void Update()
    {
        if (Input.GetKeyDown(KeyCode.L))
        {
            AddExperience(25);
        }   
    }

    IEnumerator CountDownRoutine(int seconds)
    {
        int counter = seconds;
        countDownPanel.SetActive(true);
        while (counter > 0)
        {
            countDownText.text = counter.ToString();
            yield return new WaitForSeconds(1f);
            counter--;
        }
        countDownText.text = "Go!";
        OnStartGame?.Invoke();
        yield return new WaitForSeconds(0.5f);
        countDownText.text = "";
        countDownPanel.SetActive(false);
    }



    public void OnTurnEnd()
    {
        // NPC BRAIN Do Reaparations
        AddEnergy(turnEnergyGain);

        OnEndOfTurn?.Invoke();

        if(BrainMainTarget != null)
        {
            BrainMainTarget.HandleEndOfTurn();
            BrainMainTarget.OnEndReparations += HandleOnEndReparations;
        }

        
    }

    private void HandleOnEndReparations()
    {

        BrainMainTarget.OnEndReparations -= HandleOnEndReparations;

        if (CardsPanel != null)
            CardsPanel.EnablePanel();

        if (BTNStart != null)
            BTNStart.EnablePanel();
        
        turnCounter++;
        turnCounterText.text = "Waves: " + turnCounter.ToString();
        

        OnPrepareTurn?.Invoke(); //Solo los soldados Se suscriben a esto... Mover a brains main y sub
    
    }

    public void ObjectPlaced(MonsterData data)
    {
        if(data.MonsterPrefab != null && data.MonsterPrefab.GetComponent<MonsterController>() != null)
        {
            monsterCounter++;
            if(monsterCounterText != null)
            {
                monsterCounterText.text = monsterCounter.ToString();
            }
        }

        SubstractEnergy(data.Cost);
    }

    public static void AddActiveMonster(MonsterController monster)
    {
        if (Instance != null && monster != null)
        {
            Instance.activeMonsters.Add(monster);
            monster.OnDie += Instance.HandleMonsterDeath;
        }
    }

    private void HandleMonsterDeath(MonsterController monster)
    {
        if (activeMonsters.Contains(monster))
        {
            activeMonsters.Remove(monster);
            monster.OnDie -= HandleMonsterDeath;
        }

        monsterCounter--;

        if(monsterCounterText != null)
        {
            monsterCounterText.text = monsterCounter.ToString();
        }

        if(activeMonsters.Count == 0)
        {
            OnTurnEnd();
        }
    }


    private void GameManagerInitialize()
    {

        if(BrainMainTarget == null)
        {
            GameObject obj = GameObject.FindGameObjectWithTag("MainTarget");
            if (obj != null)
            {
                BrainMainTarget = obj.GetComponent<NPCBrain>();
            }
            
        }


        if(levelExpData != null && expFillBar != null)
        {
            UpdateExperienceBar();
        }
    }

    private void HandleMainTargetDeath()
    {
        Debug.Log("Main Target has died. Game Over.");
        if (BrainMainTarget != null)
        {
            BrainMainTarget.OnDie -= HandleMainTargetDeath;
        }
        WinMenu.SetActive(true);
    }

    public int GetCurrentEnergy()
    {
        return currentEnergy;
    }
    
    public int GetCurrentLevel()
    {
        return currentLevel;
    }

    public void SubstractEnergy(int amount)
    {
        currentEnergy -= amount;
        if(currentEnergy < 0)
        {
            currentEnergy = 0;
        }
        energyText.text = currentEnergy.ToString();
        OnEnergyChanged?.Invoke(currentEnergy);
    }

    public void AddEnergy(int amount)
    {
        currentEnergy += amount;
        energyText.text = currentEnergy.ToString();
        OnEnergyChanged?.Invoke(currentEnergy);
    }

    public void AddExperience(int amount)
    {
        currentExperience += amount;
        if(levelExpData != null && levelExpData.ExperienceRequired != null && levelExpData.ExperienceRequired.Length > 0)
        {
            int levelIndex = currentLevel;
            if(levelIndex < levelExpData.ExperienceRequired.Length)
            {
                if(currentExperience >= levelExpData.ExperienceRequired[levelIndex])
                {
                    currentExperience = currentExperience - levelExpData.ExperienceRequired[levelIndex];
                    currentLevel++;
                    OnLevelUp?.Invoke(currentLevel);
                }
            }
        }

        UpdateExperienceBar();
    }
    
    private void UpdateExperienceBar()
    {
        if(expFillBar == null || levelExpData == null || levelExpData.ExperienceRequired == null) return;
        
        int levelIndex = currentLevel;
        
        // Verificar que el índice esté dentro de los límites
        if(levelIndex >= 0 && levelIndex < levelExpData.ExperienceRequired.Length)
        {
            int requiredExp = levelExpData.ExperienceRequired[levelIndex];
            
            // Evitar división por cero
            if(requiredExp > 0)
            {
                float fillValue = Mathf.Clamp01(currentExperience / (float)requiredExp);
                expFillBar.fillAmount = fillValue;
            }
            else
            {
                expFillBar.fillAmount = 0f;
            }
        }
        else
        {
            // Si el nivel está fuera de rango, llenar la barra completamente
            expFillBar.fillAmount = 1f;
        }

        if(levelText != null)
        {
            levelText.text = $"Level {currentLevel}";
        }
    }


    public void RestartGame()
    {
       SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void Faster()
    {
        Time.timeScale = Mathf.Min(3f, Time.timeScale + 0.25f);
        if(timeScaleText != null)
        {
            timeScaleText.text = "Speed: " + Time.timeScale.ToString("F2") + "x";
        }
        
    }

    public void Slower()
    {
        Time.timeScale = Mathf.Max(0.25f, Time.timeScale - 0.25f);
        if(timeScaleText != null)
        {
            timeScaleText.text = "Speed: " + Time.timeScale.ToString("F2") + "x";
        }
        
    }

}
