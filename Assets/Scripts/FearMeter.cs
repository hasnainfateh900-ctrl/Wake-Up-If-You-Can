using UnityEngine;
using UnityEngine.UI;
using TMPro;

// NEW. The player's FEAR level (0-100).
// - Rises while the Keeper is close, and in big jumps when a fear shard hits.
// - Slowly calms down when the Keeper is far away.
// - The screen darkens at the edges as fear grows; the heartbeat also speeds up.
// - At 100 the fear "swallows" the player and the dream restarts.
// Created at runtime by DreamRules (no scene setup needed). Builds its own bar under health.
public class FearMeter : MonoBehaviour
{
    public static FearMeter Instance { get; private set; }

    public float maxFear = 100f;
    public float proximityRange = 8f;
    public float proximityFearPerSecond = 6f;
    public float calmPerSecond = 4f;

    public float Fear { get; private set; }
    public float Fear01 { get { return maxFear > 0f ? Fear / maxFear : 0f; } }

    private Transform keeper;
    private Behaviour playerMovement;
    private GameOverManager gameOver;
    private RectTransform fill;
    private Image vignette;
    private Image flash;
    private GameObject barRoot;
    private bool swallowed;
    private float flashAlpha;

    private KeeperChase[] allKeepers;
    private float nextKeeperRefresh;

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        KeeperChase chase = FindFirstObjectByType<KeeperChase>();
        if (chase != null) keeper = chase.transform;
        allKeepers = FindObjectsByType<KeeperChase>(FindObjectsSortMode.None);
        playerMovement = GetComponent<ThirdPersonDreamController>();
        gameOver = FindFirstObjectByType<GameOverManager>();
        BuildUI();
    }

    public void AddFear(float amount)
    {
        if (swallowed) return;
        Fear = Mathf.Clamp(Fear + amount, 0f, maxFear);
        if (amount > 5f) flashAlpha = 0.45f;
        if (Fear >= maxFear) Swallow();
    }

    void Update()
    {
        bool active = !swallowed && Time.timeScale > 0f && (playerMovement == null || playerMovement.enabled);
        if (barRoot != null) barRoot.SetActive(playerMovement == null || playerMovement.enabled || Fear > 0f);

        if (active)
        {
            // v10: any Keeper counts (two in Dream II, four in Dream III - even the hidden one)
            if (Time.time >= nextKeeperRefresh)
            {
                allKeepers = FindObjectsByType<KeeperChase>(FindObjectsSortMode.None);
                nextKeeperRefresh = Time.time + 2f;
            }
            bool keeperNear = keeper != null && keeper.gameObject.activeInHierarchy &&
                              Vector3.Distance(transform.position, keeper.position) <= proximityRange;
            if (!keeperNear && allKeepers != null)
                foreach (KeeperChase k in allKeepers)
                    if (k != null && k.gameObject.activeInHierarchy &&
                        Vector3.Distance(transform.position, k.transform.position) <= proximityRange)
                    { keeperNear = true; break; }
            if (keeperNear)
                AddFear(proximityFearPerSecond * Time.deltaTime);
            else
                Fear = Mathf.Max(0f, Fear - calmPerSecond * Time.deltaTime);
        }

        if (fill != null) fill.anchorMax = new Vector2(Fear01, 1f);
        if (vignette != null) vignette.color = new Color(0.07f, 0.02f, 0.12f, Mathf.Pow(Fear01, 1.6f) * 0.6f);
        flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, Time.unscaledDeltaTime * 1.2f);
        if (flash != null) flash.color = new Color(0.45f, 0.2f, 0.85f, flashAlpha);
    }

    void Swallow()
    {
        swallowed = true;
        ProceduralSfx.Play2D("sting", 0.9f);
        if (gameOver != null)
            gameOver.ShowGameOver("YOUR FEAR SWALLOWED YOU...\nTHE DREAM RESTARTS");
    }

    void BuildUI()
    {
        Canvas canvas = RuntimeUI.CreateCanvas("FearUI", 5);

        // edge darkening and hit flash (full screen, never block clicks)
        vignette = RuntimeUI.Box("FearVignette", canvas.transform, new Color(0, 0, 0, 0));
        RuntimeUI.Fill(vignette.rectTransform);
        flash = RuntimeUI.Box("FearFlash", canvas.transform, new Color(0, 0, 0, 0));
        RuntimeUI.Fill(flash.rectTransform);

        // bar under the health bar (top right)
        RectTransform root = RuntimeUI.Rect("FearBar", canvas.transform);
        RuntimeUI.Place(root, new Vector2(1f, 1f), new Vector2(-100, -122), new Vector2(250, 22));
        barRoot = root.gameObject;
        Image bg = RuntimeUI.Box("Back", root, new Color(0f, 0f, 0f, 0.55f));
        RuntimeUI.Fill(bg.rectTransform);
        Image f = RuntimeUI.Box("Fill", root, new Color(0.55f, 0.3f, 0.95f, 1f));
        fill = f.rectTransform;
        RuntimeUI.Stretch(fill, Vector2.zero, new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
        TextMeshProUGUI label = RuntimeUI.Text("Label", root, "FEAR", 24, new Color(0.85f, 0.78f, 1f, 1f), TextAlignmentOptions.Right);
        RuntimeUI.Stretch(label.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(-90, -4), new Vector2(-10, 4));
    }
}
