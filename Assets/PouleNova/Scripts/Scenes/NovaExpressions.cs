// Poule Nova — Gestes et sons de Nova pendant les scènes (cot, pencher la tête, picorer…).
// Si l'Animator possède un Trigger du même nom que la réaction (ex. "PencherTete"), il est déclenché.
// Sinon, un petit rebond du modèle sert de retour visuel provisoire.

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PouleNova
{
    public class NovaExpressions : MonoBehaviour
    {
        [Tooltip("Animator de Nova (facultatif pour le prototype).")]
        public Animator animator;
        [Tooltip("Modèle visuel qui rebondit quand aucune animation n'existe (enfant de Nova, pas la racine).")]
        public Transform visuel;
        public AudioSource source;

        [Header("Sons")]
        public AudioClip[] gloussements;
        public AudioClip[] picorages;
        public AudioClip[] battementsAiles;

        [Header("Rebond provisoire")]
        public float amplitudeRebond = 0.12f;
        public float dureeRebond = 0.22f;

        Vector3 _echelleVisuel = Vector3.one;
        Coroutine _rebond;
        HashSet<string> _triggers;

        void Awake()
        {
            if (source == null) source = GetComponent<AudioSource>();
            if (visuel != null) _echelleVisuel = visuel.localScale;
        }

        void OnDisable()
        {
            if (visuel != null) visuel.localScale = _echelleVisuel;
        }

        public void Jouer(ReactionNova reaction)
        {
            if (reaction == ReactionNova.Aucune) return;

            bool anime = DeclencherAnimation(reaction.ToString());
            if (!anime && visuel != null && isActiveAndEnabled)
            {
                if (_rebond != null) StopCoroutine(_rebond);
                _rebond = StartCoroutine(Rebond(reaction == ReactionNova.Cot ? 1.4f : 1f));
            }

            AudioClip[] sons = null;
            switch (reaction)
            {
                case ReactionNova.Cot: sons = gloussements; break;
                case ReactionNova.Picorer:
                case ReactionNova.CoupDeBec: sons = picorages; break;
                case ReactionNova.LisserPlumes:
                case ReactionNova.SInstaller: sons = battementsAiles; break;
            }
            if (source != null && sons != null && sons.Length > 0)
            {
                source.pitch = Random.Range(0.92f, 1.08f);
                source.PlayOneShot(sons[Random.Range(0, sons.Length)]);
            }
        }

        bool DeclencherAnimation(string nom)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return false;
            if (_triggers == null)
            {
                _triggers = new HashSet<string>();
                foreach (var p in animator.parameters)
                    if (p.type == AnimatorControllerParameterType.Trigger) _triggers.Add(p.name);
            }
            if (!_triggers.Contains(nom)) return false;
            animator.SetTrigger(nom);
            return true;
        }

        IEnumerator Rebond(float force)
        {
            float t = 0f;
            while (t < dureeRebond)
            {
                t += Time.deltaTime;
                float k = Mathf.Sin(t / dureeRebond * Mathf.PI) * amplitudeRebond * force;
                visuel.localScale = new Vector3(_echelleVisuel.x * (1f - k * 0.5f), _echelleVisuel.y * (1f + k), _echelleVisuel.z * (1f - k * 0.5f));
                yield return null;
            }
            visuel.localScale = _echelleVisuel;
            _rebond = null;
        }
    }
}
