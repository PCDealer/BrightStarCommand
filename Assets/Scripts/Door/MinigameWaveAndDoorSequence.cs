//using System.Collections;
//using System.Collections.Generic;
//using UnityEngine;
//using UnityEngine.Events;

//public class MinigameWaveAndDoorSequence : MonoBehaviour
//{
//    [Header("Instance Info")]
//    [SerializeField] private string sequenceId = "Panel_1_Sequence";

//    [Header("Target Overworld Panel (Unique Per Location)")]
//    [SerializeField] private OverworldMinigameTrigger targetOverworldPanel;
//    [SerializeField] private bool autoStartWhenPanelCompletes = true;

//    [Header("Zombie Spawners Wave (This Panel Only)")]
//    [SerializeField] private List<ZombieSpawner> zombieSpawners = new List<ZombieSpawner>();
//    [Tooltip("How long this wave's spawners stay active (in seconds) before deactivating and unlocking the door")]
//    [SerializeField] private float waveDuration = 10f;

//    [Header("Target Door After This Wave")]
//    [SerializeField] private PuzzleDoor puzzleDoorToUnlock;
//    [SerializeField] private UnityEvent onWaveEndedAndDoorUnlocked;

//    public string SequenceId => sequenceId;
//    public bool HasStarted => hasStarted;
//    public bool IsFinished => isFinished;

//    private bool hasStarted;
//    private bool isFinished;
//    private bool isSubscribed;
//    private Coroutine sequenceRoutine;

//    void OnEnable()
//    {
//        if (autoStartWhenPanelCompletes)
//        {
//            Subscribe();
//        }
//    }

//    void OnDisable()
//    {
//        Unsubscribe();
//        if (sequenceRoutine != null)
//        {
//            StopCoroutine(sequenceRoutine);
//            sequenceRoutine = null;
//        }
//    }

//    void Update()
//    {
//        // Backup poll in case targetOverworldPanel.HasCompleted flipped before subscription
//        if (autoStartWhenPanelCompletes && !hasStarted && !isFinished &&
//            targetOverworldPanel != null && targetOverworldPanel.HasCompleted)
//        {
//            BeginSequence();
//        }
//    }

//    private void Subscribe()
//    {
//        if (targetOverworldPanel == null || isSubscribed) return;
//        targetOverworldPanel.OnPanelCompleted += BeginSequence;
//        isSubscribed = true;
//    }

//    private void Unsubscribe()
//    {
//        if (targetOverworldPanel == null || !isSubscribed) return;
//        targetOverworldPanel.OnPanelCompleted -= BeginSequence;
//        isSubscribed = false;
//    }

//    public void BeginSequence()
//    {
//        if (hasStarted || isFinished) return;
//        hasStarted = true;

//        if (sequenceRoutine != null)
//        {
//            StopCoroutine(sequenceRoutine);
//        }

//        sequenceRoutine = StartCoroutine(RunWaveThenUnlockDoor());
//    }

//    private IEnumerator RunWaveThenUnlockDoor()
//    {
//        foreach (ZombieSpawner spawner in zombieSpawners)
//        {
//            if (spawner == null) continue;
//            spawner.gameObject.SetActive(true);
//            spawner.StartSpawning();
//        }

//        float waitTime = Mathf.Max(0f, waveDuration);
//        if (waitTime > 0f)
//        {
//            yield return new WaitForSeconds(waitTime);
//        }

//        foreach (ZombieSpawner spawner in zombieSpawners)
//        {
//            if (spawner == null) continue;
//            spawner.StopSpawning(invokeFinishedEvent: false);
//            spawner.gameObject.SetActive(false);
//        }

//        if (puzzleDoorToUnlock != null)
//        {
//            puzzleDoorToUnlock.UnlockDoor();
//        }

//        isFinished = true;
//        onWaveEndedAndDoorUnlocked?.Invoke();
//        sequenceRoutine = null;
//    }
//}