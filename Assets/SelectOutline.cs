
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Selectable))]
public class SelectOutline : MonoBehaviour,
    ISelectHandler, IDeselectHandler
{
    public Color warna = Color.yellow;
    public Vector2 tebal = new Vector2(4, -4);

    private Outline outline;

    void Awake()
    {
        outline = gameObject.AddComponent<Outline>();
        outline.effectColor = warna;
        outline.effectDistance = tebal;
        outline.enabled = false;
    }

    public void OnSelect(BaseEventData e)
    {
        outline.enabled = true;
    }

    public void OnDeselect(BaseEventData e)
    {
        outline.enabled = false;
    }
}
