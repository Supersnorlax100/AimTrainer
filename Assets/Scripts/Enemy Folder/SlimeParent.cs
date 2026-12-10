using UnityEngine;

public class SlimeParent : MonoBehaviour
{
    private void Start()
    {
        EventHandeler.onSubEnemyDeath += CheckChildrenDelay;
        EventHandeler.onEnemyDeath += CheckChildrenDelay;
    }
    private void OnDisable()
    {
        EventHandeler.onEnemyDeath -= CheckChildrenDelay;
        EventHandeler.onSubEnemyDeath -= CheckChildrenDelay;
    }

    public void CheckChildrenDelay()
    {
        Invoke("CheckChildren", 0.01f);
    }
    public void CheckChildren()
    {
        if (GetComponentsInChildren<Transform>().Length == 1)
        {
            Destroy(gameObject);
            return;
        }
    }
}
