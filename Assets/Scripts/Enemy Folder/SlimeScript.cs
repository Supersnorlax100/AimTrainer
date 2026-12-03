using System.Threading.Tasks;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.GraphicsBuffer;

public class SlimeScript : MonoBehaviour
{
    int maxHealth;
    public float numberOFSplit;
    public Transform parent;
    public GameObject prefab;
    bool firstSlime = true;
    private void Start()
    {
        if (parent == null || parent.name != "SlimeParent")
        {
            parent = new GameObject("SlimeParent").transform;
            parent.parent = transform.parent.parent;
            transform.parent.parent = parent;
            parent.AddComponent<SlimeParent>();
        }
        if (firstSlime)
        {
            // numberOFSplit = Mathf.Ceil(Mathf.Pow(2f, MapManager.instance.currentRoom.y) * 1);
            numberOFSplit = Mathf.Clamp(Mathf.CeilToInt(1 * (MapManager.instance.currentRoom.y/3)), 1, 4);
        }
    }
    private void OnDestroy()
    {
        if (GameManager.instance.isSceneChanging)
        {
            return;
        }
        // Debug.Log("Ns: "+numberOFSplit);
        // Debug.Log("PL: "+parent.GetComponentsInChildren<Transform>().Length);

        //if (numberOFSplit <= 0 && parent.GetComponentsInChildren<Transform>().Length == 1)
        //{
        //    // Debug.Log("Slime has no more splits and no sibling, invoking onEnemyDeath");
        //    EventHandeler.onEnemyDeath?.Invoke();
        //    Destroy(parent.gameObject);
        //    return;
        //}

        if (numberOFSplit <= 0)
        {
            return;
        }
        GameObject slimeBall_1 = Spawn();
        GameObject slimeBall_2 = Spawn();

        if (maxHealth / 2 >= 1)
        {
            slimeBall_1.GetComponentInChildren<EnemyScript>().health = maxHealth / 2;
            slimeBall_2.GetComponentInChildren<EnemyScript>().health = maxHealth / 2;
        }
        else
        {
            slimeBall_1.GetComponentInChildren<EnemyScript>().health = 1;
            slimeBall_2.GetComponentInChildren<EnemyScript>().health = 1;
        }
        slimeBall_1.GetComponentInChildren<SlimeScript>().numberOFSplit = numberOFSplit - 1;
        slimeBall_1.GetComponentInChildren<SlimeScript>().firstSlime = false;
        slimeBall_2.GetComponentInChildren<SlimeScript>().numberOFSplit = numberOFSplit - 1;
        slimeBall_2.GetComponentInChildren<SlimeScript>().firstSlime = false;
    }

    GameObject Spawn()
    {
        if (parent == null)
        {
            return null;
        }
        GameObject newEnemy = Instantiate(prefab, transform.position, transform.rotation, parent);
        newEnemy.transform.GetChild(0).AddComponent<SlimeScript>();
        newEnemy.transform.GetChild(0).AddComponent<SubEnemyScript>();
        Vector3 targetDirection = new Vector3(Random.Range(0, 10), Random.Range(1, 10), 0);
        float targetSpeed = 3;
        newEnemy.GetComponentInChildren<Rigidbody>().AddForce(targetDirection.normalized * targetSpeed, ForceMode.Impulse);
        newEnemy.GetComponentInChildren<SlimeScript>().prefab = prefab;
        newEnemy.GetComponentInChildren<SlimeScript>().parent = parent;

        return newEnemy;
    }
}
