using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.GraphicsBuffer;

public class EnemySpawner : MonoBehaviour
{

    [SerializeField] GameObject enemyPrefab;
    float randomHealth;

    Component[] modScripts;

    [SerializeField] int attemptsToSpawn = 1000;
    public Collider[] targetCollisions;
    public Collider[] spawnableCollisions;
    public float enemySpace;

    [SerializeField] GameObject spawnArea;
    [SerializeField] GameObject enemyParent;
    private float XspawnAreaScale;
    private float YspawnAreaScale;

    [SerializeField] int initialEnemyCount;
    int numberOfSpawnedEnemys;
    [SerializeField] int maxEnemyCount;
    public bool areEnemysMoving;
    public float enemySpeed = 1;
    public float enemySpeedVariability = 0;

    private void Awake()
    {
        EventHandeler.onEnemyDeath += SpawnWait; // Make sure spawn runs before exit room check
        EventHandeler.onSubEnemyDeath += ExitroomCheckDelay;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        XspawnAreaScale = spawnArea.transform.localScale.x;
        YspawnAreaScale = spawnArea.transform.localScale.y;
        modScripts = GameManager.instance.modScriptsUnlocked.ToArray();
        GenerateRandomHealthAndCount();
        for (int i = 0; i < initialEnemyCount; i++)  Spawn();
    }

    void OnDisable()
    {
        EventHandeler.onEnemyDeath -= SpawnWait;
        EventHandeler.onSubEnemyDeath -= ExitroomCheckDelay;
    }

    private void GenerateRandomHealthAndCount()
    {
        float _randNum = Random.Range(1, 2);
        maxEnemyCount = Mathf.CeilToInt(maxEnemyCount/(modScripts.Length+1)/_randNum); 
        float maxHealth = Mathf.Pow(1.3f, Mathf.Clamp(MapManager.instance.currentRoom.y/3, 1, 10))*_randNum;
        randomHealth = Random.Range(1,maxHealth);
    }
    
    public Vector3 GenerateSpawnLocation()
    {
        // The + YtargetSpawnAreaScale/10 is because the target spawns a little too low than what it should so I added an offset
        // The sqrt is to out to if a square was rotated 45
        float targetX = spawnArea.transform.position.x + Random.Range(-(XspawnAreaScale / 2) + XspawnAreaScale / 25, XspawnAreaScale / 2 - XspawnAreaScale / 25);
        float targetY = spawnArea.transform.position.y + Random.Range(-(YspawnAreaScale / 2), YspawnAreaScale / 2);
        float targetZ = spawnArea.transform.position.z + enemyPrefab.transform.GetChild(0).gameObject.GetComponent<SphereCollider>().radius - .2f;
        Vector3 targetPos = new Vector3(targetX, targetY, targetZ);

        // Test a collider in given area
        targetCollisions = Physics.OverlapSphere(targetPos, enemyPrefab.GetComponentInChildren<SphereCollider>().radius + enemySpace);
        spawnableCollisions = Physics.OverlapSphere(targetPos, 0.1f);

        #region Debugs
        //Debug.Log("atemted spawn pos: " + targetPos);
        //Debug.Log("length: " + targetCollisions.Length);
        //Debug.Log("target coll: ");
        //foreach (Collider coll in targetCollisions) { Debug.Log("targ coll: " + coll.name); }
        //Debug.Log("spawnable collisions length: " + spawnableCollisions.Length);
        //Debug.Log("spawnable collisions layer: " + spawnableCollisions[0].gameObject.layer);
        //Debug.Log("colliders: ");
        //foreach (Collider coll in spawnableCollisions) { Debug.Log("spawn coll: " + coll.name); }
        #endregion

        if (spawnableCollisions.Length == 1 && spawnableCollisions[0].gameObject.layer == 9 && targetCollisions.Length > 0 && (targetCollisions[0].gameObject.layer != 6 || targetCollisions[1].gameObject.layer != 6))
        {
            return targetPos;
        }
        return Vector3.zero;
    }


    // These 2 functions are for sub enemy death
    public void ExitroomCheck()
    {
        Debug.Log(gameObject.GetComponentsInChildren<Transform>().Length);
        foreach(Transform child in gameObject.GetComponentsInChildren<Transform>())
        {
            Debug.Log(child.name);
        }
        if (numberOfSpawnedEnemys >= maxEnemyCount && gameObject.GetComponentsInChildren<Transform>().Length <= 5)
        {
            // Debug.Log("exit room invoke");
            EventHandeler.exitRoom?.Invoke();
        }
    }
    void ExitroomCheckDelay()
    {
        Debug.Log("delay");
        Invoke("ExitroomCheck", 0.1f);
    }

    public void SpawnWait()
    {
        Invoke("Spawn", 0.1f);
    }

    public void Spawn()
    {
        Transform[] children = gameObject.GetComponentsInChildren<Transform>();
        //Debug.Log("children length: " + children.Length);
        //for (int i = 0; i < children.Length; i++)
        //{
        //    Debug.Log("child: " + children[i].name);
        //}
        // ExitroomCheck();
        if (numberOfSpawnedEnemys >= maxEnemyCount && gameObject.GetComponentsInChildren<Transform>().Length <= 5)
        {
            // Debug.Log("exit room invoke");
            EventHandeler.exitRoom?.Invoke();
        }
        else if (numberOfSpawnedEnemys >= maxEnemyCount)
        {
            // Debug.Log("aohdfl");
            return; // have spawnd all enemys it has but player has not killed all of them yet.
        }
        for (int i = 0; i < attemptsToSpawn; i++)
        {
            Vector3 targetPos = GenerateSpawnLocation();
            if (targetPos != Vector3.zero)
            {
                MakeEnemy(targetPos);
                return;
            }
            if (i == attemptsToSpawn - 1)
            {
                Debug.Log("force");
                GenerateSpawnLocation();
                MakeEnemy(targetPos);
                return;
            }
        }
    }

    void MakeEnemy(Vector3 pos)
    {
        numberOfSpawnedEnemys++;
        GameObject newEnemy =Instantiate(enemyPrefab, pos, Quaternion.identity, enemyParent.transform);
        newEnemy = newEnemy.transform.GetChild(0).gameObject;
        newEnemy.GetComponent<EnemyScript>().maxHealth = randomHealth;
        foreach(MonoBehaviour script in modScripts)
        {
            newEnemy.AddComponent(script.GetType());
        }
        SetSpawnAreas(newEnemy.gameObject);
        GiveEnemyPreFab(newEnemy.gameObject);
        float _critSize = GameManager.instance.critSize;
        newEnemy.gameObject.transform.GetChild(0).gameObject.transform.localScale = new Vector3(_critSize, _critSize, _critSize);
        if (areEnemysMoving)
        {
            Vector3 _targetDirection = new Vector3(Random.Range(0, 10), Random.Range(1, 10), 0);
            float _targetSpeed = enemySpeed + Random.Range(-(enemySpeedVariability), enemySpeedVariability);
            newEnemy.GetComponent<Rigidbody>().AddForce(_targetDirection.normalized * _targetSpeed, ForceMode.Impulse);
        }
    }

    void SetSpawnAreas(GameObject enemy)
    {
        if (enemy.GetComponent<BlinkyModScript>())
        {
            enemy.GetComponent<BlinkyModScript>().spawnArea = spawnArea;
        }
        if (enemy.GetComponent<FlowerModScript>())
        {
            enemy.GetComponent<FlowerModScript>().spawnArea = spawnArea;
        }
    }

    void GiveEnemyPreFab(GameObject enemy)
    {
        if (enemy.GetComponent<SlimeScript>())
        {
            enemy.GetComponent<SlimeScript>().prefab = enemyPrefab;
        }
        if (enemy.GetComponent<SnorlaxMod>())
        {
            enemy.GetComponent<SnorlaxMod>().prefab = enemyPrefab;
        }
        if (enemy.GetComponent<BobsterMod>())
        {
            enemy.GetComponent<BobsterMod>().prefab = enemyPrefab;
        }
        if (enemy.GetComponent<FlowerModScript>())
        {
            enemy.GetComponent<FlowerModScript>().prefab = enemyPrefab;
        }

    }
    public void RespawnAll()
    {
        for (int i = 0; i < initialEnemyCount; i++)  Spawn();
    }
    public void ClearEnemys()
    {
        EnemyScript[] allenemys = GetComponentsInChildren<EnemyScript>();
        foreach (EnemyScript _enemy in allenemys)
        {
            Destroy(_enemy.gameObject.transform.parent.gameObject);
        }
    }
}