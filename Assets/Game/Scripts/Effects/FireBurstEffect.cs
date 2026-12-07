using UnityEngine;

public sealed class FireBurstEffect : MonoBehaviour
{
    [SerializeField] private float lifetime = .28f;
    [SerializeField] private float startScale = .35f;
    [SerializeField] private float endScale = 1.45f;

    private float elapsed;

    private void Update()
    {
        elapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsed / lifetime);
        float scale = Mathf.Lerp(startScale, endScale, progress);
        transform.localScale = Vector3.one * scale;
        if (progress >= 1f) Destroy(gameObject);
    }
}
