using System.Numerics;
using UnityEngine;

public class SlimeScript : MonoBehaviour
{
    private float last_move;
    private Rigidbody2D _rb;
    private SpriteRenderer spriteRenderer;
    private bool right_direction = true;
    private GameManager gm;

    private AudioSource audioSource;

    [SerializeField]
    private long gooGenerated;

    [SerializeField]
    private FloatingText floatingTextPrefab;

    void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        audioSource = GetComponent<AudioSource>();
    }

    public long GetGooGenerated()
    {
        return gooGenerated;
    }

    public FloatingText GetFloatingTextPrefab()
    {
        return floatingTextPrefab;
    }

    private void OnMouseDown()
    {
        BigInteger money = gm.GetMoneyPerClick(gooGenerated);

        gm.RegisterClick();
        gm.AddMoney(money);
        audioSource.Play();

        if (floatingTextPrefab != null)
        {
            UnityEngine.Vector3 spawnPos = transform.position + new UnityEngine.Vector3(Random.Range(-0.3f, 0.3f), 0.5f, 0);
            FloatingText ft = Instantiate(floatingTextPrefab, spawnPos, UnityEngine.Quaternion.identity);
            ft.Setup("+" + money);
        }
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        gm = GameManager.Instance;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.transform.tag == "Wall")
            right_direction = !right_direction;
    }

    void Action()
    {
        spriteRenderer.flipX = !right_direction;
        _rb.linearVelocity = new UnityEngine.Vector2((right_direction ? 1 : -1) * Random.Range(1f, 2f), _rb.linearVelocity.y);
    }

    void FixedUpdate()
    {
        Action();
    }

    // Update is called once per frame
    void Update()
    {

    }
}