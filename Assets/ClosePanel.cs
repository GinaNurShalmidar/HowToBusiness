using UnityEngine;

// Pasang di tombol Seller. Saat diklik: tutup panel yang disebut, lalu buka panel tujuan.
public class ClosePanel : MonoBehaviour
{
    [Header("Panel yang ditutup saat tombol ini diklik")]
    public GameObject[] panelDitutup;

    [Header("Panel yang dibuka setelahnya (opsional)")]
    public GameObject panelDibuka;

    [Header("Tombol pertama di panel yang dibuka (opsional)")]
    public GameObject tombolPertama;

    public void Klik()
    {
        foreach (GameObject p in panelDitutup)
        {
            if (p != null) p.SetActive(false);
        }

        if (panelDibuka != null)
        {
            panelDibuka.SetActive(true);

            if (UICursor.Instance != null)
                UICursor.Instance.OpenPanel(panelDibuka.transform, tombolPertama);
        }
    }
}
