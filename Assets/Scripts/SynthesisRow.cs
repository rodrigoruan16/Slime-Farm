using System.Numerics;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Uma linha do painel de Síntese. Funde 2 slimes do mesmo tipo:
// pode evoluir para o próximo nível, virar um slime raro ou falhar (perde os dois).
// Vai no objeto raiz de cada linha (mesma estrutura do EncyclopediaItem:
// Icon, NameText, DescriptionText e GetButton).
public class SynthesisRow : MonoBehaviour
{
    [SerializeField] private GameObject slimePrefab;   // prefab em Assets/Characters
    [SerializeField] private string displayName;
    [SerializeField] private Sprite lockedSprite;       // silhueta

    [Tooltip("Por quantos segundos a mensagem de resultado fica na tela.")]
    [SerializeField] private float resultMessageTime = 3f;

    [Tooltip("Fecha o painel ao fundir, para o jogador ver a animação no prado.")]
    [SerializeField] private bool closePanelOnFuse = true;

    private Image icon;
    private TMP_Text nameText;
    private TMP_Text descriptionText;
    private Button fuseButton;
    private Image fuseButtonBackground;
    private TMP_Text fuseButtonText;
    private AudioSource audioSource;
    private GameManager gm;
    private Sprite revealedSprite;

    private Color activeColor = Color.white;
    private Color inactiveColor = Color.gray;
    private Color successColor = new Color(0.15f, 0.55f, 0.15f);
    private Color failColor = new Color(0.7f, 0.15f, 0.15f);
    private Color normalTextColor;

    private float messageUntil = 0f;

    // Usado pelo script de editor que monta o painel
    public void Setup(GameObject prefab, string name, Sprite locked)
    {
        slimePrefab = prefab;
        displayName = name;
        lockedSprite = locked;
    }

    public GameObject GetSlimePrefab() { return slimePrefab; }

    private void Awake()
    {
        icon = transform.Find("Icon").GetComponent<Image>();
        nameText = transform.Find("NameText").GetComponent<TMP_Text>();
        descriptionText = transform.Find("DescriptionText").GetComponent<TMP_Text>();

        Transform buttonTransform = transform.Find("GetButton");
        fuseButton = buttonTransform.GetComponent<Button>();
        fuseButtonBackground = buttonTransform.GetComponent<Image>();
        fuseButtonText = buttonTransform.GetChild(0).GetComponent<TMP_Text>();

        audioSource = GetComponent<AudioSource>();
        normalTextColor = descriptionText.color;

        if (slimePrefab != null)
        {
            SpriteRenderer sr = slimePrefab.GetComponent<SpriteRenderer>();
            if (sr != null)
                revealedSprite = sr.sprite;
        }

        fuseButton.onClick.AddListener(Fuse);
    }

    private void Start()
    {
        gm = GameManager.Instance;
    }

    private void Update()
    {
        if (gm == null || slimePrefab == null)
            return;

        bool discovered = gm.IsSlimeDiscovered(slimePrefab.name);
        int count = gm.CountSlimes(slimePrefab.name);
        BigInteger cost = gm.GetFusionCost(slimePrefab);

        icon.sprite = discovered ? revealedSprite : lockedSprite;
        SetText(nameText, discovered ? displayName.Trim() + "  x" + count : "???");

        if (Time.time >= messageUntil)
        {
            descriptionText.color = normalTextColor;
            SetText(descriptionText, BuildDescription(discovered, count));
        }

        bool canFuse = discovered && gm.CanFuse(slimePrefab);
        fuseButton.interactable = canFuse;
        fuseButtonBackground.color = canFuse ? activeColor : inactiveColor;
        SetText(fuseButtonText, "Fundir " + cost + " Goo");
    }

    private string BuildDescription(bool discovered, int count)
    {
        if (!discovered)
            return "Descubra este slime para poder fundi-lo.";

        int rare = Mathf.RoundToInt(gm.GetFusionRareChance() * 100);
        int up = Mathf.RoundToInt(gm.GetFusionUpgradeChance() * 100);
        int fail = Mathf.Max(0, 100 - rare - up);

        GameObject next = gm.GetNextTier(slimePrefab);
        string target = next != null ? GetSlimeName(next) : "um slime especial";

        string chances = "Evoluir " + up + "%  |  Raro " + rare + "%  |  Falhar " + fail + "%";

        if (count >= 2 && !gm.HasEnoughSlimesToFuse(slimePrefab))
            return "Tenha mais slimes no prado para não ficar sem nenhum.\n" + chances;

        return "2x " + displayName.Trim() + " -> " + target + "\n" + chances;
    }

    private void Fuse()
    {
        GameManager.FusionResult result = gm.FuseSlimes(slimePrefab, out GameObject resultPrefab);

        string header, headerColor, body;
        switch (result)
        {
            case GameManager.FusionResult.Evolved:
                ShowMessage("Sucesso! Nasceu um " + GetSlimeName(resultPrefab) + "!", successColor);
                header = "Fusão bem-sucedida!"; headerColor = "#8CFF7A";
                body = "Nasceu um " + GetSlimeName(resultPrefab) + "!";
                break;
            case GameManager.FusionResult.Rare:
                ShowMessage("Incrível! Nasceu um slime raro: " + GetSlimeName(resultPrefab) + "!", successColor);
                header = "Fusão rara!!"; headerColor = "#FFD54A";
                body = "Nasceu um " + GetSlimeName(resultPrefab) + "!";
                break;
            case GameManager.FusionResult.Failed:
                ShowMessage("A fusão falhou... os dois slimes se perderam.", failColor);
                header = "A fusão falhou..."; headerColor = "#FF7A7A";
                body = "Os dois slimes se perderam.";
                break;
            default:
                return;
        }

        // Com o painel fechando, o som sai pelo banner (o AudioSource da linha seria desligado junto)
        if (audioSource != null && !closePanelOnFuse)
            audioSource.Play();

        if (closePanelOnFuse)
        {
            // Banner no topo depois da animação (o painel some para o jogador ver o prado)
            if (AchievementNotifier.Instance != null)
                AchievementNotifier.Instance.ShowBanner(header, headerColor, body, GameManager.FusionAnimationTime);
            ClosePanel();
        }
    }

    private void ClosePanel()
    {
        Transform t = transform;
        while (t != null && t.name != "SynthesisPanel")
            t = t.parent;
        if (t != null)
            t.gameObject.SetActive(false);
    }

    private void ShowMessage(string message, Color color)
    {
        descriptionText.text = message;
        descriptionText.color = color;
        messageUntil = Time.time + resultMessageTime;
    }

    private void SetText(TMP_Text text, string value)
    {
        if (text.text != value)
            text.text = value;
    }

    // Nome bonito do slime: usa o que está configurado nas linhas da Síntese
    // ou na Enciclopédia; se não achar, usa o nome do prefab.
    private static string GetSlimeName(GameObject prefab)
    {
        foreach (SynthesisRow row in FindObjectsByType<SynthesisRow>(FindObjectsInactive.Include))
        {
            if (row.slimePrefab != null && row.slimePrefab.name == prefab.name && !string.IsNullOrEmpty(row.displayName))
                return row.displayName.Trim();
        }

        foreach (EncyclopediaEntry entry in FindObjectsByType<EncyclopediaEntry>(FindObjectsInactive.Include))
        {
            if (entry.GetSlimePrefab() != null && entry.GetSlimePrefab().name == prefab.name)
                return entry.GetDisplayName().Trim();
        }

        return prefab.name;
    }
}
