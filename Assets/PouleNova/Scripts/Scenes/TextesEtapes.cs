// Poule Nova — Objectif affiché et aide de chaque étape, plus le souvenir de fin de scène.
// Les accolades sont remplacées par la touche du périphérique utilisé :
// {glousser} {interagir} {sauter} {quitter} {pause} {pointSur}.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace PouleNova
{
    [Serializable]
    public class TexteEtape
    {
        public EtapeScene etape;
        [Tooltip("Objectif discret, toujours affiché.")]
        public string objectif;
        [Tooltip("Aide affichée si l'étape traîne (délai réglé dans AffichageObjectif).")]
        [TextArea(1, 3)] public string aide;
    }

    [CreateAssetMenu(fileName = "TextesEtapes", menuName = "Poule Nova/Textes des étapes")]
    public class TextesEtapes : ScriptableObject
    {
        public List<TexteEtape> etapes = new List<TexteEtape>();

        [Header("Souvenir débloqué à la fin")]
        public string souvenirIdentifiant = "secret_professionnel";
        public string souvenirTitre;
        [TextArea(2, 4)] public string souvenirTexte;

        public TexteEtape Pour(EtapeScene etape)
        {
            foreach (var t in etapes)
                if (t.etape == etape) return t;
            return null;
        }
    }
}
