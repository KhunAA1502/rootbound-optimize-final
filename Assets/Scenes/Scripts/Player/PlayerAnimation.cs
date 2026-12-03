using UnityEngine;

public class PlayerAnimation : MonoBehaviour
{
    private Animator animator;
    private PlayerInputHandler inputHandler;
    private SpriteRenderer spriteRenderer;
    private PlayerOxygen playerOxygen; // 🫧 อ้างอิงระบบออกซิเจน
    private PlayerController playerController;

    // Animator Parameter Hashes
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int DashHash = Animator.StringToHash("Dash");
    private static readonly int InjuredHash = Animator.StringToHash("Injured");
    private static readonly int FalldownHash = Animator.StringToHash("Falldown");
    private static readonly int GetupHash = Animator.StringToHash("Getup");
    private static readonly int DeadHash = Animator.StringToHash("Dead");
    private static readonly int PickupHash = Animator.StringToHash("Pickup");
    private static readonly int IsClimbingHash = Animator.StringToHash("IsClimbing"); // 🪜 บันทึก Hash ท่าปีน
    private static readonly int OxygenTierHash = Animator.StringToHash("OxygenTier"); // 🫧 บันทึก Hash Oxygen Tier
    private static readonly int ClimbSpeedHash = Animator.StringToHash("ClimbSpeed"); // 🪜 บันทึก Hash ความเร็วปีน
    private static readonly int UseTutorialWalkHash = Animator.StringToHash("UseTutorialWalk");
private static readonly int WalkStateHash = Animator.StringToHash("Walk");
private static readonly int RunStateHash = Animator.StringToHash("Run");
private static readonly int Idle3StateHash = Animator.StringToHash("Idle3");
private static readonly int IdleStateHash = Animator.StringToHash("Idle");



    [Header("Facing Direction Settings")]
    [SerializeField] private bool is3DModel = false;

    private void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        inputHandler = GetComponent<PlayerInputHandler>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        playerOxygen = GetComponent<PlayerOxygen>();
        playerController = GetComponent<PlayerController>();
    }

    private void Update()
    {
        if (animator == null || inputHandler == null) return;

        if ((playerController != null && playerController.CurrentActionState == PlayerActionState.Dead)
            || (playerOxygen != null && playerOxygen.CurrentOxygen <= 0))
        {
            animator.SetFloat(SpeedHash, 0f);
            return;
        }

        if (playerController != null &&
            (playerController.CurrentActionState == PlayerActionState.Injured ||
             playerController.CurrentActionState == PlayerActionState.Falldown))
        {
            animator.SetFloat(SpeedHash, 0f);
            return;
        }

        // 1. อัปเดตความเร็วเดิน/วิ่ง
        float speed = inputHandler.MoveInput.sqrMagnitude;
        animator.SetFloat(SpeedHash, speed);

        // 2. อัปเดตระดับ OxygenTier ส่งเข้า Animator (0 = ปกติ, 1 = เหนื่อย, 2 = วิกฤต) เป็น Float
        UpdateOxygenTier();

        // 3. ระบบหันหน้าตามทิศทางวิ่ง
        HandleFacingDirection(inputHandler.MoveInput.x);
    }

    private void UpdateOxygenTier()
    {
        if (playerOxygen == null || animator == null) return;

        float oxygenPercent = (float)playerOxygen.CurrentOxygen / playerOxygen.MaxOxygen;
        float tier = 0f;

        if (oxygenPercent > 0.5f) tier = 0f;
        else if (oxygenPercent > 0.25f) tier = 1f;
        else tier = 2f;

        // ใช้ SetFloat ให้ตรงกับ Blend Tree ที่ตั้งไว้
        animator.SetFloat(OxygenTierHash, tier);
    }

    // 🪜 สั่งเล่น/หยุด ท่าปีนบันได
    public void SetClimbing(bool isClimbing)
    {
        if (animator != null)
        {
            animator.SetBool(IsClimbingHash, isClimbing);
        }
    }

    // 🪜 ส่งค่าความเร็วไปที่ Parameter "ClimbSpeed" ใน Animator (คุมท่าหยุดนิ่ง / ขยับปีน)
    public void SetClimbSpeed(float speed)
    {
        if (animator != null)
        {
            animator.SetFloat(ClimbSpeedHash, speed);
        }
    }

    private void HandleFacingDirection(float moveX)
    {
        if (Mathf.Abs(moveX) < 0.01f) return;

        if (is3DModel)
        {
            float targetAngle = moveX < 0 ? 180f : 0f;
            transform.rotation = Quaternion.Euler(0f, targetAngle, 0f);
        }
        else if (spriteRenderer != null)
        {
            spriteRenderer.flipX = moveX < 0;
        }
        else
        {
            Vector3 scale = transform.localScale;
            scale.x = moveX < 0 ? -Mathf.Abs(scale.x) : Mathf.Abs(scale.x);
            transform.localScale = scale;
        }
    }

    public void TriggerDash()
    {
        if (animator != null) animator.SetTrigger(DashHash);
    }

    public void TriggerInjured()
    {
        if (animator != null) animator.SetTrigger(InjuredHash);
    }

    public void TriggerFalldown()
    {
        if (animator != null) animator.SetTrigger(FalldownHash);
    }

    public void TriggerGetup()
    {
        if (animator != null) animator.SetTrigger(GetupHash);
    }

    public float GetAnimationLength(params string[] names)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return 0f;

        AnimationClip[] clips = animator.runtimeAnimatorController.animationClips;
        foreach (AnimationClip clip in clips)
        {
            string clipName = clip.name.ToLowerInvariant();
            foreach (string name in names)
            {
                if (clipName.Contains(name.ToLowerInvariant()))
                    return clip.length;
            }
        }

        return 0f;
    }

    public void TriggerDeath()
    {
        if (animator != null) animator.SetTrigger(DeadHash);
    }

    public void PlayPickUpAnimation()
    {
        if (animator != null) animator.SetTrigger(PickupHash);
    }

    public float GetDeadAnimationLength()
    {
        if (animator == null) return 0f;

        AnimationClip[] clips = animator.runtimeAnimatorController.animationClips;
        foreach (AnimationClip clip in clips)
        {
            if (clip.name.ToLower().Contains("dead") || clip.name.ToLower().Contains("die"))
            {
                return clip.length;
            }
        }
        return 1f;
    }
    public void ForceFaceRight()
    {
        HandleFacingDirection(1f); // ส่งค่า 1 (ขวา) ไปบังคับหันหน้า
    }

   public void SetTutorialWalkMode(bool enabled)
{
    if (animator == null) return;

    animator.SetBool(UseTutorialWalkHash, enabled);

    bool isMoving = inputHandler != null && inputHandler.MoveInput.sqrMagnitude > 0.01f;

    if (enabled)
    {
        animator.CrossFadeInFixedTime(isMoving ? WalkStateHash : Idle3StateHash, 0.08f, 0);
    }
    else
    {
        animator.CrossFadeInFixedTime(isMoving ? RunStateHash : IdleStateHash, 0.08f, 0);
    }
}

}