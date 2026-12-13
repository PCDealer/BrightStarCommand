using System;
using System.Collections;
using UnityEngine;

public class ZombieSpawner : MonoBehaviour
{
    [Header("Spawn Settings")]
    [SerializeField] private GameObject zombiePrefab;
    [SerializeField] private Transform[] spawnPoints;
    [Tooltip("How many zombies to spawn per second while active")]
    [SerializeField] private float spawnsPerSecond = 1.5f;
    [Tooltip("How long this spawner stays active (in seconds). 0 = runs until manually stopped")]
    [SerializeField] private float activeDuration = 10f;
    [Tooltip("Deactivate this GameObject automatically when finished")]
    [SerializeField] private bool disableGameObjectOnFinish = true;

    public bool IsSpawning { get; private set; }
    public event Action<ZombieSpawner> OnSpawnerFinished;

    private Coroutine spawnRoutine;

    void OnEnable()
    {
        StartSpawning();
    }

    void OnDisable()
    {
        StopSpawning(invokeFinishedEvent: false);
    }

    public void StartSpawning()
    {
        if (spawnRoutine != null)
        {
            StopCoroutine(spawnRoutine);
        }

        IsSpawning = true;
        spawnRoutine = StartCoroutine(SpawnLoop());
    }

    public void StopSpawning(bool invokeFinishedEvent = false)
    {
        if (spawnRoutine != null)
        {
            StopCoroutine(spawnRoutine);
            spawnRoutine = null;
        }

        if (!IsSpawning && !invokeFinishedEvent) return;

        IsSpawning = false;

        if (invokeFinishedEvent)
        {
            OnSpawnerFinished?.Invoke(this);
        }

        if (disableGameObjectOnFinish && gameObject.activeSelf)
        {
            gameObject.SetActive(false);
        }
    }

    private IEnumerator SpawnLoop()
    {
        float elapsed = 0f;
        float safeRate = Mathf.Max(0.05f, spawnsPerSecond);
        float interval = 1f / safeRate;
        float nextSpawnTime = 0f;

        while (activeDuration <= 0f || elapsed < activeDuration)
        {
            if (elapsed >= nextSpawnTime)
            {
                SpawnOneZombie();
                nextSpawnTime += interval;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        spawnRoutine = null;
        IsSpawning = false;
        OnSpawnerFinished?.Invoke(this);

        if (disableGameObjectOnFinish)
        {
            gameObject.SetActive(false);
        }
    }

    private void SpawnOneZombie()
    {
        if (zombiePrefab == null) return;

        Vector3 pos = transform.position;
        Quaternion rot = Quaternion.identity;

        if (spawnPoints != null && spawnPoints.Length > 0)
        {
            Transform chosen = spawnPoints[UnityEngine.Random.Range(0, spawnPoints.Length)];
            if (chosen != null)
            {
                pos = chosen.position;
                rot = chosen.rotation;
            }
        }

        Instantiate(zombiePrefab, pos, rot);
    }
}