// Poule Nova — Petit tas de graines versé par l'ingénieur. Nova le picore en plusieurs fois.
// Les « morceaux » (enfants visuels) disparaissent un à un pour montrer la progression.

using System;
using UnityEngine;

namespace PouleNova
{
    public class TasDeGraines : Interactif
    {
        [Tooltip("Morceaux visuels, masqués un par un à chaque coup de bec.")]
        public GameObject[] morceaux;
        public int picoragesNecessaires = 3;
        public float delaiEntrePicorages = 0.35f;

        public event Action ToutPicore;

        int _picores;
        bool _servi;
        float _dernier = -99f;

        public bool Fini => _picores >= picoragesNecessaires;
        public override bool EstDisponible => _servi && !Fini && Time.time - _dernier >= delaiEntrePicorages;

        void Reset() { verbe = "Picorer"; rayon = 0.9f; }

        /// <summary>État restauré au chargement, ou fixé par le scénario.</summary>
        public void DefinirEtat(bool servi, bool fini)
        {
            _servi = servi;
            _picores = fini ? picoragesNecessaires : 0;
            gameObject.SetActive(servi);
            MajVisuels();
        }

        protected override void Interagir()
        {
            _dernier = Time.time;
            NovaScene.JouerReaction(ReactionNova.Picorer);
            _picores++;
            MajVisuels();
            if (Fini) ToutPicore?.Invoke();
        }

        void MajVisuels()
        {
            if (morceaux == null || morceaux.Length == 0) return;
            int restants = Mathf.CeilToInt(morceaux.Length * (1f - (float)_picores / Mathf.Max(1, picoragesNecessaires)));
            for (int i = 0; i < morceaux.Length; i++)
                if (morceaux[i] != null) morceaux[i].SetActive(i < restants);
        }
    }
}
