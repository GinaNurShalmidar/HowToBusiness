using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

// Preman menyerang di beberapa jam (default 12:00 dan 18:00) dan lari ke depan lapak.
// Tiap preman menyerang selama attackDuration detik setelah tiba, lalu hilang.
// Kalau preman berhasil menyerang sampai waktunya habis (tidak diusir), uang player dirampok.
// Player bisa mengusirnya dengan F (lihat PlayerController).
// Selama ada preman yang sedang menyerang, kamera bergetar di detik genap.
public class PremanManager : MonoBehaviour
{
    [Header("Waktu")]
    [Tooltip("Jam-jam preman menyerang. Tambah elemen kalau mau lebih dari dua kali sehari.")]
    public float[] raidHours = { 12f, 18f };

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

    [Header("Kehilangan Uang")]
    [Tooltip("Uang yang dirampok tiap preman yang BERHASIL menyerang (tidak diusir).")]
    public int moneyLossPerThug = 20;
    [Tooltip("Hidup = yang dirampok persentase dari uang player, bukan angka tetap.")]
    public bool useMoneyPercent = false;
    [Range(0f, 1f)] public float moneyLossPercent = 0.1f;

    [Header("Kamera")]
    public TopDownCamera cam;
    public float shakeIntensity = 0.25f;

    [Header("Event (opsional)")]
    public UnityEvent onRaidStart;
    public UnityEvent onStallUnderAttack;      // saat preman pertama tiba
    public UnityEvent onThugRepelled;          // preman diusir player (F)
    public UnityEvent onStallAttackSucceeded;  // waktu serangan habis
    public UnityEvent<int> onMoneyLost;        // parameter: jumlah uang yang hilang
    public UnityEvent onRaidEnd;

    readonly List<AIPreman> thugs = new List<AIPreman>();
    bool[] raidDone;
    int attackingCount;
    float attackTime;

    void OnEnable() { DayManager.OnDayChanged += HandleDayChanged; }
    void OnDisable() { DayManager.OnDayChanged -= HandleDayChanged; }

    void Update()
    {
        var dm = DayManager.instance;
        if (dm == null) return;

        CheckRaidTime(dm);
        UpdateShake(dm);
    }

    void CheckRaidTime(DayManager dm)
    {
        if (raidDone == null || raidDone.Length != raidHours.Length)
            raidDone = new bool[raidHours.Length];

        bool trigger = false;
        for (int i = 0; i < raidHours.Length; i++)
        {
            if (!raidDone[i] && dm.CurrentHour >= raidHours[i])
            {
                raidDone[i] = true;
                trigger = true;
            }
        }

        // Kalau waktu melompati dua jam sekaligus, hanya satu serangan yang jalan
        if (trigger) StartCoroutine(RaidRoutine());
    }

    IEnumerator RaidRoutine()
    {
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
            Debug.LogWarning("[PremanManager] Prefab / Spawn Points / Attack Points belum diisi.", this);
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
        // Preman yang sudah dibuang oleh EndRaid (ganti hari) diabaikan,
        // supaya uang tidak terpotong gara-gara objeknya dihancurkan.
        if (!thugs.Contains(thug)) return;

        if (thug.HasArrived) attackingCount = Mathf.Max(0, attackingCount - 1);
        thugs.Remove(thug);

        if (repelled)
        {
            onThugRepelled?.Invoke();
        }
        else
        {
            StealMoney();
            onStallAttackSucceeded?.Invoke();
        }
    }

    void StealMoney()
    {
        if (MoneyManager.Instance == null) return;

        int amount = useMoneyPercent
            ? Mathf.RoundToInt(MoneyManager.Instance.currentMoney * moneyLossPercent)
            : moneyLossPerThug;

        int lost = MoneyManager.Instance.LoseMoney(amount);
        if (lost > 0) onMoneyLost?.Invoke(lost);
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
        raidDone = new bool[raidHours.Length];
    }

    void EndRaid()
    {
        StopAllCoroutines();

        // Kosongkan daftar DULU, baru hancurkan, supaya callback OnThugFinished diabaikan
        var toDestroy = new List<AIPreman>(thugs);
        thugs.Clear();
        foreach (var t in toDestroy)
            if (t != null) Destroy(t.gameObject);

        attackingCount = 0;
        attackTime = 0f;
        if (cam != null) cam.shakeIntensity = 0f;
        onRaidEnd?.Invoke();
    }
}