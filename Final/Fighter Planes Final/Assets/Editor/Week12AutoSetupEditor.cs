#if UNITY_EDITOR
using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Runs ONCE after Unity compiles the new scripts. Creates the coin prefab,
// adds a Score label by duplicating Lives, and wires GameManager automatically.
[InitializeOnLoad]
public static class Week12AutoSetupEditor
{
    private const string ScenePath = "Assets/Scenes/Game.unity";
    private const string CoinIconPath = "Assets/Week12Generated/CoinIcon.png";
    private const string CoinPrefabPath = "Assets/Week12Generated/Coin.prefab";
    private const string MarkerFilename = "WEEK12_AUTO_SETUP_PENDING.txt";

    static Week12AutoSetupEditor()
    {
        EditorApplication.delayCall += ApplyIfPending;
    }

    [MenuItem("Tools/Week 12/Run Score + Coin Setup")]
    public static void ApplyFromMenu()
    {
        Apply(true);
    }

    private static void ApplyIfPending()
    {
        Apply(false);
    }

    private static void Apply(bool manual)
    {
        string marker = Path.GetFullPath(Path.Combine(Application.dataPath, "..", MarkerFilename));
        if (!manual && !File.Exists(marker)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Week 12 auto setup: stop Play mode first.");
            return;
        }

        try
        {
            if (!File.Exists(Path.Combine(Application.dataPath, "Week12Generated", "CoinIcon.png")))
                throw new Exception("Missing generated coin image. Rerun RUN_SETUP.bat with Unity closed.");

            // Set up a real Unity sprite from the course's existing coin art.
            TextureImporter importer = AssetImporter.GetAtPath(CoinIconPath) as TextureImporter;
            if (importer == null) throw new Exception("CoinIcon.png has no TextureImporter yet.");
            if (importer.textureType != TextureImporterType.Sprite || importer.spritePixelsPerUnit != 700f)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 700f;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CoinIconPath);
            if (sprite == null) throw new Exception("Unity could not import CoinIcon.png as a Sprite.");

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CoinPrefabPath);
            if (prefab == null)
            {
                GameObject coin = new GameObject("Coin");
                SpriteRenderer spriteRenderer = coin.AddComponent<SpriteRenderer>();
                spriteRenderer.sprite = sprite;
                spriteRenderer.sortingOrder = 5;
                CircleCollider2D collider = coin.AddComponent<CircleCollider2D>();
                collider.isTrigger = true;
                collider.radius = 0.34f;
                coin.AddComponent<CoinPickup>();
                prefab = PrefabUtility.SaveAsPrefabAsset(coin, CoinPrefabPath);
                UnityEngine.Object.DestroyImmediate(coin);
                if (prefab == null) throw new Exception("Could not create coin prefab.");
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GameObject gmObject = GameObject.Find("GameManager");
            if (gmObject == null) throw new Exception("The scene does not have a GameManager object.");
            GameManager manager = gmObject.GetComponent<GameManager>();
            if (manager == null) throw new Exception("GameManager component is missing.");

            GameObject livesObject = GameObject.Find("Lives");
            if (livesObject == null) throw new Exception("Cannot find the Lives text to duplicate.");
            GameObject scoreObject = GameObject.Find("Score");
            if (scoreObject == null)
            {
                scoreObject = UnityEngine.Object.Instantiate(livesObject, livesObject.transform.parent);
                scoreObject.name = "Score";
            }
            TextMeshProUGUI scoreTMP = scoreObject.GetComponent<TextMeshProUGUI>();
            if (scoreTMP == null) throw new Exception("Score does not have a TextMeshProUGUI component.");
            scoreTMP.text = "Score: 0";
            scoreTMP.alignment = TextAlignmentOptions.Right;
            scoreTMP.raycastTarget = false;

            RectTransform rect = scoreObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = new Vector2(-20f, -40f);
            rect.sizeDelta = new Vector2(220f, 50f);

            manager.scoreText = scoreTMP;
            manager.coinPrefab = prefab;

            EditorUtility.SetDirty(scoreObject);
            EditorUtility.SetDirty(manager);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new Exception("Could not save Game.unity.");
            AssetDatabase.SaveAssets();

            if (File.Exists(marker)) File.Delete(marker);
            Debug.Log("WEEK 12 AUTO SETUP SUCCESS: Score UI and Coin prefab connected in Game scene. Press Play to test. Collect coins for +1; shoot enemies for +5.");
        }
        catch (Exception error)
        {
            Debug.LogError("WEEK 12 AUTO SETUP FAILED: " + error.Message + "\n" + error.StackTrace);
        }
    }
}
#endif
