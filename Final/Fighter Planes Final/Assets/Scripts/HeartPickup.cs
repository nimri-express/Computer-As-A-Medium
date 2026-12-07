using System.Collections.Generic;
using UnityEngine;

public class HeartPickup : MonoBehaviour
{
    private static Sprite[] animationFrames;
    private SpriteRenderer spriteRenderer;
    private float elapsed;
    private bool collected;
    public float lifetime = 5f;
    private const float FramesPerSecond = 12f;

    public static Sprite[] GetAnimationFrames()
    {
        if (animationFrames != null && animationFrames.Length > 0)
            return animationFrames;

        List<Sprite> frames = new List<Sprite>();
        for (int i = 1; i <= 8; i++)
        {
            Texture2D texture = Resources.Load<Texture2D>("HeartPickup/Animation/frame-" + i);
            if (texture == null) continue;
            frames.Add(Sprite.Create(texture,
                new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), texture.width));
        }
        animationFrames = frames.ToArray();
        return animationFrames;
    }

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        GetAnimationFrames();
        Destroy(gameObject, lifetime);
    }

    void Update()
    {
        if (spriteRenderer == null || animationFrames == null || animationFrames.Length < 2) return;
        elapsed += Time.deltaTime;
        int frame = Mathf.FloorToInt(elapsed * FramesPerSecond) % animationFrames.Length;
        spriteRenderer.sprite = animationFrames[frame];
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || !other.CompareTag("Player")) return;
        PlayerController player = other.GetComponent<PlayerController>();
        if (player == null || player.lives >= player.maxLives) return;
        collected = true;
        player.GainALife();
        Destroy(gameObject);
    }
}
