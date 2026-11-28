// Poule Nova — Trouve l'objet interactif le plus proche, affiche l'indication et déclenche
// l'interaction quand le joueur appuie sur Interagir (E / bouton gauche manette).
// À placer sur Nova.

using UnityEngine;

namespace PouleNova
{
    public class NovaInteracteur : MonoBehaviour
    {
        public IndicationInteraction indication;

        public Interactif Cible { get; private set; }

        void Update()
        {
            // Pendant un dialogue, la touche Interagir sert à avancer le texte.
            if (Time.timeScale == 0f || LecteurDialogue.CapteInteragir)
            {
                Changer(null);
                return;
            }

            Interactif meilleur = null;
            float meilleureDistance = float.MaxValue;
            Vector3 p = transform.position;
            var tous = Interactif.Tous;
            for (int i = 0; i < tous.Count; i++)
            {
                var it = tous[i];
                if (!it.EstDisponible) continue;
                Vector3 r = it.PositionReference;
                float dh = new Vector2(r.x - p.x, r.z - p.z).magnitude;
                if (dh > it.rayon || Mathf.Abs(r.y - p.y) > 1.5f) continue;
                if (dh < meilleureDistance) { meilleureDistance = dh; meilleur = it; }
            }
            Changer(meilleur);

            var input = NovaScene.Input;
            if (Cible != null && input != null && input.InteractPressed)
                Cible.Declencher();
        }

        void Changer(Interactif i)
        {
            Cible = i;
            if (indication != null) indication.Montrer(i);
        }

        void OnDisable() { Changer(null); }
    }
}
