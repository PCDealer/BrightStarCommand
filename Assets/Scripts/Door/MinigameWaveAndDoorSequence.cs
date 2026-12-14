using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class MinigameWaveAndDoorSequence : MonoBehaviour
{
    [Header("Label (To Tell Multiple Sequences Apart)")]
    [SerializeField] private string sequenceName = "Sequence 1";

    [Header("Holdout Lockdown (Doors That Lock & Close During Wave)")]
    [SerializeField] private List<KeycardDoor> keycardDoorsToCloseDuringWave = new List<KeycardDoor>();
    [SerializeField] private bool reopenClosedKeycardDoorsWhenWaveEnds = false;
    [SerializeField] private List<PuzzleDoor> puzzleDoorsToLockDuringWave = new List<PuzzleDoor>();

    [Header("Step 1: Zombie Spawners Wave")]
    [SerializeField] private List<ZombieSpawner> zombieSpawners = new List<ZombieSpawner>();
    [SerializeField] private float waveDuration = 10f;

    [Header("Step 2: Doors & Events After Wave Ends")]
    [SerializeField] private List<PuzzleDoor> puzzleDoorsToUnlock = new List<PuzzleDoor>();
    [SerializeField] private UnityEvent onWaveFinished;

    private bool hasStarted;
    private Coroutine sequenceRoutine;

    public void BeginSequence()
    {
        if (hasStarted) return;
        hasStarted = true;

        if (sequenceRoutine != null)
        {
            StopCoroutine(sequenceRoutine);
        }

        sequenceRoutine = StartCoroutine(SequenceRoutine());
    }

    private IEnumerator SequenceRoutine()
    {
        foreach (KeycardDoor kd in keycardDoorsToCloseDuringWave)
        {
            if (kd == null) continue;
            kd.ForceCloseForHoldout();
        }

        foreach (PuzzleDoor pd in puzzleDoorsToLockDuringWave)
        {
            if (pd == null) continue;
            pd.LockAndCloseForHoldout();
        }

        foreach (ZombieSpawner spawner in zombieSpawners)
        {
            if (spawner == null) continue;
            spawner.gameObject.SetActive(true);
            spawner.StartSpawning();
        }

        if (waveDuration > 0f)
        {
            yield return new WaitForSeconds(waveDuration);
        }

        foreach (ZombieSpawner spawner in zombieSpawners)
        {
            if (spawner == null) continue;
            spawner.StopSpawning(invokeFinishedEvent: false);
            spawner.gameObject.SetActive(false);
        }

        foreach (KeycardDoor kd in keycardDoorsToCloseDuringWave)
        {
            if (kd == null) continue;
            kd.ReleaseHoldoutLock(reopenClosedKeycardDoorsWhenWaveEnds);
        }

        foreach (PuzzleDoor pd in puzzleDoorsToUnlock)
        {
            if (pd == null) continue;
            pd.UnlockDoor();
        }

        onWaveFinished?.Invoke();
        sequenceRoutine = null;
    }
}