// Poule Nova — Dernier point sûr.
// Retient où Nova se tenait solidement au sol et l'y ramène si elle tombe trop bas
// ou si le joueur demande "Nova est coincée" (touche R / bouton Select, ou un futur menu pause).

using UnityEngine;
using UnityEngine.Events;

namespace PouleNova
{
    [RequireComponent(typeof(NovaController))]
    public class NovaSafePoint : MonoBehaviour
    {
        [Tooltip("Temps au sol, immobile ou non, avant qu'une position soit retenue comme sûre (s).")]
        public float groundedTimeToSave = 0.4f;
        [Tooltip("Sous cette hauteur, Nova est ramenée au dernier point sûr.")]
        public float fallLimitY = -20f;
        [Tooltip("Couches de sol considérées comme sûres (par défaut : toutes).")]
        public LayerMask safeGround = ~0;
        [Tooltip("Hauteur ajoutée au point sûr pour éviter de réapparaître dans le sol (m).")]
        public float respawnLift = 0.1f;

        public UnityEvent onRespawn;

        public Vector3 LastSafePosition { get; private set; }
        public Quaternion LastSafeRotation { get; private set; }

        NovaController _nova;
        NovaInput _input;
        CharacterController _cc;
        float _groundedTime;

        void Awake()
        {
            _nova = GetComponent<NovaController>();
            _input = GetComponent<NovaInput>();
            _cc = GetComponent<CharacterController>();
            SetSafePoint(transform.position, transform.rotation);
        }

        /// <summary>Force un point sûr (ex. : au début d'une étape, ou au chargement d'une sauvegarde).</summary>
        public void SetSafePoint(Vector3 position, Quaternion rotation)
        {
            LastSafePosition = position;
            LastSafeRotation = rotation;
        }

        public void Respawn()
        {
            _nova.Teleporter(LastSafePosition + Vector3.up * respawnLift, LastSafeRotation);
            _groundedTime = 0f;
            onRespawn?.Invoke();
        }

        void Update()
        {
            if (transform.position.y < fallLimitY || (_input != null && _input.RespawnPressed))
            {
                Respawn();
                return;
            }

            if (_nova.IsGrounded && IsOnSafeGround())
            {
                _groundedTime += Time.deltaTime;
                if (_groundedTime >= groundedTimeToSave)
                    SetSafePoint(transform.position, transform.rotation);
            }
            else _groundedTime = 0f;
        }

        bool IsOnSafeGround()
        {
            // Le centre de Nova doit être au-dessus du sol (pas juste un bord de pied sur un rebord).
            Vector3 origin = transform.position + _cc.center;
            float dist = _cc.height * 0.5f + 0.2f;
            return Physics.Raycast(origin, Vector3.down, dist, safeGround, QueryTriggerInteraction.Ignore);
        }
    }
}
