using UnityEngine;
using TMPro;

public class TutorialHint : MonoBehaviour
{
    [SerializeField] private GameObject hintRoot;      // objeto com texto + seta
    [SerializeField] private float bobAmount = 0.15f;
    [SerializeField] private float bobSpeed = 4f;

    private Vector3 startPos;
    private GameManager gm;

    void Start()
    {
        gm = GameManager.Instance;
        startPos = hintRoot.transform.position;

        // Se o jogador já clicou antes (ex.: save carregado), nem mostra
        if (gm.GetTotalClicks() > 0)
            hintRoot.SetActive(false);
    }

    void Update()
    {
        if (!hintRoot.activeSelf)
            return;

        // Anima a dica subindo e descendo
        float offset = Mathf.Sin(Time.time * bobSpeed) * bobAmount;
        hintRoot.transform.position = startPos + new Vector3(0, offset, 0);

        // Some no primeiro clique
        if (gm.GetTotalClicks() > 0)
            hintRoot.SetActive(false);
    }
}