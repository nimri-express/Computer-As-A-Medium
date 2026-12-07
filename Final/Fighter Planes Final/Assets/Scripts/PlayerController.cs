using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public int lives;
    public int maxLives = 3;
    private float speed;
    private int weaponType = 1;
    private bool invincible = false;
    private bool hasShield = false;
    private Coroutine speedBoost;
    private Coroutine weaponBoost;
    [Min(0.05f)] public float rapidFireInterval = 0.12f;
    private float nextRapidShot;
    public GameObject shieldPrefab;
    public GameObject thrusterPrefab;

    private GameManager gameManager;

    private float horizontalInput;
    private float verticalInput;

    public GameObject bulletPrefab;
    public GameObject explosionPrefab;

    void Start()
    {
        gameManager = GameObject.Find("GameManager").GetComponent<GameManager>();
        lives = maxLives;
        speed = 5.0f;
        gameManager.ChangeLivesText(lives);
        if (shieldPrefab != null) shieldPrefab.SetActive(false);
        if (thrusterPrefab != null) thrusterPrefab.SetActive(false);
    }

    void Update()
    {
        Movement();
        Shooting();
    }

    public void LoseALife()
    {
        if (invincible) return;
        if (hasShield)
        {
            hasShield = false;
            if (shieldPrefab != null) shieldPrefab.SetActive(false);
            gameManager.ManagePowerupText(0);
            gameManager.PlaySound(2);
            return;
        }

        lives--;
        gameManager.ChangeLivesText(lives);
        if (lives <= 0)
        {
            Instantiate(explosionPrefab, transform.position, Quaternion.identity);
            Destroy(gameObject);
            return;
        }
        invincible = true;
        SpriteRenderer body = GetComponent<SpriteRenderer>();
        if (body != null) body.color = new Color(1, 1, 1, 0.4f);
        StartCoroutine(InvincibleOff());
    }

    public void GainALife()
    {
        if (lives >= maxLives) return;
        lives++;
        gameManager.ChangeLivesText(lives);
    }

    IEnumerator InvincibleOff()
    {
        yield return new WaitForSeconds(2f);
        invincible = false;
        SpriteRenderer body = GetComponent<SpriteRenderer>();
        if (body != null) body.color = Color.white;
        gameManager.PlaySound(2);
    }

    IEnumerator SpeedPowerDown()
    {
        yield return new WaitForSeconds(3f);
        speed = 5f;
        if (thrusterPrefab != null) thrusterPrefab.SetActive(false);
        gameManager.ManagePowerupText(0);
        gameManager.PlaySound(2);
        speedBoost = null;
    }

    IEnumerator WeaponPowerDown()
    {
        yield return new WaitForSeconds(3f);
        weaponType = 1;
        gameManager.ManagePowerupText(0);
        gameManager.PlaySound(2);
        weaponBoost = null;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Powerup")) return;
        Destroy(other.gameObject);
        gameManager.PlaySound(1);

        int choice = Random.Range(1, 6);
        switch (choice)
        {
            case 1:
                speed = 10f;
                if (speedBoost != null) StopCoroutine(speedBoost);
                if (thrusterPrefab != null) thrusterPrefab.SetActive(true);
                speedBoost = StartCoroutine(SpeedPowerDown());
                gameManager.ManagePowerupText(1);
                break;
            case 2:
            case 3:
            case 5:
                weaponType = choice;
                if (choice == 5) nextRapidShot = Time.time;
                if (weaponBoost != null) StopCoroutine(weaponBoost);
                weaponBoost = StartCoroutine(WeaponPowerDown());
                gameManager.ManagePowerupText(choice);
                break;
            case 4:
                hasShield = true;
                if (shieldPrefab != null) shieldPrefab.SetActive(true);
                gameManager.ManagePowerupText(4);
                break;
        }
    }

    void Shooting()
    {
        // Rapid fire starts automatically, and shares the existing three-second weapon timer.
        if (weaponType == 5)
        {
            if (Time.time < nextRapidShot) return;
            nextRapidShot = Time.time + Mathf.Max(0.05f, rapidFireInterval);
            Instantiate(bulletPrefab, transform.position + new Vector3(-0.22f, 0.5f, 0f), Quaternion.Euler(0, 0, 12f));
            Instantiate(bulletPrefab, transform.position + new Vector3(0f, 0.5f, 0f), Quaternion.identity);
            Instantiate(bulletPrefab, transform.position + new Vector3(0.22f, 0.5f, 0f), Quaternion.Euler(0, 0, -12f));
            return;
        }
        if (!Input.GetKeyDown(KeyCode.Space)) return;
        switch (weaponType)
        {
            case 1:
                Instantiate(bulletPrefab, transform.position + new Vector3(0, 0.5f, 0), Quaternion.identity);
                break;
            case 2:
                Instantiate(bulletPrefab, transform.position + new Vector3(-0.5f, 0.5f, 0), Quaternion.identity);
                Instantiate(bulletPrefab, transform.position + new Vector3(0.5f, 0.5f, 0), Quaternion.identity);
                break;
            case 3:
                Instantiate(bulletPrefab, transform.position + new Vector3(-0.5f, 0.5f, 0), Quaternion.Euler(0, 0, 45));
                Instantiate(bulletPrefab, transform.position + new Vector3(0, 0.5f, 0), Quaternion.identity);
                Instantiate(bulletPrefab, transform.position + new Vector3(0.5f, 0.5f, 0), Quaternion.Euler(0, 0, -45));
                break;
        }
    }

    void Movement()
    {
        horizontalInput = Input.GetAxis("Horizontal");
        verticalInput = Input.GetAxis("Vertical");
        transform.Translate(new Vector3(horizontalInput, verticalInput, 0) * Time.deltaTime * speed);

        Camera cam = Camera.main;
        if (cam == null || !cam.orthographic) return;

        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;
        float left = cam.transform.position.x - halfWidth;
        float right = cam.transform.position.x + halfWidth;
        float bottom = cam.transform.position.y - halfHeight;
        float middle = cam.transform.position.y;

        Vector3 position = transform.position;
        if (position.x < left || position.x > right)
            position.x = left + Mathf.Repeat(position.x - left, right - left);

        SpriteRenderer body = GetComponent<SpriteRenderer>();
        float lowerPadding = body != null ? Mathf.Max(0f, transform.position.y - body.bounds.min.y) : 0f;
        float upperPadding = body != null ? Mathf.Max(0f, body.bounds.max.y - transform.position.y) : 0f;
        float minY = bottom + lowerPadding;
        float maxY = middle - upperPadding;
        position.y = minY <= maxY ? Mathf.Clamp(position.y, minY, maxY) : (bottom + middle) * 0.5f;
        transform.position = position;
    }
}
