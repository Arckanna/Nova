// Poule Nova — Chef d'orchestre de la scène « Le gloussement et la petite chaise ».
//
//  Début ─(gloussement près de l'ingénieur)→ Graines servies ─(3 coups de bec)→
//  Rejoindre l'ingénieur ─(confidence finie)→ Suivre au mess ─(il montre la chaise)→
//  Monter sur la chaise ─(Nova posée)→ Terminée (souvenir).
//
// Chaque étape est sauvegardée. Au chargement, le décor de l'étape est reconstruit
// (graines, chaise, place de l'ingénieur) et Nova est posée sur le point sûr de l'étape.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace PouleNova
{
    public class ScenarioGloussementChaise : MonoBehaviour
    {
        [Serializable]
        public struct PointSurEtape
        {
            public EtapeScene etape;
            public Transform point;
        }

        [Header("Acteurs et objets")]
        public Ingenieur ingenieur;
        public TasDeGraines graines;
        public ZoneConfidence zoneConfidence;
        public PetiteChaise chaise;
        [Tooltip("Objet visuel de la chaise, montré à partir de l'étape « Suivre au mess ». Par défaut : la chaise elle-même.")]
        public GameObject visuelChaise;

        [Header("Repères")]
        public Transform posteIngenieurSerre;
        public Transform posteIngenieurMess;
        [Tooltip("Points de passage de la serre jusqu'à sa place au mess (le dernier = posteIngenieurMess).")]
        public List<Transform> cheminVersMess = new List<Transform>();
        [Tooltip("Où reposer Nova au chargement de chaque étape. Début : position de départ de la scène.")]
        public List<PointSurEtape> pointsSurs = new List<PointSurEtape>();

        [Header("Données (ScriptableObjects)")]
        public TextesEtapes textes;
        public Dialogue sequenceDepart;
        public Dialogue sequenceChaise;
        public Dialogue sequenceFin;

        [Header("Systèmes")]
        public LecteurDialogue lecteur;
        public AffichageObjectif affichageObjectif;

        [Tooltip("Éditeur seulement : ignorer la sauvegarde au lancement (toujours repartir du début).")]
        public bool ignorerSauvegardeEnEditeur = false;

        public EtapeScene Etape { get; private set; }

        void Start()
        {
            if (visuelChaise == null && chaise != null) visuelChaise = chaise.gameObject;

            ingenieur.EtapeCourante = () => Etape;
            ingenieur.GloussementEntendu += SurGloussement;
            graines.ToutPicore += SurGrainesPicorees;
            zoneConfidence.ConfidenceTerminee += SurConfidenceTerminee;
            chaise.NovaInstallee += SurNovaInstallee;

            EtapeScene depart = SauvegardeLocale.Donnees.etape;
#if UNITY_EDITOR
            if (ignorerSauvegardeEnEditeur) depart = EtapeScene.Debut;
#endif
            Charger(depart);
        }

        void OnDestroy()
        {
            if (ingenieur != null) ingenieur.GloussementEntendu -= SurGloussement;
            if (graines != null) graines.ToutPicore -= SurGrainesPicorees;
            if (zoneConfidence != null) zoneConfidence.ConfidenceTerminee -= SurConfidenceTerminee;
            if (chaise != null) chaise.NovaInstallee -= SurNovaInstallee;
        }

        // ------------------------------------------------------------ Étapes

        /// <summary>Reconstruit l'état complet d'une étape (lancement ou chargement).</summary>
        void Charger(EtapeScene e)
        {
            AppliquerDecor(e);

            switch (e)
            {
                case EtapeScene.Debut:
                case EtapeScene.GrainesServies:
                case EtapeScene.RejoindreIngenieur:
                    ingenieur.PlacerA(posteIngenieurSerre, true);
                    break;
                case EtapeScene.SuivreAuMess:
                    // Le trajet ne se sauvegarde pas : il repart de la serre.
                    ingenieur.PlacerA(posteIngenieurSerre, false);
                    ingenieur.Marcher(cheminVersMess, SurArriveeMess);
                    break;
                default:
                    ingenieur.PlacerA(posteIngenieurMess, false);
                    break;
            }

            chaise.Reinitialiser();
            var controle = NovaScene.Controle;
            if (controle != null) controle.BloquerDeplacement(false);
            if (e != EtapeScene.Debut) NovaScene.PlacerEtRetenir(PointSur(e));

            PasserA(e);
        }

        /// <summary>Objets visibles ou actifs selon l'étape.</summary>
        void AppliquerDecor(EtapeScene e)
        {
            graines.DefinirEtat(servi: e >= EtapeScene.GrainesServies, fini: e >= EtapeScene.RejoindreIngenieur);
            zoneConfidence.Active = e == EtapeScene.RejoindreIngenieur;
            if (visuelChaise != null) visuelChaise.SetActive(e >= EtapeScene.SuivreAuMess);
            chaise.Attendue = e == EtapeScene.MonterSurLaChaise;
        }

        /// <summary>Change d'étape : objectif, sauvegarde.</summary>
        void PasserA(EtapeScene e)
        {
            Etape = e;
            AppliquerDecor(e);
            if (affichageObjectif != null && textes != null) affichageObjectif.Definir(textes.Pour(e));
            SauvegardeLocale.EnregistrerEtape(e);
        }

        // ---------------------------------------------------------- Événements

        void SurGloussement(EtapeScene etapeAuMoment)
        {
            if (Etape != EtapeScene.Debut) return;
            // La réplique « Évidemment… » est dite par l'ingénieur ; il verse les graines.
            PasserA(EtapeScene.GrainesServies);
            if (graines.retour != null) graines.retour.Jouer();
        }

        void SurGrainesPicorees()
        {
            if (Etape != EtapeScene.GrainesServies) return;
            PasserA(EtapeScene.RejoindreIngenieur);
        }

        void SurConfidenceTerminee()
        {
            if (Etape != EtapeScene.RejoindreIngenieur) return;
            PasserA(EtapeScene.SuivreAuMess);
            lecteur.DireSequence(sequenceDepart != null ? sequenceDepart.lignes : null,
                () => ingenieur.Marcher(cheminVersMess, SurArriveeMess));
        }

        void SurArriveeMess()
        {
            if (Etape != EtapeScene.SuivreAuMess) return;
            if (chaise.pointAssise != null) ingenieur.Regarder(chaise.pointAssise.position);
            lecteur.DireSequence(sequenceChaise != null ? sequenceChaise.lignes : null,
                () => PasserA(EtapeScene.MonterSurLaChaise));
        }

        void SurNovaInstallee()
        {
            if (Etape != EtapeScene.MonterSurLaChaise) return;
            chaise.Attendue = false;
            ingenieur.Regarder(NovaScene.Position);
            lecteur.DireSequence(sequenceFin != null ? sequenceFin.lignes : null, () =>
            {
                if (textes != null)
                {
                    SauvegardeLocale.AjouterSouvenir(textes.souvenirIdentifiant);
                    if (affichageObjectif != null) affichageObjectif.AfficherSouvenir(textes.souvenirTitre, textes.souvenirTexte);
                }
                PasserA(EtapeScene.Terminee);
                // Nova est libre d'explorer : elle peut redescendre de sa chaise en sautant.
                var controle = NovaScene.Controle;
                if (controle != null) controle.BloquerDeplacement(false);
            });
        }

        // ------------------------------------------------------------- Outils

        Transform PointSur(EtapeScene e)
        {
            // Le point de l'étape, sinon celui de l'étape précédente la plus proche.
            Transform meilleur = null;
            int meilleureEtape = -1;
            foreach (var p in pointsSurs)
                if (p.point != null && p.etape <= e && (int)p.etape > meilleureEtape)
                {
                    meilleur = p.point;
                    meilleureEtape = (int)p.etape;
                }
            return meilleur;
        }

        /// <summary>Recommencer la scène depuis le début (à relier au menu « Nouvelle partie », après confirmation).</summary>
        public void Recommencer()
        {
            SauvegardeLocale.EffacerProgression();
            if (lecteur != null) lecteur.OublierReprises();
            if (posteIngenieurSerre != null) ingenieur.PlacerA(posteIngenieurSerre, true);
            Charger(EtapeScene.Debut);
            NovaScene.PlacerEtRetenir(PointSur(EtapeScene.Debut));
        }

        [ContextMenu("Effacer la sauvegarde")]
        void EffacerSauvegarde()
        {
            SauvegardeLocale.EffacerProgression();
            Debug.Log("Poule Nova : progression effacée (" + SauvegardeLocale.Chemin + ").");
        }
    }
}
