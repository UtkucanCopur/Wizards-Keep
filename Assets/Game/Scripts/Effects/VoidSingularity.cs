using System.Collections.Generic;
using UnityEngine;

public sealed class VoidSingularity : MonoBehaviour
{
    [SerializeField] private float lifetime = 2.1f;
    [SerializeField] private float pullRadius = 1.75f;
    [SerializeField] private float pullStrength = 1.7f;
    [SerializeField] private int maximumTargets = 3;
    [SerializeField] private Transform vortexVisual;

    private TowerDefenseGameController owner;
    private float elapsed;

    public void Configure(Transform visual, float duration, float radius, float strength, int targetLimit)
    {
        vortexVisual = visual;
        lifetime = duration;
        pullRadius = radius;
        pullStrength = strength;
        maximumTargets = targetLimit;
    }

    public void Initialize(TowerDefenseGameController game) => owner = game;

    private void Update()
    {
        if (owner == null) { Destroy(gameObject); return; }
        elapsed += Time.deltaTime;
        if (vortexVisual != null)
        {
            float pulse = 1f + Mathf.Sin(elapsed * 15f) * .12f;
            vortexVisual.localScale = Vector3.one * pulse;
            vortexVisual.Rotate(0f, 0f, 120f * Time.deltaTime);
        }

        List<GoblinEnemy> nearby = new List<GoblinEnemy>();
        foreach (GoblinEnemy enemy in owner.ActiveEnemies)
            if (enemy != null && enemy.IsAlive && Vector2.Distance(transform.position, enemy.transform.position) <= pullRadius)
                nearby.Add(enemy);
        nearby.Sort((a, b) => Vector2.Distance(transform.position, a.transform.position).CompareTo(Vector2.Distance(transform.position, b.transform.position)));
        int count = Mathf.Min(maximumTargets, nearby.Count);
        for (int i = 0; i < count; i++) nearby[i].PullToward(transform.position, pullStrength);

        if (elapsed >= lifetime) Destroy(gameObject);
    }
}
