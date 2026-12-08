using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

// Cadangan: membaca D-pad langsung dari perangkat (Gamepad atau HID yang punya D-pad/hat)
// lalu menggerakkan pilihan UI. Pasang di objek yang selalu aktif (mis. UIManager).
public class DpadNavigator : MonoBehaviour
{
    [Tooltip("Jeda sebelum pengulangan saat D-pad ditahan (detik).")]
    public float repeatDelay = 0.3f;
    [Tooltip("Jeda antar pengulangan saat ditahan (detik).")]
    public float repeatRate = 0.1f;
    public bool debugLog = false;

    private readonly List<DpadControl> dpads = new List<DpadControl>();
    private float nextScan;
    private Vector2Int lastDir;
    private float nextRepeat;

    void Update()
    {
        if (Time.unscaledTime >= nextScan)
        {
            ScanDpads();
            nextScan = Time.unscaledTime + 1f;
        }

        Vector2Int dir = ReadDir();
        if (dir == Vector2Int.zero)
        {
            lastDir = Vector2Int.zero;
            return;
        }

        bool baru = dir != lastDir;
        bool ulang = !baru && Time.unscaledTime >= nextRepeat;
        if (!baru && !ulang) return;

        nextRepeat = Time.unscaledTime + (baru ? repeatDelay : repeatRate);
        lastDir = dir;

        Gerak(dir);
    }

    private void ScanDpads()
    {
        dpads.Clear();
        if (Gamepad.current != null) dpads.Add(Gamepad.current.dpad);

        foreach (InputDevice d in InputSystem.devices)
        {
            if (d is Gamepad || !d.added) continue;
            foreach (InputControl c in d.allControls)
            {
                if (c is DpadControl dp) dpads.Add(dp);
            }
        }
    }

    private Vector2Int ReadDir()
    {
        foreach (DpadControl dp in dpads)
        {
            Vector2 v = dp.ReadValue();
            if (v.sqrMagnitude < 0.25f) continue;

            // Satu arah dominan saja
            if (Mathf.Abs(v.x) > Mathf.Abs(v.y))
                return new Vector2Int(v.x > 0 ? 1 : -1, 0);
            return new Vector2Int(0, v.y > 0 ? 1 : -1);
        }
        return Vector2Int.zero;
    }

    private void Gerak(Vector2Int dir)
    {
        EventSystem es = EventSystem.current;
        if (es == null || es.currentSelectedGameObject == null) return;

        MoveDirection md =
            dir.x > 0 ? MoveDirection.Right :
            dir.x < 0 ? MoveDirection.Left :
            dir.y > 0 ? MoveDirection.Up : MoveDirection.Down;

        var data = new AxisEventData(es)
        {
            moveDir = md,
            moveVector = new Vector2(dir.x, dir.y)
        };

        if (debugLog)
            Debug.Log("[DpadNavigator] " + md + " dari " + es.currentSelectedGameObject.name, this);

        ExecuteEvents.Execute(es.currentSelectedGameObject, data, ExecuteEvents.moveHandler);
    }
}