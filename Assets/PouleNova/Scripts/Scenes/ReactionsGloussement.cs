// Poule Nova — Ce qu'un personnage répond quand Nova glousse près de lui, selon l'étape.
// Création : Create > Poule Nova > Réactions au gloussement.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace PouleNova
{
    [Serializable]
    public class RepliquesEtape
    {
        public EtapeScene etape;
        [Tooltip("Dites à tour de rôle, dans l'ordre, pour éviter les répétitions immédiates.")]
        public List<LigneDialogue> repliques = new List<LigneDialogue>();
    }

    [CreateAssetMenu(fileName = "ReactionsGloussement", menuName = "Poule Nova/Réactions au gloussement")]
    public class ReactionsGloussement : ScriptableObject
    {
        [Tooltip("Délai minimal entre deux répliques du personnage (secondes). Il se retourne quand même vers Nova.")]
        [Min(0f)] public float delaiEntreReactions = 4f;

        public List<RepliquesEtape> parEtape = new List<RepliquesEtape>();

        [Tooltip("Dites quand le personnage attend Nova pendant un trajet.")]
        public List<LigneDialogue> repliquesAttente = new List<LigneDialogue>();

        /// <summary>Renvoie la n-ième réplique (en boucle) pour cette étape, ou null.</summary>
        public LigneDialogue Choisir(EtapeScene etape, int n)
        {
            foreach (var r in parEtape)
                if (r.etape == etape && r.repliques.Count > 0)
                    return r.repliques[n % r.repliques.Count];
            return null;
        }

        public LigneDialogue ChoisirAttente(int n)
        {
            return repliquesAttente.Count > 0 ? repliquesAttente[n % repliquesAttente.Count] : null;
        }
    }
}
