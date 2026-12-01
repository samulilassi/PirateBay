using UnityEngine;

// JOB: the hull's health. Ramming things damages it; at 0 the boat is wrecked.
// It listens to BoatMotor's Collided event, so the motor doesn't need to know about health.
// (Later the SERVER owns this number, so players can't cheat their boat back to full health.)
[RequireComponent(typeof(BoatMotor))]
public class BoatHealth : MonoBehaviour
{
    [SerializeField] BoatStats stats;

    BoatMotor motor;
    float lastDamageTime = float.NegativeInfinity;

    public float Health { get; private set; }
    public float MaxHealth => stats.maxHealth;
    public float Fraction => stats.maxHealth > 0f ? Health / stats.maxHealth : 0f; // 1 = full, 0 = wrecked
    public bool IsWrecked => Health <= 0f;

    // For the HUD: the size of the most recent hit, and when it happened.
    public float LastDamage { get; private set; }
    public float LastDamageTime => lastDamageTime;

    void Awake()
    {
        motor = GetComponent<BoatMotor>();
        Health = stats.maxHealth;
    }

    // Subscribe to the event while enabled, unsubscribe when disabled (otherwise Unity can call a dead object).
    void OnEnable() { motor.Collided += OnCollided; }
    void OnDisable() { motor.Collided -= OnCollided; }

    void OnCollided(float impactSpeed)
    {
        if (IsWrecked || impactSpeed < stats.minDamageSpeed)
            return;
        if (Time.time - lastDamageTime < stats.damageCooldown)
            return;

        float damage = (impactSpeed - stats.minDamageSpeed) * stats.damagePerImpactSpeed;
        TakeDamage(damage);
    }

    public void TakeDamage(float amount)
    {
        if (IsWrecked || amount <= 0f)
            return;

        Health = Mathf.Max(0f, Health - amount);
        LastDamage = amount;
        lastDamageTime = Time.time;

        Debug.Log($"{stats.displayName} hull hit for {amount:0} damage ({Health:0}/{stats.maxHealth:0})" +
                  (IsWrecked ? ". WRECKED!" : ""));
    }
}
