using System.Collections.Generic;
using System.Numerics;
using TMPro;
using UnityEngine;
using Vector3 = UnityEngine.Vector3;
using Quaternion = UnityEngine.Quaternion;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;
    private float lastUpdate;
    private GameObject slimes;
    private BigInteger money = 0;
    private BigInteger maxSlimes = 10;
    private BigInteger powerClick = 1;
    private BigInteger autoClickQuantity = 0;
    private Dictionary<string, GameObject> slimePrefabs;
    private bool firstRareEgg = true;

    // Estatísticas usadas pelas conquistas
    private long totalClicks = 0;
    private BigInteger totalGooEarned = 0;
    private int upgradesBought = 0;
    private int slotsBought = 0;
    private int rareSlimesObtained = 0;
    private int fusionsDone = 0;
    private int fusionsSucceeded = 0;

    [Header("Fusão (Síntese)")]
    [Tooltip("Chance de a fusão gerar um slime especial (0.15 = 15%).")]
    [SerializeField, Range(0f, 1f)] private float fusionRareChance = 0.15f;
    [Tooltip("Chance de a fusão gerar o slime do nível seguinte (0.55 = 55%). O resto é a chance de falhar.")]
    [SerializeField, Range(0f, 1f)] private float fusionUpgradeChance = 0.55f;
    [Tooltip("Custo da fusão = este valor x Goo gerado pelo slime resultante.")]
    [SerializeField] private long fusionCostMultiplier = 50;

    // Slimes comuns em ordem de nível (do que gera menos Goo para o que gera mais)
    private List<GameObject> fusionTiers;

    public enum FusionResult { Evolved, Rare, Failed, NotAllowed }

    // Slimes já descobertos (nome do prefab, ex.: "BlueSlime"). Usado pela enciclopédia.
    private HashSet<string> discoveredSlimes = new HashSet<string>();

    [SerializeField]
    private GameObject[] slimePrefabsList;
    private int quantitySpecialSlime = 3;
    private int quantityLeftToSpecialSlime = 9;

    TMP_Text moneyText;
    TMP_Text quantitySlimesText;
    void Awake()
    {
        Instance = this;
        slimes = GameObject.FindGameObjectWithTag("Slimes");
        moneyText = GameObject.FindGameObjectWithTag("MoneyText").GetComponent<TMP_Text>();
        quantitySlimesText = GameObject.FindGameObjectWithTag("QuantitySlimeText").GetComponent<TMP_Text>();

        slimePrefabs = new Dictionary<string, GameObject>();
        foreach (GameObject slime in slimePrefabsList)
        {
            slimePrefabs.Add(slime.name + "Item", slime);
        }

        fusionTiers = BuildFusionTiers(slimePrefabsList, quantitySpecialSlime);

        // Slimes que já começam no prado (o verde inicial) contam como descobertos
        foreach (Transform child in slimes.transform)
        {
            discoveredSlimes.Add(CleanSlimeName(child.name));
        }
    }

    public BigInteger GetRemainingSlot()
    {
        return maxSlimes - slimes.transform.childCount;
    }

    public void IncreaseSlot()
    {
        maxSlimes += 10;
        slotsBought++;
        UpdateSlimeQuantityText();
    }

    private void UpdateSlimeQuantityText()
    {
        quantitySlimesText.text = "Slimes: " + slimes.transform.childCount + " / " + maxSlimes;
    }

    // Toda criação de slime passa por aqui, para registrar a descoberta
    private GameObject SpawnSlime(GameObject prefab)
    {
        GameObject slime = Instantiate(prefab, slimes.transform);
        discoveredSlimes.Add(prefab.name);
        return slime;
    }

    // "GreenSlime (1)", "GreenSlime(Clone)" ou "Green Slime" -> "GreenSlime"
    private string CleanSlimeName(string name)
    {
        name = name.Replace("(Clone)", "");
        int index = name.IndexOf(" (");
        if (index >= 0)
            name = name.Substring(0, index);
        return name.Replace(" ", "");
    }

    // ---------- Fusão (Síntese) ----------

    // Pega os slimes comuns (tudo depois dos especiais) e ordena pelo Goo gerado.
    // É estático para o script de editor que monta o painel poder usar a mesma regra.
    public static List<GameObject> BuildFusionTiers(GameObject[] list, int specialCount)
    {
        List<GameObject> tiers = new List<GameObject>();
        for (int i = specialCount; i < list.Length; i++)
        {
            if (list[i] != null)
                tiers.Add(list[i]);
        }
        tiers.Sort((a, b) => a.GetComponent<SlimeScript>().GetGooGenerated()
            .CompareTo(b.GetComponent<SlimeScript>().GetGooGenerated()));
        return tiers;
    }

    private int GetTierIndex(GameObject prefab)
    {
        return fusionTiers.FindIndex(t => t.name == prefab.name);
    }

    // Próximo nível. Null quando o slime já está no topo (a evolução vira um especial).
    public GameObject GetNextTier(GameObject prefab)
    {
        int index = GetTierIndex(prefab);
        if (index < 0 || index >= fusionTiers.Count - 1)
            return null;
        return fusionTiers[index + 1];
    }

    public bool IsFusable(GameObject prefab)
    {
        return GetTierIndex(prefab) >= 0;
    }

    public BigInteger GetFusionCost(GameObject prefab)
    {
        GameObject next = GetNextTier(prefab);
        GameObject reference = next != null ? next : slimePrefabsList[0];
        return reference.GetComponent<SlimeScript>().GetGooGenerated() * fusionCostMultiplier;
    }

    public float GetFusionRareChance() { return fusionRareChance; }
    public float GetFusionUpgradeChance() { return fusionUpgradeChance; }

    public int CountSlimes(string slimeName)
    {
        int count = 0;
        foreach (Transform child in slimes.transform)
        {
            if (CleanSlimeName(child.name) == slimeName)
                count++;
        }
        return count;
    }

    // Para não deixar o prado vazio: só funde se sobrar pelo menos 1 slime mesmo se falhar
    public bool HasEnoughSlimesToFuse(GameObject prefab)
    {
        return CountSlimes(prefab.name) >= 2 && slimes.transform.childCount > 2;
    }

    public bool CanFuse(GameObject prefab)
    {
        return IsFusable(prefab) && HasEnoughSlimesToFuse(prefab) && money >= GetFusionCost(prefab);
    }

    public FusionResult FuseSlimes(GameObject prefab, out GameObject resultPrefab)
    {
        resultPrefab = null;
        if (!CanFuse(prefab))
            return FusionResult.NotAllowed;

        money -= GetFusionCost(prefab);
        fusionsDone++;

        GameObject next = GetNextTier(prefab);
        FusionResult result;
        float roll = Random.value;
        bool failed = roll >= fusionRareChance + fusionUpgradeChance;

        // Os dois slimes correm um para o outro e somem
        Vector3 meetingPoint = RemoveSlimes(prefab.name, 2, failed);

        if (roll < fusionRareChance)
        {
            resultPrefab = slimePrefabsList[Random.Range(0, quantitySpecialSlime)];
            result = FusionResult.Rare;
        }
        else if (roll < fusionRareChance + fusionUpgradeChance)
        {
            // No topo da escada, evoluir significa ganhar um especial
            resultPrefab = next != null ? next : slimePrefabsList[Random.Range(0, quantitySpecialSlime)];
            result = next != null ? FusionResult.Evolved : FusionResult.Rare;
        }
        else
        {
            result = FusionResult.Failed;
        }

        if (resultPrefab != null)
        {
            // O slime novo brota no ponto de encontro depois da animação
            GameObject newSlime = SpawnSlime(resultPrefab);
            newSlime.transform.position = meetingPoint;
            newSlime.AddComponent<FusionPop>().Init(FusionAnimationTime);
            fusionsSucceeded++;
            if (result == FusionResult.Rare)
                rareSlimesObtained++;
        }

        StartCoroutine(ShowFusionText(meetingPoint, result));

        UpdateSlimeQuantityText();
        return result;
    }

    private const float FusionAnimationTime = 0.7f;

    // Remove os slimes com a animação de fusão e devolve o ponto onde eles se encontram
    private Vector3 RemoveSlimes(string slimeName, int amount, bool failed)
    {
        List<Transform> toRemove = new List<Transform>();
        foreach (Transform child in slimes.transform)
        {
            if (toRemove.Count >= amount)
                break;
            if (CleanSlimeName(child.name) == slimeName)
                toRemove.Add(child);
        }

        Vector3 meetingPoint = Vector3.zero;
        foreach (Transform t in toRemove)
            meetingPoint += t.position;
        if (toRemove.Count > 0)
            meetingPoint /= toRemove.Count;

        foreach (Transform t in toRemove)
        {
            // Tira do pai para a contagem atualizar na hora; a animação destrói depois
            t.SetParent(null);
            t.gameObject.AddComponent<FusionVanish>().Init(meetingPoint, failed);
        }

        return meetingPoint;
    }

    private System.Collections.IEnumerator ShowFusionText(Vector3 position, FusionResult result)
    {
        yield return new WaitForSeconds(FusionAnimationTime);

        FloatingText prefab = slimePrefabsList.Length > 0
            ? slimePrefabsList[0].GetComponent<SlimeScript>().GetFloatingTextPrefab()
            : null;
        if (prefab == null)
            yield break;

        string text = result == FusionResult.Failed ? "Puf!"
            : result == FusionResult.Rare ? "Raro!!"
            : "Evoluiu!";

        FloatingText ft = Instantiate(prefab, position + Vector3.up * 0.8f, Quaternion.identity);
        ft.Setup(text);
    }

    public int GetFusionsDone() { return fusionsDone; }
    public int GetFusionsSucceeded() { return fusionsSucceeded; }

    public bool IsSlimeDiscovered(string slimeName)
    {
        return discoveredSlimes.Contains(slimeName);
    }

    public void BuySlime(string slimeType)
    {
        SpawnSlime(slimePrefabs[slimeType]);
        UpdateSlimeQuantityText();
    }

    public void OpenRareEgg()
    {
        if (firstRareEgg)
        {
            int specialSlimeIndex = Random.Range(0, quantitySpecialSlime);
            SpawnSlime(slimePrefabsList[specialSlimeIndex]);
            firstRareEgg = false;
            rareSlimesObtained++;
            UpdateSlimeQuantityText();
            return;
        }

        if (quantityLeftToSpecialSlime <= 0)
        {
            int specialSlimeIndex = Random.Range(0, quantitySpecialSlime);
            SpawnSlime(slimePrefabsList[specialSlimeIndex]);
            quantityLeftToSpecialSlime = 9;
            rareSlimesObtained++;
            UpdateSlimeQuantityText();
            return;
        }

        int el = Random.Range(0, slimePrefabsList.Length);

        // Usuario conseguiu um slime especial
        if (el < quantitySpecialSlime)
        {
            quantityLeftToSpecialSlime = 9;
            rareSlimesObtained++;
        }
        else
        {
            quantityLeftToSpecialSlime--;
        }

        SpawnSlime(slimePrefabsList[el]);
        UpdateSlimeQuantityText();
    }

    public BigInteger GetMoneyPerClick(long baseValue)
    {
        return baseValue * powerClick + 2;
    }

    public int getQuantityLeftToSpecialSlime()
    {
        return quantityLeftToSpecialSlime;
    }

    public void updateAutoClick()
    {
        autoClickQuantity++;
        upgradesBought++;
    }

    public void updatePowerClick()
    {
        powerClick *= 2;
        upgradesBought++;
    }

    public BigInteger GetTotalMoney()
    {
        return money;
    }

    public void RemoveMoney(BigInteger amount)
    {
        money -= amount;
    }

    public void AddMoney(BigInteger amount)
    {
        money += amount;
        totalGooEarned += amount;
    }

    public void RegisterClick()
    {
        totalClicks++;
    }

    public long GetTotalClicks()
    {
        return totalClicks;
    }

    public BigInteger GetTotalGooEarned()
    {
        return totalGooEarned;
    }

    public int GetUpgradesBought()
    {
        return upgradesBought;
    }

    public int GetSlotsBought()
    {
        return slotsBought;
    }

    public int GetRareSlimesObtained()
    {
        return rareSlimesObtained;
    }

    public int GetSlimeCount()
    {
        return slimes.transform.childCount;
    }

    public BigInteger GetGooPerSecond()
    {
        if (autoClickQuantity <= 0)
            return 0;

        BigInteger total = 0;
        foreach (Transform child in slimes.transform)
        {
            SlimeScript slime = child.GetComponent<SlimeScript>();
            total += autoClickQuantity * slime.GetGooGenerated();
        }
        return total;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // Avisos de "Conquista desbloqueada!" e bolinha no troféu
        gameObject.AddComponent<AchievementNotifier>();
    }

    // Update is called once per frame
    void Update()
    {
        // Do it when buy auto farm
        if (autoClickQuantity > 0)
        {
            if (Time.time - lastUpdate >= 1f)
            {
                AddMoney(GetGooPerSecond());
                lastUpdate = Time.time;
            }
        }

        string perSecond = autoClickQuantity > 0 ? " (+" + GetGooPerSecond() + "/s)" : "";
        moneyText.text = "Goo: " + money + perSecond;
    }
}