// Poule Nova — Accès centralisé à Nova pour les scripts de scène.
// Nova est retrouvée par son tag "Nova" (posé par la maquette). Ses composants viennent
// du fil « contrôleur » : NovaController (INovaControle), NovaInput, NovaSafePoint, NovaCamera.

using System.Text.RegularExpressions;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PouleNova
{
    public static class NovaScene
    {
        static GameObject _objet;
        static INovaControle _controle;
        static NovaInput _input;
        static NovaSafePoint _pointSur;
        static NovaExpressions _expressions;
        static NovaCamera _camera;

        public static GameObject Objet
        {
            get
            {
                if (_objet == null)
                {
                    try { _objet = GameObject.FindWithTag("Nova"); }
                    catch (UnityException) { Debug.LogError("Poule Nova : le tag \"Nova\" n'existe pas (Edit > Project Settings > Tags and Layers)."); }
                    if (_objet != null)
                    {
                        _controle = _objet.GetComponent<INovaControle>();
                        _input = _objet.GetComponent<NovaInput>();
                        if (_input == null) _input = Object.FindAnyObjectByType<NovaInput>();
                        _pointSur = _objet.GetComponent<NovaSafePoint>();
                        _expressions = _objet.GetComponent<NovaExpressions>();
                        _camera = Object.FindAnyObjectByType<NovaCamera>();
                        if (_controle == null)
                            Debug.LogError("Poule Nova : aucun composant de Nova n'implémente INovaControle.", _objet);
                    }
                }
                return _objet;
            }
        }

        public static bool Presente => Objet != null;
        public static Transform Transform => Objet != null ? _objet.transform : null;
        public static Vector3 Position => Objet != null ? _objet.transform.position : Vector3.zero;
        public static INovaControle Controle => Objet != null ? _controle : null;
        public static NovaInput Input => Objet != null ? _input : null;
        public static NovaSafePoint PointSur => Objet != null ? _pointSur : null;
        public static NovaExpressions Expressions => Objet != null ? _expressions : null;
        public static NovaCamera Camera => Objet != null ? _camera : null;

        /// <summary>Place Nova et en fait son nouveau point sûr (chargement, début d'étape).</summary>
        public static void PlacerEtRetenir(Transform repere)
        {
            if (repere == null || Controle == null) return;
            Controle.Teleporter(repere.position, repere.rotation);
            if (PointSur != null) PointSur.SetSafePoint(repere.position, repere.rotation);
            if (Camera != null) Camera.SnapBehindTarget();
        }

        public static void JouerReaction(ReactionNova r)
        {
            if (Expressions != null) Expressions.Jouer(r);
        }
    }

    /// <summary>
    /// Nom des touches à afficher, selon le dernier périphérique utilisé (clavier ou manette).
    /// Clés reconnues : glousser, interagir, sauter, quitter, pause, pointSur.
    /// </summary>
    public static class Touches
    {
        static readonly Regex Motif = new Regex(@"\{(\w+)\}");

        public static bool Manette => NovaScene.Input != null && NovaScene.Input.UsingGamepad;

        public static string Libelle(string cle)
        {
#if ENABLE_INPUT_SYSTEM
            var input = NovaScene.Input;
            InputAction action = null;
            switch (cle)
            {
                case "glousser": action = input != null ? input.CluckAction : null; break;
                case "interagir": action = input != null ? input.InteractAction : null; break;
                case "sauter": action = input != null ? input.JumpAction : null; break;
                case "pause": action = input != null ? input.PauseAction : null; break;
                case "pointSur": action = input != null ? input.RespawnAction : null; break;
                case "quitter": action = LecteurDialogue.ActionQuitter; break;
            }
            if (action != null)
            {
                string s = LibelleAction(action, Manette);
                if (!string.IsNullOrEmpty(s)) return s;
            }
#endif
            switch (cle)
            {
                case "glousser": return "A";
                case "interagir": return "E";
                case "sauter": return "Espace";
                case "quitter": return "Retour arrière";
                case "pause": return "Échap";
                case "pointSur": return "R";
                default: return cle;
            }
        }

        /// <summary>Remplace {cle} par [Touche] dans un texte.</summary>
        public static string Remplacer(string texte)
        {
            if (string.IsNullOrEmpty(texte)) return texte;
            return Motif.Replace(texte, m => "[" + Libelle(m.Groups[1].Value) + "]");
        }

#if ENABLE_INPUT_SYSTEM
        static string LibelleAction(InputAction action, bool manette)
        {
            var liaisons = action.bindings;
            for (int i = 0; i < liaisons.Count; i++)
            {
                var b = liaisons[i];
                if (b.isComposite || b.isPartOfComposite) continue;
                string disposition = InputControlPath.TryGetDeviceLayout(b.effectivePath);
                if (string.IsNullOrEmpty(disposition)) continue;
                bool estManette = InputSystem.IsFirstLayoutBasedOnSecond(disposition, "Gamepad");
                bool estClavier = InputSystem.IsFirstLayoutBasedOnSecond(disposition, "Keyboard")
                               || InputSystem.IsFirstLayoutBasedOnSecond(disposition, "Mouse");
                if (manette ? estManette : estClavier)
                    return action.GetBindingDisplayString(i);
            }
            return null;
        }
#endif
    }
}
