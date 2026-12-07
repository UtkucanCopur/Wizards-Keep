using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public sealed class LightningChainEffect : MonoBehaviour
{
    [SerializeField] private float lifetime = .17f;
    [SerializeField] private float jitter = .16f;

    private LineRenderer line;
    private float elapsed;
    private Color baseColor;

    private void Awake()
    {
        line = GetComponent<LineRenderer>();
    }

    public void Initialize(Vector3 start, Vector3 end, Color tint)
    {
        if (line == null) line = GetComponent<LineRenderer>();
        baseColor = tint;
        line.useWorldSpace = true;
        line.positionCount = 7;
        Vector3 axis = end - start;
        Vector3 perpendicular = new Vector3(-axis.y, axis.x, 0f).normalized;
        for (int i = 0; i < line.positionCount; i++)
        {
            float t = (float)i / (line.positionCount - 1);
            Vector3 point = Vector3.Lerp(start, end, t);
            if (i > 0 && i < line.positionCount - 1)
                point += perpendicular * Random.Range(-jitter, jitter);
            line.SetPosition(i, point);
        }
        line.startColor = new Color(tint.r, tint.g, tint.b, .98f);
        line.endColor = new Color(tint.r, tint.g, tint.b, .72f);
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float fade = 1f - Mathf.Clamp01(elapsed / lifetime);
        if (line != null)
        {
            line.startColor = new Color(baseColor.r, baseColor.g, baseColor.b, fade);
            line.endColor = new Color(baseColor.r, baseColor.g, baseColor.b, fade * .72f);
            line.widthMultiplier = Mathf.Lerp(.15f, .015f, 1f - fade);
        }
        if (elapsed >= lifetime) Destroy(gameObject);
    }
}
