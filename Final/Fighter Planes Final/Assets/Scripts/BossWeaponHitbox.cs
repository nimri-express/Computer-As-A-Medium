using UnityEngine;

public class BossWeaponHitbox : MonoBehaviour
{
    public int Health { get; private set; }
    private TVBossEntrance owner;
    private int weaponId;
    private BoxCollider2D hitbox;
    private bool broken;
    private SpriteRenderer visual;
    private float flashTime;

    public void Initialize(TVBossEntrance boss, int id, int health)
    {
        owner = boss; weaponId = id; Health = health;
        visual = GetComponent<SpriteRenderer>();
        hitbox = gameObject.AddComponent<BoxCollider2D>();
        hitbox.isTrigger = true;
        Bounds bounds = visual.sprite.bounds;
        hitbox.size = new Vector2(bounds.size.x * 0.88f, bounds.size.y * 0.86f);
        hitbox.offset = bounds.center;
    }

    public void SetVulnerable(bool value)
    {
        if (hitbox != null) hitbox.enabled = value && !broken;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (broken || owner == null || hitbox == null || !hitbox.enabled || !other.CompareTag("Weapons")) return;
        // Consume each bullet immediately to avoid double damage on overlapping colliders.
        if (!other.enabled) return;
        other.enabled = false;
        Destroy(other.gameObject);
        Health--;
        if (Health <= 0)
        {
            broken = true; hitbox.enabled = false;
            owner.WeaponDestroyed(weaponId, transform.position);
        }
        else
        {
            visual.color = new Color(1f, 0.55f, 0.55f);
            flashTime = 0.09f;
        }
    }

    void Update()
    {
        if (broken || flashTime <= 0f) return;
        flashTime -= Time.deltaTime;
        if (flashTime <= 0f) visual.color = Color.white;
    }
}
