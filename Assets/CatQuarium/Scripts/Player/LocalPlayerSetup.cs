using CatQuarium.Core.UI;
using CatQuarium.Environment.Audio;
using FishNet.Object;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace CatQuarium.Player
{
    /// <summary>
    /// Turns on input, camera, audio and HUD for this machine's own cat, and the visible body for everyone else's.
    /// The player prefab keeps all of these off until ownership is known.
    /// </summary>
    public class LocalPlayerSetup : NetworkBehaviour
    {
        [SerializeField] private FirstPersonController controller;
        [SerializeField] private CharacterController body;
        [SerializeField] private Camera view;
        [SerializeField] private AudioListener listener;
        [SerializeField] private GameObject hud;
        [SerializeField] private GameObject remoteBody;
        [SerializeField] private MusicSO music;

        private bool _playingMusic;
        private bool _following;

        public override void OnStartClient()
        {
            bool mine = IsOwner;
            remoteBody.SetActive(!mine);
            body.enabled = mine;
            controller.enabled = mine;
            view.enabled = mine;
            listener.enabled = mine;
            hud.SetActive(mine);

            if (mine)
            {
                view.GetUniversalAdditionalCameraData().renderPostProcessing = VideoRuntime.Grading;
                VideoRuntime.GradingPreviewed += OnGradingPreviewed;
                _following = true;
                _playingMusic = true;
                Music.Play(music);
            }
        }

        public override void OnStopClient()
        {
            if (_following)
            {
                _following = false;
                VideoRuntime.GradingPreviewed -= OnGradingPreviewed;
            }

            // Remembered rather than asked, as ownership may already be gone by now.
            if (!_playingMusic) return;

            _playingMusic = false;
            Music.Stop();
        }

        // Settings can be changed from the pause menu while this camera is the one in use.
        private void OnGradingPreviewed(bool grading)
        {
            view.GetUniversalAdditionalCameraData().renderPostProcessing = grading;
        }
    }
}
