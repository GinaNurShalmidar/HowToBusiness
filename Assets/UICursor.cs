using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Kursor UI yang hanya bekerja di dalam "panel aktif" (panel terbuka paling atas).
// Panel didaftarkan lewat komponen UIPanelScope (otomatis) atau OpenPanel / SelectFirstButton(panel).
[DefaultExecutionOrder(-100)]
public class UICursor : MonoBehaviour
{
    static UICursor instance;
    public static UICursor Instance
    {
        get
        {
            if (instance == null)
            {
                // Unity 2022: overload includeInactive tersedia (sejak 2020.1),
                // supaya Instance tetap ketemu walau objek kursor sedang nonaktif.
                instance = FindObjectOfType<UICursor>(true);
            }
            return instance;
        }
    }

    [Header("Cursor Settings")]
    public RectTransform cursor;
    public Image cursorImage;
    [Tooltip("Opsional. Kalau diisi, kursor disembunyikan lewat alpha, bukan dengan mematikan objek/Image.")]
    public CanvasGroup cursorGroup;
    public Vector2 padding = new Vector2(10f, 10f);
    public float moveSpeed = 25f;
    public Color warnaKursor = new Color(1f, 0.8f, 0f, 1f);

    [Header("Panel")]
    [Tooltip("Panel dengan CanvasGroup alpha 0 dianggap tertutup. Matikan kalau panel fade-in dari alpha 0.")]
    public bool alphaNolDianggapTertutup = true;
    [Tooltip("Lama (detik) menunggu tombol pertama siap setelah panel dibuka, misalnya saat fade-in.")]
    public float batasWaktuMenunggu = 2f;

    [Header("Validasi Tombol")]
    [Tooltip("Kalau dicentang, tombol dengan Navigation = None tetap boleh dipilih. Untuk kursor kustom biasanya ini yang diinginkan.")]
    public bool abaikanNavigationNone = true;

    [Header("Debug")]
    [Tooltip("Tampilkan penjelasan di Console kalau tombol tidak terpilih atau kursor ditarik balik.")]
    public bool debugLog = false;

    private GameObject lastSelected;
    private Vector3 smoothPos;
    private Vector2 smoothSize;
    private bool hasPos;

    private readonly Vector3[] corners = new Vector3[4];

    // Panel yang terbuka. Elemen paling akhir = panel teratas (yang aktif).
    private readonly List<Transform> panelStack = new List<Transform>();
    private readonly Dictionary<Transform, GameObject> lastInPanel = new Dictionary<Transform, GameObject>();
    private readonly Dictionary<Transform, GameObject> preferredFirst = new Dictionary<Transform, GameObject>();
    private Transform currentPanel;
    private Transform pendingSelectFirst;
    private float pendingDeadline;
    private float nextDebug;

    // Buffer supaya tidak membuat array baru tiap frame
    private readonly List<Canvas> canvasBuf = new List<Canvas>();
    private readonly List<CanvasGroup> groupBuf = new List<CanvasGroup>();
    private readonly List<Selectable> selBuf = new List<Selectable>();

    void Awake()
    {
        instance = this;

        if (cursor == null) cursor = transform as RectTransform;
        if (cursorImage == null && cursor != null) cursorImage = cursor.GetComponent<Image>();

        if (cursorImage != null)
            cursorImage.raycastTarget = false;

        // Peringatan dini: kursor yang jadi anak panel akan ikut mati saat panel ditutup.
        if (cursor != null && cursor.GetComponentInParent<UIPanelScope>(true) != null)
        {
            Debug.LogWarning("[UICursor] Objek kursor berada di dalam panel (UIPanelScope). " +
                             "Saat panel ditutup kursornya ikut nonaktif. Pindahkan ke Canvas terpisah yang selalu aktif.", this);
        }

        if (cursorImage == null && cursorGroup == null && cursor != null && cursor.gameObject == gameObject)
        {
            Debug.LogWarning("[UICursor] Tidak ada cursorImage / cursorGroup, dan kursor = objek script ini. " +
                             "Isi cursorImage atau cursorGroup di Inspector supaya kursor bisa disembunyikan dengan aman.", this);
        }
    }

    void LateUpdate()
    {
        EventSystem es = EventSystem.current;

        if (es == null || cursor == null)
            return;

        UpdateCurrentPanel(es);

        GameObject sel = es.currentSelectedGameObject;

        // Pilihan tidak valid, atau keluar dari panel aktif -> kembalikan ke panel aktif
        if (!IsValid(sel) || !InPanel(sel))
        {
            if (debugLog && sel != null)
            {
                Debug.Log("[UICursor] Ditarik balik. panel=" + (currentPanel ? currentPanel.name : "null") +
                          " dipilih=" + sel.name + " valid=" + IsValid(sel) + " diPanel=" + InPanel(sel), this);
            }

            sel = null;

            if (IsValid(lastSelected) && InPanel(lastSelected))
                sel = lastSelected;
            else
                sel = FindFirstSelectable(currentPanel);

            if (sel != null)
            {
                es.SetSelectedGameObject(sel);
                hasPos = false;
            }
        }

        if (sel == null)
        {
            if (debugLog && Time.unscaledTime >= nextDebug)
            {
                nextDebug = Time.unscaledTime + 1f;
                Debug.Log(Snapshot(), this);
            }

            // PENTING: jangan SetActive(false) pada objek kursor kalau script ini menempel di sana.
            TampilkanKursor(false);
            hasPos = false;
            return;
        }

        RectTransform target = sel.GetComponent<RectTransform>();

        if (target == null)
        {
            TampilkanKursor(false);
            return;
        }

        lastSelected = sel;
        if (currentPanel != null) lastInPanel[currentPanel] = sel;

        TampilkanKursor(true);

        if (cursorImage != null)
            cursorImage.color = warnaKursor;

        // Mengambil posisi sudut tombol dalam World Space
        target.GetWorldCorners(corners);

        Vector3 goalPos = (corners[0] + corners[2]) * 0.5f;

        // Menghitung ukuran tombol berdasarkan World Space
        Vector2 goalSize = new Vector2(
            Vector3.Distance(corners[0], corners[3]),
            Vector3.Distance(corners[0], corners[1])
        );

        // Konversi ukuran ke local scale cursor
        Vector3 scale = cursor.lossyScale;

        goalSize = new Vector2(
            goalSize.x / Mathf.Max(Mathf.Abs(scale.x), 0.0001f),
            goalSize.y / Mathf.Max(Mathf.Abs(scale.y), 0.0001f)
        );

        goalSize += padding;

        // Jika pertama kali muncul atau berpindah panel
        if (!hasPos)
        {
            smoothPos = goalPos;
            smoothSize = goalSize;
            hasPos = true;
        }

        float t = 1f - Mathf.Exp(-moveSpeed * Time.unscaledDeltaTime);

        smoothPos = Vector3.Lerp(smoothPos, goalPos, t);
        smoothSize = Vector2.Lerp(smoothSize, goalSize, t);

        cursor.position = smoothPos;
        cursor.sizeDelta = smoothSize;
    }

    // Sembunyikan kursor tanpa mematikan objek yang menjalankan script ini.
    private void TampilkanKursor(bool tampil)
    {
        if (cursorGroup != null)
        {
            cursorGroup.alpha = tampil ? 1f : 0f;
            cursorGroup.blocksRaycasts = false;
            cursorGroup.interactable = false;
            return;
        }

        if (cursorImage != null)
        {
            cursorImage.enabled = tampil;
            return;
        }

        // Fallback terakhir: hanya aman kalau kursor objek lain, bukan objek script ini.
        if (cursor != null && cursor.gameObject != gameObject)
            cursor.gameObject.SetActive(tampil);
    }

    // ---------- Panel aktif ----------

    private void UpdateCurrentPanel(EventSystem es)
    {
        // Buang panel teratas yang sudah tertutup (SetActive false / canvas disabled / alpha 0).
        // Panel yang baru dibuka dan masih menunggu tombolnya siap (mis. fade-in dari alpha 0) tidak dibuang.
        while (panelStack.Count > 0)
        {
            Transform atas = panelStack[panelStack.Count - 1];
            bool menunggu = atas == pendingSelectFirst && Time.unscaledTime < pendingDeadline;

            if (IsPanelOpen(atas, menunggu)) break;

            if (debugLog && atas == pendingSelectFirst)
                Debug.LogWarning("[UICursor] Panel '" + (atas ? atas.name : "null") +
                                 "' dianggap tertutup sebelum tombol pertamanya terpilih " +
                                 "(objek nonaktif, Canvas disabled, atau CanvasGroup alpha 0).", this);

            panelStack.RemoveAt(panelStack.Count - 1);
        }

        Transform top = panelStack.Count > 0 ? panelStack[panelStack.Count - 1] : null;
        bool changed = top != currentPanel;
        currentPanel = top;

        // Panel baru dibuka: pilih tombol pertamanya (diulang tiap frame sampai tombol siap)
        if (pendingSelectFirst != null)
        {
            if (pendingSelectFirst != currentPanel)
            {
                pendingSelectFirst = null;
            }
            else
            {
                GameObject first = FindFirstSelectable(currentPanel);
                if (first != null)
                {
                    Select(es, first);
                    pendingSelectFirst = null;
                    return;
                }

                if (Time.unscaledTime >= pendingDeadline)
                {
                    if (debugLog) Diagnosa(currentPanel);
                    pendingSelectFirst = null;
                }
            }
        }

        // Panel teratas berganti (misalnya panel di atas ditutup): kembali ke tombol terakhir di panel ini
        if (changed)
        {
            hasPos = false;

            GameObject restore;
            if (currentPanel != null &&
                lastInPanel.TryGetValue(currentPanel, out GameObject saved) &&
                IsValid(saved) && InPanel(saved))
            {
                restore = saved;
            }
            else
            {
                restore = FindFirstSelectable(currentPanel);
            }

            if (restore != null) Select(es, restore);
        }
    }

    private bool IsPanelOpen(Transform t, bool abaikanAlpha)
    {
        if (t == null || !t.gameObject.activeInHierarchy)
            return false;

        t.GetComponentsInParent(false, canvasBuf);
        foreach (Canvas c in canvasBuf)
        {
            if (!c.enabled) return false;
        }

        if (alphaNolDianggapTertutup && !abaikanAlpha)
        {
            t.GetComponentsInParent(false, groupBuf);
            foreach (CanvasGroup g in groupBuf)
            {
                if (g.alpha <= 0f) return false;
            }
        }

        return true;
    }

    private bool InPanel(GameObject go)
    {
        if (currentPanel == null) return true;   // tidak ada panel terdaftar = tanpa batasan
        return go != null && go.transform.IsChildOf(currentPanel);
    }

    // ---------- Validasi & pencarian tombol ----------

    private bool IsValid(GameObject go)
    {
        if (go == null || !go.activeInHierarchy)
            return false;

        Selectable s = go.GetComponent<Selectable>();

        if (s == null || !s.enabled || !s.IsInteractable())
            return false;

        go.GetComponentsInParent(false, canvasBuf);
        foreach (Canvas c in canvasBuf)
        {
            if (!c.enabled)
                return false;
        }

        go.GetComponentsInParent(false, groupBuf);
        foreach (CanvasGroup g in groupBuf)
        {
            if (g.alpha <= 0f || !g.interactable)
                return false;
        }

        return true;
    }

    private bool Usable(Selectable s)
    {
        if (s == null || !IsValid(s.gameObject))
            return false;

        if (!abaikanNavigationNone && s.navigation.mode == Navigation.Mode.None)
            return false;

        return true;
    }

    private GameObject FindFirstSelectable(Transform panel)
    {
        // Tidak ada panel terdaftar: perilaku lama (cari di seluruh scene)
        if (panel == null)
        {
            foreach (Selectable s in Selectable.allSelectablesArray)
            {
                if (Usable(s)) return s.gameObject;
            }
            return null;
        }

        // Tombol favorit yang diatur di UIPanelScope / OpenPanel
        if (preferredFirst.TryGetValue(panel, out GameObject pref) &&
            pref != null && pref.transform.IsChildOf(panel) && IsValid(pref))
        {
            return pref;
        }

        // Urutan Hierarchy, hanya di dalam panel ini
        panel.GetComponentsInChildren(true, selBuf);
        foreach (Selectable s in selBuf)
        {
            if (Usable(s)) return s.gameObject;
        }

        return null;
    }

    private void Select(EventSystem es, GameObject go)
    {
        es.SetSelectedGameObject(null);
        es.SetSelectedGameObject(go);

        lastSelected = go;
        hasPos = false;
    }

    // ---------- Diagnosis (hanya saat debugLog aktif) ----------

    private void Diagnosa(Transform panel)
    {
        if (panel == null) return;

        panel.GetComponentsInChildren(true, selBuf);

        if (selBuf.Count == 0)
        {
            Debug.LogWarning("[UICursor] Panel '" + panel.name + "' tidak punya Button/Selectable sama sekali " +
                             "di dalamnya. Pastikan tombol-tombolnya adalah ANAK dari panel ini.", panel);
            return;
        }

        foreach (Selectable s in selBuf)
        {
            Debug.LogWarning("[UICursor] Di panel '" + panel.name + "', tombol '" + s.name +
                             "' tidak bisa dipilih: " + Alasan(s), s);
        }
    }

    private string Alasan(Selectable s)
    {
        if (!s.gameObject.activeInHierarchy) return "objek nonaktif";
        if (!s.enabled) return "komponen disabled";
        if (!s.IsInteractable()) return "Interactable mati";
        if (!abaikanNavigationNone && s.navigation.mode == Navigation.Mode.None) return "Navigation = None";

        s.GetComponentsInParent(false, canvasBuf);
        foreach (Canvas c in canvasBuf)
        {
            if (!c.enabled) return "Canvas '" + c.name + "' disabled";
        }

        s.GetComponentsInParent(false, groupBuf);
        foreach (CanvasGroup g in groupBuf)
        {
            if (g.alpha <= 0f) return "CanvasGroup '" + g.name + "' alpha 0";
            if (!g.interactable) return "CanvasGroup '" + g.name + "' Interactable mati";
        }

        return "valid (seharusnya bisa dipilih)";
    }

    private string Snapshot()
    {
        var sb = new System.Text.StringBuilder();
        sb.Append("[UICursor] Tidak ada tombol terpilih. ");
        sb.Append("panelAktif=").Append(currentPanel ? currentPanel.name : "null");

        sb.Append(" | stack=[");
        for (int i = 0; i < panelStack.Count; i++)
        {
            if (i > 0) sb.Append(", ");
            sb.Append(panelStack[i] ? panelStack[i].name : "null");
        }
        sb.Append("]");

        sb.Append(" | menunggu=").Append(pendingSelectFirst ? pendingSelectFirst.name : "tidak");

        if (currentPanel != null)
        {
            currentPanel.GetComponentsInChildren(true, selBuf);
            int bisa = 0;
            foreach (Selectable s in selBuf) if (Usable(s)) bisa++;
            sb.Append(" | tombolDiPanelAktif=").Append(selBuf.Count).Append(" bisaDipilih=").Append(bisa);
        }

        int semua = 0;
        foreach (Selectable s in Selectable.allSelectablesArray) if (Usable(s)) semua++;
        sb.Append(" | bisaDipilihDiSeluruhScene=").Append(semua);

        // TAMBAHAN: alasan tombol yang sedang terpilih ditolak
        EventSystem es = EventSystem.current;
        GameObject sel = es != null ? es.currentSelectedGameObject : null;
        if (sel != null)
        {
            Selectable s = sel.GetComponent<Selectable>();
            sb.Append(" | dipilih=").Append(sel.name)
              .Append(" alasan=").Append(s != null ? Alasan(s) : "tidak ada komponen Selectable");
        }

        return sb.ToString();
    }

    // Klik kanan judul komponen UICursor saat Play -> Dump State
    [ContextMenu("Dump State")]
    private void DumpState()
    {
        Debug.Log(Snapshot(), this);
    }

    // ---------- API publik ----------

    // Daftarkan panel sebagai panel aktif dan pilih tombol pertamanya.
    public void OpenPanel(Transform panel, GameObject firstSelected)
    {
        if (panel == null)
            return;

        panelStack.Remove(panel);
        panelStack.Add(panel);

        lastInPanel.Remove(panel);
        if (firstSelected != null) preferredFirst[panel] = firstSelected;

        pendingSelectFirst = panel;
        pendingDeadline = Time.unscaledTime + batasWaktuMenunggu;
    }

    // Opsional: panel yang ditutup otomatis terdeteksi, jadi pemanggilan ini tidak wajib.
    public void ClosePanel(Transform panel)
    {
        panelStack.Remove(panel);
        if (pendingSelectFirst == panel) pendingSelectFirst = null;
    }

    // Kompatibel dengan kode lama (TestButton)
    public void SelectFirstButton(Transform panel)
    {
        OpenPanel(panel, null);
    }

    public void SelectButton(GameObject button)
    {
        EventSystem es = EventSystem.current;

        if (es == null || !IsValid(button))
            return;

        if (!InPanel(button))
        {
            Debug.LogWarning("[UICursor] " + button.name + " bukan bagian dari panel aktif (" +
                             (currentPanel != null ? currentPanel.name : "-") + "), pilihan diabaikan.", button);
            return;
        }

        Select(es, button);
    }
}
