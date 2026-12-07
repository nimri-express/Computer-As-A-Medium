using UnityEngine;

// Hostile shots use their own movement/damage logic, not the player's Weapons tag.
public class BossAttackProjectile : MonoBehaviour
{
    private GameManager manager;
    private PlayerController player;
    private Vector2 velocity;
    private bool bouncing;
    private float radius;
    private int bounces;
    private float age;
    private bool initialized;

    public void Initialize(GameManager gameManager, Vector2 initialVelocity, bool bounce, float hitRadius)
    {
        manager = gameManager;
        velocity = initialVelocity;
        bouncing = bounce;
        radius = hitRadius;
        player = FindObjectOfType<PlayerController>();
        initialized = true;
    }

    void Update()
    {
        if (!initialized) return;
        if (manager == null || manager.GameEnded || player == null || player.lives <= 0)
        {
            Destroy(gameObject);
            return;
        }
        Camera cam = Camera.main;
        if (cam == null || !cam.orthographic) { Destroy(gameObject); return; }
        age += Time.deltaTime;
        // Safety limit in case the camera bounds change unexpectedly.
        if (age > (bouncing ? 20f : 8f)) { Destroy(gameObject); return; }
        float h = cam.orthographicSize, w = h * cam.aspect;
        Vector2 center = cam.transform.position;
        float left = center.x - w, right = center.x + w;
        float bottom = center.y - h, top = center.y + h;
        Vector2 from = transform.position;
        Vector2 to = from + velocity * Time.deltaTime;
        bool bounced = false;
        if (bouncing)
        {
            // Reflect only when heading into a boundary; a corner is one bounce.
            if (to.x < left + radius) { to.x = left + radius; if (velocity.x < 0f) { velocity.x = -velocity.x; bounced = true; } }
            else if (to.x > right - radius) { to.x = right - radius; if (velocity.x > 0f) { velocity.x = -velocity.x; bounced = true; } }
            if (to.y < bottom + radius) { to.y = bottom + radius; if (velocity.y < 0f) { velocity.y = -velocity.y; bounced = true; } }
            else if (to.y > top - radius) { to.y = top - radius; if (velocity.y > 0f) { velocity.y = -velocity.y; bounced = true; } }
        }
        transform.position = new Vector3(to.x, to.y, 0f);
        // Swept hit detection is independent of the player's projectile colliders.
        // A small player hit radius makes this arcade shooter forgiving.
        if (DistanceToSegment(player.transform.position, from, to) <= radius + 0.20f)
        {
            player.LoseALife();
            Destroy(gameObject);
            return;
        }
        if (bounced && ++bounces >= 3) { Destroy(gameObject); return; }
        if (!bouncing && (to.x < left - 0.6f || to.x > right + 0.6f || to.y < bottom - 0.6f || to.y > top + 0.6f))
            Destroy(gameObject);
    }

    public static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / Mathf.Max(0.000001f, ab.sqrMagnitude));
        return Vector2.Distance(point, a + ab * t);
    }
}
