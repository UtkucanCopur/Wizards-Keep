using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public sealed class TowerDefenseGameController : MonoBehaviour
{
    private static readonly int[] WizardUnlockCosts = { 0, 300, 400, 600, 1000 };
    private static readonly int[] WizardPlacementCosts = { 75, 100, 200, 300, 500 };
    [Header("Scene references")]
    [SerializeField] private DefenseMap map;
    [SerializeField] private GameHUD hud;
    [SerializeField] private Transform actorRoot;

    [Header("Actor prefabs")]
    [SerializeField] private GameObject[] wizardPrefabs;
    [SerializeField] private GameObject[] goblinPrefabs;
    [SerializeField] private GameObject bossPrefab;
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private GameObject fireBurstPrefab;
    [SerializeField] private GameObject voidSingularityPrefab;
    [SerializeField] private GameObject lightningChainEffectPrefab;

    [Header("Run settings")]
    [SerializeField, Range(1, 5)] private int chapterIndex = 1;
    [SerializeField] private bool showTutorialOnStart = true;
    [SerializeField] private int startingGold = 500;
    [SerializeField] private int castleMaximumHealth = 100;
    [SerializeField] private int totalWaves = 9;
    [SerializeField] private float spawnInterval = .9f;

    private readonly List<GoblinEnemy> activeEnemies = new List<GoblinEnemy>();
    private readonly List<WizardTower> activeWizards = new List<WizardTower>();
    private readonly List<GameObject> spawnedEffects = new List<GameObject>();
    private readonly bool[] unlockedWizardTiers = { true, false, false, false, false };
    private int gold;
    private int castleHealth;
    private int currentWave;
    private int highestWizardLevel = 1;
    private bool waveActive;
    private bool spawning;
    private bool ended;
    private bool purchaseMode;
    private bool waveStarting;
    private bool doubleSpeed;
    private WizardKind purchaseKind = WizardKind.Standard;
    private WizardTower draggedWizard;
    private Vector3 dragOrigin;

    public bool WaveActive => waveActive && !ended;
    public int CurrentWave => currentWave;
    public int ChapterIndex => chapterIndex;
    public GameObject ProjectilePrefab => projectilePrefab;
    public GameObject FireBurstPrefab => fireBurstPrefab;
    public GameObject VoidSingularityPrefab => voidSingularityPrefab;
    public GameObject LightningChainEffectPrefab => lightningChainEffectPrefab;
    public Transform ActorRoot => actorRoot;
    public IReadOnlyList<GoblinEnemy> ActiveEnemies => activeEnemies;

    public void Configure(DefenseMap defenseMap, GameHUD gameHud, Transform spawnedActorRoot,
        GameObject[] wizards, GameObject[] goblins, GameObject boss, GameObject projectile,
        GameObject fireBurst, GameObject voidSingularity, int initialGold = 500)
    {
        map = defenseMap;
        hud = gameHud;
        actorRoot = spawnedActorRoot;
        wizardPrefabs = wizards;
        goblinPrefabs = goblins;
        bossPrefab = boss;
        projectilePrefab = projectile;
        fireBurstPrefab = fireBurst;
        voidSingularityPrefab = voidSingularity;
        startingGold = initialGold;
    }

    private void Awake()
    {
        Time.timeScale = 1f;
        doubleSpeed = false;
        if (map == null) map = FindFirstObjectByType<DefenseMap>();
        if (hud == null) hud = FindFirstObjectByType<GameHUD>();
        gold = startingGold;
        castleHealth = castleMaximumHealth;
        if (hud != null)
        {
            hud.Bind(this);
            RefreshHud();
            hud.SetEvolutionStage(1);
            hud.SetMessage("Skill tree'de sınıfları sırayla altınla aç; aynı seviyedeki iki büyücüyü birleştir.");
            hud.ShowSkillTree(true);
            hud.ShowTutorial(showTutorialOnStart);
        }
    }

    private void Update()
    {
        if (!ended) HandleBoardPointer();
        if (waveActive && !spawning && activeEnemies.Count == 0)
        {
            waveActive = false;
            if (currentWave >= totalWaves) EndRun(true);
            else
            {
                hud.SetWave(currentWave, totalWaves, false);
                hud.SetMessage("Dalga temizlendi! Savunmanı düzenle ve sonraki dalgayı başlat.");
                RefreshHud();
                hud.ShowSkillTree(true);
            }
        }
    }

    public void BuyStandardWizard() => BuyWizard(WizardKind.Standard);

    public void BuyWizard(WizardKind kind)
    {
        if (ended) return;
        int tier = (int)kind;
        if (tier < 0 || tier >= unlockedWizardTiers.Length || !unlockedWizardTiers[tier])
        {
            hud.SetMessage("Bu büyücü kilitli. Önce yetenek ağacından kilidini aç.");
            return;
        }
        int cost = WizardPlacementCosts[tier];
        if (gold < cost)
        {
            hud.SetMessage(WizardName(kind) + " yerleştirmek için " + cost + " altın gerekiyor.");
            return;
        }
        purchaseMode = true;
        purchaseKind = kind;
        hud.SetMessage(WizardName(kind) + " hazır. Boş bir rune alanına dokunarak yerleştir.");
    }

    public void UnlockWizard(WizardKind kind)
    {
        int tier = (int)kind;
        if (tier <= 0 || tier >= unlockedWizardTiers.Length || unlockedWizardTiers[tier]) return;
        if (!unlockedWizardTiers[tier - 1])
        {
            hud.SetMessage("Önce bir önceki büyücü kademesinin kilidini aç.");
            return;
        }

        int cost = WizardUnlockCosts[tier];
        if (gold < cost)
        {
            hud.SetMessage("Bu kilidi açmak için " + cost + " altın gerekiyor.");
            return;
        }

        gold -= cost;
        unlockedWizardTiers[tier] = true;
        RefreshHud();
        hud.SetMessage(WizardName(kind) + " kilidi açıldı. Mağazadan satın alabilirsin.");
    }

    public void StartNextWave()
    {
        if (ended || waveActive || waveStarting || spawning || currentWave >= totalWaves) return;
        purchaseMode = false;
        currentWave++;
        waveStarting = true;
        hud.ShowSkillTree(false);
        hud.SetWave(currentWave, totalWaves, false);
        hud.SetMessage("Dalga " + currentWave + " başlamak üzere. Hazırlan!");
        StartCoroutine(CountdownToWave());
    }

    private IEnumerator CountdownToWave()
    {
        for (int seconds = 5; seconds >= 0; seconds--)
        {
            hud.ShowWaveCountdown(seconds);
            if (seconds > 0) yield return new WaitForSeconds(1f);
        }
        yield return new WaitForSeconds(.25f);
        hud.HideWaveCountdown();
        waveStarting = false;
        if (ended) yield break;
        waveActive = true;
        hud.SetWave(currentWave, totalWaves, true);
        hud.SetMessage(currentWave % 3 == 0
            ? "BOSS DALGASI! Bu bölümde yalnızca boss saldırıyor."
            : "Goblinler tek taşlı rotadan kaleye ilerliyor!");
        StartCoroutine(SpawnWave());
    }

    public void ToggleGameSpeed()
    {
        if (ended) return;
        doubleSpeed = !doubleSpeed;
        Time.timeScale = doubleSpeed ? 2f : 1f;
        hud.SetSpeedMode(doubleSpeed);
    }

    public void ReturnToMainMenu()
    {
        StopAllCoroutines();
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    public void DismissTutorial()
    {
        if (hud != null) hud.ShowTutorial(false);
    }

    private IEnumerator SpawnWave()
    {
        spawning = true;
        if (currentWave % 3 == 0)
        {
            if (bossPrefab == null)
            {
                Debug.LogError("Boss dalgası için Boss prefabı atanmamış.", this);
                spawning = false;
                waveActive = false;
                hud.ShowSkillTree(true);
                yield break;
            }
            GoblinEnemy boss = Instantiate(bossPrefab, map.RoutePoints[0].position, Quaternion.identity, actorRoot).GetComponent<GoblinEnemy>();
            boss.Initialize(this, map.RoutePoints, currentWave, chapterIndex);
            activeEnemies.Add(boss);
            GameAudioManager.Instance?.PlayGoblinGrunt(GoblinKind.Boss);
            yield return new WaitForSeconds(spawnInterval);
        }
        else
        {
            int count = 5 + currentWave * 2 + Mathf.Max(0, chapterIndex - 1) * 2;
            for (int i = 0; i < count && !ended; i++)
            {
                GoblinKind kind = (GoblinKind)(i % 3);
                GameObject prefab = goblinPrefabs[(int)kind];
                GoblinEnemy enemy = Instantiate(prefab, map.RoutePoints[0].position, Quaternion.identity, actorRoot).GetComponent<GoblinEnemy>();
                enemy.Initialize(this, map.RoutePoints, currentWave, chapterIndex);
                activeEnemies.Add(enemy);
                yield return new WaitForSeconds(spawnInterval);
            }
        }
        spawning = false;
    }

    public GoblinEnemy FindTarget(Vector3 origin, float range)
    {
        GoblinEnemy best = null;
        float furthestProgress = float.MinValue;
        foreach (GoblinEnemy enemy in activeEnemies)
        {
            if (enemy == null || !enemy.IsAlive || Vector2.Distance(origin, enemy.transform.position) > range) continue;
            if (enemy.Progress > furthestProgress) { furthestProgress = enemy.Progress; best = enemy; }
        }
        return best;
    }

    public void ResolveSpellHit(GoblinEnemy target, float damage, WizardKind source)
    {
        if (target == null || !target.IsAlive) return;
        if (source == WizardKind.Ice) target.ApplySlow(1.5f);
        if (source == WizardKind.Fire)
        {
            Vector3 impact = target.transform.position;
            if (fireBurstPrefab != null) Instantiate(fireBurstPrefab, impact, Quaternion.identity, actorRoot);
            GoblinEnemy[] nearby = new List<GoblinEnemy>(activeEnemies).ToArray();
            foreach (GoblinEnemy enemy in nearby)
            {
                if (enemy == null || !enemy.IsAlive) continue;
                float distance = Vector2.Distance(impact, enemy.transform.position);
                if (distance <= 1.35f) ApplyDamage(enemy, enemy == target ? damage : damage * .62f);
            }
            return;
        }
        if (source == WizardKind.Void)
        {
            Vector3 impact = target.transform.position;
            if (voidSingularityPrefab != null)
            {
                GameObject hole = Instantiate(voidSingularityPrefab, impact, Quaternion.identity, actorRoot);
                hole.GetComponent<VoidSingularity>().Initialize(this);
            }
            ApplyDamage(target, damage);
            return;
        }
        Vector3 previousImpact = target.transform.position;
        ApplyDamage(target, damage);
        if (source != WizardKind.Lightning) return;

        HashSet<GoblinEnemy> hitTargets = new HashSet<GoblinEnemy> { target };
        const int maximumJumps = 2;
        const float chainRadius = 2.05f;
        for (int jump = 0; jump < maximumJumps; jump++)
        {
            GoblinEnemy chain = null;
            float nearest = chainRadius;
            foreach (GoblinEnemy enemy in activeEnemies)
            {
                if (enemy == null || !enemy.IsAlive || hitTargets.Contains(enemy)) continue;
                float distance = Vector2.Distance(previousImpact, enemy.transform.position);
                if (distance < nearest) { nearest = distance; chain = enemy; }
            }
            if (chain == null) break;

            hitTargets.Add(chain);
            Vector3 chainImpact = chain.transform.position;
            if (lightningChainEffectPrefab != null)
            {
                GameObject arc = Instantiate(lightningChainEffectPrefab, Vector3.zero, Quaternion.identity, actorRoot);
                arc.GetComponent<LightningChainEffect>()?.Initialize(previousImpact, chainImpact, GamePalette.Lightning);
            }
            GameAudioManager.Instance?.PlaySpellImpact(WizardKind.Lightning, .55f);
            ApplyDamage(chain, damage * (jump == 0 ? .68f : .45f));
            previousImpact = chainImpact;
        }
    }

    private void ApplyDamage(GoblinEnemy enemy, float damage)
    {
        if (!enemy.TakeDamage(damage)) return;
        activeEnemies.Remove(enemy);
        gold += enemy.Bounty + currentWave * 5;
        Destroy(enemy.gameObject);
        RefreshHud();
    }

    public void EnemyReachedCastle(GoblinEnemy enemy)
    {
        activeEnemies.Remove(enemy);
        castleHealth = Mathf.Max(0, castleHealth - (enemy != null ? enemy.CastleDamage : 12));
        if (enemy != null) Destroy(enemy.gameObject);
        RefreshHud();
        if (castleHealth <= 0) EndRun(false);
    }

    private void HandleBoardPointer()
    {
        if (hud != null && (hud.SkillTreeOpen || hud.TutorialOpen)) return;
        Pointer pointer = Pointer.current;
        if (pointer == null || map == null || Camera.main == null) return;
        Vector2 screen = pointer.position.ReadValue();
        Vector3 world = Camera.main.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 10f));
        bool overHud = screen.y < Screen.height * .235f || screen.y > Screen.height * .875f;
        if (pointer.press.wasPressedThisFrame && !overHud)
        {
            Collider2D[] hits = Physics2D.OverlapPointAll(world);
            WizardTower clickedTower = null;
            WizardSlot clickedSlot = null;
            foreach (Collider2D hit in hits)
            {
                if (clickedTower == null) clickedTower = hit.GetComponentInParent<WizardTower>();
                if (clickedSlot == null) clickedSlot = hit.GetComponent<WizardSlot>();
            }
            if (clickedTower != null)
            {
                draggedWizard = clickedTower;
                dragOrigin = clickedTower.transform.position;
            }
            else if (purchaseMode && clickedSlot != null && clickedSlot.IsEmpty)
            {
                gold -= WizardPlacementCosts[(int)purchaseKind];
                purchaseMode = false;
                PlaceWizard(clickedSlot, purchaseKind);
                RefreshHud();
                hud.SetMessage("Büyücü yerleştirildi. İki aynı seviyedeki büyücüyü sürükleyerek birleştir.");
            }
        }
        if (draggedWizard != null && pointer.press.isPressed)
            draggedWizard.transform.position = new Vector3(world.x, world.y, 0f);
        if (draggedWizard != null && pointer.press.wasReleasedThisFrame)
        {
            WizardTower moving = draggedWizard;
            draggedWizard = null;
            WizardSlot destination = FindNearestSlot(world);
            if (destination == null) { moving.transform.position = dragOrigin; return; }
            if (destination.Occupant == moving) { moving.transform.position = destination.transform.position; return; }
            if (destination.Occupant == null)
            {
                moving.Slot.Clear();
                destination.Place(moving);
                moving.Initialize(this, destination);
                moving.transform.position = destination.transform.position;
            }
            else if (destination.Occupant != moving)
            {
                TryMerge(moving, destination.Occupant, destination);
            }
        }
    }

    private WizardSlot FindNearestSlot(Vector2 point)
    {
        WizardSlot best = null;
        float nearest = .56f;
        foreach (WizardSlot slot in map.WizardSlots)
        {
            float distance = Vector2.Distance(point, slot.transform.position);
            if (distance < nearest) { nearest = distance; best = slot; }
        }
        return best;
    }

    private void PlaceWizard(WizardSlot slot, WizardKind kind)
    {
        GameObject instance = Instantiate(wizardPrefabs[(int)kind], slot.transform.position, Quaternion.identity, actorRoot);
        WizardTower wizard = instance.GetComponent<WizardTower>();
        wizard.Initialize(this, slot);
        slot.Place(wizard);
        activeWizards.Add(wizard);
    }

    private void TryMerge(WizardTower moving, WizardTower target, WizardSlot targetSlot)
    {
        if (moving.Level != target.Level)
        {
            moving.transform.position = moving.Slot.transform.position;
            hud.SetMessage("Birleştirmek için aynı seviyedeki büyücüleri eşleştir.");
            return;
        }
        if (moving.Level >= 5)
        {
            moving.transform.position = moving.Slot.transform.position;
            hud.SetMessage("Void büyücüleri bu prototipte en yüksek seviyede.");
            return;
        }
        WizardKind nextKind = (WizardKind)moving.Level;
        WizardSlot sourceSlot = moving.Slot;
        sourceSlot.Clear();
        targetSlot.Clear();
        activeWizards.Remove(moving);
        activeWizards.Remove(target);
        Destroy(moving.gameObject);
        Destroy(target.gameObject);
        PlaceWizard(targetSlot, nextKind);
        highestWizardLevel = Mathf.Max(highestWizardLevel, (int)nextKind + 1);
        hud.SetEvolutionStage(highestWizardLevel);
        hud.SetMessage("Birleşim tamamlandı: " + WizardName(nextKind) + " hazır.");
    }

    private string WizardName(WizardKind kind)
    {
        switch (kind)
        {
            case WizardKind.Ice: return "Buz büyücü";
            case WizardKind.Lightning: return "Yıldırım büyücü";
            case WizardKind.Fire: return "Ateş büyücü";
            case WizardKind.Void: return "Void büyücü";
            default: return "Standart büyücü";
        }
    }

    private void RefreshHud()
    {
        if (hud == null) return;
        hud.SetGold(gold);
        hud.SetCastleHealth(castleHealth, castleMaximumHealth);
        hud.SetWave(currentWave, totalWaves, waveActive);
        hud.SetWizardUnlockState(unlockedWizardTiers, gold, WizardUnlockCosts, WizardPlacementCosts);
    }

    private void EndRun(bool won)
    {
        ended = true;
        waveActive = false;
        spawning = false;
        purchaseMode = false;
        waveStarting = false;
        doubleSpeed = false;
        Time.timeScale = 1f;
        StopAllCoroutines();
        RefreshHud();
        hud.SetSpeedMode(false);
        hud.HideWaveCountdown();
        hud.SetEndState(won);
        hud.ShowSkillTree(true);
    }

    public void RestartRun()
    {
        StopAllCoroutines();
        waveStarting = false;
        doubleSpeed = false;
        Time.timeScale = 1f;
        hud.SetSpeedMode(false);
        hud.HideWaveCountdown();
        foreach (GoblinEnemy enemy in activeEnemies) if (enemy != null) Destroy(enemy.gameObject);
        foreach (WizardTower wizard in activeWizards) if (wizard != null) Destroy(wizard.gameObject);
        foreach (Transform child in actorRoot) Destroy(child.gameObject);
        activeEnemies.Clear();
        activeWizards.Clear();
        foreach (WizardSlot slot in map.WizardSlots) slot.Clear();
        gold = startingGold;
        castleHealth = castleMaximumHealth;
        currentWave = 0;
        highestWizardLevel = 1;
        waveActive = spawning = ended = purchaseMode = false;
        purchaseKind = WizardKind.Standard;
        for (int i = 0; i < unlockedWizardTiers.Length; i++) unlockedWizardTiers[i] = i == 0;
        hud.ShowRestart(false);
        hud.SetEvolutionStage(1);
        hud.SetMessage("Skill tree'de sınıfları sırayla altınla aç; aynı seviyedeki iki büyücüyü birleştir.");
        RefreshHud();
        hud.ShowSkillTree(true);
    }
}
