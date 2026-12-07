using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Enemy : MonoBehaviour
{
    public GameObject explosionPrefab;

    private GameManager gameManager;
    private bool defeated;

    void Start()
    {
        gameManager = GameObject.Find("GameManager").GetComponent<GameManager>();
    }

    private void OnTriggerEnter2D(Collider2D whatDidIHit)
    {
        if (defeated) return;

        if (whatDidIHit.CompareTag("Player"))
        {
            defeated = true;
            whatDidIHit.GetComponent<PlayerController>().LoseALife();
            Instantiate(explosionPrefab, transform.position, Quaternion.identity);
            Destroy(gameObject);
        }
        else if (whatDidIHit.CompareTag("Weapons"))
        {
            defeated = true;
            Destroy(whatDidIHit.gameObject);
            Instantiate(explosionPrefab, transform.position, Quaternion.identity);
            gameManager.AddScore(5);
            gameManager.RegisterEnemyDefeat();
            gameManager.TrySpawnHeartPickup(transform.position);
            Destroy(gameObject);
        }
    }
}
