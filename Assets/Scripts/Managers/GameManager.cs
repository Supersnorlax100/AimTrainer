
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum RunType
{
    CLICKING,
    SWITCHING,
    TRACKING,
    CLICK_TRACK,
    TRACK_SWITCH

}
public class GameManager : MonoBehaviour
{
    public static GameManager instance;


    [HideInInspector] public bool isSceneChanging; // On destroy functionality occurs on enemies even on scene change which throws errors

    public float[] playerStats = new float[11];
    [HideInInspector] public float damageIncreaseStat;
    [HideInInspector] public float damageMultStat;
    [HideInInspector] public float comboTimeStat;
    [HideInInspector] public float comboIncreaseStat;
    [HideInInspector] public float comboMultStat;
    [HideInInspector] public float critMultStat;
    [HideInInspector] public float critSizeStat;
    [HideInInspector] public float timeIncreaseStat;
    [HideInInspector] public float timeMultStat;
    [HideInInspector] public float bulletSizeStat;
    


    [HideInInspector] public bool isPaused { get; private set; }
    [HideInInspector] public bool forceLock { get; private set; }
    [HideInInspector] public bool cameraLock { get; private set; }
    
    [HideInInspector] public TargetType stageType;

    public Attachment[] attachmentPool;

    [SerializeField] int secondsGiven;
    [HideInInspector] public int curTime; // in centiseconds
    [HideInInspector] public int timeToStore; // in centiseconds, save time on every room clear


    [SerializeField] float defaultMaxComboTimer = 1;
    public float maxComboTimer;
    public float activeComboTimer;

    public int comboValue;
    [SerializeField] float defaultComboIncrease = 1;
    [HideInInspector] public float comboIncrease;
    [HideInInspector] public float comboMult;
    [HideInInspector] public float comboMultDivisor = 10;
    [HideInInspector] public float comboMultAddition = 0;

    float defaultCritSize = 0.4f; // based of initial crit size may need to change later.
    [HideInInspector] public float critSize;
    [SerializeField] float defaultCritMult = 1.5f; 
    [HideInInspector] public float critMult;

    [SerializeField] float baseDamage = 1;
    [HideInInspector] public float damage;
    
    [HideInInspector] public float roomScore;
    public int score;

    public List<MonoBehaviour> modScripts;
    public List<MonoBehaviour> modScriptsUnlocked;
    public List<MonoBehaviour> modScriptsToLock;
    public List<int> tempModsFloorCount;

    public float accuracy; //Calculated by player

    public RunType runType;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }

        EventManager.onPlayerDeath += PlayerDie;

        EventManager.onTargetDeath += RefreshCombo;
        EventManager.onTargetDeath += AddScore;

        EventManager.onEnemyDeath += AddScore;
        EventManager.onEnemyDeath += RefreshCombo;

        EventManager.onSubEnemyDeath += RefreshCombo;

        EventManager.exitRoom += FinalizeScore;
        EventManager.exitRoom += ClearTempMods;
        EventManager.exitRoom += AdvanceLevelCheck;

        EventManager.enterRoom += StopCombo;
        EventManager.enterRoom += EnterRoom;

        EventManager.levelClear += LevelClear;
        
        curTime = secondsGiven * 100;

        playerStats[0] = damageIncreaseStat;
        playerStats[1] = damageMultStat;
        playerStats[2] = comboIncreaseStat;
        playerStats[3] = comboTimeStat;
        playerStats[4] = comboMultStat;
        playerStats[5] = critMultStat;
        playerStats[6] = critSizeStat;
        playerStats[7] = timeIncreaseStat;
        playerStats[8] = timeMultStat;
        playerStats[9] = bulletSizeStat;
    }

    void OnDisable()
    {
        EventManager.onPlayerDeath -= PlayerDie;

        EventManager.onTargetDeath -= RefreshCombo;
        EventManager.onTargetDeath -= AddScore;

        EventManager.onEnemyDeath -= AddScore;
        EventManager.onEnemyDeath -= RefreshCombo;

        EventManager.onSubEnemyDeath -= RefreshCombo;

        EventManager.exitRoom -= FinalizeScore;
        EventManager.exitRoom -= ClearTempMods;
        EventManager.exitRoom -= AdvanceLevelCheck;

        EventManager.enterRoom -= StopCombo;
        EventManager.enterRoom -= EnterRoom;

        EventManager.levelClear -= LevelClear;
    }


    void Update()
    {
        #if UNITY_EDITOR
        if (Input.GetKeyDown(KeyCode.RightShift))
        {
            EventManager.levelClear?.Invoke();
        }
        if (Input.GetKeyDown(KeyCode.Minus))
        {
            Debug.Log("restart");
            _ = Restart();
        }
        #endif
    }

    void Start()
    {
        Pause(true);
        foreach (GameObject obj in GameObject.FindGameObjectsWithTag("AutoHide"))
        {
            obj.SetActive(false);
        }

        UpdateStats();
    }

    public async Task Restart()
    {
        Loading(true);

        UiManager.instance.CloseAllMenus();
        UiManager.instance.CloseSpecialMenus();
        
        Debug.Log("post menu close");
        Debug.Log("onto map manager");

        await MapManager.instance.Restart();

        Debug.Log("post map man");
        

        for (int i = 0; i < playerStats.Length; i++)
        {
            playerStats[i] = 0;
        }
        StopCombo();
        Debug.Log("post combo");
        ResetMods();
        Debug.Log("post resetMods");
        ClearTempMods();
        Debug.Log("post stuff");
        score = 0;
        roomScore = 0;
        comboValue = 0;
        curTime = secondsGiven * 100;
        UpdateStats();
        Debug.Log("post stats");


        Loading(false);
        Debug.Log("loading false");
    }

    public void AdvanceLevelCheck()
    {
        if (MapManager.instance.currentRoomType == RoomType.BOSS)
        {
            EventManager.levelClear?.Invoke();
        }
    }

    public void LevelClear()
    {
        curTime = secondsGiven * 100;
    }

    public void EnterRoom()
    {
        // Debug.Log("enter room");
        roomScore = 0;

        // EventManager.updateUI?.Invoke();
        
        DetermineTargetType();
        if (stageType == TargetType.TRACKING)
        {
            maxComboTimer = maxComboTimer / 10;
            comboMultDivisor = comboMultDivisor * 10;
        }

        #region ModStuff
        
        switch (MapManager.instance.currentRoomType)
        {
            case RoomType.COMBAT:
                break;
            case RoomType.MINIBOSS:
                AddTempMod(null,1); // when adding a temp mod if it is random have the mod be null and the number of floors be 1.
                break;
            case RoomType.BOSS:
                AddPermanentMod(null);
                AddTempMod(null,1); 
                break;
            case RoomType.EVENT:
                break;
            case RoomType.SHOP:
                break;
            case RoomType.HOME:
                break;
            default:
                Debug.LogError("Room type out of range GameManger EnterRoom");
                break;
        }
        #endregion
    }

    public void RemoveModEveryWear(MonoBehaviour mod)
    {
        if (IsModInList(mod))
        {
            if (IsModUnlocked(mod))
            {
                modScriptsUnlocked.Remove(mod);
                int index = modScriptsToLock.IndexOf(mod);
                tempModsFloorCount.RemoveAt(index);
                modScriptsToLock.Remove(mod);
            }
            modScripts.Remove(mod);
            return;
        }
        if (IsModUnlocked(mod))
        {
            modScriptsUnlocked.Remove(mod);
        }
    }
    public void LockMod(MonoBehaviour mod)
    {
        if (IsModInList(mod))
        {
            if (IsModUnlocked(mod))
            {
                modScriptsUnlocked.Remove(mod);
                int index = modScriptsToLock.IndexOf(mod);
                tempModsFloorCount.RemoveAt(index);
                modScriptsToLock.Remove(mod);
            }
        }
        else
        {
            if (IsModUnlocked(mod))
            {
                modScripts.Add(mod);
                modScriptsUnlocked.Remove(mod);
            }
        }
    }
    public void AddPermanentMod(MonoBehaviour mod)
    {
        if (modScripts.Count == 0)
        {
            Debug.Log("obtained all mods");
            return;
        }
        if (mod == null)
        {
            int randomNum = UnityEngine.Random.Range(0, modScripts.Count);
            if(IsModUnlocked(modScripts[randomNum]))
            {
                modScriptsToLock.Remove(modScripts[randomNum]);
                modScripts.RemoveAt(randomNum);
                return;
            }
            modScriptsUnlocked.Add(modScripts[randomNum]);
            modScripts.Remove(modScripts[randomNum]);
            return;
        }
        if (IsModUnlocked(mod))
        {
            if (IsModInList(mod))
            {
                modScripts.Remove(mod);
                modScriptsToLock.Remove(mod); 
            }
            return;
        }
        modScriptsUnlocked.Add(mod);
        modScripts.Remove(mod);
        return;
    }
    public void AddTempMod(MonoBehaviour mod, int numberOfFloors)
    {
        if (numberOfFloors < 1)
        {
            numberOfFloors = 1; //number Of Floors has to be at least 1
        }
        if (!mod)
        {
            if (modScripts.Count == 0)
            {
                Debug.Log("obtained all mods");
                return;
            }
            int randomNum = Random.Range(0, modScripts.Count);
            if (!IsModUnlocked(modScripts[randomNum]))
            {
                modScriptsUnlocked.Add(modScripts[randomNum]);
                modScriptsToLock.Add(modScripts[randomNum]);
                tempModsFloorCount.Add(numberOfFloors);
                return;
            }
            return; // For Now I have it so that if the mod is unlocked we just do nothing tell me if you ever want this changed
        }
        if (!IsModUnlocked(mod))
        {
            modScriptsUnlocked.Add(mod);
            modScriptsToLock.Add(mod);
            tempModsFloorCount.Add(numberOfFloors);
        }
    }
    public bool IsModInList(MonoBehaviour script)
    {
        foreach (MonoBehaviour _script in modScripts)
        {
            if (script == _script)
            {
                return true;
            }
        }
        return false;
    }
    public bool IsModUnlocked(MonoBehaviour script)
    {
        foreach (MonoBehaviour _script in modScriptsUnlocked)
        {
            if (_script == script)
            {
                return true;
            }
        }
        return false;    
    }

    void DetermineTargetType()
    {
        switch(runType)
        {
            case RunType.CLICKING:
                stageType = TargetType.CLICKING;
                break;
            case RunType.SWITCHING:
                stageType = TargetType.SWITCHING;
                break;
            case RunType.TRACKING:
                stageType = TargetType.TRACKING;
                break;
            case RunType.CLICK_TRACK:
                int randomnum = Random.Range(0, 2);
                if (randomnum == 0)
                {
                    stageType = TargetType.CLICKING;
                }
                else
                {
                    stageType = TargetType.TRACKING;
                }
                break;
            case RunType.TRACK_SWITCH:
                int randomnum2 = Random.Range(0, 2);
                if (randomnum2 == 0)
                {
                    stageType = TargetType.TRACKING;
                }
                else
                {
                    stageType = TargetType.SWITCHING;
                }
                break;
            default:
                Debug.LogError("run type out of range");
                break;
        }
    }

    // ClearTempMods + restore base mods
    void ResetMods()
    {
        ClearTempMods();
        Debug.Log("half through reset mods");
        // foreach (MonoBehaviour script in modScriptsUnlocked) // meaning all mods that were permanent
        // {
            // if (! script) continue;
            // modScripts.Add(script);
            // modScriptsUnlocked.Remove(script); 
        // }
        for (int i = 0; i < modScriptsUnlocked.Count; i++)
        {
            if (! modScriptsUnlocked[i]) continue;
            modScripts.Add(modScriptsUnlocked[i]);
            modScriptsUnlocked.Remove(modScriptsUnlocked[i]); 
        }
        Debug.Log("end foreach");
    }

    public void ClearTempMods()
    {
        for(int i = 0; i < modScriptsToLock.Count; i++) 
        {
            tempModsFloorCount[i]--;
            if (tempModsFloorCount[i] <= 0)
            {
                modScriptsUnlocked.Remove(modScriptsToLock[i]);
                modScriptsToLock.Remove(modScriptsToLock[i]);
                tempModsFloorCount.RemoveAt(i);
                i--;
            }
        }
    }
   
    // When a loading screen is needed, just pauses player and whatnot
    public void Loading(bool _isLoading)
    {
        ForceLock(_isLoading);
        isPaused = _isLoading;
        UiManager.instance.LoadingScreen(_isLoading);
    }

    #region Combo Stuff
    public void RefreshCombo()
    {
        // Debug.Log("combo value" + comboValue);
        // Debug.Log("max timer: " + maxComboTimer);
        comboValue += (int)comboIncrease;
        // Debug.Log("active Combo Timer: " + Mathf.Clamp(maxComboTimer / Mathf.Clamp(comboValue * 0.05f, 1, 10), 0.4f, maxComboTimer));
        activeComboTimer = Mathf.Clamp(maxComboTimer / Mathf.Clamp(comboValue * 0.05f, 1, 10), 0.4f, maxComboTimer);
    }

    public void ComboTimer()
    {
        if (isPaused) CancelInvoke("ComboTimer");
        activeComboTimer -= .01f;
        if (activeComboTimer <= 0)   comboValue = 0;
        if (UiManager.instance)  UiManager.instance.UpdateComboUI();
    }

    public void StopCombo()
    {
        comboValue = 0;
        activeComboTimer = 0;
        UiManager.instance.UpdateComboUI();
        CancelInvoke("ComboTimer");
    }
    #endregion

    #region Score
    public void AddScore()
    {
        if (! PlayerControler.instance.target)
        {
            // Debug.Log("no target");
            return;
        }
        comboMult = (1 + comboValue/comboMultDivisor + comboMultAddition) * (1 + comboMultStat);
        if (stageType == TargetType.TRACKING)
        {
            roomScore += PlayerControler.instance.target.GetComponent<EnemyScript>().scoreValue / 10 * comboMult;
        }
        else
        {
            roomScore += PlayerControler.instance.target.GetComponent<EnemyScript>().scoreValue * comboMult;
        }
        UiManager.instance.UpdateScoreAndAccuracyText();
    }

    public void FinalizeScore()
    {
        score += Mathf.CeilToInt(roomScore * accuracy);
        UiManager.instance.UpdateScoreAndAccuracyText();
    }
    #endregion
    public void PlayerDie()
    {
        Destroy(PlayerControler.instance.gameObject);
        CursorLock(false);
        Time.timeScale = 0;
        forceLock = true;
    }

    public void Pause(bool isPausing)
    {
        // Debug.Log("attempt pause");
        // Reqs to unpause
        if (! isPausing && ! IsActiveUI() && ! MapManager.instance.canLeaveRoom)
        {
            // Debug.Log("unpause");
            isPaused = false;
            CursorLock(true);
            Time.timeScale = 1;
            InvokeRepeating("ComboTimer", 0.01f, 0.01f);
            return;
        }
        // else if (!isPausing)
        // {
        //      Debug.Log("issue, active ui need false: " + IsActiveUI() + "can leave need false: " + MapManager.instance.canLeaveRoom);
        //     //return;
        // }
        // Debug.Log("pause, was trying: " + isPausing);
        isPaused = true;
        CancelInvoke("ComboTimer");
        if (IsActiveUI()) {CursorLock(false);}
        else {CursorLock(true);}
        Time.timeScale = 0;
    }

    // Checks if in a UI scene or if UI is active
    public bool IsActiveUI()
    {
        if (MapManager.instance.map.activeSelf || MapManager.instance.IsUIRoom() || 
        ( UiManager.instance && (UiManager.instance.roomCompletionMenu.activeSelf || UiManager.instance.activeMenu)))
        {return true;}
        else return false;
    }

    // Mainly created for when force lock is used and whatnot
    public void CursorLock(bool isLocking)
    {
        if (isLocking)
        {
            Cursor.lockState = CursorLockMode.Locked;
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
        }
    }

    public void ForceLock(bool isLocking)
    {
        forceLock = isLocking;
    }

    public void CameraLock(bool isLocking)
    {
        cameraLock = isLocking;
    }

    // For button
    public void GameStart()
    {
        MapManager.instance.canLeaveRoom = true;
        MapManager.instance.OpenMap();
    }

    public void UpdateStats()
    {
        damageIncreaseStat = playerStats[0];
        damageMultStat = playerStats[1];
        comboTimeStat = playerStats[2];
        comboIncreaseStat = playerStats[3];
        comboMultStat = playerStats[4];
        critMultStat = playerStats[5];
        critSizeStat = playerStats[6];
        timeIncreaseStat = playerStats[7];
        timeMultStat = playerStats[8];
        bulletSizeStat = playerStats[9];

        maxComboTimer = defaultMaxComboTimer + comboTimeStat;
        comboIncrease = defaultComboIncrease + comboIncreaseStat;
        critMult = defaultCritMult + critMultStat;
        critSize = defaultCritSize + critSizeStat;
        damage = (baseDamage + damageIncreaseStat) * (1 + damageMultStat);
    }


    public Attachment CreateAttachment(Rarity rarity , AttachmentType type)
    {
        Attachment _attachment = null;
        if (type == AttachmentType.NONE)
        {
            _attachment = Instantiate(GameManager.instance.attachmentPool[Random.Range(0, GameManager.instance.attachmentPool.Length)]);
        }
        else
        {
            _attachment = Instantiate(GameManager.instance.attachmentPool[(int)type]);
        }

        if (rarity == Rarity.NONE)
        {
            int _rarity = Random.Range(0, 101);
            /*
            5% Legendary
            10% Epic
            15% Rare
            30% Uncommon
            40% Common
            */
            Debug.Log("rarity num: " + _rarity);
            Debug.Log("rarity after sub: " + (_rarity + MapManager.instance.currnetLvl));
            if (_rarity <= 45 - MapManager.instance.floorsCleared) { Debug.Log("rarity"); _attachment.rarity = Rarity.COMMON; }
            else if (_rarity <= 75 - MapManager.instance.floorsCleared) { Debug.Log("rarity"); _attachment.rarity = Rarity.UNCOMMON; }
            else if (_rarity <= 90 - MapManager.instance.floorsCleared) { Debug.Log("rarity"); _attachment.rarity = Rarity.RARE; }
            else if (_rarity <= 100 - MapManager.instance.floorsCleared) { Debug.Log("rarity"); _attachment.rarity = Rarity.EPIC; }
            else if (_rarity <= 105 - MapManager.instance.floorsCleared) { Debug.Log("rarity"); _attachment.rarity = Rarity.LEGENDARY; }
            else { Debug.LogError("rarity calculation failure"); }
        }
        else
        {
            _attachment.rarity = rarity;
        }

        RollStats(_attachment);
        return _attachment;
    }


    public void RollStats(Attachment attachment)
    {
        // Debug.Log("Roll stats");
        // Debug.Log("mod count: " + modifiers.Count);
        foreach (Modifier modifier in attachment.modifiers)
        {
            Vector2 rollLimits = GetRollLimits(modifier.type, attachment);
            if (InventoryManager.instance.IsModTypePercentage(modifier.type))
            {
                modifier.value = Mathf.Ceil(Random.Range(rollLimits.x, rollLimits.y));
                return;
            }
            modifier.value = Mathf.Round(Random.Range(rollLimits.x, rollLimits.y) * 100) / 100;
        }
    }


    Vector2 GetRollLimits(ModifierType modifierType, Attachment attachment)
    {
        switch (modifierType)
        {
            case ModifierType.ComboTime:
                // Debug.Log("roll comboTime");
                switch (attachment.rarity)
                {
                    case Rarity.COMMON:
                        // Debug.Log("common");
                        return new Vector2(0, 1);
                    case Rarity.UNCOMMON:
                        // Debug.Log("uncommon");
                        return new Vector2(0, 1.75f);
                    case Rarity.RARE:
                        // Debug.Log("rare");
                        return new Vector2(1, 2.5f);
                    case Rarity.EPIC:
                        // Debug.Log("epic");
                        return new Vector2(2, 4);
                    case Rarity.LEGENDARY:
                        // Debug.Log("Legendary");
                        return new Vector2(3, 6);
                    default:
                        return Vector2.zero;
                }
            case ModifierType.DamageIncrease:
                // Debug.Log("roll damageInc");
                switch (attachment.rarity)
                {
                    case Rarity.COMMON:
                        // Debug.Log("common");
                        return new Vector2(0, 5);
                    case Rarity.UNCOMMON:
                        // Debug.Log("uncommon");
                        return new Vector2(2, 7);
                    case Rarity.RARE:
                        // Debug.Log("rare");
                        return new Vector2(4, 9);
                    case Rarity.EPIC:
                        // Debug.Log("epic");
                        return new Vector2(7, 14);
                    case Rarity.LEGENDARY:
                        // Debug.Log("Legendary");
                        return new Vector2(12, 20);
                    default:
                        return Vector2.zero;
                }
            case ModifierType.DamageMult:
                // Debug.Log("roll DamageMult");
                // Returns value in percentage
                switch (attachment.rarity)
                {
                    case Rarity.COMMON:
                        // Debug.Log("common");
                        return new Vector2(0, 30);
                    case Rarity.UNCOMMON:
                        // Debug.Log("uncommon");
                        return new Vector2(0, 60);
                    case Rarity.RARE:
                        // Debug.Log("rare");
                        return new Vector2(0, 100);
                    case Rarity.EPIC:
                        // Debug.Log("epic");
                        return new Vector2(50, 130);
                    case Rarity.LEGENDARY:
                        // Debug.Log("Legendary");
                        return new Vector2(100, 250);
                    default:
                        return Vector2.zero;
                }
            case ModifierType.BulletSize:
                // Debug.Log("roll BulletSize")
                // Returns value in percentage
                switch (attachment.rarity)
                {
                    case Rarity.COMMON:
                        // Debug.Log("common");
                        return new Vector2(0, 100);
                    case Rarity.UNCOMMON:
                        // Debug.Log("uncommon");
                        return new Vector2(0, 200);
                    case Rarity.RARE:
                        // Debug.Log("rare");
                        return new Vector2(100, 300);
                    case Rarity.EPIC:
                        // Debug.Log("epic");
                        return new Vector2(200, 350);
                    case Rarity.LEGENDARY:
                        // Debug.Log("Legendary");
                        return new Vector2(300, 500);
                    default:
                        return Vector2.zero;
                }
            case ModifierType.CritMult:
                // Debug.Log("roll CritMult")
                // Returns value in percentage
                switch (attachment.rarity)
                {
                    // Returns value in percentage
                    case Rarity.COMMON:
                        // Debug.Log("common");
                        return new Vector2(0, 30);
                    case Rarity.UNCOMMON:
                        // Debug.Log("uncommon");
                        return new Vector2(0, 60);
                    case Rarity.RARE:
                        // Debug.Log("rare");
                        return new Vector2(0, 100);
                    case Rarity.EPIC:
                        // Debug.Log("epic");
                        return new Vector2(50, 130);
                    case Rarity.LEGENDARY:
                        // Debug.Log("Legendary");
                        return new Vector2(100, 250);
                    default:
                        return Vector2.zero;
                }
            case ModifierType.CritSize:
                // Debug.Log("roll CritSize")
                // Returns value in percentage
                switch (attachment.rarity)
                {
                    case Rarity.COMMON:
                        // Debug.Log("common");
                        return new Vector2(0, 30);
                    case Rarity.UNCOMMON:
                        // Debug.Log("uncommon");
                        return new Vector2(0, 60);
                    case Rarity.RARE:
                        // Debug.Log("rare");
                        return new Vector2(0, 100);
                    case Rarity.EPIC:
                        // Debug.Log("epic");
                        return new Vector2(50, 130);
                    case Rarity.LEGENDARY:
                        // Debug.Log("Legendary");
                        return new Vector2(100, 250);
                    default:
                        return Vector2.zero;
                }
            case ModifierType.TimeIncrease:
                // Debug.Log("roll TimeIncrease")
                switch (attachment.rarity)
                {
                    case Rarity.COMMON:
                        // Debug.Log("common");
                        return new Vector2(0, 2);
                    case Rarity.UNCOMMON:
                        // Debug.Log("uncommon");
                        return new Vector2(1, 3.5f);
                    case Rarity.RARE:
                        // Debug.Log("rare");
                        return new Vector2(2, 4);
                    case Rarity.EPIC:
                        // Debug.Log("epic");
                        return new Vector2(3, 4.5f);
                    case Rarity.LEGENDARY:
                        // Debug.Log("Legendary");
                        return new Vector2(5, 7);
                    default:
                        return Vector2.zero;
                }
            case ModifierType.TimeMult:
                // Debug.Log("roll TimeMult")
                // Returns value in percentage
                switch (attachment.rarity)
                {
                    case Rarity.COMMON:
                        // Debug.Log("common");
                        return new Vector2(0, 3);
                    case Rarity.UNCOMMON:
                        // Debug.Log("uncommon");
                        return new Vector2(0, 5);
                    case Rarity.RARE:
                        // Debug.Log("rare");
                        return new Vector2(0, 8);
                    case Rarity.EPIC:
                        // Debug.Log("epic");
                        return new Vector2(3, 10);
                    case Rarity.LEGENDARY:
                        // Debug.Log("Legendary");
                        return new Vector2(10, 25);
                    default:
                        return Vector2.zero;
                }
            case ModifierType.ComboIncrease:
                // Debug.Log("roll ComboIncrease")
                switch (attachment.rarity)
                {
                    case Rarity.COMMON:
                        // Debug.Log("common");
                        return new Vector2(0, 2);
                    case Rarity.UNCOMMON:
                        // Debug.Log("uncommon");
                        return new Vector2(0, 4);
                    case Rarity.RARE:
                        // Debug.Log("rare");
                        return new Vector2(2, 6);
                    case Rarity.EPIC:
                        // Debug.Log("epic");
                        return new Vector2(4, 9);
                    case Rarity.LEGENDARY:
                        // Debug.Log("Legendary");
                        return new Vector2(5, 12);
                    default:
                        return Vector2.zero;
                }
            case ModifierType.ComboMult:
                // Debug.Log("roll ComboMult")
                // Returns value in percentage
                switch (attachment.rarity)
                {
                    case Rarity.COMMON:
                        // Debug.Log("common");
                        return new Vector2(0, 5);
                    case Rarity.UNCOMMON:
                        // Debug.Log("uncommon");
                        return new Vector2(0, 10);
                    case Rarity.RARE:
                        // Debug.Log("rare");
                        return new Vector2(5, 15);
                    case Rarity.EPIC:
                        // Debug.Log("epic");
                        return new Vector2(10, 20);
                    case Rarity.LEGENDARY:
                        // Debug.Log("Legendary");
                        return new Vector2(20, 30);
                    default:
                        return Vector2.zero;
                }
            default:
                return Vector2.zero;
        }
    }
}
