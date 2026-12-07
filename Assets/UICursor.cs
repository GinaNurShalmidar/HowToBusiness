using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Kursor UI yang hanya bekerja di dalam "panel aktif" (panel terbuka paling atas).
// Panel didaftarkan lewat komponen UIPanelScope (otomatis) atau SelectFirstButton(panel).
[DefaultExecutionOrder(-100)]
public class UICursor : MonoBehaviour
{
    static UICursor instance;
    public static UICursor Instance
    {
        get
        {
            if (instance == null) instance = FindObjectOfType<UICursor>();
            return instance;
        }
    }

    [Header("Cursor Settings")]
    public RectTransform cursor;
    public Image cursorImage;
    public Vector2 padding = new Vector2(10f, 10f);
    public float moveSpeed = 25f;
    public Color warnaKursor = new Color(1f, 0.8f, 0f, 1f);

    [Header("Panel")]
    [Tooltip("Panel dengan CanvasGroup alpha 0 dianggap tertutup. Matikan kalau panel fade-in dari alpha 0.")]
    public bool alphaNolDianggapTertutup = true;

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

    // Buffer supaya tidak membuat array baru tiap frame
    private readonly List<Canvas> canvasBuf = new List<Canvas>();
    private readonly List<CanvasGroup> groupBuf = new List<CanvasGroup>();
    private readonly List<Selectable> selBuf = new List<Selectable>();

    void Awake()
    {
        instance = this;

        if (cursorImage != null)
        {
            cursorImage.raycastTarget = false;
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
            cursor.gameObject.SetActive(false);
            hasPos = false;
            return;
        }

        RectTransform target = sel.GetComponent<RectTransform>();

        if (target == null)
            return;

        lastSelected = sel;
        if (currentPanel != null) lastInPanel[currentPanel] = sel;

        cursor.gameObject.SetActive(true);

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

        float t = 1f - Mathf.Exp(
            -moveSpeed * Time.unscaledDeltaTime
        );

        smoothPos = Vector3.Lerp(smoothPos, goalPos, t);
        smoothSize = Vector2.Lerp(smoothSize, goalSize, t);

        cursor.position = smoothPos;
        cursor.sizeDelta = smoothSize;
    }

    // ---------- Panel aktif ----------

    private void UpdateCurrentPanel(EventSystem es)
    {
        // Buang panel teratas yang sudah tertutup (SetActive false / canvas disabled / alpha 0)
        while (panelStack.Count > 0 && !IsPanelOpen(panelStack[panelStack.Count - 1]))
            panelStack.RemoveAt(panelStack.Count - 1);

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

    private bool IsPanelOpen(Transform t)
    {
        if (t == null || !t.gameObject.activeInHierarchy)
            return false;

        t.GetComponentsInParent(false, canvasBuf);
        foreach (Canvas c in canvasBuf)
        {
            if (!c.enabled) return false;
        }

        if (alphaNolDianggapTertutup)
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
        return s != null &&
               s.navigation.mode != Navigation.Mode.None &&
               IsValid(s.gameObject);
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

        // Tombol favorit yang diatur di UIPanelScope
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
                             currentPanel.name + "), pilihan diabaikan.", button);
            return;
        }

        Select(es, button);
    }
}