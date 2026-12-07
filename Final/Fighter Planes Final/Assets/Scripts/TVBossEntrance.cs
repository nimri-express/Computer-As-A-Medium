using System.Collections;
using TMPro;
using UnityEngine;

// Final boss: modular weapons, damage, attack sequence and entrance.
public class TVBossEntrance : MonoBehaviour
{
    public Transform BossRoot { get; private set; }
    public Transform LeftArmRoot { get; private set; }
    public Transform TvRoot { get; private set; }
    public Transform RightArmRoot { get; private set; }
    public Transform RemoteRoot { get; private set; }

    public SpriteRenderer LeftArm { get; private set; }
    public SpriteRenderer RightArm { get; private set; }
    public SpriteRenderer TV { get; private set; }
    public SpriteRenderer Face { get; private set; }
    public SpriteRenderer Remote { get; private set; }
    public SpriteRenderer LeftArmCracks { get; private set; }
    public SpriteRenderer RightArmCracks { get; private set; }
    public SpriteRenderer TvCracks { get; private set; }
    public SpriteRenderer RemoteCracks { get; private set; }

    public bool EntranceComplete { get; private set; }
    public bool LeftBroken { get; private set; }
    public bool RightBroken { get; private set; }
    public bool RemoteBroken { get; private set; }

    // All attack timings are in seconds and use scaled game time.
    public float attackGap = 3f;
    public float spreadDuration = 1.6f;
    public float spreadInterval = 0.28f;
    public float laserWarningDuration = 1.5f;
    public float laserDuration = 1.2f;
    public float remoteRecoveryDuration = 2f;
    private Transform attackRoot;
    private Material laserMaterial;
    private Sprite spreadSprite, orbSprite;
    private bool started;
    private bool defeated;
    private GameManager manager;
    private Coroutine hurtRoutine;
    public const int WeaponHealth = 50;
    private BossWeaponHitbox leftHitbox, rightHitbox, remoteHitbox;
    private GameObject explosionPrefab;
    private AudioSource bossAudio;
    private TextMeshProUGUI warningLabel;
    private const float warningDuration = 2.0f;
    private const float slideDuration = 2.35f;
    private static readonly Color BossSky = new Color(0.38f, 0.12f, 0.16f, 1f);
    private readonly Vector3 remoteHiddenLocal = new Vector3(0f, -0.14f, 0f);
    private readonly Vector3 remoteExtendedLocal = new Vector3(0f, -2.35f, 0f);

    public void Begin(TextMeshProUGUI score, TextMeshProUGUI countdown)
    {
        if (started) return;
        started = true;
        manager = GetComponent<GameManager>();
        StartCoroutine(EnterBoss(score, countdown));
    }

    public static Sprite LoadSprite(string name)
    {
        string path = "FinalTVBoss/" + name;
        Sprite sprite = Resources.Load<Sprite>(path);
        if (sprite != null) return sprite;
        Texture2D texture = Resources.Load<Texture2D>(path);
        if (texture == null)
        {
            Debug.LogError("Boss image missing: " + path);
            return null;
        }
        return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
    }

    SpriteRenderer CreatePart(Transform parent, string name, string file, Vector2 position, int order, float width)
    {
        GameObject part = new GameObject(name, typeof(SpriteRenderer));
        part.transform.SetParent(parent, false);
        part.transform.localPosition = new Vector3(position.x, position.y, 0f);
        SpriteRenderer renderer = part.GetComponent<SpriteRenderer>();
        renderer.sprite = LoadSprite(file);
        renderer.sortingOrder = order;
        if (renderer.sprite != null)
            part.transform.localScale = Vector3.one * (width / renderer.sprite.bounds.size.x);
        return renderer;
    }

    SpriteRenderer CreateOverlay(SpriteRenderer target, string name, string file, int order, Color tint)
    {
        SpriteRenderer renderer = CreatePart(target.transform, name, file, Vector2.zero, order, 1f);
        if (renderer.sprite != null && target.sprite != null)
        {
            Vector3 size = target.sprite.bounds.size;
            Vector3 overlay = renderer.sprite.bounds.size;
            renderer.transform.localScale = new Vector3(size.x / overlay.x, size.y / overlay.y, 1f);
        }
        renderer.color = tint;
        renderer.gameObject.SetActive(false);
        return renderer;
    }

    TextMeshProUGUI CreateWarning(TextMeshProUGUI score)
    {
        Canvas canvas = score != null ? score.GetComponentInParent<Canvas>(true) : FindObjectOfType<Canvas>();
        if (canvas == null) return null;
        GameObject warning = new GameObject("BossWarning", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        RectTransform rect = warning.GetComponent<RectTransform>();
        rect.SetParent(canvas.transform, false);
        rect.anchorMin = new Vector2(0.05f, 0.5f);
        rect.anchorMax = new Vector2(0.95f, 0.5f);
        rect.sizeDelta = new Vector2(0f, 112f);
        rect.anchoredPosition = Vector2.zero;
        rect.SetAsLastSibling();
        TextMeshProUGUI text = warning.GetComponent<TextMeshProUGUI>();
        if (score != null) text.font = score.font;
        text.text = "WARNING!\nBOSS APPROACHING!";
        text.alignment = TextAlignmentOptions.Center;
        text.fontStyle = FontStyles.Bold;
        text.enableAutoSizing = true;
        text.fontSizeMin = 18f;
        text.fontSizeMax = 44f;
        text.color = new Color(1f, 0.88f, 0.60f);
        text.raycastTarget = false;
        return text;
    }

    void BuildBossHierarchy()
    {
        BossRoot = new GameObject("TVBoss").transform;
        LeftArmRoot = new GameObject("LeftArmRoot").transform;
        TvRoot = new GameObject("TvRoot").transform;
        RightArmRoot = new GameObject("RightArmRoot").transform;
        RemoteRoot = new GameObject("RemoteRoot").transform;

        LeftArmRoot.SetParent(BossRoot, false);
        TvRoot.SetParent(BossRoot, false);
        RightArmRoot.SetParent(BossRoot, false);
        RemoteRoot.SetParent(BossRoot, false);

        LeftArmRoot.localPosition = new Vector3(-4.58f, -0.62f, 0f);
        TvRoot.localPosition = Vector3.zero;
        RightArmRoot.localPosition = new Vector3(4.62f, -0.62f, 0f);
        RemoteRoot.localPosition = remoteHiddenLocal;

        LeftArm = CreatePart(LeftArmRoot, "Left_Bubble_Gun", "Left_Bubble_Gun", Vector2.zero, 11, 4.44f);
        RightArm = CreatePart(RightArmRoot, "Right_Camera", "Right_Camera", Vector2.zero, 11, 4.28f);
        // Face is behind the TV so later we can swap expressions without editing the TV body.
        Face = CreatePart(TvRoot, "Face", "Face_Normal", Vector2.zero, 11, 5.76f);
        TV = CreatePart(TvRoot, "TV_Head", "TV_Head", Vector2.zero, 12, 5.76f);
        Remote = CreatePart(RemoteRoot, "Remote", "Remote_Upside_Down", Vector2.zero, 10, 1.60f);
        Remote.gameObject.SetActive(false);

        LeftArmCracks = CreateOverlay(LeftArm, "LeftArmCracks", "Crack_Arm", 14, new Color(1f,1f,1f,0.95f));
        RightArmCracks = CreateOverlay(RightArm, "RightArmCracks", "Crack_Arm", 14, new Color(1f,1f,1f,0.95f));
        TvCracks = CreateOverlay(TV, "TvCracks", "Crack_TV", 15, new Color(1f,1f,1f,0.95f));
        RemoteCracks = CreateOverlay(Remote, "RemoteCracks", "Crack_Remote", 11, new Color(1f,1f,1f,0.95f));
    }

    public void SetNormalFace() => SetFace("Face_Normal");
    public void SetHurtFace() => SetFace("Face_Hurt");
    public void SetDeadFace() => SetFace("Face_Dead");

    void SetFace(string file)
    {
        if (Face == null) return;
        Face.sprite = LoadSprite(file);
    }

    public void BreakLeftArm()
    {
        if (LeftBroken) return;
        LeftBroken = true;
        if (LeftArm != null) LeftArm.color = new Color(0.78f, 0.78f, 0.78f, 1f);
        if (LeftArmCracks != null) LeftArmCracks.gameObject.SetActive(true);
        ShowHurtFace();
    }

    public void BreakRightArm()
    {
        if (RightBroken) return;
        RightBroken = true;
        if (RightArm != null) RightArm.color = new Color(0.78f, 0.78f, 0.78f, 1f);
        if (RightArmCracks != null) RightArmCracks.gameObject.SetActive(true);
        ShowHurtFace();
    }

    public void BreakRemote()
    {
        if (RemoteBroken) return;
        RemoteBroken = true;
        if (Remote != null)
        {
            Remote.gameObject.SetActive(true);
            RemoteRoot.localPosition = remoteExtendedLocal;
            Remote.color = new Color(0.78f, 0.78f, 0.78f, 1f);
        }
        if (RemoteCracks != null) RemoteCracks.gameObject.SetActive(true);
        ShowHurtFace();
    }

    public void BreakTVAndDie()
    {
        if (TV != null) TV.color = new Color(0.72f, 0.72f, 0.72f, 1f);
        if (TvCracks != null) TvCracks.gameObject.SetActive(true);
        SetDeadFace();
    }

    void ShowHurtFace()
    {
        if (hurtRoutine != null) StopCoroutine(hurtRoutine);
        hurtRoutine = StartCoroutine(FlashHurtFace());
    }

    IEnumerator FlashHurtFace()
    {
        SetHurtFace();
        yield return new WaitForSeconds(0.7f);
        if (!defeated) SetNormalFace();
    }


    public void AbortEncounter()
    {
        StopAllCoroutines();
        ClearAttacks();
        if (warningLabel != null) Destroy(warningLabel.gameObject);
        if (BossRoot != null) Destroy(BossRoot.gameObject);
    }

    void EnableDamage()
    {
        leftHitbox = AttachHitbox(LeftArm, 0);
        rightHitbox = AttachHitbox(RightArm, 1);
        remoteHitbox = AttachHitbox(Remote, 2);
        remoteHitbox.SetVulnerable(false);
        attackRoot = new GameObject("BossAttackEffects").transform;
        spreadSprite = LoadSprite("Spread_Laser_Shot");
        orbSprite = LoadSprite("Yellow_Energy_Orb");
        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null) laserMaterial = new Material(shader);
        StartCoroutine(AttackRotation());
    }

    BossWeaponHitbox AttachHitbox(SpriteRenderer renderer, int id)
    {
        BossWeaponHitbox hitbox = renderer.gameObject.AddComponent<BossWeaponHitbox>();
        hitbox.Initialize(this, id, WeaponHealth);
        return hitbox;
    }

    bool EncounterActive => !defeated && manager != null && !manager.GameEnded && BossRoot != null;

    bool WeaponAvailable(int index)
    {
        return index == 0 ? !LeftBroken : index == 1 ? !RightBroken : !RemoteBroken;
    }

    IEnumerator AttackRotation()
    {
        int next = 0;
        yield return new WaitForSeconds(attackGap);
        while (EncounterActive)
        {
            // Advance past broken weapons without spending a turn on them.
            int checkedCount = 0;
            while (checkedCount < 3 && !WeaponAvailable(next))
            {
                next = (next + 1) % 3;
                checkedCount++;
            }
            if (checkedCount == 3) yield break;
            int current = next;
            next = (next + 1) % 3;
            if (current == 0) yield return SpreadAttack();
            else if (current == 1) yield return OrbAttack();
            else yield return TripleLaserAttack();
            if (!EncounterActive) yield break;
            yield return new WaitForSeconds(attackGap);
        }
    }

    Vector2 Muzzle(SpriteRenderer part, float xFraction)
    {
        Bounds b = part.bounds;
        return new Vector2(Mathf.Lerp(b.min.x, b.max.x, xFraction), b.min.y + 0.12f);
    }

    BossAttackProjectile LaunchProjectile(Sprite sprite, Vector2 origin, Vector2 direction,
        float speed, float size, bool bounce)
    {
        if (sprite == null || attackRoot == null) return null;
        GameObject obj = new GameObject(bounce ? "BossEnergyOrb" : "BossSpreadShot", typeof(SpriteRenderer));
        obj.transform.SetParent(attackRoot, false);
        obj.transform.position = origin;
        SpriteRenderer sr = obj.GetComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 17;
        float extent = bounce ? sprite.bounds.size.x : sprite.bounds.size.y;
        obj.transform.localScale = Vector3.one * (size / Mathf.Max(0.01f, extent));
        if (!bounce)
            obj.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + 90f);
        BossAttackProjectile projectile = obj.AddComponent<BossAttackProjectile>();
        projectile.Initialize(manager, direction.normalized * speed, bounce, bounce ? size * 0.46f : 0.09f);
        return projectile;
    }

    IEnumerator SpreadAttack()
    {
        float elapsed = 0f;
        int burst = 0;
        // Short outward fans, never a solid wall of bullets.
        while (EncounterActive && !LeftBroken && elapsed < spreadDuration)
        {
            Vector2 origin = Muzzle(LeftArm, 0.37f);
            float offset = (burst % 2 == 0) ? -7f : 7f;
            for (int i = -2; i <= 2; i++)
            {
                float angle = (i * 19f + 12f + offset) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));
                LaunchProjectile(spreadSprite, origin, dir, 5.8f, 0.43f, false);
            }
            burst++;
            float delay = Mathf.Max(0.05f, spreadInterval);
            elapsed += delay;
            yield return new WaitForSeconds(delay);
        }
        // Let the last shots travel out before the three-second rest.
        yield return WaitForProjectiles();
    }

    IEnumerator OrbAttack()
    {
        float[] angles = { -42f, 12f, 48f };
        for (int i = 0; i < angles.Length; i++)
        {
            if (!EncounterActive || RightBroken) break;
            float angle = angles[i] * Mathf.Deg2Rad;
            LaunchProjectile(orbSprite, Muzzle(RightArm, 0.65f),
                new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)), 7.5f, 0.88f, true);
            if (i < angles.Length - 1) yield return new WaitForSeconds(0.25f);
        }
        yield return WaitForProjectiles();
    }

    IEnumerator WaitForProjectiles()
    {
        while (EncounterActive && attackRoot != null && attackRoot.childCount > 0)
            yield return null;
    }

    IEnumerator TripleLaserAttack()
    {
        if (!EncounterActive || RemoteBroken) yield break;
        Remote.gameObject.SetActive(true);
        // Enable the hitbox once the remote is fully visible.
        yield return MoveRemote(remoteExtendedLocal, 0.45f);
        if (!EncounterActive || RemoteBroken) yield break;
        remoteHitbox.SetVulnerable(true);
        Camera cam = Camera.main;
        if (cam != null && laserMaterial != null)
        {
            Vector2 origin = Muzzle(Remote, 0.5f);
            float halfWidth = cam.orthographicSize * cam.aspect;
            float bottom = cam.transform.position.y - cam.orthographicSize;
            float left = cam.transform.position.x - halfWidth;
            float right = cam.transform.position.x + halfWidth;
            Vector2[] ends = {
                new Vector2(left + halfWidth * 0.20f, bottom),
                new Vector2(origin.x, bottom),
                new Vector2(right - halfWidth * 0.20f, bottom)
            };
            GameObject beams = new GameObject("TripleLaser");
            beams.transform.SetParent(attackRoot, false);
            LineRenderer[] outer = new LineRenderer[3];
            LineRenderer[] core = new LineRenderer[3];
            for (int i = 0; i < 3; i++)
            {
                outer[i] = CreateBeam(beams.transform, origin, ends[i], 0.34f, new Color(1f, 0.22f, 0.28f, 0.23f), 16);
                core[i] = CreateBeam(beams.transform, origin, ends[i], 0.055f, new Color(1f, 0.83f, 0.84f, 0.55f), 17);
            }
            float elapsed = 0f;
            while (EncounterActive && !RemoteBroken && elapsed < laserWarningDuration)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
            if (EncounterActive && !RemoteBroken)
            {
                for (int i = 0; i < 3; i++)
                {
                    SetBeam(outer[i], 0.34f, new Color(1f, 0.24f, 0.29f, 1f));
                    SetBeam(core[i], 0.12f, new Color(1f, 0.87f, 0.87f, 1f));
                }
                elapsed = 0f;
                // Warning is purely visual. Only this firing interval damages the player.
                while (EncounterActive && !RemoteBroken && elapsed < laserDuration)
                {
                    PlayerController player = FindObjectOfType<PlayerController>();
                    if (player != null && player.lives > 0)
                    {
                        Vector2 p = player.transform.position;
                        for (int i = 0; i < 3; i++)
                            if (BossAttackProjectile.DistanceToSegment(p, origin, ends[i]) <= 0.17f + 0.20f)
                            {
                                player.LoseALife();
                                break;
                            }
                    }
                    elapsed += Time.deltaTime;
                    yield return null;
                }
            }
            if (beams != null) Destroy(beams);
        }
        if (!EncounterActive || RemoteBroken) yield break;
        // An exposed recovery window makes it practical to shoot the remote.
        float recovery = 0f;
        while (EncounterActive && !RemoteBroken && recovery < remoteRecoveryDuration)
        {
            recovery += Time.deltaTime;
            yield return null;
        }
        if (!EncounterActive || RemoteBroken) yield break;
        yield return MoveRemote(remoteHiddenLocal, 0.45f);
        if (!RemoteBroken)
        {
            remoteHitbox.SetVulnerable(false);
            Remote.gameObject.SetActive(false);
        }
    }

    LineRenderer CreateBeam(Transform parent, Vector2 start, Vector2 end, float width, Color color, int order)
    {
        GameObject obj = new GameObject("LaserBeam", typeof(LineRenderer));
        obj.transform.SetParent(parent, false);
        LineRenderer line = obj.GetComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.positionCount = 2;
        line.SetPosition(0, new Vector3(start.x, start.y, 0f));
        line.SetPosition(1, new Vector3(end.x, end.y, 0f));
        line.sharedMaterial = laserMaterial;
        line.sortingOrder = order;
        line.numCapVertices = 0;
        SetBeam(line, width, color);
        return line;
    }

    void SetBeam(LineRenderer line, float width, Color color)
    {
        line.startWidth = line.endWidth = width;
        line.startColor = line.endColor = color;
    }

    void ClearAttacks()
    {
        if (attackRoot != null)
        {
            attackRoot.gameObject.SetActive(false);
            Destroy(attackRoot.gameObject);
            attackRoot = null;
        }
    }

    void OnDestroy()
    {
        ClearAttacks();
        if (laserMaterial != null) Destroy(laserMaterial);
    }

    IEnumerator MoveRemote(Vector3 target, float duration)
    {
        Vector3 from = RemoteRoot.localPosition;
        float elapsed = 0f;
        while (elapsed < duration && !RemoteBroken && !defeated)
        {
            elapsed += Time.deltaTime;
            RemoteRoot.localPosition = Vector3.Lerp(from, target, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }
        if (!RemoteBroken && !defeated) RemoteRoot.localPosition = target;
    }

    public void WeaponDestroyed(int id, Vector3 position)
    {
        if (defeated || manager == null || manager.GameEnded) return;
        if (id == 0) BreakLeftArm();
        else if (id == 1) BreakRightArm();
        else BreakRemote();
        manager.SpawnGuaranteedHeart(position);
        SpawnExplosion(position, 0.7f);
        PlayWeaponBreakSound();
        if (LeftBroken && RightBroken && RemoteBroken)
        {
            defeated = true;
            ClearAttacks();
            if (hurtRoutine != null) StopCoroutine(hurtRoutine);
            BreakTVAndDie();
            StartCoroutine(DefeatSequence());
        }
    }

    // Keep boss sounds separate from the menu and regular explosion effects.
    void PlayBossSound(AudioClip clip, float volume)
    {
        if (clip == null) return;
        if (bossAudio == null)
        {
            bossAudio = gameObject.AddComponent<AudioSource>();
            bossAudio.playOnAwake = false;
            bossAudio.spatialBlend = 0f;
        }
        bossAudio.PlayOneShot(clip, volume);
    }

    void PlayWeaponBreakSound()
    {
        AudioClip clip = Resources.Load<AudioClip>("BossAudio/WeaponBreak");
        PlayBossSound(clip, 0.4f);
    }

    void PlayFinalExplosionSound()
    {
        if (explosionPrefab == null) return;
        AudioSource source = explosionPrefab.GetComponentInChildren<AudioSource>(true);
        if (source != null)
            PlayBossSound(source.clip, 0.6f);
    }

    void SpawnExplosion(Vector3 position, float scale)
    {
        if (explosionPrefab == null) return;
        GameObject effect = Instantiate(explosionPrefab, position, Quaternion.identity);
        effect.transform.localScale *= scale;
        foreach (SpriteRenderer sr in effect.GetComponentsInChildren<SpriteRenderer>()) sr.sortingOrder = 18;
        foreach (AudioSource source in effect.GetComponentsInChildren<AudioSource>()) source.mute = true;
    }

    IEnumerator DefeatSequence()
    {
        PlayFinalExplosionSound();
        // Leave the final heart in play during the explosion sequence.
        for (int i = 0; i < 6; i++)
        {
            Vector3 position = TV.transform.position + new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(-0.8f, 0.8f), 0f);
            SpawnExplosion(position, 1.0f);
            yield return new WaitForSeconds(0.3f);
        }
        if (BossRoot != null) Destroy(BossRoot.gameObject);
        if (manager != null) manager.EndGame(true);
    }

    IEnumerator EnterBoss(TextMeshProUGUI score, TextMeshProUGUI countdown)
    {
        Camera cam = Camera.main;
        if (cam == null || !cam.orthographic)
        {
            Debug.LogError("Boss entrance needs the existing orthographic Main Camera.");
            yield break;
        }
        Color originalSky = cam.backgroundColor;
        TextMeshProUGUI warning = CreateWarning(score);
        warningLabel = warning;
        float elapsed = 0f;
        while (elapsed < warningDuration)
        {
            elapsed += Time.deltaTime;
            cam.backgroundColor = Color.Lerp(originalSky, BossSky, Mathf.Clamp01(elapsed / warningDuration));
            if (warning != null)
                warning.alpha = Mathf.FloorToInt(elapsed / 0.25f) % 2 == 0 ? 1f : 0.15f;
            yield return null;
        }
        cam.backgroundColor = BossSky;
        if (warning != null) Destroy(warning.gameObject);

        foreach (Enemy enemy in FindObjectsOfType<Enemy>()) Destroy(enemy.gameObject);
        if (FindObjectOfType<PlayerController>() == null) yield break;

        BuildBossHierarchy();
        float halfHeight = cam.orthographicSize;
        float screenWidth = 2f * halfHeight * cam.aspect;
        float scale = Mathf.Min(screenWidth * 0.83f / 13.6f, halfHeight * 0.77f / 5.6f);
        BossRoot.localScale = Vector3.one * scale;
        Vector3 target = new Vector3(cam.transform.position.x, cam.transform.position.y + halfHeight * 0.44f, 0f);
        Vector3 start = new Vector3(target.x, cam.transform.position.y + halfHeight + 5.0f * scale, 0f);
        BossRoot.position = start;
        elapsed = 0f;
        while (elapsed < slideDuration)
        {
            elapsed += Time.deltaTime;
            BossRoot.position = Vector3.Lerp(start, target, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / slideDuration)));
            yield return null;
        }
        BossRoot.position = target;
        if (countdown != null) countdown.text = "BOSS BATTLE";
        SetNormalFace();
        EntranceComplete = true;
        PlayerController player = FindObjectOfType<PlayerController>();
        if (player != null) explosionPrefab = player.explosionPrefab;
        EnableDamage();
    }
}
