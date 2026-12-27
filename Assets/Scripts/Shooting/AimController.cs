using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Runs before ShootingController so the muzzle is in place when a shot is recorded
[DefaultExecutionOrder(-10)]
public class AimController : MonoBehaviour
{
    SessionManager session;
    [SerializeField] Camera cam;
    TargetBoard target;
    [SerializeField] Transform gunPivot;
    [SerializeField] RectTransform crosshair;

    void Awake()
    {
        session = GetComponent<SessionManager>();
        target = FindAnyObjectByType<TargetBoard>();
    }

    void Update()
    {
        var mouse = Mouse.current;
        if (mouse == null) return;

        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        bool aiming = session.State == SessionState.Running && !overUI;

        // Hide the system cursor only while the crosshair replaces it.
        crosshair.gameObject.SetActive(aiming);
        Cursor.visible = !aiming;
        if (!aiming) return;

        Vector2 screen = mouse.position.ReadValue();
        crosshair.position = screen;

        Ray ray = cam.ScreenPointToRay(screen);
        if (target.Surface.Raycast(ray, out float enter))
            gunPivot.LookAt(ray.GetPoint(enter));
    }

    void OnDisable() => Cursor.visible = true;
}