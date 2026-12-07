using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Tekan action -> buka panel. Tekan lagi -> tutup panel yang sama.
public class SpecialButton : MonoBehaviour
{
    [Header("Input")]
    public InputActionReference aksi;

    [Header("Panel")]
    public GameObject panel;
    [Tooltip("Opsional: tombol yang dipilih pertama kali saat panel dibuka.")]
    public GameObject tombolPertama;

    [Header("Opsional")]
    [Tooltip("Panel lain yang otomatis ditutup saat panel ini dibuka.")]
    public List<GameObject> tutupSaatDibuka = new List<GameObject>();

    void OnEnable()
    {
        if (aksi == null) return;
        aksi.action.performed += OnAksi;
        aksi.action.Enable();
    }

    void OnDisable()
    {
        if (aksi == null) return;
        aksi.action.performed -= OnAksi;
    }

    void OnAksi(InputAction.CallbackContext ctx)
    {
        if (panel == null) return;

        if (panel.activeSelf) Tutup();
        else Buka();
    }

    public void Buka()
    {
        foreach (GameObject p in tutupSaatDibuka)
        {
            if (p != null && p != panel) p.SetActive(false);
        }

        panel.SetActive(true);

        if (UICursor.Instance != null)
            UICursor.Instance.OpenPanel(panel.transform, tombolPertama);
    }

    public void Tutup()
    {
        panel.SetActive(false);

        if (UICursor.Instance != null)
            UICursor.Instance.ClosePanel(panel.transform);
    }
}