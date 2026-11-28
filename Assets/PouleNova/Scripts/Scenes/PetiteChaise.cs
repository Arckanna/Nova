// Poule Nova — La petite chaise de Nova au mess.
// Nova s'y installe quand elle se pose sur l'assise (saut). Si le joueur peine à sauter,
// une indication « Se poser » apparaît après un moment près de la chaise et fait un bond assisté.
// Un saut raté ne coûte rien : Nova retombe au sol et peut réessayer (critère de recette n° 2).

using System;
using System.Collections;
using UnityEngine;

namespace PouleNova
{
    public class PetiteChaise : Interactif
    {
        [Tooltip("Point exact où Nova se tient, orienté vers la table. Pivot de Nova = ses pattes.")]
        public Transform pointAssise;
        [Tooltip("Distance à plat du centre de l'assise pour compter Nova comme posée (m).")]
        public float rayonAssise = 0.3f;
        public float toleranceHauteur = 0.2f;
        [Tooltip("Temps posée au sol sur l'assise avant validation (s).")]
        public float dureeSurAssise = 0.2f;

        [Header("Aide au saut")]
        [Tooltip("Secondes passées près de la chaise avant de proposer « Se poser ».")]
        public float delaiSautAssiste = 20f;
        public float rayonProximite = 1.5f;
        public float dureeBond = 0.6f;
        public float hauteurBond = 0.5f;

        public event Action NovaInstallee;

        /// <summary>Vrai à l'étape « Monter sur la chaise ».</summary>
        public bool Attendue { get; set; }
        public bool Installee { get; private set; }

        float _tempsSur, _tempsPres;
        bool _bond;

        void Reset() { verbe = "Se poser"; rayon = 1.5f; }

        public override Vector3 PositionReference => pointAssise != null ? pointAssise.position : transform.position;
        public override bool EstDisponible => Attendue && !Installee && !_bond && _tempsPres >= delaiSautAssiste;

        public void Reinitialiser()
        {
            Installee = false;
            _bond = false;
            _tempsSur = 0f;
            _tempsPres = 0f;
        }

        void Update()
        {
            if (!Attendue || Installee || _bond || pointAssise == null || !NovaScene.Presente) return;
            Vector3 p = NovaScene.Position;
            Vector3 s = pointAssise.position;
            float dh = DistanceHorizontale(p, s);

            if (dh <= rayonProximite) _tempsPres += Time.deltaTime;

            var ctrl = NovaScene.Controle;
            bool posee = dh <= rayonAssise && Mathf.Abs(p.y - s.y) <= toleranceHauteur && ctrl != null && ctrl.EstAuSol;
            _tempsSur = posee ? _tempsSur + Time.deltaTime : 0f;
            if (_tempsSur >= dureeSurAssise) Installer();
        }

        protected override void Interagir()
        {
            StartCoroutine(BondAssiste());
        }

        IEnumerator BondAssiste()
        {
            var ctrl = NovaScene.Controle;
            if (ctrl == null) yield break;
            _bond = true;
            ctrl.BloquerDeplacement(true);
            NovaScene.JouerReaction(ReactionNova.SInstaller);

            Vector3 depart = NovaScene.Position;
            Quaternion rotDepart = NovaScene.Transform.rotation;
            for (float t = 0f; t < dureeBond; t += Time.deltaTime)
            {
                float k = t / dureeBond;
                Vector3 pos = Vector3.Lerp(depart, pointAssise.position, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * hauteurBond;
                ctrl.Teleporter(pos, Quaternion.Slerp(rotDepart, pointAssise.rotation, k));
                yield return null;
            }
            _bond = false;
            Installer();
        }

        void Installer()
        {
            if (Installee) return;
            Installee = true;
            var ctrl = NovaScene.Controle;
            if (ctrl != null)
            {
                ctrl.BloquerDeplacement(true);
                ctrl.Teleporter(pointAssise.position, pointAssise.rotation);
            }
            if (NovaScene.PointSur != null) NovaScene.PointSur.SetSafePoint(pointAssise.position, pointAssise.rotation);
            NovaScene.JouerReaction(ReactionNova.LisserPlumes);
            if (retour != null) retour.Jouer();
            NovaInstallee?.Invoke();
        }

        void OnDrawGizmosSelected()
        {
            if (pointAssise == null) return;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(pointAssise.position, rayonAssise);
        }
    }
}
