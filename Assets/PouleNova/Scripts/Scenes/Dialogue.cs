// Poule Nova — Un dialogue (confidence ou courte séquence) stocké en ScriptableObject.
// Création : clic droit dans le dossier Projet > Create > Poule Nova > Dialogue.

using System.Collections.Generic;
using UnityEngine;

namespace PouleNova
{
    [CreateAssetMenu(fileName = "NouveauDialogue", menuName = "Poule Nova/Dialogue")]
    public class Dialogue : ScriptableObject
    {
        [Tooltip("Identifiant stable, utilisé pour mémoriser où la confidence a été interrompue.")]
        public string identifiant;

        [Tooltip("Note pour l'équipe : source dans le récit, ce qui est ajouté par le jeu.")]
        [TextArea(2, 6)] public string noteAuteur;

        public List<LigneDialogue> lignes = new List<LigneDialogue>();

        [Tooltip("Dites avant de reprendre une confidence interrompue.")]
        public List<LigneDialogue> lignesReprise = new List<LigneDialogue>();

        [Tooltip("Dites quand Nova s'éloigne en pleine confidence (la première seulement).")]
        public List<LigneDialogue> lignesInterruption = new List<LigneDialogue>();
    }
}
