using UnityEngine;
using UnityEngine.Events;

public class DamageDealer : MonoBehaviour
{
    [SerializeField] private int damageAmount = 20;
    [SerializeField] private float wallHitDelay = 0.05f;

    [Header("Smash Trap Settings")]
    [SerializeField] private bool checkTopSmash = true;
    [SerializeField] private bool heavyHitReaction = false;

    public UnityEvent onHitPlayer;

    private float spawnTime;
    private BoxCollider myCollider;
    private PlayerHealth cachedPlayerHealth;
    private Transform cachedPlayerRoot;

    public void SetHeavyHitReaction(bool heavy)
    {
        heavyHitReaction = heavy;
    }

    private void Start()
    {
        myCollider = GetComponent<BoxCollider>();
    }

    private void OnEnable()
    {
        spawnTime = Time.time;
    }

    private void OnTriggerEnter(Collider other)
    {
        // ถ้าไม่ได้ติ๊ก Is Trigger ไว้ จะไม่ทำดาเมจตามเงื่อนไข
        if (myCollider != null && !myCollider.isTrigger) return;

        HandleDamage(other);
    }

    private void OnCollisionEnter(Collision collision)
    {
        // OnCollision จะทำงานเฉพาะตอนที่ isTrigger เป็น false (ชนกันแบบกายภาพ)
        // ดังนั้นถ้าใช้หลักการนี้ OnCollision จะไม่ทำดาเมจ (ปล่อยให้ชนบล็อกเฉยๆ)
        HandleDamage(collision.collider);
    }

    private void HandleDamage(Collider other)
    {
        GameObject target = other.gameObject;
        Transform playerRoot = target.transform.root;
        PlayerHealth playerHealth;

        if (cachedPlayerHealth != null && cachedPlayerRoot == playerRoot)
        {
            playerHealth = cachedPlayerHealth;
        }
        else
        {
            playerHealth = target.GetComponentInParent<PlayerHealth>();
            if (playerHealth != null)
            {
                cachedPlayerHealth = playerHealth;
                cachedPlayerRoot = playerRoot;
            }
        }

        if (playerHealth != null)
        {
            if (checkTopSmash)
            {
                // เช็คแค่ Is Trigger ตามไอเดียของคุณเลยครับ!
                // ถ้า isTrigger เปิดอยู่ (กำลังทุบ) และชนผู้เล่น -> ทำดาเมจ
                if (myCollider != null && myCollider.isTrigger)
                {
                    if (heavyHitReaction)
                        playerHealth.TakeHeavyDamage(damageAmount);
                    else
                        playerHealth.TakeDamage(damageAmount);
                    onHitPlayer?.Invoke();
                }
            }
            else
            {
                if (heavyHitReaction)
                    playerHealth.TakeHeavyDamage(damageAmount);
                else
                    playerHealth.TakeDamage(damageAmount);
                onHitPlayer?.Invoke();
            }
            return;
        }

        if (Time.time - spawnTime < wallHitDelay) return;

        if (target.CompareTag("Wall") || target.transform.root.CompareTag("Wall"))
        {
            onHitPlayer?.Invoke();
        }
    }
}