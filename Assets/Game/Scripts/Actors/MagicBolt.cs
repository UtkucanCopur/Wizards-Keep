using UnityEngine;

public sealed class MagicBolt : MonoBehaviour
{
    [SerializeField] private float travelSpeed = 7f;
    private TowerDefenseGameController owner;
    private GoblinEnemy target;
    private WizardKind sourceKind;
    private float damage;

    public void Initialize(TowerDefenseGameController game, GoblinEnemy enemy, WizardKind kind, float amount)
    {
        owner = game;
        target = enemy;
        sourceKind = kind;
        damage = amount;
    }

    private void Update()
    {
        if (target == null || !target.IsAlive)
        {
            Destroy(gameObject);
            return;
        }
        Vector3 aim = target.transform.position + Vector3.up * .22f;
        transform.position = Vector3.MoveTowards(transform.position, aim, travelSpeed * Time.deltaTime);
        if (Vector3.Distance(transform.position, aim) <= .12f)
        {
            GameAudioManager.Instance?.PlaySpellImpact(sourceKind);
            owner.ResolveSpellHit(target, damage, sourceKind);
            Destroy(gameObject);
        }
    }
}
