using UnityEngine;

[RequireComponent(typeof(PlayerInputHandler))]
[RequireComponent(typeof(PlayerMovement))]
[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    [Header("Dash Settings")]
    [SerializeField] private float dashDuration = 0.2f;
    [SerializeField] private float dashCooldown = 0.8f;
    [SerializeField] private int dashHealthCost = 10;
    [SerializeField] private int dashOxygenCost = 15;
    [SerializeField] private bool dashUnlocked = true;

    [Header("Audio Settings")]
    [SerializeField] private AudioSource audioSource;         // สำหรับเสียงเอฟเฟกต์ทั่วไป (Fall)
    [SerializeField] private AudioSource footstepAudioSource; // สำหรับเสียงเดิน
    [SerializeField] private AudioSource dashAudioSource;     // 👈 แยก AudioSource สำหรับเสียง Dash โดยเฉพาะ
    [SerializeField] private AudioClip dashSound;
    [SerializeField] private AudioClip footstepSound;
    [SerializeField] private AudioClip fallSound;

    [Header("Fall Detection")]
    [SerializeField] private float fallThresholdSpeed = -2f;
    [SerializeField] private float fallSoundDelay = 0.25f;
    private Rigidbody rb;
    private bool isFallingSoundPlayed = false;
    private float fallTimer;

    [Header("State Settings")]
    [SerializeField] private PlayerActionState currentActionState = PlayerActionState.Normal;

    // ทำ Public Property เผื่อให้สคริปต์อื่นเช็คค่าได้ง่ายๆ
    public PlayerActionState CurrentActionState => currentActionState;

    private PlayerInputHandler inputHandler;
    private PlayerMovement movement;
    private PlayerAnimation playerAnim;
    private PlayerHealth playerHealth;
    private PlayerOxygen playerOxygen;

    private bool isDashing;
    private float dashTimer;
    private float dashCooldownTimer;
    private Vector3 dashDirection;

    public float DashCooldown => dashCooldown;
    public float DashCooldownTimer => dashCooldownTimer;
    public float DashCooldownNormalized => dashCooldown > 0f ? Mathf.Clamp01(dashCooldownTimer / dashCooldown) : 0f;
    public bool CanDash => dashCooldownTimer <= 0f && !isDashing;
    public bool IsDashing => isDashing;

    private void Awake()
    {
        inputHandler = GetComponent<PlayerInputHandler>();
        movement = GetComponent<PlayerMovement>();
        playerAnim = GetComponent<PlayerAnimation>();
        playerHealth = GetComponent<PlayerHealth>();
        playerOxygen = GetComponent<PlayerOxygen>();

        rb = GetComponent<Rigidbody>();

        if (audioSource == null) audioSource = GetComponent<AudioSource>();

        // ตรวจสอบและสร้าง AudioSource สำหรับ Footstep หากยังไม่มี
        if (footstepAudioSource == null || footstepAudioSource == audioSource)
        {
            footstepAudioSource = gameObject.AddComponent<AudioSource>();
            footstepAudioSource.loop = false;
            footstepAudioSource.playOnAwake = false;
        }

        // 👈 ตรวจสอบและสร้าง AudioSource สำหรับ Dash โดยเฉพาะ
        if (dashAudioSource == null || dashAudioSource == audioSource)
        {
            dashAudioSource = gameObject.AddComponent<AudioSource>();
            dashAudioSource.loop = false;
            dashAudioSource.playOnAwake = false;
        }
    }

    private void Update()
    {
        if (currentActionState == PlayerActionState.Dead)
        {
            StopFootstepSound();
            FreezeForDeath();
            return;
        }

        if (currentActionState != PlayerActionState.Injured &&
            currentActionState != PlayerActionState.Falldown)
        {
            HandleDashState();
        }
        else
        {
            StopFootstepSound();
            dashCooldownTimer = Mathf.Max(0f, dashCooldownTimer - Time.deltaTime);
        }
        CheckFallingState();

        // เช็คสถานะหลักของตัวละคร
        switch (currentActionState)
        {
            case PlayerActionState.Normal:
                // 1. ถ้าปกติ เช็คว่ากำลังปีนอยู่ไหม (สลับไป Climbing)
                if (movement != null && movement.IsClimbing)
                {
                    currentActionState = PlayerActionState.Climbing;
                    break;
                }

                // 2. ขยับปกติ + เสียงเดิน
                movement.Move(inputHandler.MoveInput);
                HandleFootstepSounds();
                break;

            case PlayerActionState.Dashing:
                // กำลังแดช
                movement.Dash(dashDirection);
                StopFootstepSound();

                // ถ้าหมดเวลาแดช ให้กลับมา Normal
                if (!isDashing)
                {
                    currentActionState = PlayerActionState.Normal;
                }
                break;

            case PlayerActionState.Climbing:
                // ถ้าหลุดจากการปีน ให้กลับมา Normal
                if (movement != null && !movement.IsClimbing)
                {
                    currentActionState = PlayerActionState.Normal;
                    break;
                }
                StopFootstepSound();
                break;

            case PlayerActionState.Injured:
            case PlayerActionState.Falldown:
                StopFootstepSound();
                if (movement != null)
                    movement.StopMovement();
                break;

            case PlayerActionState.Dead:
                // ถ้าตายแล้ว ห้ามทำอะไรทั้งสิ้น
                StopFootstepSound();
                return;
        }
    }

    private void HandleFootstepSounds()
    {
        bool isGrounded = movement != null && movement.IsGrounded;
        bool isMoving = inputHandler.MoveInput.sqrMagnitude > 0.01f;

        if (isGrounded && isMoving)
        {
            if (footstepSound != null && footstepAudioSource != null)
            {
                if (!footstepAudioSource.isPlaying)
                {
                    footstepAudioSource.clip = footstepSound;
                    footstepAudioSource.Play();
                }
            }
        }
        else
        {
            StopFootstepSound();
        }
    }

    private void StopFootstepSound()
    {
        if (footstepAudioSource != null && footstepAudioSource.isPlaying)
        {
            footstepAudioSource.Stop();
        }
    }

    private void CheckFallingState()
    {
        float verticalVelocity = rb != null ? rb.linearVelocity.y : 0f;
        bool isGrounded = movement != null && movement.IsGrounded;

        if (!isGrounded && verticalVelocity < fallThresholdSpeed)
        {
            fallTimer += Time.deltaTime;

            if (!isFallingSoundPlayed && fallTimer >= fallSoundDelay)
            {
                StopFootstepSound();
                PlaySound(fallSound);
                isFallingSoundPlayed = true;
            }
        }
        else
        {
            fallTimer = 0f;
            isFallingSoundPlayed = false;
        }
    }

    private void HandleDashState()
    {
        if (dashCooldownTimer > 0f)
        {
            dashCooldownTimer -= Time.deltaTime;
        }

        if (dashUnlocked && inputHandler.DashPressed && !isDashing && dashCooldownTimer <= 0f)
        {
            StartDash();
        }

        if (isDashing)
        {
            dashTimer -= Time.deltaTime;
            if (dashTimer <= 0)
            {
                isDashing = false;
                movement.StopDash();

                currentActionState = PlayerActionState.Normal;
            }
        }
    }

    private void StartDash()
    {
        // 1. เล่นเสียงและตัดเลือด/ออกซิเจนตามปกติ
        if (dashSound != null && dashAudioSource != null)
        {
            dashAudioSource.PlayOneShot(dashSound);
        }

        if (playerOxygen != null)
        {
            playerOxygen.ConsumeOxygen(dashOxygenCost);
        }
        else if (playerHealth != null)
        {
            playerHealth.TakeDamage(dashHealthCost);
        }

        if (currentActionState == PlayerActionState.Dead)
        {
            isDashing = false;
            if (movement != null) movement.StopDash();
            inputHandler.ResetDashFlag();
            return;
        }

        currentActionState = PlayerActionState.Dashing;
        isDashing = true;
        dashTimer = dashDuration;
        dashCooldownTimer = dashCooldown;

        Vector2 input = inputHandler.MoveInput;
        Vector3 moveDir = new Vector3(input.x, 0, input.y);

        // 2. เช็คทิศทาง: ถ้าไม่ได้กดปุ่มเดิน ให้กำหนดพุ่งไปทางขวาและบังคับหันหน้าทันที
        if (moveDir.sqrMagnitude < 0.01f)
        {
            dashDirection = Vector3.right;

            if (playerAnim != null)
            {
                playerAnim.ForceFaceRight(); // 👈 บังคับหันหน้าขวาก่อนพุ่ง
            }
        }
        else
        {
            dashDirection = moveDir.normalized;
        }

        // 3. 🌟 สั่งเล่นแอนิเมชัน Dash ให้ทำงานก่อนบรรทัดใส่แรงพุ่ง
        if (playerAnim != null)
        {
            playerAnim.TriggerDash();
        }

        inputHandler.ResetDashFlag();
    }

    public void ResetAfterRespawn()
    {
        currentActionState = PlayerActionState.Normal; // 👈 รีเซ็ตกลับมาปกติ
        isDashing = false;

        dashTimer = 0f;
        dashCooldownTimer = 0f;
        dashDirection = Vector3.zero;

        if (inputHandler != null)
        {
            inputHandler.enabled = true;
            inputHandler.ResetInputState();
        }

        if (movement != null)
        {
            movement.enabled = true;
            movement.ResetAfterRespawn();
        }

        enabled = true;
    }

    public void FreezeForDeath()
    {
        isDashing = false;
        dashTimer = 0f;
        dashDirection = Vector3.zero;

        if (inputHandler != null)
            inputHandler.ResetInputState();

        if (movement != null)
            movement.FreezeForDeath();
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }

    public void SetActionState(PlayerActionState newState)
    {
        currentActionState = newState;
    }

    public void SetDashUnlocked(bool unlocked)
    {
        dashUnlocked = unlocked;

        if (!dashUnlocked)
        {
            if (inputHandler != null)
            {
                inputHandler.ResetDashFlag();
            }

            if (isDashing)
            {
                isDashing = false;
                if (movement != null) movement.StopDash();
                if (currentActionState == PlayerActionState.Dashing)
                {
                    currentActionState = PlayerActionState.Normal;
                }
            }
        }
    }
}