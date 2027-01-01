using UnityEngine;
using UnityEngine.UI;
using Raatiya.Horror;
using Raatiya.Player;

namespace Raatiya.UI
{
    /// <summary>
    /// Manages all Season 1 prototype HUD elements:
    /// - Health bar & numeric readout
    /// - Torch battery bar & charging indicator
    /// - Ghanti countdown timer
    /// - 4-second Intro title + rule banner
    /// - 5-second "GHANTI BAJI... JAWAB MAT DENA" warning banner
    /// - Damage red flash overlay, diya safe badge, ghost frozen hint
    /// - Button toggle visual highlights & death respawn panel
    /// </summary>
    public class GameHUD : MonoBehaviour
    {
        [Header("Gameplay References")]
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private TorchController playerTorch;
        [SerializeField] private MobileInput mobileInput;
        [SerializeField] private GhantiEventManager ghantiManager;
        [SerializeField] private GhostAI ghostAI;

        [Header("Bars & Status Text")]
        [SerializeField] private Image healthFillImage;
        [SerializeField] private Text healthValueText;
        [SerializeField] private Image batteryFillImage;
        [SerializeField] private Text batteryValueText;
        [SerializeField] private Text ghantiTimerText;
        [SerializeField] private Text diyaSafeText;
        [SerializeField] private Text ghostFrozenText;

        [Header("Intro Banner (4 seconds)")]
        [SerializeField] private CanvasGroup introGroup;
        [SerializeField] private float introDisplaySeconds = 4f;

        [Header("Ghanti Alert Banner (5 seconds)")]
        [SerializeField] private CanvasGroup ghantiAlertGroup;
        [SerializeField] private Text ghantiAlertText;

        [Header("Damage Flash & Death Panel")]
        [SerializeField] private Image damageFlashImage;
        [SerializeField] private GameObject deathPanel;

        [Header("Action Button Visuals")]
        [SerializeField] private Image torchButtonImage;
        [SerializeField] private Image runButtonImage;
        [SerializeField] private Image crouchButtonImage;
        [SerializeField] private Text torchButtonLabel;

        private float _introTimer;
        private float _ghantiAlertTimer;
        private float _damageFlashAlpha;

        private static readonly Color BtnDefaultColor = new Color(0.10f, 0.11f, 0.15f, 0.78f);
        private static readonly Color TorchOnColor = new Color(0.82f, 0.62f, 0.14f, 0.88f);
        private static readonly Color ActiveToggleColor = new Color(0.58f, 0.16f, 0.16f, 0.88f);
        private static readonly Color BatteryNormalColor = new Color(0.95f, 0.76f, 0.22f, 1f);
        private static readonly Color BatteryLowColor = new Color(0.92f, 0.24f, 0.20f, 1f);
        private static readonly Color BatteryChargeColor = new Color(0.42f, 0.92f, 0.56f, 1f);

        private void Awake()
        {
            _introTimer = introDisplaySeconds;
            if (introGroup != null)
            {
                introGroup.alpha = 1f;
                introGroup.gameObject.SetActive(true);
            }
            if (ghantiAlertGroup != null)
            {
                ghantiAlertGroup.alpha = 0f;
                ghantiAlertGroup.gameObject.SetActive(false);
            }
            if (damageFlashImage != null)
            {
                Color c = damageFlashImage.color;
                c.a = 0f;
                damageFlashImage.color = c;
            }
            if (deathPanel != null)
            {
                deathPanel.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (playerHealth != null)
            {
                playerHealth.OnDamaged += HandlePlayerDamaged;
                playerHealth.OnDied += HandlePlayerDied;
                playerHealth.OnRespawned += HandlePlayerRespawned;
            }
            if (ghantiManager != null)
            {
                ghantiManager.OnGhantiRang += HandleGhantiRang;
            }
        }

        private void OnDisable()
        {
            if (playerHealth != null)
            {
                playerHealth.OnDamaged -= HandlePlayerDamaged;
                playerHealth.OnDied -= HandlePlayerDied;
                playerHealth.OnRespawned -= HandlePlayerRespawned;
            }
            if (ghantiManager != null)
            {
                ghantiManager.OnGhantiRang -= HandleGhantiRang;
            }
        }

        private void Update()
        {
            UpdateHealthUI();
            UpdateBatteryUI();
            UpdateGhantiTimerUI();
            UpdateIntroBanner();
            UpdateGhantiAlertBanner();
            UpdateDamageFlash();
            UpdateButtonHighlights();
            UpdateContextHints();
        }

        private void UpdateHealthUI()
        {
            if (playerHealth == null) return;
            float norm = playerHealth.HealthNormalized;
            if (healthFillImage != null)
            {
                healthFillImage.fillAmount = norm;
            }
            if (healthValueText != null)
            {
                healthValueText.text = $"HP  {Mathf.CeilToInt(playerHealth.CurrentHealth)}";
            }
        }

        private void UpdateBatteryUI()
        {
            if (playerTorch == null) return;
            float pct = playerTorch.BatteryPercent;

            if (batteryFillImage != null)
            {
                batteryFillImage.fillAmount = pct;
                if (playerTorch.IsRecharging)
                {
                    batteryFillImage.color = BatteryChargeColor;
                }
                else if (pct < 0.2f)
                {
                    batteryFillImage.color = BatteryLowColor;
                }
                else
                {
                    batteryFillImage.color = BatteryNormalColor;
                }
            }

            if (batteryValueText != null)
            {
                string suffix = playerTorch.IsRecharging ? "  (+)" : "";
                batteryValueText.text = $"TORCH  {Mathf.RoundToInt(pct * 100f)}%{suffix}";
            }
        }

        private void UpdateGhantiTimerUI()
        {
            if (ghantiManager == null || ghantiTimerText == null) return;

            if (ghantiManager.IsEventActive)
            {
                ghantiTimerText.text = "GHANTI BAJ RAHI HAI!";
                ghantiTimerText.color = new Color(1f, 0.34f, 0.30f, 1f);
            }
            else
            {
                int totalSec = Mathf.Max(0, Mathf.CeilToInt(ghantiManager.TimeRemaining));
                int mins = totalSec / 60;
                int secs = totalSec % 60;
                ghantiTimerText.text = $"AGLI GHANTI  {mins:00}:{secs:00}";
                ghantiTimerText.color = totalSec <= 10
                    ? new Color(1f, 0.45f, 0.32f, 1f)
                    : new Color(0.95f, 0.88f, 0.72f, 1f);
            }
        }

        private void UpdateIntroBanner()
        {
            if (introGroup == null || !introGroup.gameObject.activeSelf) return;

            _introTimer -= Time.deltaTime;
            if (_introTimer <= 0f)
            {
                introGroup.alpha = 0f;
                introGroup.gameObject.SetActive(false);
            }
            else if (_introTimer < 0.8f)
            {
                introGroup.alpha = Mathf.Clamp01(_introTimer / 0.8f);
            }
        }

        private void UpdateGhantiAlertBanner()
        {
            if (ghantiAlertGroup == null || !ghantiAlertGroup.gameObject.activeSelf) return;

            _ghantiAlertTimer -= Time.deltaTime;
            if (_ghantiAlertTimer <= 0f)
            {
                ghantiAlertGroup.alpha = 0f;
                ghantiAlertGroup.gameObject.SetActive(false);
            }
            else
            {
                // Subtle eerie pulse while visible, then fade in last 0.8s
                float pulse = 0.84f + 0.16f * Mathf.Sin(Time.time * 10f);
                float fadeOut = _ghantiAlertTimer < 0.8f ? Mathf.Clamp01(_ghantiAlertTimer / 0.8f) : 1f;
                ghantiAlertGroup.alpha = pulse * fadeOut;
            }
        }

        private void UpdateDamageFlash()
        {
            if (damageFlashImage == null) return;
            if (_damageFlashAlpha > 0f)
            {
                _damageFlashAlpha = Mathf.Max(0f, _damageFlashAlpha - Time.deltaTime * 1.45f);
                Color c = damageFlashImage.color;
                c.a = _damageFlashAlpha;
                damageFlashImage.color = c;
            }
        }

        private void UpdateButtonHighlights()
        {
            if (torchButtonImage != null && playerTorch != null)
            {
                torchButtonImage.color = playerTorch.IsTorchOn ? TorchOnColor : BtnDefaultColor;
            }
            if (torchButtonLabel != null && playerTorch != null)
            {
                torchButtonLabel.text = playerTorch.IsTorchOn ? "TORCH\nON" : "TORCH\nOFF";
            }
            if (runButtonImage != null && mobileInput != null)
            {
                runButtonImage.color = mobileInput.IsRunToggled ? ActiveToggleColor : BtnDefaultColor;
            }
            if (crouchButtonImage != null && mobileInput != null)
            {
                crouchButtonImage.color = mobileInput.IsCrouching ? ActiveToggleColor : BtnDefaultColor;
            }
        }

        private void UpdateContextHints()
        {
            if (diyaSafeText != null && playerHealth != null)
            {
                diyaSafeText.enabled = playerHealth.IsNearDiya;
            }

            if (ghostFrozenText != null && ghostAI != null)
            {
                ghostFrozenText.enabled = ghostAI.IsFrozen;
            }
        }

        private void HandlePlayerDamaged(float amount)
        {
            _damageFlashAlpha = 0.62f;
        }

        private void HandlePlayerDied()
        {
            if (deathPanel != null)
            {
                deathPanel.SetActive(true);
            }
        }

        private void HandlePlayerRespawned()
        {
            if (deathPanel != null)
            {
                deathPanel.SetActive(false);
            }
            _damageFlashAlpha = 0f;
            if (damageFlashImage != null)
            {
                Color c = damageFlashImage.color;
                c.a = 0f;
                damageFlashImage.color = c;
            }
        }

        private void HandleGhantiRang(float duration)
        {
            _ghantiAlertTimer = duration;
            if (ghantiAlertGroup != null)
            {
                ghantiAlertGroup.gameObject.SetActive(true);
                ghantiAlertGroup.alpha = 1f;
            }
            if (ghantiAlertText != null)
            {
                ghantiAlertText.text = "GHANTI BAJI... JAWAB MAT DENA";
            }
        }

        public void OnRetryButtonClicked()
        {
            if (playerHealth != null)
            {
                playerHealth.Respawn();
            }
        }

        public void ConfigureReferences(
            PlayerHealth healthRef,
            TorchController torchRef,
            MobileInput inputRef,
            GhantiEventManager ghantiRef,
            GhostAI ghostRef)
        {
            playerHealth = healthRef;
            playerTorch = torchRef;
            mobileInput = inputRef;
            ghantiManager = ghantiRef;
            ghostAI = ghostRef;
        }

        public void ConfigureWidgets(
            Image hpFill,
            Text hpText,
            Image batFill,
            Text batText,
            Text timerText,
            Text diyaText,
            Text frozenText,
            CanvasGroup intro,
            CanvasGroup alertGroup,
            Text alertText,
            Image flashImg,
            GameObject deathGo,
            Image torchBtnImg,
            Image runBtnImg,
            Image crouchBtnImg,
            Text torchBtnText)
        {
            healthFillImage = hpFill;
            healthValueText = hpText;
            batteryFillImage = batFill;
            batteryValueText = batText;
            ghantiTimerText = timerText;
            diyaSafeText = diyaText;
            ghostFrozenText = frozenText;
            introGroup = intro;
            ghantiAlertGroup = alertGroup;
            ghantiAlertText = alertText;
            damageFlashImage = flashImg;
            deathPanel = deathGo;
            torchButtonImage = torchBtnImg;
            runButtonImage = runBtnImg;
            crouchButtonImage = crouchBtnImg;
            torchButtonLabel = torchBtnText;
        }
    }
}
