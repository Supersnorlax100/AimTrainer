using UnityEngine;
using TMPro;
using Unity.VisualScripting;

public class TimerScript : MonoBehaviour
{
    [SerializeField] TMP_Text timerTextUI;
    [SerializeField] TMP_Text countdownTimerText;
    [SerializeField] GameObject countDownScreen;

    // Combat UI
    [SerializeField] GameObject crosshair; // Want to keep this part of combat UI
    [SerializeField] GameObject TimerValueObj;
    [SerializeField] GameObject ScoreObj;
    [SerializeField] GameObject ComboObj;

    int minutes;
    int seconds;
    int centiseconds;


    int bonusMinutes;
    int bonusSeconds;
    int bonusCentiseconds;

    public int countdownTime;
    public int roomTime; // in centiseconds

    bool hasBonusTimeRemaining;

    void Awake()
    {
        // EventManager.exitRoom += StoreTime;
        EventManager.enterRoom += EnterRoom;
        EventManager.enterRoom += Timer;
        EventManager.exitRoom += StopTimer;
    }

    void OnDisable()
    {
        EventManager.enterRoom -= EnterRoom;
        EventManager.enterRoom -= Timer;
        EventManager.exitRoom -= StopTimer;
    }

    void Start()
    {
        countdownTime = SettingsManager.instance.countdownTime; 
    }

    public void Timer()
    {
        int time = GameManager.instance.curTime;

        // Sets time values
        if (time >= 100)
        {
            seconds = Mathf.FloorToInt(time/100);
            centiseconds = time - (seconds * 100);
        }
        if (seconds >= 60)
        {
             minutes = Mathf.FloorToInt(seconds/60);
        }
        seconds = seconds - (minutes * 60);
       

        RoomType _curRoomType = MapManager.instance.currentRoomType;
        if (_curRoomType == RoomType.COMBAT || _curRoomType == RoomType.MINIBOSS || _curRoomType == RoomType.BOSS)
        {
            GameManager.instance.CameraLock(true);
            countdownTime++; // if 3, becomes 4 so when starting it shows 3 since it subtracts on the start of the function
            InvokeRepeating("CountdownTimer", 0, 1);
        }

        // Sets bonus time values
        if(GameManager.instance.timeIncreaseStat > 0 || GameManager.instance.timeMultStat > 0)
        {
            int bonusTime = Mathf.CeilToInt(GameManager.instance.timeIncreaseStat + (GameManager.instance.curTime * (GameManager.instance.timeMultStat/100)));
            // Debug.Log("bonus time inc" + Mathf.CeilToInt(GameManager.instance.timeIncreaseStat));
            Debug.Log("bonus time cur time mult: " + (GameManager.instance.timeMultStat/100));
            Debug.Log("cur time: " + GameManager.instance.curTime);
            // Debug.Log("bonus time cur time post mult" + (GameManager.instance.curTime * (1 + GameManager.instance.timeMultStat/100)));
            Debug.Log("bonus time: " + bonusTime);
            if (bonusTime > 0) hasBonusTimeRemaining = true;
            else
            {
                hasBonusTimeRemaining = false;
            }
            if (bonusTime >= 100)
            {
                bonusSeconds = Mathf.FloorToInt(bonusTime / 100);
                bonusCentiseconds = bonusTime - (bonusSeconds * 100);
            }
            if (bonusSeconds >= 60)
            {
                bonusMinutes = Mathf.FloorToInt(bonusSeconds / 60);
            }
            bonusSeconds = bonusSeconds - (bonusMinutes * 60);
        }
        UpdateTimer();
    }

    public void StopTimer()
    {
        CancelInvoke("UpdateTimer");
    }

    public void StoreTime()
    {
        // Debug.Log("what store, timescript time: " + ((minutes * 60) + seconds) * 100 + centiseconds);
        // Debug.Log("store, time: " + GameManager.instance.curTime);
        GameManager.instance.curTime = ((minutes * 60) + seconds) * 100 + centiseconds;
        // Debug.Log("after store: " + GameManager.instance.curTime);
    }

    public void EnterRoom()
    {
        roomTime = 0;
    }

    private void UpdateTimer()
    {
        if (hasBonusTimeRemaining)
        {
            if (bonusSeconds <= 0 && bonusMinutes <= 0 && bonusCentiseconds <= 0)
            {
                hasBonusTimeRemaining = false;
            }
            if (bonusCentiseconds <= 0)
            {
                if (bonusSeconds <= 0)
                {
                    bonusMinutes--;
                    bonusSeconds = 59;
                    bonusCentiseconds = 99;
                }
                else
                {
                    bonusSeconds--;
                    bonusCentiseconds = 99;
                }
            }
            else
            {
                bonusCentiseconds--;
            }
            timerTextUI.text = string.Format("{0:00}:{1:00}:{2:00}", bonusMinutes, bonusSeconds, bonusCentiseconds);
            timerTextUI.color = Color.green;
        }
        else
        {
            bonusCentiseconds = 0;
            bonusSeconds = 0;
            bonusMinutes = 0;
            if (seconds <= 0 && minutes <= 0 && centiseconds <= 0)
            {
                CancelInvoke("UpdateTimer");
                EventManager.onPlayerDeath?.Invoke();
                return;
            }
            if (centiseconds <= 0)
            {
                if (seconds <= 0)
                {
                    minutes--;
                    seconds = 59;
                    centiseconds = 99;
                }
                else
                {
                    seconds--;
                    centiseconds = 99;
                }
            }
            else
            {
                centiseconds--;
            }
            GameManager.instance.curTime--;
            timerTextUI.text = string.Format("{0:00}:{1:00}:{2:00}", minutes, seconds, centiseconds);
            timerTextUI.color = Color.orangeRed;
            roomTime++;
        }
        
    }

    public void CountdownTimer() 
    {
        countDownScreen.SetActive(true);
        crosshair.SetActive(true);
        ComboObj.SetActive(false);
        TimerValueObj.SetActive(false);
        ScoreObj.SetActive(false);
        
        countdownTime--;
        if (countdownTime >= 3)
        {
            countdownTimerText.color = Color.red;
        }
        if (countdownTime == 2)
        {
            countdownTimerText.color = Color.yellow;
        }
        if (countdownTime == 1)
        {
            countdownTimerText.color = Color.green;
        }
        countdownTimerText.text = countdownTime.ToString();
        if (countdownTime <= 0)
        {
            GameManager.instance.CameraLock(false);
            countDownScreen.SetActive(false);
            ComboObj.SetActive(true);
            TimerValueObj.SetActive(true);
            ScoreObj.SetActive(true);
            InvokeRepeating("UpdateTimer", 0.01f, 0.01f);
            countdownTime = SettingsManager.instance.countdownTime;
            CancelInvoke("CountdownTimer");
        }
    }

    public void ForceStop()
    {
        countdownTime = SettingsManager.instance.countdownTime;
        countDownScreen.SetActive(false);
        CancelInvoke("CountdownTimer");
        CancelInvoke("UpdateTimer");
    }
}
