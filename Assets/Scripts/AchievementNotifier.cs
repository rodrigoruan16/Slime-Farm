using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Avisa quando uma conquista é completada:
//  - um banner "Conquista desbloqueada!" desce no topo da tela;
//  - uma bolinha vermelha pulsa no botão do troféu enquanto houver conquista para resgatar.
// É criado sozinho pelo GameManager, não precisa montar nada na cena.
public class AchievementNotifier : MonoBehaviour
{
    public static AchievementNotifier Instance;

    private const float CheckInterval = 0.2f;
    private const float SlideTime = 0.3f;
    private const float HoldTime = 2.5f;

    private List<AchievementButton> achievements = new List<AchievementButton>();
    private HashSet<AchievementButton> notified = new HashSet<AchievementButton>();
    private List<string> pending = new List<string>();

    private RectTransform toast;
    private TMP_Text toastText;
    private GameObject dot;
    private AudioSource audioSource;

    private float nextCheck;
    private int waitingBanners; // banners da fusão esperando a animação terminar
    private bool showing;

    private void Awake()
    {
        Instance = this;
    }

    // Mostra um aviso qualquer no mesmo banner (usado pela fusão)
    public void ShowBanner(string header, string headerColorHex, string body, float delay = 0f)
    {
        StartCoroutine(EnqueueLater(BuildText(header, headerColorHex, body), delay));
    }

    private IEnumerator EnqueueLater(string text, float delay)
    {
        waitingBanners++;
        if (delay > 0f)
            yield return new WaitForSeconds(delay);
        waitingBanners--;
        pending.Insert(0, text); // resultado da fusão passa na frente dos avisos de conquista
    }

    private static string BuildText(string header, string headerColorHex, string body)
    {
        return "<size=65%><color=" + headerColorHex + ">" + header + "</color></size>\n" + body;
    }

    private void Start()
    {
        achievements.AddRange(FindObjectsByType<AchievementButton>(FindObjectsInactive.Include));

        TMP_FontAsset font = null;
        GameObject moneyText = GameObject.FindGameObjectWithTag("MoneyText");
        if (moneyText != null)
            font = moneyText.GetComponent<TMP_Text>().font;

        BuildToast(font);
        BuildDot();

        // Som: usa o mesmo som do resgate das conquistas
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        foreach (AchievementButton a in achievements)
        {
            AudioSource source = a.transform.parent.GetComponent<AudioSource>();
            if (source != null && source.clip != null)
            {
                audioSource.clip = source.clip;
                break;
            }
        }
    }

    private void Update()
    {
        if (dot != null && dot.activeSelf)
        {
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 6f) * 0.12f;
            dot.transform.localScale = new Vector3(pulse, pulse, 1f);
        }

        if (Time.unscaledTime < nextCheck)
            return;
        nextCheck = Time.unscaledTime + CheckInterval;

        int claimable = 0;
        foreach (AchievementButton a in achievements)
        {
            if (a == null || !a.IsCompleted())
                continue;

            if (!a.IsClaimed())
                claimable++;

            if (notified.Add(a))
                pending.Add(BuildText("Conquista desbloqueada!", "#FFD54A", a.GetTitle()));
        }

        if (dot != null)
            dot.SetActive(claimable > 0);

        if (!showing && waitingBanners == 0 && pending.Count > 0 && toast != null)
        {
            string next = pending[0];
            pending.RemoveAt(0);
            StartCoroutine(ShowToast(next));
        }
    }

    private IEnumerator ShowToast(string text)
    {
        showing = true;
        toastText.text = text;

        if (audioSource.clip != null)
            audioSource.Play();

        Vector2 hidden = new Vector2(0, 160);
        Vector2 shown = new Vector2(0, -30);

        yield return Slide(hidden, shown);
        yield return new WaitForSecondsRealtime(HoldTime);
        yield return Slide(shown, hidden);

        showing = false;
    }

    private IEnumerator Slide(Vector2 from, Vector2 to)
    {
        float t = 0;
        while (t < SlideTime)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0, 1, t / SlideTime);
            toast.anchoredPosition = Vector2.Lerp(from, to, k);
            yield return null;
        }
        toast.anchoredPosition = to;
    }

    // ---------- Montagem da interface por código ----------

    private void BuildToast(TMP_FontAsset font)
    {
        GameObject canvasObject = new GameObject("Achievement Toast Canvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject panel = new GameObject("Toast", typeof(RectTransform), typeof(Image), typeof(Outline));
        panel.transform.SetParent(canvasObject.transform, false);
        toast = panel.GetComponent<RectTransform>();
        toast.anchorMin = toast.anchorMax = new Vector2(0.5f, 1f);
        toast.pivot = new Vector2(0.5f, 1f);
        toast.sizeDelta = new Vector2(720, 130);
        toast.anchoredPosition = new Vector2(0, 160);

        panel.GetComponent<Image>().color = new Color(0.36f, 0.22f, 0.13f, 0.95f);
        Outline outline = panel.GetComponent<Outline>();
        outline.effectColor = new Color(0.18f, 0.1f, 0.05f, 1f);
        outline.effectDistance = new Vector2(5, -5);

        GameObject textObject = new GameObject("Text", typeof(RectTransform));
        textObject.transform.SetParent(panel.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(20, 10);
        textRect.offsetMax = new Vector2(-20, -10);

        toastText = textObject.AddComponent<TextMeshProUGUI>();
        if (font != null)
            toastText.font = font;
        toastText.fontSize = 44;
        toastText.alignment = TextAlignmentOptions.Center;
        toastText.color = Color.white;
        toastText.raycastTarget = false;
        panel.GetComponent<Image>().raycastTarget = false;
    }

    private void BuildDot()
    {
        GameObject trophy = GameObject.Find("AchievementsButton");
        if (trophy == null)
            return;

        dot = new GameObject("NotificationDot", typeof(RectTransform), typeof(Image));
        dot.transform.SetParent(trophy.transform, false);
        RectTransform rect = dot.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(-12, -12);
        rect.sizeDelta = new Vector2(36, 36);

        Image image = dot.GetComponent<Image>();
        image.sprite = CreateCircleSprite();
        image.raycastTarget = false;

        GameObject mark = new GameObject("Mark", typeof(RectTransform));
        mark.transform.SetParent(dot.transform, false);
        RectTransform markRect = mark.GetComponent<RectTransform>();
        markRect.anchorMin = Vector2.zero;
        markRect.anchorMax = Vector2.one;
        markRect.offsetMin = markRect.offsetMax = Vector2.zero;
        TextMeshProUGUI markText = mark.AddComponent<TextMeshProUGUI>();
        if (toastText != null)
            markText.font = toastText.font;
        markText.text = "!";
        markText.fontSize = 28;
        markText.alignment = TextAlignmentOptions.Center;
        markText.color = Color.white;
        markText.raycastTarget = false;

        dot.SetActive(false);
    }

    // Bolinha vermelha em pixel art (borda mais escura)
    private static Sprite CreateCircleSprite()
    {
        const int size = 16;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;

        Color fill = new Color(0.9f, 0.15f, 0.15f, 1f);
        Color border = new Color(0.5f, 0.05f, 0.05f, 1f);
        Vector2 center = new Vector2((size - 1) / 2f, (size - 1) / 2f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), center);
                Color c = d <= size / 2f - 1.5f ? fill : d <= size / 2f - 0.3f ? border : Color.clear;
                texture.SetPixel(x, y, c);
            }
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
