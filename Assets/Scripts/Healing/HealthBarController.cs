using UnityEngine;
using UnityEngine.UI;

public class HealthBarController : MonoBehaviour
{
    public static HealthBarController current;

    private const float CriticalHealthThreshold = 0.35f;
    private const float CriticalBlinkPeriod = 1f;
    private const float CriticalBlinkMinAlpha = 0.25f;

    private void Awake()
    {
        current = this;
    }

    public void ChangeHealthBar(float amount, Image healthBar, float currentHealth, float maxHealth)
    {
        if (healthBar != null)
        {
            var currentHealth_new = Mathf.Clamp(currentHealth - amount, 0f, maxHealth);
            healthBar.fillAmount = Mathf.Clamp01(currentHealth_new / maxHealth);

            if (healthBar.fillAmount >= 0.85f)
            {
                healthBar.color = Color.white;
            }
            else if (healthBar.fillAmount >= CriticalHealthThreshold)
            {
                healthBar.color = new Color32(226, 141, 118, 255); // #c34141
            }
            else
            {
                healthBar.color = new Color32(255, 0, 0, 255); // #ff0606
            }

            UpdateCriticalBlink(healthBar);
        }
    }

    public static void UpdateCriticalBlink(Image healthBar, bool allowBlinking = true)
    {
        if (healthBar == null) return;

        Color color = healthBar.color;
        color.a = 1f;

        if (allowBlinking && healthBar.isActiveAndEnabled && healthBar.fillAmount < CriticalHealthThreshold)
        {
            float pulse = 0.5f + 0.5f * Mathf.Cos(Time.unscaledTime * 2f * Mathf.PI / CriticalBlinkPeriod);
            color.a = Mathf.Lerp(CriticalBlinkMinAlpha, 1f, pulse);
        }

        healthBar.color = color;
    }
}

