using UnityEngine;
using SpaceDorr.Spaceship;

namespace SpaceDorr.Core
{
    /// <summary>
    /// Bagian pemutaran SFX pada <see cref="AudioManager"/>, lengkap dengan pembatas frekuensi (throttle),
    /// atenuasi jarak, ducking ambience, dan pemilihan variasi klip tanpa pengulangan berurutan.
    /// </summary>
    public partial class AudioManager
    {
        /// <summary>
        /// Memutar SFX tembakan blaster pesawat (pemain atau NPC/musuh dengan atenuasi jarak).
        /// </summary>
        public void PlayBlasterShot(bool isPlayer = true, Vector3 worldPos = default)
        {
            if (!Application.isPlaying) return;

            EnsureAudioClipsLoaded();
            if (m_blasterShotClip == null) return;
            EnsureAudioSources();

            float now = Time.unscaledTime;

            if (isPlayer)
            {
                if (now - m_lastPlayerShotSfxTime < 0.045f) return;
                m_lastPlayerShotSfxTime = now;

                m_sfxSource.pitch = Random.Range(0.95f, 1.05f);
                m_sfxSource.PlayOneShot(m_blasterShotClip, m_playerBlasterVolume);
            }
            else
            {
                // Throttle tembakan NPC/musuh agar kanal audio tidak penuh saat pertempuran ramai
                if (now - m_lastNpcShotSfxTime < 0.14f) return;

                Camera cam = Camera.main;
                if (cam == null) return;

                float dist = Vector3.Distance(cam.transform.position, worldPos);
                if (dist > 110f) return;

                float attenuation = Mathf.Clamp01(1f - (dist / 110f));
                m_lastNpcShotSfxTime = now;
                m_sfxSource.pitch = Random.Range(0.88f, 1.12f);
                m_sfxSource.PlayOneShot(m_blasterShotClip, m_npcBlasterVolume * attenuation);
            }
        }

        /// <summary>
        /// Memutar salah satu variasi tembakan senjata laser alien 1st-person tanpa mengulang klip terakhir.
        /// Kembali ke <see cref="PlayBlasterShot"/> bila seluruh klip belum tersedia.
        /// </summary>
        public void PlayAlienLaserShot()
        {
            if (!Application.isPlaying) return;

            EnsureAudioClipsLoaded();
            EnsureAudioSources();

            float now = Time.unscaledTime;
            if (now - m_lastAlienShotSfxTime < 0.04f) return;

            AudioClip chosenClip = PickNonRepeatingClip(m_alienLaserShotClips, ref m_lastAlienShotClipIndex);
            if (chosenClip != null && m_alienWeaponSource != null)
            {
                m_lastAlienShotSfxTime = now;
                m_alienWeaponSource.pitch = Random.Range(0.96f, 1.05f);
                m_alienWeaponSource.PlayOneShot(chosenClip, m_alienLaserVolume);
            }
            else
            {
                PlayBlasterShot(isPlayer: true);
            }
        }

        /// <summary>
        /// Memutar salah satu variasi SFX tumbukan/ricochet laser alien dengan atenuasi jarak.
        /// </summary>
        public void PlayAlienLaserImpact(Vector3 worldPos)
        {
            if (!Application.isPlaying) return;

            EnsureAudioClipsLoaded();
            EnsureAudioSources();

            float now = Time.unscaledTime;
            if (now - m_lastAlienImpactSfxTime < 0.035f) return;

            float attenuation = 1f;
            Camera cam = Camera.main;
            if (cam != null)
            {
                float dist = Vector3.Distance(cam.transform.position, worldPos);
                if (dist > 90f) return;
                attenuation = Mathf.Clamp01(1f - (dist / 90f));
            }

            AudioClip chosenClip = PickNonRepeatingClip(m_alienLaserImpactClips, ref m_lastAlienImpactClipIndex);
            if (chosenClip != null && m_alienWeaponSource != null)
            {
                m_lastAlienImpactSfxTime = now;
                m_alienWeaponSource.pitch = Random.Range(0.92f, 1.14f);
                m_alienWeaponSource.PlayOneShot(chosenClip, m_alienLaserImpactVolume * attenuation);
            }
        }

        /// <summary>
        /// Memutar SFX ledakan pesawat atau ledakan besar dengan ducking ambience dan bunyi kill-confirm opsional.
        /// </summary>
        public void PlayExplosion(Vector3 worldPos, float scale = 1.0f, bool playKillConfirm = false)
        {
            if (!Application.isPlaying) return;

            EnsureAudioClipsLoaded();
            EnsureAudioSources();

            float now = Time.unscaledTime;
            bool isBig = scale >= 1.4f;
            if (!isBig && now - m_lastExplosionSfxTime < 0.045f) return;

            float attenuation = 1f;
            Camera cam = Camera.main;
            if (cam != null)
            {
                float maxDist = isBig ? 260f : 185f;
                float dist = Vector3.Distance(cam.transform.position, worldPos);
                if (!isBig && dist > maxDist) return;
                attenuation = Mathf.Pow(Mathf.Clamp01(1f - (dist / maxDist)), 1.35f);
                if (isBig) attenuation = Mathf.Max(0.25f, attenuation);
            }

            AudioClip chosenClip = (isBig && m_bigExplosionClip != null)
                ? m_bigExplosionClip
                : PickNonRepeatingClip(m_shipExplosionClips, ref m_lastExplosionClipIndex);

            if (chosenClip != null && m_explosionSource != null)
            {
                m_lastExplosionSfxTime = now;
                m_explosionSource.pitch = isBig ? Random.Range(0.88f, 0.98f) : Random.Range(0.91f, 1.12f);
                float vol = m_explosionVolume * attenuation * (isBig ? 1.0f : Mathf.Clamp(0.82f + scale * 0.14f, 0.65f, 1.0f));
                m_explosionSource.PlayOneShot(chosenClip, vol);

                // Ducking ambience sesaat agar hentakan ledakan terasa menonjol
                if (attenuation > 0.25f)
                {
                    ApplyAmbienceDuck(isBig ? 0.35f : 0.62f, isBig ? 0.55f : 0.24f);
                }
            }

            if (playKillConfirm && m_killConfirmPopClip != null && m_confirmSource != null)
            {
                m_confirmSource.pitch = Random.Range(0.98f, 1.06f);
                m_confirmSource.PlayOneShot(m_killConfirmPopClip, m_killConfirmVolume);
            }
        }

        /// <summary>
        /// Memutar SFX dentuman sonik dan raungan turbin saat Afterburner Overdrive (R3/C) aktif.
        /// </summary>
        public void PlayAfterburnerBoost()
        {
            if (!Application.isPlaying) return;

            EnsureAudioClipsLoaded();
            if (m_afterburnerBoostClip == null) return;
            EnsureAudioSources();

            if (m_explosionSource != null)
            {
                m_explosionSource.pitch = Random.Range(0.96f, 1.04f);
                m_explosionSource.PlayOneShot(m_afterburnerBoostClip, m_afterburnerVolume);
                ApplyAmbienceDuck(0.55f, 0.55f);
            }
        }

        private void ApplyAmbienceDuck(float targetMultiplier, float holdSeconds)
        {
            m_ambienceDuckMultiplier = Mathf.Min(m_ambienceDuckMultiplier, targetMultiplier);
            m_ambienceDuckHoldUntil = Time.unscaledTime + holdSeconds;
        }

        private static AudioClip PickNonRepeatingClip(AudioClip[] clips, ref int lastIndex)
        {
            if (clips == null || clips.Length == 0) return null;

            int validCount = 0;
            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i] != null) validCount++;
            }
            if (validCount == 0) return null;

            int pick = Random.Range(0, clips.Length);
            if (validCount > 1 && pick == lastIndex)
            {
                pick = (pick + 1) % clips.Length;
            }

            for (int tries = 0; tries < clips.Length; tries++)
            {
                int idx = (pick + tries) % clips.Length;
                if (clips[idx] != null)
                {
                    lastIndex = idx;
                    return clips[idx];
                }
            }
            return null;
        }
    }
}
