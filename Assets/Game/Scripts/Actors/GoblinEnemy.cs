using UnityEngine;

public sealed class GoblinEnemy : MonoBehaviour
{
    [Header("Enemy type")]
    [SerializeField] private GoblinKind kind;
    [SerializeField] private float baseHealth = 48f;
    [SerializeField] private float baseSpeed = 1.05f;
    [SerializeField] private float speedMultiplier = 1f;
    [SerializeField] private int bounty = 22;
    [SerializeField] private int castleDamage = 12;

    [Header("World health bar")]
    [SerializeField] private Transform healthBar;
    [SerializeField] private Transform healthFill;
    [SerializeField] private float healthBarHeight = .72f;

    private TowerDefenseGameController owner;
    private Transform[] route;
    private int routeIndex;
    private float currentHealth;
    private float maxHealth;
    private float slowTime;
    private float nextGruntTime;
    private bool alive;

    public GoblinKind Kind => kind;
    public float Progress { get; private set; }
    public float Health => currentHealth;
    public int Bounty => bounty;
    public int CastleDamage => castleDamage;
    public bool IsAlive => alive && currentHealth > 0f;

    public void Configure(GoblinKind enemyKind, float health, float speed, float speedScale, int reward,
        Transform bar, Transform fill, int fortressDamage = 12)
    {
        kind = enemyKind;
        baseHealth = health;
        baseSpeed = speed;
        speedMultiplier = speedScale;
        bounty = reward;
        castleDamage = fortressDamage;
        healthBar = bar;
        healthFill = fill;
    }

    public void Initialize(TowerDefenseGameController game, Transform[] pathPoints, int wave, int chapterIndex = 1)
    {
        owner = game;
        route = pathPoints;
        routeIndex = 0;
        transform.position = route[0].position;
        float waveScale = 1f + Mathf.Max(0, wave - 1) * .22f;
        float chapterScale = 1f + Mathf.Max(0, chapterIndex - 1) * .12f;
        maxHealth = baseHealth * waveScale * chapterScale;
        currentHealth = maxHealth;
        Progress = 0f;
        slowTime = 0f;
        nextGruntTime = Time.time + Random.Range(2.5f, 5f);
        alive = true;
        UpdateHealthBar();
    }

    private void Update()
    {
        if (!alive || route == null || route.Length < 2) return;
        if (Time.time >= nextGruntTime)
        {
            GameAudioManager.Instance?.PlayGoblinGrunt(kind);
            nextGruntTime = Time.time + Random.Range(5f, 9f);
        }
        slowTime = Mathf.Max(0, slowTime - Time.deltaTime);
        float chapterSpeed = 1f + Mathf.Max(0, owner.ChapterIndex - 1) * .025f;
        float distanceLeft = baseSpeed * speedMultiplier * chapterSpeed * (1f + Mathf.Max(0, owner.CurrentWave - 1) * .035f) * (slowTime > 0 ? .48f : 1f) * Time.deltaTime;
        while (distanceLeft > 0f && routeIndex < route.Length - 1)
        {
            Vector3 destination = route[routeIndex + 1].position;
            Vector2 delta = destination - transform.position;
            float distance = delta.magnitude;
            if (distance <= .001f) { routeIndex++; continue; }
            transform.right = delta.normalized;
            float step = Mathf.Min(distanceLeft, distance);
            transform.position += (Vector3)(delta.normalized * step);
            distanceLeft -= step;
            Progress += step;
            if (step >= distance - .001f) routeIndex++;
        }
        if (routeIndex >= route.Length - 1)
        {
            alive = false;
            owner.EnemyReachedCastle(this);
            return;
        }
        UpdateHealthBar();
    }

    private void LateUpdate()
    {
        if (healthBar == null || !alive) return;
        healthBar.position = transform.position + Vector3.up * (healthBarHeight * transform.localScale.y);
        healthBar.rotation = Quaternion.identity;
    }

    public void ApplySlow(float seconds)
    {
        slowTime = Mathf.Max(slowTime, seconds);
    }

    public bool TakeDamage(float amount)
    {
        if (!IsAlive) return false;
        currentHealth = Mathf.Max(0, currentHealth - amount);
        UpdateHealthBar();
        if (currentHealth <= 0)
        {
            alive = false;
            return true;
        }
        return false;
    }

    public void PullToward(Vector3 point, float strength)
    {
        if (!IsAlive) return;
        float distance = Vector3.Distance(transform.position, point);
        if (distance < .12f) return;
        float moved = Mathf.Min(distance, strength * Time.deltaTime);
        transform.position = Vector3.MoveTowards(transform.position, point, moved);
        Progress = Mathf.Max(0f, Progress - moved * .55f);
    }

    private void UpdateHealthBar()
    {
        if (healthFill == null || maxHealth <= 0f) return;
        float ratio = Mathf.Clamp01(currentHealth / maxHealth);
        healthFill.localScale = new Vector3(.42f * ratio, .022f, 1f);
        healthFill.localPosition = new Vector3(-.21f * (1f - ratio), 0f, -.001f);
    }
}
