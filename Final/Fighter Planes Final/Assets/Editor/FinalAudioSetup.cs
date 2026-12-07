using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class FinalAudioSetup
{
    [MenuItem("Fighter Planes/Set Up Existing Audio")]
    public static void SetUpAudio()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Stop the game before setting up audio.");
            return;
        }

        GameManager manager = Object.FindObjectOfType<GameManager>();
        AudioClip music = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/music.wav");
        AudioClip shoot = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/shoot.wav");
        string bulletPath = "Assets/Prefab/Bullet.prefab";

        if (manager == null || music == null || shoot == null ||
            AssetDatabase.LoadAssetAtPath<GameObject>(bulletPath) == null)
        {
            Debug.LogWarning("Open the Game scene and check that the original music, shoot and Bullet assets are present.");
            return;
        }

        // Assign the music that is already in the project.
        Undo.RecordObject(manager, "Assign Menu Music");
        manager.menuMusic = music;
        EditorUtility.SetDirty(manager);
        PrefabUtility.RecordPrefabInstancePropertyModifications(manager);
        EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);

        // Each bullet plays its own sound when it is created.
        GameObject bullet = PrefabUtility.LoadPrefabContents(bulletPath);
        try
        {
            AudioSource sound = bullet.GetComponent<AudioSource>();
            if (sound == null)
            {
                sound = bullet.AddComponent<AudioSource>();
            }
            sound.enabled = true;
            sound.clip = shoot;
            sound.playOnAwake = true;
            sound.loop = false;
            sound.spatialBlend = 0f;
            sound.volume = 0.12f;
            PrefabUtility.SaveAsPrefabAsset(bullet, bulletPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(bullet);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("Audio setup finished. Save the Game scene with Ctrl+S.");
    }
}
