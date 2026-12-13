using System.Collections;
using UnityEngine;

// Efeitos visuais da fusão. Adicionados por código pelo GameManager.

// Slime que está sendo consumido na fusão: corre até o ponto de encontro,
// encolhe e some. Se a fusão falhou, fica acinzentado antes de sumir.
public class FusionVanish : MonoBehaviour
{
    private Vector3 meetingPoint;
    private bool failed;

    private const float MoveTime = 0.45f;
    private const float ShrinkTime = 0.25f;

    public void Init(Vector3 meetingPoint, bool failed)
    {
        this.meetingPoint = meetingPoint;
        this.failed = failed;
        FusionEffects.Freeze(gameObject);
    }

    private void Start()
    {
        StartCoroutine(Animate());
    }

    private IEnumerator Animate()
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        Vector3 start = transform.position;
        Vector3 startScale = transform.localScale;
        Color startColor = sr != null ? sr.color : Color.white;
        Color endColor = failed ? new Color(0.35f, 0.35f, 0.35f, startColor.a) : startColor;

        // Corre até o ponto de encontro dando pulinhos
        float t = 0;
        while (t < MoveTime)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / MoveTime);
            float hop = Mathf.Sin(k * Mathf.PI * 2f) * 0.15f;
            transform.position = Vector3.Lerp(start, meetingPoint, k * k) + Vector3.up * Mathf.Abs(hop);
            if (sr != null)
                sr.color = Color.Lerp(startColor, endColor, k);
            yield return null;
        }

        // Encolhe e some
        t = 0;
        while (t < ShrinkTime)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / ShrinkTime);
            transform.localScale = Vector3.Lerp(startScale, Vector3.zero, k);
            if (sr != null)
                sr.color = new Color(endColor.r, endColor.g, endColor.b, 1f - k);
            yield return null;
        }

        Destroy(gameObject);
    }
}

// Slime que nasce da fusão: aparece no ponto de encontro com um "pulo"
// (cresce, passa um pouco do tamanho e volta) e um brilho dourado.
public class FusionPop : MonoBehaviour
{
    private float delay;
    private Vector3 finalScale;
    private const float GrowTime = 0.4f;

    // Chamado logo depois do Instantiate: já esconde o slime no mesmo frame
    public void Init(float delay)
    {
        this.delay = delay;
        finalScale = transform.localScale;
        transform.localScale = Vector3.zero;
        FusionEffects.Freeze(gameObject);
    }

    private void Start()
    {
        StartCoroutine(Animate());
    }

    private IEnumerator Animate()
    {
        yield return new WaitForSeconds(delay);

        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        Color normal = sr != null ? sr.color : Color.white;
        Color glow = new Color(1f, 0.9f, 0.4f, normal.a);

        float t = 0;
        while (t < GrowTime)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / GrowTime);
            // Curva com "passada" (overshoot): 0 -> 1.25 -> 1
            float s = k < 0.6f ? Mathf.Lerp(0f, 1.25f, k / 0.6f) : Mathf.Lerp(1.25f, 1f, (k - 0.6f) / 0.4f);
            transform.localScale = finalScale * s;
            if (sr != null)
                sr.color = Color.Lerp(glow, normal, k);
            yield return null;
        }

        transform.localScale = finalScale;
        if (sr != null)
            sr.color = normal;

        FusionEffects.Unfreeze(gameObject);
        Destroy(this);
    }
}

public static class FusionEffects
{
    // Para o slime durante a animação (sem andar, sem física, sem clique)
    public static void Freeze(GameObject slime)
    {
        SlimeScript script = slime.GetComponent<SlimeScript>();
        if (script != null) script.enabled = false;
        Rigidbody2D rb = slime.GetComponent<Rigidbody2D>();
        if (rb != null) rb.simulated = false;
        Collider2D col = slime.GetComponent<Collider2D>();
        if (col != null) col.enabled = false;
    }

    public static void Unfreeze(GameObject slime)
    {
        SlimeScript script = slime.GetComponent<SlimeScript>();
        if (script != null) script.enabled = true;
        Rigidbody2D rb = slime.GetComponent<Rigidbody2D>();
        if (rb != null) rb.simulated = true;
        Collider2D col = slime.GetComponent<Collider2D>();
        if (col != null) col.enabled = true;
    }
}
