using UnityEngine;
using UnityEngine.UI;
using System.Collections;

// Red screen flash when the player is hit.
// FIXES:
//  - Flash now uses real (unscaled) time. Before, if the player died during a flash,
//    Time.timeScale = 0 froze the coroutine and the screen stayed red forever.
//  - The red overlay can never block clicks on buttons (Raycast Target forced off).
//  - Smooth fade-out instead of an instant cut.
public class DamageScreenEffect : MonoBehaviour
{
    public Image damageImage;
    public float flashDuration = 0.25f;
    public float fadeOutDuration = 0.35f;
    public float maximumAlpha = 0.55f;

    private Coroutine flashCoroutine;

    void Start()
    {
        if (damageImage == null)
            damageImage = GetComponent<Image>();

        if (damageImage != null)
        {
            damageImage.raycastTarget = false;
            SetAlpha(0f);
        }
    }

    public void FlashRed()
    {
        if (damageImage == null) return;

        if (flashCoroutine != null)
            StopCoroutine(flashCoroutine);

        flashCoroutine = StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        SetAlpha(maximumAlpha);

        yield return new WaitForSecondsRealtime(flashDuration);

        float t = 0f;
        while (t < fadeOutDuration)
        {
            t += Time.unscaledDeltaTime;
            SetAlpha(Mathf.Lerp(maximumAlpha, 0f, t / fadeOutDuration));
            yield return null;
        }

        SetAlpha(0f);
        flashCoroutine = null;
    }

    private void SetAlpha(float a)
    {
        Color color = damageImage.color;
        color.a = a;
        damageImage.color = color;
    }
}
