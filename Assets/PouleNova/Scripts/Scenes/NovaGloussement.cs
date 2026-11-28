// Poule Nova — Le gloussement : son, geste, et alerte des personnages proches dans le même espace.
// À placer sur Nova. Lit NovaInput.CluckPressed (A en AZERTY, Q en QWERTY, bouton haut à la manette).

using System;
using System.Collections.Generic;
using UnityEngine;

namespace PouleNova
{
    /// <summary>Un personnage capable d'entendre Nova.</summary>
    public interface IEcouteGloussement
    {
        /// <summary>Racine du personnage : ses propres colliders ne bloquent pas le son.</summary>
        Transform Racine { get; }
        Vector3 PositionOreilles { get; }
        void EntendreGloussement(Vector3 source);
    }

    public static class EcoutesGloussement
    {
        static readonly List<IEcouteGloussement> _tous = new List<IEcouteGloussement>();
        public static IReadOnlyList<IEcouteGloussement> Tous => _tous;
        public static void Inscrire(IEcouteGloussement e) { if (!_tous.Contains(e)) _tous.Add(e); }
        public static void Desinscrire(IEcouteGloussement e) { _tous.Remove(e); }
    }

    public class NovaGloussement : MonoBehaviour
    {
        [Tooltip("Distance à laquelle un personnage entend Nova (m).")]
        public float rayonEcoute = 7f;
        [Tooltip("Délai minimal entre deux gloussements (s), pour éviter le spam.")]
        public float delaiMin = 0.5f;
        [Tooltip("Couches qui peuvent arrêter le son.")]
        public LayerMask obstaclesSon = ~0;
        [Tooltip("Seuls les objets au moins aussi hauts (murs, cloisons) arrêtent le son ; les meubles, bancs et bacs le laissent passer (m).")]
        public float hauteurMinObstacle = 1.8f;

        /// <summary>Émis à chaque gloussement (position de la tête de Nova).</summary>
        public static event Action<Vector3> Glousse;

        float _dernier = -99f;
        readonly List<IEcouteGloussement> _copie = new List<IEcouteGloussement>();
        readonly RaycastHit[] _impacts = new RaycastHit[16];

        void Update()
        {
            if (Time.timeScale == 0f) return;
            var input = NovaScene.Input;
            if (input != null && input.CluckPressed) Glousser();
        }

        public void Glousser()
        {
            if (Time.time - _dernier < delaiMin) return;
            _dernier = Time.time;

            NovaScene.JouerReaction(ReactionNova.Cot);
            Vector3 tete = transform.position + Vector3.up * 0.3f;
            Glousse?.Invoke(tete);

            _copie.Clear();
            _copie.AddRange(EcoutesGloussement.Tous);
            foreach (var e in _copie)
            {
                Vector3 oreilles = e.PositionOreilles;
                if ((oreilles - tete).sqrMagnitude > rayonEcoute * rayonEcoute) continue;
                // « Même espace » : un mur entre les deux bloque le son.
                if (MurEntre(tete, oreilles, e.Racine)) continue;
                e.EntendreGloussement(tete);
            }
        }

        bool MurEntre(Vector3 a, Vector3 b, Transform ecoutant)
        {
            Vector3 d = b - a;
            int n = Physics.RaycastNonAlloc(a, d.normalized, _impacts, d.magnitude, obstaclesSon, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = _impacts[i].collider;
                if (c == null) continue;
                if (c.transform.IsChildOf(transform)) continue;                       // Nova elle-même
                if (ecoutant != null && c.transform.IsChildOf(ecoutant)) continue;  // le personnage
                if (c.bounds.size.y < hauteurMinObstacle) continue;                 // meuble bas
                return true;
            }
            return false;
        }
    }
}
