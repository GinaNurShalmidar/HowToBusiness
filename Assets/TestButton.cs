using JetBrains.Annotations;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static UnityEngine.GraphicsBuffer;

public class TestButton : MonoBehaviour
{
    public Canvas kanvas1;
    public Canvas kanvas2;

    public Button buttonutamakanvas1;
    public Button buttonutamakanvas2;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        pindahcanvas1();

    }

    // Update is called once per frame
    void Update()
    {

    }

    public void buttonKlik(string teks)
    {
        Debug.Log("Tomobol " + teks + " ditekan");
    }


    public void buttonselect(string teks)
    {
        Debug.Log("Tombol " + teks + " dipilih");
    }

    public void pindahcanvas1()
    {
        kanvas2.enabled = false;
        kanvas1.enabled = true;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(buttonutamakanvas1.gameObject);
    }

    public void pindahcanvas2()
    {
        kanvas1.enabled = false;
        kanvas2.enabled = true;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(buttonutamakanvas2.gameObject);
    }
}
