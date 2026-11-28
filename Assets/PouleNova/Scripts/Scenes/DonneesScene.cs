// Poule Nova — Types communs de la scène « Le gloussement et la petite chaise ».
// Les textes eux-mêmes vivent dans des ScriptableObjects (Dialogue, ReactionsGloussement,
// TextesEtapes) pour être modifiés sans toucher au code.

using System;
using UnityEngine;

namespace PouleNova
{
    /// <summary>Étapes de la scène, dans l'ordre. Chaque étape est un point de sauvegarde.</summary>
    public enum EtapeScene
    {
        Debut = 0,              // L'ingénieur est assis à l'écart dans la serre.
        GrainesServies = 1,     // Il a réagi au gloussement et versé des graines.
        RejoindreIngenieur = 2, // Graines picorées : rester près de lui déclenche la confidence.
        SuivreAuMess = 3,       // Confidence terminée : il emmène Nova au mess.
        MonterSurLaChaise = 4,  // Il a montré la petite chaise.
        Terminee = 5            // Nova est sur sa chaise, souvenir débloqué.
    }

    /// <summary>Geste ou bruit de Nova joué au moment d'une ligne de dialogue.</summary>
    public enum ReactionNova
    {
        Aucune = 0,
        Cot = 1,
        LeverTete = 2,
        PencherTete = 3,
        SApprocher = 4,
        CoupDeBec = 5,
        Picorer = 6,
        LisserPlumes = 7,
        SInstaller = 8
    }

    /// <summary>Une ligne de sous-titre.</summary>
    [Serializable]
    public class LigneDialogue
    {
        [Tooltip("Nom affiché avant le texte. Laisser vide pour une didascalie (geste, bruit), affichée entre crochets.")]
        public string locuteur;

        [TextArea(2, 5)]
        public string texte;

        [Tooltip("Geste ou son de Nova déclenché quand la ligne s'affiche.")]
        public ReactionNova reactionNova;

        [Tooltip("Si la confidence est quittée puis reprise, elle repart de la dernière ligne cochée ici.")]
        public bool pointDeReprise;

        [Tooltip("Temps supplémentaire avant la ligne suivante (secondes).")]
        [Min(0f)] public float pauseApres;
    }
}
