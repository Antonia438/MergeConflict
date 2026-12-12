using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MergeConflict
{
    /// <summary>
    /// Reproduce el sonido de glitch y agita la cámara al corromperse el repo.
    /// Adjunta este componente al mismo GameObject que UIController (o cualquier
    /// GameObject activo en la escena Game).
    /// </summary>
    public class GlitchEffect : MonoBehaviour
    {
        [Header("Audio")]
        [Tooltip("Clip de glitch/corrupción. Si está vacío se genera un ruido sintetizado.")]
        public AudioClip glitchClip;
        [Range(0f, 1f)] public float volume = 0.85f;

        [Header("Camera Shake")]
        public bool shakeCameraOnDefeat = true;
        [Tooltip("Duración del shake en segundos.")]
        public float shakeDuration = 0.6f;
        [Tooltip("Magnitud del shake en unidades de mundo.")]
        public float shakeMagnitude = 0.18f;

        [Header("Screen Flash")]
        [Tooltip("Image que cubre toda la pantalla para el flash rojo. Puede ser null.")]
        public Image flashOverlay;
        public Color flashColor = new Color(1f, 0.1f, 0.2f, 0.55f);  // rojo neón
        public float flashDuration = 0.4f;

        // ── Estado interno ───────────────────────────────────────────────────

        private AudioSource audioSource;
        private Camera cam;
        private Vector3 camOrigin;
        private bool shaking;

        // ── Ciclo de vida ────────────────────────────────────────────────────

        private void Awake()
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
                audioSource = gameObject.AddComponent<AudioSource>();

            cam = Camera.main;
        }

        private void OnEnable()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnDefeat += HandleDefeat;
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnDefeat -= HandleDefeat;
        }

        // ── Handlers ─────────────────────────────────────────────────────────

        private void HandleDefeat() => StartCoroutine(PlayGlitch());

        // ── Corrutinas ────────────────────────────────────────────────────────

        private IEnumerator PlayGlitch()
        {
            // 1. Audio
            if (glitchClip != null)
            {
                audioSource.PlayOneShot(glitchClip, volume);
            }
            else
            {
                // Ruido sintetizado: burst de clicks random
                StartCoroutine(SynthGlitch());
            }

            // 2. Flash
            if (flashOverlay != null)
                StartCoroutine(Flash());

            // 3. Camera shake
            if (shakeCameraOnDefeat && cam != null && !shaking)
                StartCoroutine(CameraShake());

            yield return null;
        }

        /// <summary>
        /// Genera un efecto de glitch sin clips externos: varios pulsos de volumen cortos.
        /// </summary>
        private IEnumerator SynthGlitch()
        {
            // Genera un buffer de ruido blanco de 0.3 s a 44100 Hz
            int sampleRate = AudioSettings.outputSampleRate;
            int samples = Mathf.RoundToInt(sampleRate * 0.3f);
            var data = new float[samples];
            for (int i = 0; i < samples; i++)
                data[i] = Random.Range(-1f, 1f) * Mathf.Exp(-4f * i / samples); // decay

            var clip = AudioClip.Create("GlitchSynth", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            audioSource.PlayOneShot(clip, volume);

            // Tres rebotes adicionales
            for (int burst = 0; burst < 3; burst++)
            {
                yield return new WaitForSeconds(Random.Range(0.08f, 0.18f));
                int blen = Mathf.RoundToInt(sampleRate * 0.05f);
                var bd = new float[blen];
                for (int i = 0; i < blen; i++)
                    bd[i] = Random.Range(-1f, 1f);
                var bc = AudioClip.Create("GlitchBurst" + burst, blen, 1, sampleRate, false);
                bc.SetData(bd, 0);
                audioSource.PlayOneShot(bc, volume * 0.5f);
            }
        }

        private IEnumerator Flash()
        {
            flashOverlay.gameObject.SetActive(true);
            flashOverlay.color = flashColor;

            float t = 0f;
            while (t < flashDuration)
            {
                t += Time.deltaTime;
                float alpha = flashColor.a * (1f - t / flashDuration);
                flashOverlay.color = new Color(flashColor.r, flashColor.g, flashColor.b, alpha);
                yield return null;
            }

            flashOverlay.color = Color.clear;
            flashOverlay.gameObject.SetActive(false);
        }

        private IEnumerator CameraShake()
        {
            shaking = true;
            camOrigin = cam.transform.localPosition;
            float elapsed = 0f;

            while (elapsed < shakeDuration)
            {
                float strength = shakeMagnitude * (1f - elapsed / shakeDuration);
                cam.transform.localPosition = camOrigin + (Vector3)Random.insideUnitCircle * strength;
                elapsed += Time.deltaTime;
                yield return null;
            }

            cam.transform.localPosition = camOrigin;
            shaking = false;
        }
    }
}
