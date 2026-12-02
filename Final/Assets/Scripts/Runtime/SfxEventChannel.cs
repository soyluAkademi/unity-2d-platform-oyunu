using System;
using UnityEngine;

namespace PayeGames.Platformer.Audio
{
    // Ses efekti isteklerini taşıyan ScriptableObject event kanalı.
    // Prefab'lar sahnedeki SfxPlayer'a referans veremez ama bu asset'e verebilir;
    // böylece ses isteyen nesne, sesi kimin çaldığını bilmez (singleton gerekmez).
    [CreateAssetMenu(fileName = "SfxEventChannel", menuName = "Paye Games/Audio/Sfx Event Channel")]
    public class SfxEventChannel : ScriptableObject
    {
        // Dinleyen: SfxPlayer
        public event Action<AudioClip, float> OnSfxRequested;

        public void Play(AudioClip clip, float volume = 1f)
        {
            if (clip == null) return;

            if (OnSfxRequested == null)
            {
                Debug.LogWarning($"{nameof(SfxEventChannel)} ({name}): Dinleyen yok, '{clip.name}' çalınmadı. Sahnede SfxPlayer var mı?", this);
                return;
            }

            OnSfxRequested.Invoke(clip, volume);
        }
    }
}
