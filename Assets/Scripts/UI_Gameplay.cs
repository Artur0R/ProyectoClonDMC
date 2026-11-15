using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UI_Gameplay : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private PlayerStats stats;

    [Header("Vida")]
    [SerializeField] private Transform healthBarContainer;
    [SerializeField] private Image healthSegmentPrefab;
    [SerializeField] private Color healthFullColor = Color.green;
    [SerializeField] private Color healthEmptyColor = new Color(0.2f, 0.2f, 0.2f, 1f);

    [Header("Orbes")]
    [SerializeField] private TMP_Text orbsText;
    [SerializeField] private string orbsFormat = "{0}";

    private readonly List<Image> healthSegments = new();
    private bool subscribed = false;

    private void Awake()
    {
        if (stats == null)
            stats = FindFirstObjectByType<PlayerStats>();
    }

    private void OnEnable()
    {
        TrySubscribe();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void TrySubscribe()
    {
        if (subscribed) return;
        if (stats == null) return;

        stats.OnHealthChanged += HandleHealthChanged;
        stats.OnCoinsChanged += HandleCoinsChanged;
        stats.OnHealthUpgraded += HandleHealthUpgraded;
        subscribed = true;

        HandleHealthChanged(stats.CurrentHealth, stats.MaxHealth);
        HandleCoinsChanged(stats.CurrentCoins);
    }

    private void Unsubscribe()
    {
        if (!subscribed) return;
        if (stats == null) return;

        stats.OnHealthChanged -= HandleHealthChanged;
        stats.OnCoinsChanged -= HandleCoinsChanged;
        stats.OnHealthUpgraded -= HandleHealthUpgraded;
        subscribed = false;
    }

    private void HandleHealthChanged(int current, int max)
    {
        int healthPerSegment = stats.HealthPerSegment;
        if (healthPerSegment <= 0) return;

        int totalSegments = Mathf.CeilToInt((float)max / healthPerSegment);
        EnsureSegmentCount(totalSegments);

        for (int i = 0; i < totalSegments; i++)
        {
            int segmentStart = i * healthPerSegment;
            int healthInSegment = Mathf.Clamp(current - segmentStart, 0, healthPerSegment);
            float fill = (float)healthInSegment / healthPerSegment;

            Image seg = healthSegments[i];
            seg.fillAmount = fill;
            seg.color = Color.Lerp(healthEmptyColor, healthFullColor, fill);
        }
    }

    private void HandleCoinsChanged(int coins)
    {
        if (orbsText == null) return;
        orbsText.text = string.Format(orbsFormat, coins);
    }

    private void HandleHealthUpgraded()
    {
        HandleHealthChanged(stats.CurrentHealth, stats.MaxHealth);
    }

    private void EnsureSegmentCount(int count)
    {
        while (healthSegments.Count < count)
        {
            Image seg = Instantiate(healthSegmentPrefab, healthBarContainer);
            seg.type = Image.Type.Filled;
            seg.fillMethod = Image.FillMethod.Horizontal;
            seg.fillOrigin = (int)Image.OriginHorizontal.Left;
            healthSegments.Add(seg);
        }

        while (healthSegments.Count > count)
        {
            int last = healthSegments.Count - 1;
            Destroy(healthSegments[last].gameObject);
            healthSegments.RemoveAt(last);
        }
    }
}