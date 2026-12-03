using UnityEngine;

public class PlayerControler : MonoBehaviour
{
    public static PlayerControler instance;

    // Shooting
    public GameObject target;
    Ray gunRay;
    RaycastHit targetHit;
    LayerMask targetHitMask;
    LayerMask targetCritMask;

    float shotTimer = 0.1f;
    float curShotTimer;

    public float mouseSens;

    public float critMultiplier = 1.5f;

    int shotsHit;
    int shotsMissed;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }

        EventManager.exitRoom += ExitRoom;
        EventManager.enterRoom += EnterRoom;

        targetHitMask = LayerMask.GetMask("TargetHit");
        targetCritMask = LayerMask.GetMask("TargetCrit");

        curShotTimer = shotTimer;
    }

    void OnDisable()
    {
        EventManager.exitRoom -= ExitRoom;
        EventManager.enterRoom -= EnterRoom;
    }

    void Start()
    {
        mouseSens = SettingsManager.instance.mouseSens;
    }

    private void Update()
    {
        if (GameManager.instance.isPaused || GameManager.instance.forceLock)
        {
            return;
        }
        else if (! GameManager.instance.isPaused)
        {
            curShotTimer -= Time.deltaTime;
        }

        if (GameManager.instance.stageType == TargetType.CLICKING)
        {
            if (Input.GetKeyDown(KeyCode.Mouse0))
            {
                Shoot();
            }
        }
        else
        {
            if (Input.GetKey(KeyCode.Mouse0))
            {
                if (curShotTimer <= 0)
                {
                    Shoot();
                    curShotTimer = shotTimer;
                }
            }
        }
    }

    void Shoot()
    {
        if (GameManager.instance.cameraLock || GameManager.instance.forceLock) return;

        gunRay = Camera.main.ScreenPointToRay(Input.mousePosition);
        Debug.DrawRay(gunRay.origin, gunRay.direction * 100f, Color.red, 1f);
        if (Physics.Raycast(gunRay, out targetHit, 9999999, targetCritMask))
        {
            target = targetHit.collider.transform.gameObject;
            if (target.GetComponent<EnemyScript>() == null)
            {
                target = target?.transform?.parent?.gameObject;
            }
            shotsHit++;
            target.GetComponent<EnemyScript>()?.GetHit(DamageCalc(true));
            if (target.GetComponent<EnemyScript>().canGetHit) 
            {
                AudioManager.instance.PlayCritSound();
                shotsHit++;
            }
            else shotsMissed++;
            // Debug.Log("Crit Hit");
        }
        else if (Physics.Raycast(gunRay, out targetHit, 99999999, targetHitMask))
        {
            target = targetHit.collider.transform.gameObject;
            if(target.GetComponent<EnemyScript>() == null)
            {
                target = target?.transform?.parent?.gameObject;
            }
            target.GetComponent<EnemyScript>()?.GetHit(DamageCalc(false));
            // Debug.Log("Hit");
            if (target.GetComponent<EnemyScript>().canGetHit) 
            {
                if (target.GetComponent<SubEnemyScript>()) AudioManager.instance.PlaySubEnemyHitSound();
                else AudioManager.instance.PlayHitSound();
                
                shotsHit++;
            }
            else shotsMissed++;

        }
        else {shotsMissed++;}
        AccuracyCalc();
    }

    float DamageCalc(bool isCrit)
    {
        float damage = GameManager.instance.damage;
        if (isCrit)
        {
            damage *= GameManager.instance.critMult;
        }
        // Debug.Log("Damage: " + damage);
        return damage;
    }

    public void EnterRoom()
    {
        shotsHit = 0;
        shotsMissed = 0;
        GameManager.instance.accuracy = 0;
        UiManager.instance.UpdateScoreAndAccuracyText();
    }

    public void ExitRoom()
    {
        AccuracyCalc();
    }

    public void AccuracyCalc()
    {
        // Debug.Log(" accCalc: " + ((float)shotsHit/(shotsMissed+shotsHit)) + " calcwithround: " + Mathf.Round((float)shotsHit/(shotsMissed + shotsHit)*100)/100);
        GameManager.instance.accuracy = Mathf.Clamp(Mathf.Round((float)shotsHit/(shotsMissed + shotsHit)*100)/100, 0, 1);
        UiManager.instance.UpdateScoreAndAccuracyText();
    }
}
