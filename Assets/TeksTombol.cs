using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Daftar tombol yang SUDAH ADA di scene (Tabungan, Email, dll).
// Tiap tombol punya teksnya sendiri; saat ditekan, teks di dialogText berganti.
public class TeksPerTombol : MonoBehaviour
{
    [System.Serializable]
    public class Entri
    {
        [Tooltip("Hanya label untuk memudahkan Anda di Inspector.")]
        public string nama = "Tabungan";
        public Button tombol;
        [TextArea(2, 6)]
        public string teks;
        public UnityEvent onDipilih;
    }

    [Header("Tampilan")]
    public TextMeshProUGUI dialogText;
    [Tooltip("Teks yang tampil saat panel dibuka, sebelum ada tombol yang ditekan.")]
    [TextArea(2, 6)]
    public string teksAwal;
    [Tooltip("Mati = teks langsung tampil semua. Hidup = diketik huruf demi huruf.")]
    public bool efekKetik = false;
    public float delayPerHuruf = 0.04f;

    [Header("Daftar Tombol")]
    public List<Entri> daftar = new List<Entri>();

    private Coroutine routine;
    private bool sedangMengetik;
    private Entri entriSekarang;

    [Header("Tombol Tutup (Opsional)")]
    [Tooltip("Kalau diisi, menekan tombol ini akan menonaktifkan Panel Arah UI.")]
    public Button tombolTutup;
    public GameObject panelArahUI;
    void Awake()
    {
        foreach (Entri e in daftar)
        {
            if (e == null || e.tombol == null) continue;

            Entri salinan = e;
            e.tombol.onClick.AddListener(() => Pilih(salinan));
        }

        if (tombolTutup != null)
            tombolTutup.onClick.AddListener(TutupPanelArahUI);
    }

    void OnDestroy()
    {
        if (tombolTutup != null)
            tombolTutup.onClick.RemoveListener(TutupPanelArahUI);
    }

    public void TutupPanelArahUI()
    {
        if (panelArahUI == null) return;

        panelArahUI.SetActive(false);

        // Opsional: beri tahu kursor bahwa panel ini sudah ditutup
        if (UICursor.Instance != null)
            UICursor.Instance.ClosePanel(panelArahUI.transform);
    }

    void OnEnable()
    {
        entriSekarang = null;
        TampilkanTeks(teksAwal);
    }

    void OnDisable()
    {
        routine = null;
        sedangMengetik = false;
    }

    // Bisa dipanggil dari event lain: tampilkan teks milik elemen nomor tertentu (mulai dari 0).
    public void Tampilkan(int index)
    {
        if (index < 0 || index >= daftar.Count) return;
        Pilih(daftar[index]);
    }

    public void TampilkanAwal()
    {
        entriSekarang = null;
        TampilkanTeks(teksAwal);
    }

    private void Pilih(Entri e)
    {
        // Tombol yang sama ditekan lagi saat masih mengetik: tampilkan sisa teksnya
        if (sedangMengetik && e == entriSekarang)
        {
            if (routine != null) StopCoroutine(routine);
            routine = null;
            sedangMengetik = false;
            if (dialogText != null) dialogText.maxVisibleCharacters = int.MaxValue;
            return;
        }

        entriSekarang = e;
        TampilkanTeks(e.teks);
        e.onDipilih?.Invoke();
    }

    private void TampilkanTeks(string isi)
    {
        if (dialogText == null)
        {
            Debug.LogWarning("[TeksPerTombol] dialogText belum diisi.", this);
            return;
        }

        if (routine != null)
        {
            StopCoroutine(routine);
            routine = null;
        }
        sedangMengetik = false;

        if (efekKetik && isActiveAndEnabled && !string.IsNullOrEmpty(isi))
        {
            routine = StartCoroutine(Ketik(isi));
        }
        else
        {
            dialogText.text = isi;
            dialogText.maxVisibleCharacters = int.MaxValue;
        }
    }

    private IEnumerator Ketik(string isi)
    {
        sedangMengetik = true;

        dialogText.text = isi;
        dialogText.maxVisibleCharacters = 0;
        dialogText.ForceMeshUpdate();

        int total = dialogText.textInfo.characterCount;

        for (int i = 0; i < total; i++)
        {
            dialogText.maxVisibleCharacters = i + 1;
            yield return new WaitForSecondsRealtime(delayPerHuruf);
        }

        sedangMengetik = false;
        routine = null;
    }

    // Klik kanan nama komponen di Inspector untuk memakai ini.
    [ContextMenu("Isi daftar dari semua Button di bawah objek ini")]
    private void IsiDariTombolAnak()
    {
        foreach (Button b in GetComponentsInChildren<Button>(true))
        {
            bool sudahAda = daftar.Exists(x => x != null && x.tombol == b);
            if (sudahAda) continue;

            daftar.Add(new Entri { nama = b.name, tombol = b });
        }

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }
}