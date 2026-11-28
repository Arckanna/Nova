// Poule Nova — Base de tout objet avec lequel Nova peut interagir (picorer, se poser, écouter…).
// Seuls les objets dérivés de cette classe sont manipulables (cahier des charges, « Interactions »).
// Chaque objet affiche une indication et joue un retour (critère de recette n° 3).

using System.Collections.Generic;
using UnityEngine;

namespace PouleNova
{
    public abstract class Interactif : MonoBehaviour
    {
        static readonly List<Interactif> _tous = new List<Interactif>();
        public static IReadOnlyList<Interactif> Tous => _tous;

        [Tooltip("Verbe affiché dans l'indication, ex. « Picorer ».")]
        public string verbe = "Interagir";
        [Tooltip("Point au-dessus duquel s'affiche l'indication. Par défaut : 50 cm au-dessus de l'objet.")]
        public Transform pointIndication;
        [Tooltip("Distance (horizontale) à laquelle Nova peut interagir (m).")]
        public float rayon = 1.2f;
        [Tooltip("Retour visuel et sonore joué à chaque interaction.")]
        public RetourInteraction retour;

        public virtual string Verbe => verbe;
        public virtual Vector3 PositionIndication =>
            pointIndication != null ? pointIndication.position : transform.position + Vector3.up * 0.5f;
        public virtual Vector3 PositionReference => transform.position;
        public virtual bool EstDisponible => true;

        protected virtual void OnEnable() { _tous.Add(this); }
        protected virtual void OnDisable() { _tous.Remove(this); }

        public void Declencher()
        {
            if (!EstDisponible) return;
            if (retour != null) retour.Jouer();
            Interagir();
        }

        protected abstract void Interagir();

        protected static float DistanceHorizontale(Vector3 a, Vector3 b)
        {
            a.y = 0f; b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}
