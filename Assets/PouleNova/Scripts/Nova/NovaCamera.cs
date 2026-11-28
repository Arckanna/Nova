// Poule Nova — Caméra de dos à hauteur de poule, qui ne traverse pas les murs.
// À placer sur la caméra principale. Pas besoin de Cinemachine.

using UnityEngine;

namespace PouleNova
{
    [DefaultExecutionOrder(100)] // après le déplacement de Nova
    public class NovaCamera : MonoBehaviour
    {
        [Header("Cible")]
        public Transform target;
        [Tooltip("Vide = cherché sur la cible.")]
        public NovaInput input;
        [Tooltip("Point visé, par rapport aux pieds de Nova (m).")]
        public Vector3 pivotOffset = new Vector3(0f, 0.45f, 0f);

        [Header("Cadrage")]
        public float distance = 2.6f;
        [Tooltip("Inclinaison de départ (degrés, positif = vue plongeante).")]
        public float startPitch = 15f;
        public float minPitch = -20f;
        public float maxPitch = 65f;

        [Header("Sensibilité (réglable dans les options)")]
        [Tooltip("Degrés par pixel de souris.")]
        public float mouseSensitivity = 0.12f;
        [Tooltip("Degrés par seconde au stick poussé à fond.")]
        public float stickSensitivity = 160f;
        public bool invertY = false;

        [Header("Suivi")]
        [Tooltip("Lissage horizontal du suivi (s). 0 = collé.")]
        public float followSmoothTime = 0.05f;
        [Tooltip("Lissage vertical (s) : plus doux pendant les grands sauts pour ne pas secouer l'image.")]
        public float verticalSmoothTime = 0.18f;

        [Header("Recentrage automatique derrière Nova")]
        public bool autoRecenter = true;
        [Tooltip("Délai sans toucher la caméra avant de recentrer (s).")]
        public float recenterDelay = 2f;
        [Tooltip("Vitesse de recentrage (degrés/s).")]
        public float recenterSpeed = 90f;

        [Header("Collision avec les murs")]
        [Tooltip("Couches qui bloquent la caméra. Les colliders de Nova sont ignorés automatiquement.")]
        public LayerMask collisionMask = ~0;
        [Tooltip("Rayon de la sphère testée (m). Plus grand = la caméra se tient plus loin des murs.")]
        public float collisionRadius = 0.18f;
        public float minDistance = 0.3f;
        [Tooltip("Vitesse à laquelle la caméra recule quand l'obstacle disparaît (m/s). Le rapprochement, lui, est immédiat.")]
        public float returnSpeed = 3f;

        [Header("Souris")]
        public bool lockCursor = true;

        float _yaw, _pitch;
        float _currentDistance;
        float _lastLookInputTime;
        Vector3 _pivot, _pivotVelXZ;
        float _pivotVelY;
        readonly RaycastHit[] _hits = new RaycastHit[16];
        NovaController _nova;

        void Start()
        {
            if (target == null)
            {
                var n = FindFirstObjectByType<NovaController>();
                if (n != null) target = n.transform;
            }
            if (target != null)
            {
                if (input == null) input = target.GetComponent<NovaInput>();
                _nova = target.GetComponent<NovaController>();
                if (_nova != null && _nova.cameraTransform == null) _nova.cameraTransform = transform;
                _yaw = target.eulerAngles.y;
                _pivot = target.position + pivotOffset;
            }
            _pitch = startPitch;
            _currentDistance = distance;

            var cam = GetComponent<Camera>();
            if (cam != null) cam.nearClipPlane = Mathf.Min(cam.nearClipPlane, 0.05f);

            if (lockCursor) SetCursorLocked(true);
        }

        void LateUpdate()
        {
            if (target == null) return;
            float dt = Time.deltaTime;

            // --- Souris : Échap libère le curseur, un clic le reprend ---
            if (lockCursor && input != null)
            {
                if (input.PausePressed) SetCursorLocked(Cursor.lockState != CursorLockMode.Locked);
#if ENABLE_INPUT_SYSTEM
                var mouse = UnityEngine.InputSystem.Mouse.current;
                if (Cursor.lockState != CursorLockMode.Locked && mouse != null && mouse.leftButton.wasPressedThisFrame)
                    SetCursorLocked(true);
#else
                if (Cursor.lockState != CursorLockMode.Locked && Input.GetMouseButtonDown(0)) SetCursorLocked(true);
#endif
            }

            // --- Rotation ---
            Vector2 look = Vector2.zero;
            if (input != null)
            {
                bool mouseActive = !lockCursor || Cursor.lockState == CursorLockMode.Locked;
                if (mouseActive) look += input.LookMouse * mouseSensitivity;
                look += input.LookStick * stickSensitivity * dt;
            }
            if (look.sqrMagnitude > 0.000001f) _lastLookInputTime = Time.time;

            _yaw += look.x;
            _pitch += (invertY ? look.y : -look.y);
            _pitch = Mathf.Clamp(_pitch, minPitch, maxPitch);

            // Recentrage derrière Nova quand elle avance et que le joueur ne touche pas la caméra.
            if (autoRecenter && Time.time - _lastLookInputTime > recenterDelay && _nova != null && _nova.HorizontalSpeed > 0.5f)
                _yaw = Mathf.MoveTowardsAngle(_yaw, target.eulerAngles.y, recenterSpeed * dt);

            // --- Suivi du pivot (lissage séparé horizontal / vertical) ---
            Vector3 desiredPivot = target.position + pivotOffset;
            if ((desiredPivot - _pivot).sqrMagnitude > 25f) SnapBehindTarget(); // téléportation : on ne traverse pas la base en glissant
            Vector3 flat = Vector3.SmoothDamp(new Vector3(_pivot.x, 0f, _pivot.z), new Vector3(desiredPivot.x, 0f, desiredPivot.z), ref _pivotVelXZ, followSmoothTime);
            float y = Mathf.SmoothDamp(_pivot.y, desiredPivot.y, ref _pivotVelY, verticalSmoothTime);
            _pivot = new Vector3(flat.x, y, flat.z);

            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 back = rot * Vector3.back;

            // Le pivot lissé peut se retrouver dans un mur : on part toujours d'un point sûr, Nova elle-même.
            Vector3 safeOrigin = target.position + pivotOffset;
            Vector3 toPivot = _pivot - safeOrigin;
            float lag = toPivot.magnitude;
            Vector3 origin = safeOrigin;
            if (lag > 0.0001f) origin = safeOrigin + toPivot / lag * CastDistance(safeOrigin, toPivot / lag, lag);

            // --- Collision : la caméra se rapproche immédiatement si un mur gêne, puis recule en douceur ---
            float allowed = CastDistance(origin, back, distance);
            if (allowed < _currentDistance) _currentDistance = allowed;
            else _currentDistance = Mathf.MoveTowards(_currentDistance, allowed, returnSpeed * dt);
            _currentDistance = Mathf.Max(_currentDistance, Mathf.Min(minDistance, allowed));

            transform.SetPositionAndRotation(origin + back * _currentDistance, rot);
        }

        /// <summary>Distance libre depuis origin dans la direction dir, jusqu'à maxDist, en ignorant Nova.</summary>
        float CastDistance(Vector3 origin, Vector3 dir, float maxDist)
        {
            int count = Physics.SphereCastNonAlloc(origin, collisionRadius, dir, _hits, maxDist, collisionMask, QueryTriggerInteraction.Ignore);
            float best = maxDist;
            for (int i = 0; i < count; i++)
            {
                var h = _hits[i];
                if (h.collider.transform.IsChildOf(target)) continue;
                // distance 0 = la sphère touche déjà quelque chose au départ : on reste au plus près.
                if (h.distance <= 0f) { best = 0f; continue; }
                if (h.distance < best) best = h.distance;
            }
            return Mathf.Max(0f, best);
        }

        public void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        /// <summary>Replace la caméra derrière Nova instantanément (après une téléportation ou une cinématique).</summary>
        public void SnapBehindTarget()
        {
            if (target == null) return;
            _yaw = target.eulerAngles.y;
            _pitch = startPitch;
            _pivot = target.position + pivotOffset;
            _pivotVelXZ = Vector3.zero; _pivotVelY = 0f;
            _currentDistance = distance;
        }
    }
}
