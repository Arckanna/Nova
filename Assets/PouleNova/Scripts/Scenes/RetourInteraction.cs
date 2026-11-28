// Poule Nova — Retour d'interaction : son, particules et petit rebond d'échelle.

using System.Collections;
using UnityEngine;

namespace PouleNova
{
    /// <summary>Retour d'interaction : son, particules et petit rebond d'échelle.</summary>
    public class RetourInteraction : MonoBehaviour
    {
        public AudioSource source;
        public AudioClip[] sons;
        public ParticleSystem particules;
        [Tooltip("Objet qui rebondit. Par défaut : celui-ci.")]
        public Transform cible;
        public float amplitude = 0.15f;
        public float duree = 0.25f;

        Vector3 _echelle;
        Coroutine _c;

        void Awake()
        {
            if (cible == null) cible = transform;
            _echelle = cible.localScale;
        }

        void OnDisable()
        {
            if (cible != null) cible.localScale = _echelle;
            _c = null;
        }

        public void Jouer()
        {
            if (source != null && sons != null && sons.Length > 0)
                source.PlayOneShot(sons[Random.Range(0, sons.Length)]);
            if (particules != null) particules.Play();
            if (isActiveAndEnabled)
            {
                if (_c != null) StopCoroutine(_c);
                _c = StartCoroutine(Rebond());
            }
        }

        IEnumerator Rebond()
        {
            float t = 0f;
            while (t < duree)
            {
                t += Time.deltaTime;
                cible.localScale = _echelle * (1f + Mathf.Sin(t / duree * Mathf.PI) * amplitude);
                yield return null;
            }
            cible.localScale = _echelle;
            _c = null;
        }
    }
}
