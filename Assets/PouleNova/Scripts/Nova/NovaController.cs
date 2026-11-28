// Poule Nova — Contrôleur de déplacement de Nova.
// Marche, course, grands sauts en faible gravité réglable, battement d'ailes limité
// (pas de vol libre), contrôle en l'air, tolérances de saut, rebond contre les plafonds.
//
// À placer sur l'objet racine de Nova, avec un CharacterController.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace PouleNova
{
    [RequireComponent(typeof(CharacterController))]
    public class NovaController : MonoBehaviour, INovaControle
    {
        [Header("Références")]
        [Tooltip("Caméra qui définit l'avant. Vide = Camera.main.")]
        public Transform cameraTransform;
        [Tooltip("Vide = cherché sur le même objet.")]
        public NovaInput input;
        [Tooltip("Optionnel. Paramètres reconnus : Vitesse (float), AuSol (bool), VitesseVerticale (float), Saut, Battement, Reception (triggers).")]
        public Animator animator;

        [Header("Marche et course (m/s)")]
        public float walkSpeed = 2f;
        public float runSpeed = 4f;
        [Tooltip("Accélération au sol (m/s²).")]
        public float groundAcceleration = 20f;
        [Tooltip("Freinage au sol quand on lâche le stick (m/s²).")]
        public float groundDeceleration = 25f;
        [Tooltip("Vitesse de rotation (degrés/s).")]
        public float turnSpeed = 720f;

        [Header("Saut en faible gravité")]
        [Tooltip("Hauteur max du saut en mètres (Nova mesure environ 0,5 m).")]
        public float jumpHeight = 2f;
        [Tooltip("Temps pour atteindre le sommet (s). Plus c'est long, plus le saut flotte. La gravité en découle.")]
        public float timeToApex = 0.9f;
        [Tooltip("Gravité multipliée pendant la descente (>1 = retombée moins molle, plus lisible).")]
        public float fallGravityMultiplier = 1.4f;
        [Tooltip("Gravité multipliée si on relâche Saut en montant (petit saut).")]
        public float jumpCutGravityMultiplier = 2.5f;
        [Tooltip("Vitesse de chute maximale (m/s).")]
        public float maxFallSpeed = 8f;
        [Tooltip("Délai de grâce pour sauter juste après avoir quitté un rebord (s).")]
        public float coyoteTime = 0.15f;
        [Tooltip("Un appui sur Saut juste avant de toucher le sol est mémorisé pendant ce délai (s).")]
        public float jumpBufferTime = 0.15f;

        [Header("Contrôle en l'air")]
        [Range(0f, 1f), Tooltip("0 = trajectoire figée, 1 = autant de contrôle qu'au sol.")]
        public float airControl = 0.45f;
        [Tooltip("Freinage horizontal en l'air sans entrée (m/s²). Faible = on garde son élan.")]
        public float airDrag = 0.5f;
        [Range(0f, 1f), Tooltip("Vitesse de rotation en l'air, en fraction de celle au sol.")]
        public float airTurnFactor = 0.5f;

        [Header("Battement d'ailes (pas de vol libre)")]
        [Tooltip("Nombre de battements autorisés par saut (0 = désactivé).")]
        public int maxFlapsPerJump = 1;
        [Tooltip("Hauteur gagnée par un battement (m).")]
        public float flapHeight = 0.7f;
        [Tooltip("Délai minimal après le décollage avant de pouvoir battre des ailes (s).")]
        public float flapMinDelay = 0.15f;
        [Tooltip("Durée du léger plané après un battement (s).")]
        public float flapGlideDuration = 0.35f;
        [Range(0.1f, 1f), Tooltip("Gravité pendant ce plané, en fraction de la normale.")]
        public float flapGlideGravityFactor = 0.5f;
        [Tooltip("Si Nova tombe et que le sol est plus proche que ça (m), un appui sur Saut est gardé pour le prochain saut au lieu de battre des ailes.")]
        public float flapGroundProximity = 0.35f;

        [Header("Sol")]
        [Tooltip("Petite poussée vers le bas qui colle Nova aux pentes et aux marches.")]
        public float groundStickVelocity = 5f;

        [Header("Événements (sons, particules, animations)")]
        public UnityEvent onJump;
        public UnityEvent onFlap;
        public UnityEvent onLand;

        // ---- État lisible par d'autres scripts ----
        public bool IsGrounded { get; private set; }
        public Vector3 Velocity => new Vector3(_horizontal.x, _verticalSpeed, _horizontal.z);
        public float HorizontalSpeed => _horizontal.magnitude;
        public int FlapsLeft => _flapsLeft;
        /// <summary>Gravité vers le bas (m/s², valeur positive), déduite de la hauteur et du temps de saut.</summary>
        public float Gravity => 2f * jumpHeight / (timeToApex * timeToApex);
        public float JumpVelocity => 2f * jumpHeight / timeToApex;

        // ---- INovaControle (interface partagée avec les scènes) ----
        public bool EstAuSol => IsGrounded;
        public bool DeplacementBloque { get; private set; }

        public void BloquerDeplacement(bool bloque)
        {
            DeplacementBloque = bloque;
            if (bloque) { _horizontal = Vector3.zero; _jumpBufferTimer = 0f; }
        }

        public void Teleporter(Vector3 position, Quaternion rotation)
        {
            // Le CharacterController écrase les changements de position : on le coupe le temps du déplacement.
            bool wasEnabled = _cc.enabled;
            _cc.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            _cc.enabled = wasEnabled;
            StopMotion();
        }

        /// <summary>Annule toute vitesse (utile après une téléportation ou une cinématique).</summary>
        public void StopMotion()
        {
            _horizontal = Vector3.zero;
            _verticalSpeed = 0f;
            _jumpBufferTimer = 0f;
            _glideTimer = 0f;
            _isJumping = false;
        }

        // ---- Interne ----
        CharacterController _cc;
        Vector3 _horizontal;
        float _verticalSpeed;
        float _coyoteTimer;
        float _jumpBufferTimer;
        float _timeSinceJump;
        float _glideTimer;
        float _airSpeedCap;
        int _flapsLeft;
        bool _isJumping;
        HashSet<int> _animParams;

        static readonly int AnimSpeed = Animator.StringToHash("Vitesse");
        static readonly int AnimGrounded = Animator.StringToHash("AuSol");
        static readonly int AnimVSpeed = Animator.StringToHash("VitesseVerticale");
        static readonly int AnimJump = Animator.StringToHash("Saut");
        static readonly int AnimFlap = Animator.StringToHash("Battement");
        static readonly int AnimLand = Animator.StringToHash("Reception");

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (input == null) input = GetComponent<NovaInput>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (animator != null)
            {
                _animParams = new HashSet<int>();
                foreach (var p in animator.parameters) _animParams.Add(p.nameHash);
            }
        }

        void Start()
        {
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
            IsGrounded = true;
            _flapsLeft = maxFlapsPerJump;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector2 move = Vector2.zero;
            bool run = false, jumpPressed = false, jumpHeld = false;
            if (input != null && !DeplacementBloque)
            {
                move = input.Move;
                run = input.RunHeld;
                jumpPressed = input.JumpPressed;
                jumpHeld = input.JumpHeld;
            }

            // Direction voulue, relative à la caméra, à plat.
            Vector3 wish = CameraRelative(move);

            // --- Minuteries ---
            _coyoteTimer = IsGrounded ? coyoteTime : _coyoteTimer - dt;
            _jumpBufferTimer -= dt;
            _timeSinceJump += dt;
            _glideTimer -= dt;

            // --- Appui sur Saut : saut, battement d'ailes, ou mémorisation ---
            if (jumpPressed)
            {
                bool canGroundJump = IsGrounded || (_coyoteTimer > 0f && !_isJumping);
                if (canGroundJump) _jumpBufferTimer = jumpBufferTime;
                else if (CanFlap()) DoFlap();
                else _jumpBufferTimer = jumpBufferTime;
            }

            if (_jumpBufferTimer > 0f && (IsGrounded || (_coyoteTimer > 0f && !_isJumping)))
                DoJump();

            // --- Horizontal ---
            float inputAmount = Mathf.Clamp01(move.magnitude);
            float groundTarget = (run ? runSpeed : walkSpeed) * inputAmount;
            if (IsGrounded)
            {
                Vector3 target = wish * groundTarget;
                float accel = inputAmount > 0.01f ? groundAcceleration : groundDeceleration;
                _horizontal = Vector3.MoveTowards(_horizontal, target, accel * dt);
            }
            else
            {
                if (inputAmount > 0.01f)
                {
                    // En l'air, on peut corriger la trajectoire sans dépasser l'élan pris au sol.
                    float cap = Mathf.Max(_airSpeedCap, groundTarget);
                    Vector3 target = wish * cap * inputAmount;
                    _horizontal = Vector3.MoveTowards(_horizontal, target, groundAcceleration * airControl * dt);
                }
                else
                {
                    _horizontal = Vector3.MoveTowards(_horizontal, Vector3.zero, airDrag * dt);
                }
            }

            // --- Vertical ---
            float g = Gravity;
            if (_verticalSpeed < 0f) g *= fallGravityMultiplier;
            else if (_isJumping && !jumpHeld) g *= jumpCutGravityMultiplier;
            if (_glideTimer > 0f) g *= flapGlideGravityFactor;

            if (IsGrounded && !_isJumping)
                _verticalSpeed = -groundStickVelocity;
            else
                _verticalSpeed = Mathf.Max(_verticalSpeed - g * dt, -maxFallSpeed);

            // --- Rotation vers la direction de déplacement ---
            if (wish.sqrMagnitude > 0.0001f)
            {
                float turn = turnSpeed * (IsGrounded ? 1f : airTurnFactor) * dt;
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(wish), turn);
            }

            // --- Déplacement ---
            Vector3 delta = new Vector3(_horizontal.x, _verticalSpeed, _horizontal.z) * dt;
            CollisionFlags flags = _cc.Move(delta);

            // Plafond : on arrête la montée pour ne pas "coller" au plafond.
            if ((flags & CollisionFlags.Above) != 0 && _verticalSpeed > 0f)
                _verticalSpeed = 0f;

            // Mur : on retire la part de vitesse qui pousse dans le mur (évite les accrochages).
            if ((flags & CollisionFlags.Sides) != 0)
            {
                Vector3 actual = _cc.velocity; // vitesse réellement obtenue (glisse le long du mur)
                actual.y = 0f;
                if (actual.sqrMagnitude < _horizontal.sqrMagnitude) _horizontal = actual;
            }

            bool wasGrounded = IsGrounded;
            IsGrounded = _cc.isGrounded;

            if (IsGrounded && _verticalSpeed <= 0f)
            {
                _isJumping = false;
                _glideTimer = 0f;
                _flapsLeft = maxFlapsPerJump;
                if (!wasGrounded) { onLand?.Invoke(); SetTrigger(AnimLand); }
            }
            else if (wasGrounded && !IsGrounded && !_isJumping)
            {
                // Nova tombe d'un rebord sans sauter : l'élan actuel devient la limite en l'air.
                _airSpeedCap = Mathf.Max(_horizontal.magnitude, walkSpeed);
                _verticalSpeed = Mathf.Max(_verticalSpeed, 0f);
            }

            UpdateAnimator();
        }

        Vector3 CameraRelative(Vector2 move)
        {
            if (move.sqrMagnitude < 0.0001f) return Vector3.zero;
            Vector3 fwd = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
            Vector3 right = cameraTransform != null ? cameraTransform.right : Vector3.right;
            fwd.y = 0f; right.y = 0f;
            fwd.Normalize(); right.Normalize();
            Vector3 dir = fwd * move.y + right * move.x;
            return dir.sqrMagnitude > 1f ? dir.normalized : dir;
        }

        void DoJump()
        {
            _jumpBufferTimer = 0f;
            _coyoteTimer = 0f;
            _isJumping = true;
            IsGrounded = false;
            _timeSinceJump = 0f;
            _flapsLeft = maxFlapsPerJump;
            _verticalSpeed = JumpVelocity;
            _airSpeedCap = Mathf.Max(_horizontal.magnitude, walkSpeed);
            onJump?.Invoke();
            SetTrigger(AnimJump);
        }

        bool CanFlap()
        {
            if (_flapsLeft <= 0 || _timeSinceJump < flapMinDelay) return false;
            // Tout près du sol en descente : mieux vaut garder l'appui pour le prochain saut.
            if (_verticalSpeed < 0f && NearGround()) return false;
            return true;
        }

        bool NearGround()
        {
            Vector3 origin = transform.position + _cc.center;
            float halfHeight = Mathf.Max(_cc.height * 0.5f - _cc.radius, 0f);
            return Physics.SphereCast(origin, _cc.radius * 0.9f, Vector3.down, out _,
                                      halfHeight + flapGroundProximity, ~0, QueryTriggerInteraction.Ignore);
        }

        void DoFlap()
        {
            _flapsLeft--;
            _isJumping = true; // le battement compte comme une impulsion : relâcher Saut le raccourcit aussi
            float flapVelocity = Mathf.Sqrt(2f * Gravity * flapHeight);
            _verticalSpeed = Mathf.Max(_verticalSpeed, flapVelocity);
            _glideTimer = flapGlideDuration;
            onFlap?.Invoke();
            SetTrigger(AnimFlap);
        }

        void UpdateAnimator()
        {
            if (animator == null) return;
            SetFloat(AnimSpeed, _horizontal.magnitude);
            SetFloat(AnimVSpeed, _verticalSpeed);
            if (_animParams.Contains(AnimGrounded)) animator.SetBool(AnimGrounded, IsGrounded);
        }

        void SetFloat(int id, float v) { if (animator != null && _animParams.Contains(id)) animator.SetFloat(id, v); }
        void SetTrigger(int id) { if (animator != null && _animParams.Contains(id)) animator.SetTrigger(id); }

        void OnValidate()
        {
            walkSpeed = Mathf.Max(0f, walkSpeed);
            runSpeed = Mathf.Max(walkSpeed, runSpeed);
            jumpHeight = Mathf.Max(0.05f, jumpHeight);
            timeToApex = Mathf.Max(0.05f, timeToApex);
            fallGravityMultiplier = Mathf.Max(0.1f, fallGravityMultiplier);
            jumpCutGravityMultiplier = Mathf.Max(1f, jumpCutGravityMultiplier);
            maxFallSpeed = Mathf.Max(0.5f, maxFallSpeed);
            maxFlapsPerJump = Mathf.Max(0, maxFlapsPerJump);
            flapHeight = Mathf.Max(0f, flapHeight);
        }
    }
}
