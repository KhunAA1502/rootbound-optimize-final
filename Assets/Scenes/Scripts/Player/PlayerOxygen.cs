using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal; // ใช้สำหรับ URP

/// <summary>
/// จัดการค่าออกซิเจนของผู้เล่น การลด/ฟื้นฟูออกซิเจนตาม Safe Zone และเอฟเฟกต์มืด/ขอบดำบน Global Volume
/// </summary>
public class PlayerOxygen : MonoBehaviour
{
    [Header("Oxygen Settings")]
    [SerializeField]
    private int maxOxygen = 100;
    [SerializeField]
    private int currentOxygen = 100;

    [Header("Drain / Regen")]
    [SerializeField]
    private int drainPerTick = 5;
    [SerializeField]
    private float drainTickInterval = 1f;
    [SerializeField]
    private int regenPerTick = 10;
    [SerializeField]
    private float regenTickInterval = 0.5f;

    [Header("Oxygen Healing Audio")]
    [SerializeField]
    private AudioClip oxygenHealingClip;
    [SerializeField, Range(0f, 1f)]
    private float oxygenHealingVolume = 1f;

    [Header("Low Oxygen Audio")]
    [SerializeField]
    private AudioClip lowOxygenPantingClip;
    [SerializeField, Min(0)]
    private int lowOxygenPantingThreshold = 50;
    [SerializeField]
    private AudioClip criticalOxygenHeartbeatClip;
    [SerializeField, Min(0)]
    private int criticalOxygenThreshold = 20;
    [SerializeField, Range(0f, 1f)]
    private float pantingVolumeDuringHeartbeat = 0.35f;
    private AudioSource lowOxygenAudioSource;
    private AudioSource criticalOxygenAudioSource;
    private AudioSource oxygenHealingAudioSource;
    private float lowOxygenAudioDefaultVolume = 1f;
    private bool lowOxygenAudioEnabled = true;

    [Header("Critical Oxygen Movement")]
    [SerializeField, Range(0.1f, 1f)]
    private float criticalOxygenMovementMultiplier = 0.65f;

    [Header("Post Processing / Global Volume Settings")]
    [SerializeField]
    private Volume globalVolume;
    [Range(0f, 1f)]
    [SerializeField]
    private float dangerThreshold = 0.4f; // เริ่มแสดงเอฟเฟกต์เมื่อออกซิเจนต่ำกว่า 40%

    [SerializeField]
    private float slowDrainTickInterval = 2.5f;
    private float originalDrainInterval;

    [Header("Vignette Settings")]
    [SerializeField]
    private Color vignetteColor = Color.black;   // สีขอบมืด Vignette
    [SerializeField]
    private float vignetteSmoothness = 1f;       // ความฟุ้งของขอบ Vignette
    [SerializeField]
    private float minVignetteIntensity = 0.2f;   // ความเข้มขอบมืดตอนออกซิเจนเต็ม
    [SerializeField]
    private float maxVignetteIntensity = 0.4f;  // ความเข้มขอบมืดสูงสุดตอนออกซิเจนหมด

    [Header("Color Adjustments Settings")]
    [SerializeField]
    private float minExposure = -2.5f;           // ความมืดของภาพตอนออกซิเจนหมด

    [Header("Game Over Delay Settings")]
    [SerializeField]
    private float gameOverAfterDeathDelay = 0.45f;

    [Header("Events")]
    public UnityEvent<int, int> onOxygenChanged; // (current, max)
    public UnityEvent onOxygenDepleted;

    private Coroutine oxygenRoutine;
    private bool isInSafeZone;
    private bool gameOverTriggered;
    private bool oxygenRegenSuppressedUntilSafeZoneExit;
    private bool isOxygenFrozen = false;
    private PlayerMovement playerMovement;

    // อ้างอิงถึง Override บน Volume Profile
    private Vignette vignette;
    private ColorAdjustments colorAdjustments;

    public int CurrentOxygen => currentOxygen;
    public int MaxOxygen => maxOxygen;
    public bool IsInSafeZone => isInSafeZone;

    private void Awake()
    {
        if (currentOxygen <= 0 || currentOxygen > maxOxygen)
            currentOxygen = maxOxygen;

        InitPostProcessing();
        SaveOriginalInterval();
        lowOxygenAudioSource = GetComponent<AudioSource>();
        if (lowOxygenAudioSource != null)
        {
            lowOxygenAudioDefaultVolume = lowOxygenAudioSource.volume;
        }
        playerMovement = GetComponent<PlayerMovement>();
    }

    private void OnValidate()
    {
        if (currentOxygen <= 0)
            currentOxygen = maxOxygen;
    }

    private void Start()
    {
        onOxygenChanged?.Invoke(currentOxygen, maxOxygen);
        UpdateLowOxygenAudio();
        UpdateLowOxygenMovement();
        UpdateSafeZoneState(isInSafeZone);
        UpdatePostProcessing();
    }

    private void InitPostProcessing()
    {
        if (globalVolume != null && globalVolume.profile != null)
        {
            if (!globalVolume.profile.TryGet(out vignette))
            {
                vignette = globalVolume.profile.Add<Vignette>();
            }

            if (!globalVolume.profile.TryGet(out colorAdjustments))
            {
                colorAdjustments = globalVolume.profile.Add<ColorAdjustments>();
            }

            vignette.color.overrideState = true;
            vignette.color.value = vignetteColor;

            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = vignetteSmoothness;

            vignette.intensity.overrideState = true;
            vignette.intensity.value = minVignetteIntensity;

            colorAdjustments.postExposure.overrideState = true;

            vignette.active = true;
        }
        else
        {
            Debug.LogWarning("[PlayerOxygen] ยังไม่ได้ใส่ Global Volume ใน Inspector");
        }
    }

    private void UpdatePostProcessing()
    {
        if (globalVolume == null) return;

        float oxygenRatio = (float)currentOxygen / maxOxygen;
        float dangerFactor = 1f - Mathf.InverseLerp(0f, dangerThreshold, oxygenRatio);

        if (vignette != null)
        {
            vignette.color.value = vignetteColor;
            vignette.smoothness.value = vignetteSmoothness;

            float targetIntensity = Mathf.Lerp(minVignetteIntensity, maxVignetteIntensity, dangerFactor);
            vignette.intensity.value = Mathf.Clamp(targetIntensity, minVignetteIntensity, maxVignetteIntensity);
        }

        if (colorAdjustments != null)
        {
            colorAdjustments.postExposure.value = Mathf.Lerp(0f, minExposure, dangerFactor);
        }
    }

    public void UpdateSafeZoneState(bool safe)
    {
        if (!safe)
        {
            StopOxygenHealingAudio();
            oxygenRegenSuppressedUntilSafeZoneExit = false;
        }

        isInSafeZone = safe;

        if (oxygenRoutine != null)
        {
            StopCoroutine(oxygenRoutine);
        }

        if (isOxygenFrozen) return;

        if (isInSafeZone && !oxygenRegenSuppressedUntilSafeZoneExit)
        {
            oxygenRoutine = StartCoroutine(RegenRoutine());
        }
        else
        {
            oxygenRoutine = StartCoroutine(DrainRoutine());
        }
    }

    public void SetOxygenRegenSuppressedUntilSafeZoneExit(bool suppressed)
    {
        oxygenRegenSuppressedUntilSafeZoneExit = suppressed;

        if (suppressed)
        {
            StopOxygenHealingAudio();
        }

        if (oxygenRoutine != null)
        {
            StopCoroutine(oxygenRoutine);
            oxygenRoutine = null;
        }
    }

    private IEnumerator DrainRoutine()
    {
        while (!isInSafeZone || oxygenRegenSuppressedUntilSafeZoneExit)
        {
            yield return new WaitForSeconds(drainTickInterval);

            currentOxygen -= drainPerTick;
            currentOxygen = Mathf.Clamp(currentOxygen, 0, maxOxygen);
            onOxygenChanged?.Invoke(currentOxygen, maxOxygen);
            UpdateLowOxygenAudio();
            UpdateLowOxygenMovement();
            UpdatePostProcessing();

            if (currentOxygen <= 0)
            {
                TriggerGameOver();
                yield break;
            }
        }
    }

    private IEnumerator RegenRoutine()
    {
        bool healingAudioStarted = false;

        while (isInSafeZone)
        {
            if (currentOxygen < maxOxygen)
            {
                if (!healingAudioStarted)
                {
                    PlayOxygenHealingAudio();
                    healingAudioStarted = true;
                }

                currentOxygen += regenPerTick;
                currentOxygen = Mathf.Clamp(currentOxygen, 0, maxOxygen);
                onOxygenChanged?.Invoke(currentOxygen, maxOxygen);
                UpdateLowOxygenAudio();
                UpdateLowOxygenMovement();
                UpdatePostProcessing();

                if (currentOxygen >= maxOxygen)
                {
                    StopOxygenHealingAudio();
                    healingAudioStarted = false;
                }
            }
            else
            {
                StopOxygenHealingAudio();
                healingAudioStarted = false;
            }
            yield return new WaitForSeconds(regenTickInterval);
        }

        StopOxygenHealingAudio();
    }

    private void PlayOxygenHealingAudio()
    {
        if (oxygenHealingClip == null) return;

        if (oxygenHealingAudioSource == null)
        {
            oxygenHealingAudioSource = gameObject.AddComponent<AudioSource>();
            oxygenHealingAudioSource.playOnAwake = false;
            oxygenHealingAudioSource.spatialBlend = lowOxygenAudioSource != null
                ? lowOxygenAudioSource.spatialBlend
                : 0f;
            oxygenHealingAudioSource.outputAudioMixerGroup = lowOxygenAudioSource != null
                ? lowOxygenAudioSource.outputAudioMixerGroup
                : null;
        }

        if (oxygenHealingAudioSource.isPlaying && oxygenHealingAudioSource.clip == oxygenHealingClip) return;

        AudioManager.Instance?.RouteSourceToSfx(oxygenHealingAudioSource);
        oxygenHealingAudioSource.Stop();
        oxygenHealingAudioSource.clip = oxygenHealingClip;
        oxygenHealingAudioSource.loop = false;
        oxygenHealingAudioSource.volume = oxygenHealingVolume;
        oxygenHealingAudioSource.Play();
    }

    private void StopOxygenHealingAudio()
    {
        if (oxygenHealingAudioSource == null) return;

        oxygenHealingAudioSource.Stop();
        oxygenHealingAudioSource.clip = null;
    }

    /// <summary>
    /// ใช้ออกซิเจน เช่น ตอนกด Dash
    /// </summary>
    public void ConsumeOxygen(int amount)
    {
        if (amount <= 0 || isOxygenFrozen) return;

        currentOxygen -= amount;
        currentOxygen = Mathf.Clamp(currentOxygen, 0, maxOxygen);
        onOxygenChanged?.Invoke(currentOxygen, maxOxygen);
        UpdateLowOxygenAudio();
        UpdateLowOxygenMovement();
        UpdatePostProcessing();

        if (currentOxygen <= 0)
        {
            TriggerGameOver();
        }
    }

    private void TriggerGameOver()
    {
        if (gameOverTriggered) return;
        gameOverTriggered = true;

        if (oxygenRoutine != null)
        {
            StopCoroutine(oxygenRoutine);
            oxygenRoutine = null;
        }

        StopLowOxygenAudio();
        StopOxygenHealingAudio();
        onOxygenDepleted?.Invoke();

        // เปลี่ยนสถานะตัวละครเป็น Dead และหยุดแรงเคลื่อนที่ทันที
        PlayerController controller = GetComponent<PlayerController>();
        if (controller != null)
        {
            controller.SetActionState(PlayerActionState.Dead);
        }

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        PlayerAnimation anim = GetComponent<PlayerAnimation>();
        if (anim != null)
        {
            anim.TriggerDeath();
        }

        StartCoroutine(ShowGameOverAfterDeathAnimRoutine(anim));
    }

    private IEnumerator ShowGameOverAfterDeathAnimRoutine(PlayerAnimation anim)
    {
        float animLength = anim != null ? anim.GetDeadAnimationLength() : 0.5f;
        yield return new WaitForSeconds(Mathf.Max(animLength, 0.5f) + gameOverAfterDeathDelay);

        GameOverUIManager uiManager = GameOverUIManager.Instance;
        if (uiManager == null)
        {
            uiManager = FindFirstObjectByType<GameOverUIManager>(FindObjectsInactive.Include);
        }

        if (uiManager != null)
        {
            if (!uiManager.gameObject.activeSelf)
            {
                uiManager.gameObject.SetActive(true);
            }
            uiManager.TriggerGameOver("ออกซิเจนหมด! คุณขาดอากาศหายใจ");
        }
        else
        {
            Debug.LogWarning("[PlayerOxygen] ไม่พบ GameOverUIManager ในฉากเลย!");
        }
    }

    private void SaveOriginalInterval()
    {
        if (originalDrainInterval <= 0)
        {
            originalDrainInterval = drainTickInterval;
        }
    }

    /// <summary>
    /// ตั้งค่าออกซิเจนโดยตรง และปลดล็อกแฟล็ก Game Over หากค่าออกซิเจนมากกว่า 0
    /// </summary>
    public void SetOxygen(int value)
    {
        currentOxygen = Mathf.Clamp(value, 0, maxOxygen);
        if (currentOxygen >= maxOxygen)
        {
            StopOxygenHealingAudio();
        }
        if (currentOxygen > 0)
        {
            gameOverTriggered = false;
        }
        onOxygenChanged?.Invoke(currentOxygen, maxOxygen);
        UpdateLowOxygenAudio();
        UpdateLowOxygenMovement();
        UpdatePostProcessing();
    }

    private void UpdateLowOxygenAudio()
    {
        if (!lowOxygenAudioEnabled)
        {
            StopLowOxygenAudio();
            return;
        }

        bool isCriticalOxygen = currentOxygen <= criticalOxygenThreshold &&
            criticalOxygenHeartbeatClip != null;

        if (currentOxygen <= lowOxygenPantingThreshold && lowOxygenPantingClip != null)
        {
            if (lowOxygenAudioSource == null)
            {
                lowOxygenAudioSource = GetComponent<AudioSource>();
                if (lowOxygenAudioSource != null)
                {
                    lowOxygenAudioDefaultVolume = lowOxygenAudioSource.volume;
                }
            }

            if (lowOxygenAudioSource == null)
            {
                Debug.LogWarning("[PlayerOxygen] ใส่เสียงหอบแล้ว แต่ไม่พบ AudioSource บนผู้เล่น");
            }
            else
            {
                if (AudioManager.Instance != null)
                    AudioManager.Instance.RouteSourceToSfx(lowOxygenAudioSource);

                lowOxygenAudioSource.volume = lowOxygenAudioDefaultVolume *
                    (isCriticalOxygen ? pantingVolumeDuringHeartbeat : 1f);
                PlayLoopingClip(lowOxygenAudioSource, lowOxygenPantingClip);
            }
        }
        else
        {
            StopPantingAudio();
        }

        if (isCriticalOxygen)
        {
            if (criticalOxygenAudioSource == null)
            {
                criticalOxygenAudioSource = gameObject.AddComponent<AudioSource>();
                criticalOxygenAudioSource.playOnAwake = false;
                criticalOxygenAudioSource.spatialBlend = lowOxygenAudioSource != null
                    ? lowOxygenAudioSource.spatialBlend
                    : 0f;
                criticalOxygenAudioSource.outputAudioMixerGroup = lowOxygenAudioSource != null
                    ? lowOxygenAudioSource.outputAudioMixerGroup
                    : null;
            }

            criticalOxygenAudioSource.volume = lowOxygenAudioDefaultVolume;
            PlayLoopingClip(criticalOxygenAudioSource, criticalOxygenHeartbeatClip);
        }
        else
        {
            StopHeartbeatAudio();
        }
    }

    private void StopLowOxygenAudio()
    {
        StopPantingAudio();
        StopHeartbeatAudio();
    }

    private void StopPantingAudio()
    {
        if (lowOxygenAudioSource == null) return;

        if (lowOxygenAudioSource.clip == lowOxygenPantingClip)
        {
            lowOxygenAudioSource.Stop();
            lowOxygenAudioSource.loop = false;
            lowOxygenAudioSource.clip = null;
        }

        lowOxygenAudioSource.volume = lowOxygenAudioDefaultVolume;
    }

    private void StopHeartbeatAudio()
    {
        if (criticalOxygenAudioSource == null) return;

        criticalOxygenAudioSource.Stop();
        criticalOxygenAudioSource.loop = false;
        criticalOxygenAudioSource.clip = null;
    }

    private static void PlayLoopingClip(AudioSource audioSource, AudioClip clip)
    {
        if (audioSource.isPlaying && audioSource.clip == clip) return;

        audioSource.Stop();
        audioSource.clip = clip;
        audioSource.loop = true;
        audioSource.Play();
    }

    private void UpdateLowOxygenMovement()
    {
        if (playerMovement == null)
        {
            playerMovement = GetComponent<PlayerMovement>();
        }

        if (playerMovement == null) return;

        float speedMultiplier = currentOxygen <= criticalOxygenThreshold
            ? criticalOxygenMovementMultiplier
            : 1f;
        playerMovement.SetMovementSpeedMultiplier(speedMultiplier);
    }

    public void SetLowOxygenAudioEnabled(bool enabled)
    {
        lowOxygenAudioEnabled = enabled;
        if (enabled)
        {
            UpdateLowOxygenAudio();
        }
        else
        {
            StopLowOxygenAudio();
        }
    }

    public void SetFreezeOxygen(bool frozen)
    {
        isOxygenFrozen = frozen;
        if (frozen)
        {
            StopOxygenHealingAudio();

            if (oxygenRoutine != null)
            {
                StopCoroutine(oxygenRoutine);
                oxygenRoutine = null;
            }
            UpdatePostProcessing();
        }
        else
        {
            UpdateSafeZoneState(isInSafeZone);
        }
    }

    public void SetOxygenSlowDrain(bool isSlowed)
    {
        if (isSlowed)
        {
            drainTickInterval = slowDrainTickInterval;
        }
        else
        {
            drainTickInterval = originalDrainInterval;
        }
    }
}