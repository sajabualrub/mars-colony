// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using UnityEngine;
using UnityEngine.InputSystem;

namespace MarsColony
{
    /// <summary>
    /// Isometric-style strategy camera: pan (WASD / arrows / right-drag / screen edge),
    /// zoom (wheel) and 90-degree rotation steps (Q/E), all smoothed.
    /// </summary>
    public class CameraController : MonoBehaviour
    {
        [SerializeField] Camera cam;
        [SerializeField] float pitch = 52f;
        [SerializeField] float minDistance = 14f;
        [SerializeField] float maxDistance = 95f;
        [SerializeField] float panSpeed = 28f;
        [SerializeField] float zoomSpeed = 0.12f;
        [SerializeField] float boundsRadius = 75f;
        [SerializeField] bool edgePan = false;

        Vector3 target, targetGoal;
        float distance = 52f, distanceGoal = 52f;
        float yaw = 45f, yawGoal = 45f;
        Vector2 lastMouse;
        bool dragging;
        public bool InputEnabled = true;
        public bool AutoOrbit;
        /// <summary>When set (player mode), the camera follows this transform and WASD is left to the player.</summary>
        public Transform FollowTarget;
        public float Yaw => yaw;

        public Camera Cam => cam;

        void Awake()
        {
            if (cam == null) cam = GetComponentInChildren<Camera>();
            target = targetGoal = Vector3.zero;
            Apply();
        }

        public void Focus(Vector3 point, float? dist = null)
        {
            targetGoal = new Vector3(point.x, 0, point.z);
            if (dist.HasValue) distanceGoal = Mathf.Clamp(dist.Value, minDistance, maxDistance);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (AutoOrbit)
            {
                yawGoal += dt * 4f;
            }
            else if (InputEnabled)
            {
                HandleInput(dt);
            }
            if (FollowTarget != null && !AutoOrbit && FollowTarget.gameObject.activeInHierarchy)
                targetGoal = new Vector3(FollowTarget.position.x, 0, FollowTarget.position.z);
            float k = 1f - Mathf.Exp(-10f * dt);
            target = Vector3.Lerp(target, targetGoal, k);
            distance = Mathf.Lerp(distance, distanceGoal, k);
            yaw = Mathf.LerpAngle(yaw, yawGoal, 1f - Mathf.Exp(-8f * dt));
            Apply();
        }

        void HandleInput(float dt)
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            Vector2 move = Vector2.zero;
            bool following = FollowTarget != null;
            if (kb != null && !following)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1;
            }
            if (kb != null)
            {
                if (kb.qKey.wasPressedThisFrame) yawGoal -= 90f;
                if (kb.eKey.wasPressedThisFrame) yawGoal += 90f;
            }
            if (mouse != null)
            {
                Vector2 mp = mouse.position.ReadValue();
                if (edgePan && Application.isFocused && !following)
                {
                    const float edge = 6f;
                    if (mp.x <= edge) move.x -= 1; else if (mp.x >= Screen.width - edge) move.x += 1;
                    if (mp.y <= edge) move.y -= 1; else if (mp.y >= Screen.height - edge) move.y += 1;
                }
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f && !UIInput.PointerOverUI)
                    distanceGoal = Mathf.Clamp(distanceGoal * (1f - Mathf.Sign(scroll) * zoomSpeed), minDistance, maxDistance);

                bool dragButton = mouse.rightButton.isPressed || mouse.middleButton.isPressed;
                if (dragButton && !dragging && !UIInput.PointerOverUI && !following) { dragging = true; lastMouse = mp; }
                if (!dragButton) dragging = false;
                if (dragging)
                {
                    Vector2 delta = mp - lastMouse;
                    lastMouse = mp;
                    float scale = distance * 0.0022f;
                    var right = Quaternion.Euler(0, yaw, 0) * Vector3.right;
                    var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                    targetGoal -= (right * delta.x + fwd * delta.y) * scale;
                }
            }
            if (move.sqrMagnitude > 0f)
            {
                var right = Quaternion.Euler(0, yaw, 0) * Vector3.right;
                var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                targetGoal += (right * move.x + fwd * move.y).normalized * panSpeed * (distance / 50f) * dt;
            }
            var flat = new Vector2(targetGoal.x, targetGoal.z);
            if (flat.magnitude > boundsRadius) { flat = flat.normalized * boundsRadius; targetGoal = new Vector3(flat.x, 0, flat.y); }
        }

        void Apply()
        {
            var rot = Quaternion.Euler(pitch, yaw, 0);
            transform.position = target - rot * Vector3.forward * distance;
            transform.rotation = rot;
        }
    }
}
