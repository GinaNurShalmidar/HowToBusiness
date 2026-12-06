using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

// Mulai jam raidHour (default 18:00) preman muncul dan lari ke depan lapak.
// Tiap preman menyerang selama attackDuration detik setelah tiba, lalu hilang.
// Player bisa mengusirnya dengan F (lihat PlayerController).
// Selama ada preman yang sedang menyerang, kamera bergetar di detik genap.
public class PremanManager : MonoBehaviour
{
    [Header("Waktu")]
    public float raidHour = 18f;

    [Header("Preman")]
    public AIPreman thugPrefab;
    public int thugCount = 3;
    public float spawnDelay = 1.5f;        // jeda antar preman muncul
    public float attackDuration = 5f;      // lama tiap preman menyerang (detik)
    public Transform[] spawnPoints;        // harus di atas NavMesh

    [Header("Lapak")]
    public Transform lapak;                // pusat lapak (preman menghadap ke sini)
    public Transform[] attackPoints;       // titik di depan lapak (di atas NavMesh)
    public float attackSpread = 0.8f;      // sebaran posisi supaya tidak menumpuk

    [Header("Kamera")]
    public TopDownCamera cam;
    public float shakeIntensity = 0.25f;

    [Header("Event (opsional)")]
    public UnityEvent onRaidStart;
    public UnityEvent onStallUnderAttack;      // saat preman pertama tiba
    public UnityEvent onThugRepelled;          // preman diusir player (F)
    public UnityEvent onStallAttackSucceeded;  // waktu serangan habis (bisa dipakai untuk kerusakan/denda)
    public UnityEvent onRaidEnd;

    readonly List<AIPreman> thugs = new List<AIPreman>();
    bool raidToday;
    int attackingCount;
    float attackTime;

    void OnEnable() { DayManager.OnDayChanged += HandleDayChanged; }
    void OnDisable() { DayManager.OnDayChanged -= HandleDayChanged; }

    void Update()
    {
        var dm = DayManager.instance;
        if (dm == null) return;

        if (!raidToday && dm.CurrentHour >= raidHour)
        {
            raidToday = true;
            StartCoroutine(RaidRoutine());
        }

        UpdateShake(dm);
    }

    IEnumerator RaidRoutine()
    {
        attackingCount = 0;
        attackTime = 0f;
        onRaidStart?.Invoke();

        for (int i = 0; i < thugCount; i++)
        {
            SpawnThug(i);
            yield return new WaitForSeconds(spawnDelay);
        }
    }

    void SpawnThug(int index)
    {
        if (thugPrefab == null || spawnPoints.Length == 0 || attackPoints.Length == 0)
        {
            Debug.LogWarning("[ThugRaidManager] Prefab / Spawn Points / Attack Points belum diisi.", this);
            return;
        }

        Transform sp = spawnPoints[index % spawnPoints.Length];
        Vector3 spawnPos = sp.position;
        if (NavMesh.SamplePosition(spawnPos, out var hit, 3f, NavMesh.AllAreas))
            spawnPos = hit.position;

        AIPreman thug = Instantiate(thugPrefab, spawnPos, sp.rotation);
        thug.attackDuration = attackDuration;

        Transform ap = attackPoints[index % attackPoints.Length];
        Vector2 r = Random.insideUnitCircle * attackSpread;
        Vector3 dest = ap.position + new Vector3(r.x, 0f, r.y);
        if (NavMesh.SamplePosition(dest, out hit, 2f, NavMesh.AllAreas))
            dest = hit.position;

        thug.Init(dest, lapak, OnThugArrived, OnThugFinished);
        thugs.Add(thug);
    }

    void OnThugArrived(AIPreman thug)
    {
        attackingCount++;
        if (attackingCount == 1)
        {
            attackTime = 0f;
            onStallUnderAttack?.Invoke();
        }
    }

    void OnThugFinished(AIPreman thug, bool repelled)
    {
        if (thug.HasArrived) attackingCount = Mathf.Max(0, attackingCount - 1);
        thugs.Remove(thug);

        if (repelled) onThugRepelled?.Invoke();
        else onStallAttackSucceeded?.Invoke();
    }

    void UpdateShake(DayManager dm)
    {
        if (cam == null) return;

        bool paused = dm.isPaused || EffectKetik.WaktuBerhenti;
        if (attackingCount <= 0 || paused)
        {
            cam.shakeIntensity = 0f;
            return;
        }

        attackTime += Time.deltaTime;
        bool evenSecond = Mathf.FloorToInt(attackTime) % 2 == 0;
        cam.shakeIntensity = evenSecond ? shakeIntensity : 0f;
    }

    void HandleDayChanged(int day)
    {
        EndRaid();
        raidToday = false;
    }

    void EndRaid()
    {
        StopAllCoroutines();
        foreach (var t in thugs)
            if (t != null) Destroy(t.gameObject);
        thugs.Clear();

        attackingCount = 0;
        attackTime = 0f;
        if (cam != null) cam.shakeIntensity = 0f;
        onRaidEnd?.Invoke();
    }
}