// Poule Nova — L'ingénieur en chef (provisoire) : entend le gloussement, se tourne vers Nova,
// répond selon l'étape, et peut marcher sur un trajet balisé en attendant Nova.
// Aucun humain n'obéit instantanément : il finit sa phrase, et ne réagit pas plus d'une fois
// toutes les quelques secondes (cahier des charges, « Interactions »).

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PouleNova
{
    public class Ingenieur : MonoBehaviour, IEcouteGloussement
    {
        public ReactionsGloussement reactions;
        [Tooltip("Tête (se tourne vers Nova quand il est assis). Par défaut : enfant nommé « Tete ».")]
        public Transform tete;
        [Tooltip("Facultatif. Paramètres attendus : bool « Assis », bool « Marche ».")]
        public Animator animator;
        [Tooltip("Petit retour visuel quand il entend Nova (ex. rebond de la tête).")]
        public RetourInteraction retourEcoute;

        [Header("Mouvements")]
        public float vitesseMarche = 1.3f;
        public float vitesseRotation = 220f;
        [Tooltip("Angle maximal de la tête quand il est assis (degrés).")]
        public float angleTeteMax = 70f;
        [Tooltip("Pendant un trajet, il s'arrête si Nova traîne à plus de cette distance (m).")]
        public float distanceAttente = 4.5f;
        [Tooltip("Délai entre deux « Tu viens ? » (s).")]
        public float delaiRappel = 12f;

        /// <summary>Fourni par le scénario pour choisir les répliques.</summary>
        public Func<EtapeScene> EtapeCourante;
        public event Action<EtapeScene> GloussementEntendu;

        public bool Assis { get; private set; } = true;
        public bool EnMarche => _marche != null;
        public Transform Racine => transform;
        public Vector3 PositionOreilles => tete != null ? tete.position : transform.position + Vector3.up * 1.4f;

        readonly Dictionary<EtapeScene, int> _compteurs = new Dictionary<EtapeScene, int>();
        float _derniereReaction = -99f;
        int _compteurAttente;
        Coroutine _marche;
        Vector3? _regard;
        Quaternion _teteRepos;

        void Awake()
        {
            if (tete == null) tete = transform.Find("Tete");
            if (tete != null) _teteRepos = tete.localRotation;
        }

        void OnEnable() { EcoutesGloussement.Inscrire(this); }
        void OnDisable() { EcoutesGloussement.Desinscrire(this); }

        // ------------------------------------------------------------ Écoute

        public void EntendreGloussement(Vector3 source)
        {
            Regarder(source);
            if (retourEcoute != null) retourEcoute.Jouer();

            var etape = EtapeCourante != null ? EtapeCourante() : EtapeScene.Debut;
            var lecteur = LecteurDialogue.Instance;
            bool repond = Time.time - _derniereReaction >= (reactions != null ? reactions.delaiEntreReactions : 4f)
                          && lecteur != null && !lecteur.SequenceOuConfidence;
            if (repond && reactions != null)
            {
                _compteurs.TryGetValue(etape, out int n);
                var ligne = reactions.Choisir(etape, n);
                if (ligne != null && lecteur.DireReplique(ligne))
                {
                    _compteurs[etape] = n + 1;
                    _derniereReaction = Time.time;
                }
            }
            GloussementEntendu?.Invoke(etape);
        }

        /// <summary>Tourne la tête (assis) ou le corps (debout) vers un point.</summary>
        public void Regarder(Vector3 point) { _regard = point; }
        public void ArreterDeRegarder() { _regard = null; }

        void Update()
        {
            if (_marche != null) return; // la marche gère l'orientation
            if (_regard.HasValue)
            {
                if (Assis && tete != null) TournerTete(_regard.Value);
                else TournerCorps(_regard.Value);
            }
            else if (tete != null)
            {
                tete.localRotation = Quaternion.RotateTowards(tete.localRotation, _teteRepos, vitesseRotation * Time.deltaTime);
            }
        }

        void TournerTete(Vector3 point)
        {
            Vector3 dir = point - tete.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            float angle = Vector3.SignedAngle(transform.forward, dir, Vector3.up);
            angle = Mathf.Clamp(angle, -angleTeteMax, angleTeteMax);
            Quaternion cible = _teteRepos * Quaternion.Euler(0f, angle, 0f);
            tete.localRotation = Quaternion.RotateTowards(tete.localRotation, cible, vitesseRotation * Time.deltaTime);
        }

        void TournerCorps(Vector3 point)
        {
            Vector3 dir = point - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), vitesseRotation * Time.deltaTime);
            if (tete != null) tete.localRotation = Quaternion.RotateTowards(tete.localRotation, _teteRepos, vitesseRotation * Time.deltaTime);
        }

        // ---------------------------------------------------------- Placement

        /// <summary>Place l'ingénieur immédiatement (chargement d'une sauvegarde).</summary>
        public void PlacerA(Transform poste, bool assis)
        {
            if (_marche != null) { StopCoroutine(_marche); _marche = null; }
            if (poste != null) transform.SetPositionAndRotation(poste.position, poste.rotation);
            DefinirAssis(assis);
            DefinirMarche(false);
            _regard = null;
            if (tete != null) tete.localRotation = _teteRepos;
        }

        public void DefinirAssis(bool assis)
        {
            Assis = assis;
            AnimSur.Bool(animator, "Assis", assis);
        }

        void DefinirMarche(bool marche) { AnimSur.Bool(animator, "Marche", marche); }

        // -------------------------------------------------------------- Marche

        /// <summary>Suit les points dans l'ordre, en attendant Nova si elle traîne derrière.</summary>
        public void Marcher(IList<Transform> chemin, Action arrivee)
        {
            if (_marche != null) StopCoroutine(_marche);
            _marche = StartCoroutine(Parcourir(chemin, arrivee));
        }

        IEnumerator Parcourir(IList<Transform> chemin, Action arrivee)
        {
            DefinirAssis(false);
            _regard = null;
            if (tete != null) tete.localRotation = _teteRepos;
            float dernierRappel = -99f;
            Vector3 fin = chemin.Count > 0 && chemin[chemin.Count - 1] != null ? chemin[chemin.Count - 1].position : transform.position;

            foreach (var point in chemin)
            {
                if (point == null) continue;
                while (true)
                {
                    Vector3 cible = point.position;
                    cible.y = transform.position.y;
                    Vector3 versCible = cible - transform.position;
                    if (versCible.magnitude < 0.05f) break;

                    if (NovaTraine(fin))
                    {
                        DefinirMarche(false);
                        TournerCorps(NovaScene.Position);
                        if (Time.time - dernierRappel >= delaiRappel && reactions != null)
                        {
                            var l = reactions.ChoisirAttente(_compteurAttente);
                            if (l != null && LecteurDialogue.Instance != null && LecteurDialogue.Instance.DireReplique(l))
                            {
                                _compteurAttente++;
                                dernierRappel = Time.time;
                            }
                        }
                        yield return null;
                        continue;
                    }

                    DefinirMarche(true);
                    transform.position = Vector3.MoveTowards(transform.position, cible, vitesseMarche * Time.deltaTime);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(versCible), vitesseRotation * Time.deltaTime);
                    yield return null;
                }
            }

            // Orientation finale du dernier point.
            var dernier = chemin.Count > 0 ? chemin[chemin.Count - 1] : null;
            if (dernier != null)
            {
                for (float t = 0f; t < 0.6f; t += Time.deltaTime)
                {
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, dernier.rotation, vitesseRotation * Time.deltaTime);
                    yield return null;
                }
                transform.rotation = dernier.rotation;
            }
            DefinirMarche(false);
            _marche = null;
            arrivee?.Invoke();
        }

        /// <summary>Nova est loin ET plus éloignée que lui de l'arrivée : elle est derrière.</summary>
        bool NovaTraine(Vector3 fin)
        {
            if (!NovaScene.Presente) return false;
            Vector3 n = NovaScene.Position;
            float dNova = Plat(n - transform.position);
            return dNova > distanceAttente && Plat(n - fin) > Plat(transform.position - fin);
        }

        static float Plat(Vector3 v) { v.y = 0f; return v.magnitude; }
    }

    /// <summary>Appels d'Animator qui ne font rien si le paramètre n'existe pas (prototype sans animations).</summary>
    public static class AnimSur
    {
        public static void Bool(Animator a, string nom, bool valeur)
        {
            if (a == null || a.runtimeAnimatorController == null) return;
            foreach (var p in a.parameters)
                if (p.name == nom && p.type == AnimatorControllerParameterType.Bool) { a.SetBool(nom, valeur); return; }
        }
    }
}
