#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Adds Week 13 content to a COPY of the working Week 12 project.
// Does NOT replace the scene, camera, player sprite, collider or movement.
[InitializeOnLoad]
public static class Week13Additions
{
    const string ScenePath = "Assets/Scenes/Game.unity";
    const string PendingFile = "WEEK13_ADD_ONLY_PENDING.txt";
    static Week13Additions() { EditorApplication.delayCall += RunIfPending; }

    [MenuItem("Tools/Fighter Planes/Add Week 13 to Week 12")]
    public static void RunManually() { Apply(); }

    static void RunIfPending()
    {
        string path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, PendingFile);
        if (File.Exists(path)) Apply();
    }

    static void EnsureTag()
    {
        UnityEngine.Object[] asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (asset == null || asset.Length == 0) throw new Exception("Cannot find TagManager.asset");
        SerializedObject so = new SerializedObject(asset[0]);
        SerializedProperty tags = so.FindProperty("tags");
        if (tags == null) throw new Exception("Cannot find Unity tags array");
        for (int i = 0; i < tags.arraySize; i++)
            if (tags.GetArrayElementAtIndex(i).stringValue == "Powerup") return;
        int n = tags.arraySize;
        tags.InsertArrayElementAtIndex(n);
        tags.GetArrayElementAtIndex(n).stringValue = "Powerup";
        so.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
    }

    static GameObject EnsurePlayerChildren()
    {
        const string path = "Assets/Prefab/Player.prefab";
        var player = PrefabUtility.LoadPrefabContents(path);
        if (player == null) throw new Exception("Missing the original Week 12 Player prefab");
        try
        {
            var script = player.GetComponent<PlayerController>();
            if (script == null) throw new Exception("Original Player has no PlayerController");
            GameObject shield = ChildWithSprite(player.transform, "Shield", 
                "Assets/Sprites/Player_Shield/Shields_00000.png", 1,
                new Vector3(-0.28f, 0, 0), new Vector3(1.1061f, 1.1061f, 1.1061f));
            GameObject thruster = ChildWithSprite(player.transform, "Thruster",
                "Assets/Sprites/Thruster/Thruster_00000.png", 0,
                new Vector3(-0.19f, -2.3f, 0), Vector3.one);
            script.shieldPrefab = shield;
            script.thrusterPrefab = thruster;
            // Keep original parent sprite, collider, audio, and controller.
            GameObject result = PrefabUtility.SaveAsPrefabAsset(player, path);
            if (result == null) throw new Exception("Could not save Player prefab");
        }
        finally { PrefabUtility.UnloadPrefabContents(player); }
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    static GameObject ChildWithSprite(Transform parent, string name, string spritePath, 
        int sorting, Vector3 localPosition, Vector3 localScale)
    {
        Transform existing = parent.Find(name);
        GameObject child = existing != null ? existing.gameObject : new GameObject(name);
        child.transform.SetParent(parent, false);
        child.transform.localPosition = localPosition;
        child.transform.localScale = localScale;
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        if (sprite == null) throw new Exception("Missing course sprite: " + spritePath);
        SpriteRenderer renderer = child.GetComponent<SpriteRenderer>();
        if (renderer == null) renderer = child.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = sorting;
        child.SetActive(false);
        return child;
    }

    static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        try
        {
            AssetDatabase.Refresh();
            EnsureTag();
            GameObject player = EnsurePlayerChildren();
            GameObject orb = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Powerup.prefab");
            if (orb == null) throw new Exception("Missing supplied Powerup prefab");

            Scene active = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GameObject gmObject = GameObject.Find("GameManager");
            GameManager gm = gmObject != null ? gmObject.GetComponent<GameManager>() : null;
            if (gm == null) throw new Exception("GameManager not present in the original Game scene");
            gm.playerPrefab = player;
            gm.powerupPrefab = orb;

            GameObject audio = GameObject.Find("AudioPlayer");
            if (audio == null) audio = new GameObject("AudioPlayer");
            AudioSource src = audio.GetComponent<AudioSource>();
            if (src == null) src = audio.AddComponent<AudioSource>();
            src.enabled = true;
            src.playOnAwake = false;
            src.spatialBlend = 0;
            gm.audioPlayer = audio;
            gm.powerupSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/powerup.wav");
            gm.powerdownSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/powerdown.wav");

            // Preserve existing score and lives UI and its original font and scaling.
            GameObject canvas = GameObject.Find("Canvas");
            GameObject lives = GameObject.Find("Lives");
            if (canvas == null || lives == null) throw new Exception("Lives/Canvas from Week 12 is missing");
            GameObject label = GameObject.Find("PowerupText");
            if (label == null)
            {
                label = UnityEngine.Object.Instantiate(lives, canvas.transform);
                label.name = "PowerupText";
            }
            TextMeshProUGUI tmp = label.GetComponent<TextMeshProUGUI>();
            if (tmp == null) throw new Exception("PowerupText lacks TextMeshProUGUI");
            tmp.text = "";
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 23;
            tmp.raycastTarget = false;
            RectTransform rect = label.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0, -72);
            rect.sizeDelta = new Vector2(420, 60);
            gm.powerupText = tmp;
            if (gm.powerupSound == null || gm.powerdownSound == null)
                Debug.LogWarning("WEEK 13 AUDIO: a sound could not import; check the Unity Console and audio settings. Game and controls still prepared.");

            EditorUtility.SetDirty(label);
            EditorUtility.SetDirty(gm);
            EditorSceneManager.MarkSceneDirty(active);
            EditorSceneManager.SaveScene(active);
            AssetDatabase.SaveAssets();
            string marker = Path.Combine(Directory.GetParent(Application.dataPath).FullName, PendingFile);
            if (File.Exists(marker)) File.Delete(marker);
            Debug.Log("WEEK 13 ADDITIONS READY: Week 12 game intact. Try Play, WASD/arrow keys + Space, pick up an orb.");
        }
        catch (Exception e)
        {
            Debug.LogError("WEEK 13 ADDITIONS NEED ATTENTION: " + e.Message + "\\n" + e.StackTrace);
        }
    }
}
#endif
