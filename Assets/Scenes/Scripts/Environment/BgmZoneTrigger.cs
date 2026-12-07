using UnityEngine;

[RequireComponent(typeof(Collider))]
public class BgmZoneTrigger : MonoBehaviour
{
    [SerializeField] private AudioClip bgmClip;
    [SerializeField, Range(0f, 1f)] private float zoneVolume = 1f;

    private void Start()
    {
        if (bgmClip != null
            && bgmClip.loadType != AudioClipLoadType.Streaming
            && bgmClip.loadState == AudioDataLoadState.Unloaded)
            bgmClip.LoadAudioData();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") && !other.transform.root.CompareTag("Player"))
            return;

        if (AudioManager.Instance == null)
        {
            Debug.LogWarning("[BgmZoneTrigger] Cannot play the zone BGM because AudioManager is missing.");
            return;
        }

        AudioManager.Instance.PlayBGM(bgmClip, zoneVolume);
    }
}
