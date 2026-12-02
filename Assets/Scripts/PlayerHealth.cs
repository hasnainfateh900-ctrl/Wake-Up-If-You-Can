using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Player health, health bar and heartbeat audio.
// FIXES:
//  - If Game Over Manager was left empty, the player hit 0 health and nothing happened
//    (game kept running). It now finds the GameOverManager automatically.
//  - A missing heartbeat AudioSource was a red error; it is now a warning, since the game
//    works fine without it.
//  - Added IsDead so other scripts (e.g. the Keeper) can check it.
//  - NEW: the heartbeat also speeds up with FEAR, not only with low health.
public class PlayerHealth : MonoBehaviour
{
    [Header("Health")]
    public float maxHealth = 100f;
    public float currentHealth = 100f;

    [Header("UI")]
    public Slider healthSlider;
    public TextMeshProUGUI healthText;

    [Header("Heartbeat")]
    public AudioSource heartbeatSource;
    public float normalPitch = 0.8f;
    public float criticalPitch = 1.6f;
    public float normalVolume = 0.25f;
    public float criticalVolume = 0.7f;

    [Header("Game Over")]
    public GameOverManager gameOverManager;

    private bool isDead = false;
    public bool IsDead { get { return isDead; } }

    void Start()
    {
        currentHealth = maxHealth;

        if (gameOverManager == null)
            gameOverManager = FindFirstObjectByType<GameOverManager>();

        if (heartbeatSource == null)
            heartbeatSource = GetComponent<AudioSource>();

        if (heartbeatSource != null)
        {
            heartbeatSource.loop = true;
            heartbeatSource.pitch = normalPitch;
            heartbeatSource.volume = normalVolume;
            heartbeatSource.Play();
        }
        else
        {
            Debug.LogWarning("PlayerHealth: no heartbeat AudioSource assigned.");
        }

        UpdateHealthUI();
    }

    void Update()
    {
        UpdateHeartbeat();
    }

    public void TakeDamage(float damage)
    {
        if (isDead) return;

        currentHealth = Mathf.Clamp(currentHealth - damage, 0f, maxHealth);
        UpdateHealthUI();
        ChaseFX.Kick(0.35f);   // camera jolt when you get hit

        if (currentHealth <= 0f)
        {
            isDead = true;

            if (heartbeatSource != null)
                heartbeatSource.Stop();

            if (gameOverManager != null)
                gameOverManager.ShowGameOver();
            else
                Debug.LogError("PlayerHealth: no GameOverManager in the scene.");
        }
    }

    void UpdateHeartbeat()
    {
        if (heartbeatSource == null || isDead || maxHealth <= 0f) return;

        float danger = 1f - (currentHealth / maxHealth);
        if (FearMeter.Instance != null) danger = Mathf.Max(danger, FearMeter.Instance.Fear01);
        float chase = ChaseFX.Intensity;                      // 0..1 while the Keeper hunts you
        danger = Mathf.Max(danger, chase);
        float pitch = Mathf.Lerp(normalPitch, criticalPitch + 0.55f * chase, danger);
        if (chase > 0.6f)                                      // palpitations: an uneven, racing beat
            pitch += (Mathf.PerlinNoise(Time.time * 1.7f, 0.3f) - 0.5f) * 0.35f * chase;
        heartbeatSource.pitch = pitch;
        heartbeatSource.volume = Mathf.Lerp(normalVolume, Mathf.Max(criticalVolume, 0.9f * chase), danger);
    }

    void UpdateHealthUI()
    {
        if (healthSlider != null)
        {
            healthSlider.maxValue = maxHealth;
            healthSlider.value = currentHealth;
        }

        if (healthText != null)
            healthText.text = Mathf.CeilToInt(currentHealth) + " / " + Mathf.CeilToInt(maxHealth);
    }
}
