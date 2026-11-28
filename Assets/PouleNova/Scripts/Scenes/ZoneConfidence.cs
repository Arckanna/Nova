// Poule Nova — Zone « rester près de lui » : quand Nova y reste un instant, la confidence démarre.
// S'éloigner (ou la touche « quitter ») l'interrompt sans rien perdre ; revenir la reprend.
// Si le joueur quitte avec la touche en restant dans la zone, l'indication « Écouter » permet de relancer.

using System;
using UnityEngine;

namespace PouleNova
{
    public class ZoneConfidence : Interactif
    {
        public Dialogue dialogue;
        [Tooltip("Rayon de la zone autour de ce point (m), mesuré à plat.")]
        public float rayonZone = 1.6f;
        [Tooltip("Temps à rester dans la zone avant que la confidence commence (s).")]
        public float delaiPresence = 1.5f;
        [Tooltip("Facultatif : personnage qui se tourne vers Nova quand la confidence commence.")]
        public Ingenieur ingenieur;

        public event Action ConfidenceTerminee;

        /// <summary>Activée par le scénario à l'étape « Rejoindre l'ingénieur ».</summary>
        public bool Active { get; set; }

        float _tempsDedans;
        bool _enCours;
        bool _attendreRelance;

        void Reset() { verbe = "Rester l'écouter"; rayon = 1.6f; }

        public override bool EstDisponible => Active && !_enCours && _attendreRelance && NovaDedans();

        bool NovaDedans()
        {
            if (!NovaScene.Presente) return false;
            Vector3 p = NovaScene.Position;
            return DistanceHorizontale(p, transform.position) <= rayonZone && Mathf.Abs(p.y - transform.position.y) < 1.2f;
        }

        void Update()
        {
            if (!Active || Time.timeScale == 0f) return;
            var lecteur = LecteurDialogue.Instance;
            if (lecteur == null) return;

            bool dedans = NovaDedans();

            if (_enCours)
            {
                if (!dedans) lecteur.InterrompreConfidence();
                return;
            }
            if (!dedans) { _tempsDedans = 0f; _attendreRelance = false; return; }
            if (_attendreRelance) return;
            if (lecteur.SequenceOuConfidence) { _tempsDedans = 0f; return; }

            _tempsDedans += Time.deltaTime;
            if (_tempsDedans >= delaiPresence) Lancer();
        }

        protected override void Interagir()
        {
            _attendreRelance = false;
            Lancer();
        }

        void Lancer()
        {
            _enCours = true;
            _tempsDedans = 0f;
            if (ingenieur != null) ingenieur.Regarder(NovaScene.Position);
            LecteurDialogue.Instance.LancerConfidence(dialogue, termine =>
            {
                _enCours = false;
                if (termine)
                {
                    Active = false;
                    ConfidenceTerminee?.Invoke();
                }
                else
                {
                    // Quittée avec la touche en restant là : attendre « Écouter » ou un aller-retour.
                    _attendreRelance = NovaDedans();
                }
            });
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.3f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, rayonZone);
        }
    }
}
