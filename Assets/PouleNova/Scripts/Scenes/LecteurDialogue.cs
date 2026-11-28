// Poule Nova — Joue les dialogues en sous-titres.
// Trois usages :
//  • DireReplique   : une réplique courte (réaction à un gloussement). Ne bloque rien.
//  • DireSequence   : quelques lignes scénarisées. Interagir avance le texte.
//  • LancerConfidence : comme une séquence, mais on peut la quitter (s'éloigner, ou touche
//    « quitter ») puis la reprendre là où elle s'était arrêtée (critère de recette n° 4).

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PouleNova
{
    public class LecteurDialogue : MonoBehaviour
    {
        enum Mode { Aucun, Replique, Sequence, Confidence }

        public static LecteurDialogue Instance { get; private set; }
        public static bool ConfidenceEnCours => Instance != null && Instance._mode == Mode.Confidence;
        /// <summary>Vrai quand Interagir sert à avancer le texte (séquence ou confidence).</summary>
        public static bool CapteInteragir => Instance != null && (Instance._mode == Mode.Sequence || Instance._mode == Mode.Confidence);

#if ENABLE_INPUT_SYSTEM
        /// <summary>Action « quitter la confidence », créée ici car NovaInput ne la prévoit pas.</summary>
        public static InputAction ActionQuitter { get; private set; }
#endif

        public SousTitres sousTitres;
        [Tooltip("Vitesse de lecture supposée, pour la durée d'affichage automatique.")]
        public float caracteresParSeconde = 14f;
        public float dureeMin = 2.4f;
        [Tooltip("Délai avant qu'Interagir puisse passer une ligne (évite de sauter la première).")]
        public float delaiAvantAvance = 0.3f;

        public event Action<LigneDialogue> LigneAffichee;

        Mode _mode = Mode.Aucun;
        Coroutine _courante;
        Dialogue _confidence;
        Action<bool> _finConfidence;
        int _indexConfidence;
        readonly Dictionary<string, int> _reprises = new Dictionary<string, int>();

        public bool Occupe => _mode != Mode.Aucun;
        public bool SequenceOuConfidence => _mode == Mode.Sequence || _mode == Mode.Confidence;

        void Awake()
        {
            Instance = this;
#if ENABLE_INPUT_SYSTEM
            if (ActionQuitter == null)
            {
                ActionQuitter = new InputAction("QuitterConfidence", InputActionType.Button, "<Keyboard>/backspace");
                ActionQuitter.AddBinding("<Gamepad>/buttonEast");
            }
#endif
        }

#if ENABLE_INPUT_SYSTEM
        void OnEnable() { ActionQuitter?.Enable(); }
        void OnDisable() { ActionQuitter?.Disable(); }
#endif

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
#if ENABLE_INPUT_SYSTEM
            ActionQuitter?.Dispose();
            ActionQuitter = null;
#endif
        }

        void Update()
        {
            if (_mode == Mode.Confidence && Time.timeScale > 0f && QuitterAppuye())
                InterrompreConfidence();
        }

        static bool QuitterAppuye()
        {
#if ENABLE_INPUT_SYSTEM
            return ActionQuitter != null && ActionQuitter.WasPressedThisFrame();
#else
            return UnityEngine.Input.GetKeyDown(KeyCode.Backspace);
#endif
        }

        static bool AvancerAppuye()
        {
            var input = NovaScene.Input;
            return input != null && input.InteractPressed;
        }

        // ------------------------------------------------------------------ API

        /// <summary>Réplique isolée. Refusée si une séquence ou une confidence est en cours.</summary>
        public bool DireReplique(LigneDialogue ligne)
        {
            if (ligne == null || SequenceOuConfidence) return false;
            Arreter();
            Demarrer(Mode.Replique, new List<LigneDialogue> { ligne }, null, null);
            return true;
        }

        /// <summary>Séquence scénarisée. Remplace ce qui est en cours (sauf confidence, qui est interrompue proprement).</summary>
        public void DireSequence(IList<LigneDialogue> lignes, Action fin)
        {
            if (_mode == Mode.Confidence) InterrompreConfidence(false);
            Arreter();
            if (lignes == null || lignes.Count == 0) { fin?.Invoke(); return; }
            Demarrer(Mode.Sequence, lignes, null, fin);
        }

        /// <summary>
        /// Lance (ou reprend) une confidence. fin(true) = terminée, fin(false) = interrompue.
        /// </summary>
        public void LancerConfidence(Dialogue dialogue, Action<bool> fin)
        {
            if (dialogue == null || dialogue.lignes.Count == 0) { fin?.Invoke(true); return; }
            if (_mode == Mode.Confidence) return;
            Arreter();

            _confidence = dialogue;
            _finConfidence = fin;

            int depart = 0;
            if (_reprises.TryGetValue(Cle(dialogue), out int arret))
            {
                // Repartir de la dernière ligne marquée « point de reprise » avant l'arrêt.
                depart = arret;
                for (int i = Mathf.Min(arret, dialogue.lignes.Count - 1); i >= 0; i--)
                    if (dialogue.lignes[i].pointDeReprise) { depart = i; break; }
            }

            var lignes = new List<LigneDialogue>();
            int decalage = 0;
            if (depart > 0 && dialogue.lignesReprise.Count > 0)
            {
                lignes.AddRange(dialogue.lignesReprise);
                decalage = dialogue.lignesReprise.Count;
            }
            for (int i = depart; i < dialogue.lignes.Count; i++) lignes.Add(dialogue.lignes[i]);

            _indexConfidence = depart;
            Demarrer(Mode.Confidence, lignes, i => _indexConfidence = Mathf.Max(depart, depart + i - decalage), () =>
            {
                _reprises.Remove(Cle(dialogue));
                var f = _finConfidence;
                _confidence = null;
                _finConfidence = null;
                f?.Invoke(true);
            });
        }

        /// <summary>Quitte la confidence en cours en mémorisant la ligne atteinte.</summary>
        public void InterrompreConfidence() { InterrompreConfidence(true); }

        void InterrompreConfidence(bool direInterruption)
        {
            if (_mode != Mode.Confidence || _confidence == null) return;
            var dialogue = _confidence;
            var f = _finConfidence;
            _reprises[Cle(dialogue)] = _indexConfidence;
            _confidence = null;
            _finConfidence = null;
            Arreter();
            if (direInterruption && dialogue.lignesInterruption.Count > 0)
                Demarrer(Mode.Replique, new List<LigneDialogue> { dialogue.lignesInterruption[0] }, null, null);
            f?.Invoke(false);
        }

        /// <summary>Efface la mémoire des reprises (nouvelle partie).</summary>
        public void OublierReprises() { _reprises.Clear(); }

        // ------------------------------------------------------------- Interne

        static string Cle(Dialogue d) => string.IsNullOrEmpty(d.identifiant) ? d.name : d.identifiant;

        void Demarrer(Mode mode, IList<LigneDialogue> lignes, Action<int> parLigne, Action fin)
        {
            _mode = mode;
            _courante = StartCoroutine(Jouer(mode, lignes, parLigne, fin));
        }

        void Arreter()
        {
            if (_courante != null) StopCoroutine(_courante);
            _courante = null;
            _mode = Mode.Aucun;
            if (sousTitres != null) sousTitres.Masquer();
        }

        IEnumerator Jouer(Mode mode, IList<LigneDialogue> lignes, Action<int> parLigne, Action fin)
        {
            for (int i = 0; i < lignes.Count; i++)
            {
                var l = lignes[i];
                parLigne?.Invoke(i);
                if (sousTitres != null) sousTitres.Afficher(l, mode == Mode.Confidence, mode != Mode.Replique);
                NovaScene.JouerReaction(l.reactionNova);
                LigneAffichee?.Invoke(l);

                int longueur = string.IsNullOrEmpty(l.texte) ? 0 : l.texte.Length;
                float duree = Mathf.Max(dureeMin, longueur / Mathf.Max(1f, caracteresParSeconde)) + l.pauseApres;
                float t = 0f;
                // Attendre la première image pour ne pas consommer l'appui qui a lancé le dialogue.
                yield return null;
                while (true)
                {
                    t += Time.deltaTime;
                    bool peutAvancer = mode != Mode.Replique && t >= delaiAvantAvance && Time.timeScale > 0f;
                    if (peutAvancer && AvancerAppuye()) break;
                    if ((Reglages.AvanceAutomatique || mode == Mode.Replique) && t >= duree) break;
                    yield return null;
                }
            }

            if (sousTitres != null) sousTitres.Masquer();
            _courante = null;
            _mode = Mode.Aucun;
            fin?.Invoke();
        }
    }
}
