// Poule Nova — Interface commune pour que les scènes (gloussement, chaise, confidences…)
// pilotent Nova sans dépendre du contrôleur précis. Implémentée par NovaController.
// Un seul fichier doit définir cette interface dans le projet.

using UnityEngine;

namespace PouleNova
{
    public interface INovaControle
    {
        /// <summary>Vrai si Nova a les pattes au sol.</summary>
        bool EstAuSol { get; }

        /// <summary>Bloque (true) ou rend (false) le contrôle du joueur : marche, saut, rotation. La gravité continue d'agir.</summary>
        void BloquerDeplacement(bool bloque);

        /// <summary>Place Nova instantanément et annule sa vitesse.</summary>
        void Teleporter(Vector3 position, Quaternion rotation);
    }
}
