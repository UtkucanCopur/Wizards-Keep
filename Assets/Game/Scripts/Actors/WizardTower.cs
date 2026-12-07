using UnityEngine;

public sealed class WizardTower : MonoBehaviour
{
    [SerializeField] private WizardKind kind;
    [SerializeField] private float range = 3.15f;
    [SerializeField] private float attackInterval = 1.05f;
    [SerializeField] private float damage = 18f;
    [SerializeField] private Transform boltOrigin;

    private TowerDefenseGameController owner;
    private WizardSlot slot;
    private float cooldown;

    public WizardKind Kind => kind;
    public int Level => (int)kind + 1;
    public WizardSlot Slot => slot;

    public void Configure(WizardKind wizardKind, float attackRange, float interval, float attackDamage, Transform projectileOrigin)
    {
        kind = wizardKind;
        range = attackRange;
        attackInterval = interval;
        damage = attackDamage;
        boltOrigin = projectileOrigin;
    }

    public void Initialize(TowerDefenseGameController game, WizardSlot home)
    {
        owner = game;
        slot = home;
        cooldown = .4f;
    }

    private void Update()
    {
        if (owner == null || !owner.WaveActive) return;
        cooldown -= Time.deltaTime;
        if (cooldown > 0f) return;
        GoblinEnemy target = owner.FindTarget(transform.position, range);
        if (target == null) return;
        cooldown = attackInterval;
        GameObject bolt = Instantiate(owner.ProjectilePrefab, boltOrigin != null ? boltOrigin.position : transform.position + Vector3.up * .45f, Quaternion.identity, owner.ActorRoot);
        SpriteRenderer renderer = bolt.GetComponent<SpriteRenderer>();
        if (renderer != null)
            renderer.color = kind == WizardKind.Ice ? GamePalette.Ice
                : kind == WizardKind.Lightning ? GamePalette.Lightning
                : kind == WizardKind.Fire ? GamePalette.Fire
                : kind == WizardKind.Void ? GamePalette.Void
                : GamePalette.Blue;
        bolt.GetComponent<MagicBolt>().Initialize(owner, target, kind, damage);
        GameAudioManager.Instance?.PlaySpellCast(kind);
    }
}
