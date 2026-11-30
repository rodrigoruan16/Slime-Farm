using UnityEngine;
using TMPro;

public class FloatingText : MonoBehaviour
{
    [SerializeField] private float lifetime = 0.8f;
    [SerializeField] private float riseSpeed = 1.5f;

    private TextMeshPro tmp;
    private float timer;
    private Color startColor;

    void Awake()
    {
        print("TEST");
        tmp = GetComponent<TextMeshPro>();
        startColor = tmp.color;
    }

    public void Setup(string text)
    {
        tmp.text = text;
    }

    void Update()
    {
        timer += Time.deltaTime;
        transform.position += Vector3.up * riseSpeed * Time.deltaTime;

        // Fade out
        float alpha = 1f - (timer / lifetime);
        tmp.color = new Color(startColor.r, startColor.g, startColor.b, alpha);

        if (timer >= lifetime)
            Destroy(gameObject);
    }
}