using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class FlowerModScript : MonoBehaviour
{
    public GameObject prefab;
    int petalCount;
    GameObject petalParent;
    Vector3 petalOfset = new Vector3(0,1,0);
    List<GameObject> petals = new List<GameObject>();
    float petalSpinSpeed;
    bool petalsSpin;
    bool allPetalsDead;
    int degreasBetweenPetals;

    [SerializeField] int petalRotateVariationMax;
    int petalRotateVariationCurrent;

    public GameObject spawnArea;

    private void Awake()
    {
        EventManager.onSubEnemyDeath += CheckPetals;
    }

    void OnDisable()
    {
        EventManager.onSubEnemyDeath -= CheckPetals;        
    }

    private void Start()
    {
        petalParent = new GameObject("PetalParent");
        petalParent.transform.parent = transform.parent;
        petalParent.transform.localPosition = Vector3.zero;
        Rigidbody pPRB = petalParent.transform.gameObject.AddComponent<Rigidbody>();
        pPRB.useGravity = false;
        pPRB.excludeLayers = ~0;
        // petalCount =(int) Mathf.Pow(1.5f, MapManager.instance.currentRoom.y) * 3;
        petalCount = Mathf.CeilToInt(3 + (MapManager.instance.currentRoom.y/3));
        SpawnPetals();
        GetComponent<EnemyScript>().canGetHit = false;
        petalRotateVariationMax = Random.Range(1, petalRotateVariationMax + 1);
        petalRotateVariationCurrent = petalRotateVariationMax;
    }


    public void Update()
    {
        petalParent.transform.position = gameObject.transform.position;
        petalParent.GetComponent<Rigidbody>().angularVelocity = new Vector3(0, 0, petalSpinSpeed);
    }
    public void SpawnPetals()
    {
        if (petalCount > 0) allPetalsDead = false;

        degreasBetweenPetals = 360 / petalCount;
        for (int i = petalCount; i > 0; i--)
        {
            GameObject newPetal = Instantiate(prefab, petalParent.transform);
            newPetal.GetComponentInChildren<Rigidbody>().excludeLayers = ~0;
            newPetal.transform.GetChild(0).AddComponent<SubEnemyScript>();
            int randomChanceforBlink = Random.Range(0, 1);
            if (randomChanceforBlink == 1)
            {
                newPetal.AddComponent<BlinkyModScript>();
                newPetal.GetComponentInChildren<BlinkyModScript>().spawnArea = spawnArea;
            }
            petalParent.transform.rotation = Quaternion.Euler(0, 0, degreasBetweenPetals * i);
            newPetal.gameObject.transform.position = gameObject.transform.position + petalOfset;
            petals.Add(newPetal);

        }
    }

    public async void CheckPetals()
    {
        if (allPetalsDead) return;

        await Awaitable.NextFrameAsync();
        for (int i = 0; i < petals.Count; i++)
        {
            if (petals[i] == null)
            {
                petals.RemoveAt(i);
                petalRotateVariationCurrent--;
                if (petalRotateVariationCurrent <= 0)
                {

                    petalSpinSpeed *= -1;
                    petalRotateVariationCurrent = petalRotateVariationMax;
                }


            }
        }
        if (petals.Count == 0)
        {
            allPetalsDead = true;
            GetComponent<EnemyScript>().canGetHit = true;
        }
    }
}
