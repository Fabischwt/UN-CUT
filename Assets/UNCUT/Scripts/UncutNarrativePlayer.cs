using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uncut
{
    [Serializable] public class NarrativeShot
    {
        public string image, title, subtitle, audio, video, sound;
        public float fadeIn = .6f, fadeOut = .6f, panFrom = -12, panTo = 12;
        public float duration = 7, zoomFrom = 1.03f, zoomTo = 1.12f;
    }
    [Serializable] public class NarrativeSequence
    {
        public string id;
        public NarrativeShot[] shots;
    }

    // Presentation only: owns no investigation state and never spends actions.
    public sealed class UncutNarrativePlayer
    {
        VisualElement overlay, picture;
        Label title, subtitle;
        IVisualElementScheduledItem tick;
        NarrativeSequence sequence;
        Action completed;
        int index;
        float started;
        AudioSource narration;
        UnityEngine.Video.VideoPlayer videoPlayer;
        RenderTexture videoTexture;
        public bool Playing => overlay != null;
        public string SequenceId => sequence?.id;
        public int ShotIndex => index;
        public void Play(VisualElement parent, NarrativeSequence value, Action onComplete)
        {
            Stop(false);
            if (value?.shots == null || value.shots.Length == 0) { onComplete?.Invoke(); return; }
            if (Application.isPlaying) { var host = new GameObject("UN//CUT Narration"); narration = host.AddComponent<AudioSource>(); narration.spatialBlend = 0; narration.volume = PlayerPrefs.GetFloat("uncut-voice-volume", .8f); }
            sequence = value; completed = onComplete; index = 0;
            overlay = new VisualElement { name = "narrative-sequence" };
            overlay.style.position = Position.Absolute;
            overlay.style.left = overlay.style.right = overlay.style.top = overlay.style.bottom = 0;
            overlay.style.backgroundColor = Color.black;
            parent.Add(overlay);
            picture = new VisualElement { pickingMode = PickingMode.Ignore };
            picture.style.position = Position.Absolute;
            picture.style.left = picture.style.right = picture.style.top = picture.style.bottom = 0;
            overlay.Add(picture);
            var credit = new Label("NARRATIVE ILLUSTRATION · KEIN BELEG"); credit.style.position = Position.Absolute; credit.style.left = 28; credit.style.top = 24; credit.style.color = Color.white; overlay.Add(credit);
            var band = new VisualElement();
            band.style.position = Position.Absolute; band.style.left = band.style.right = 0; band.style.bottom = 0;
            band.style.paddingLeft = band.style.paddingRight = 64; band.style.paddingTop = band.style.paddingBottom = 28;
            band.style.backgroundColor = new Color(0.015f,0.025f,0.045f,.88f);
            overlay.Add(band);
            title = new Label(); title.style.fontSize = 34; title.style.color = new Color(1,.76f,.42f); band.Add(title);
            subtitle = new Label(); subtitle.style.fontSize = 23; subtitle.style.color = Color.white;
            subtitle.style.whiteSpace = WhiteSpace.Normal; band.Add(subtitle);
            var skip = new Button(Skip) { text = "Überspringen · Esc", name = "narrative-skip" };
            skip.style.position = Position.Absolute; skip.style.right = 28; skip.style.top = 24; overlay.Add(skip);
            ShowShot(); tick = overlay.schedule.Execute(Tick).Every(16);
        }
        void ShowShot()
        {
            var shot = sequence.shots[index];
            picture.style.backgroundImage = new StyleBackground(Resources.Load<Texture2D>(shot.image));
            var voice = string.IsNullOrEmpty(shot.audio) ? null : Resources.Load<AudioClip>(shot.audio);
            if (narration != null) { narration.Stop(); narration.clip = voice; if (voice != null) narration.Play(); }
            if (narration != null && !string.IsNullOrEmpty(shot.sound)) { var effect = Resources.Load<AudioClip>(shot.sound); if (effect != null) narration.PlayOneShot(effect); }
            if (videoPlayer != null) videoPlayer.Stop();
            if (Application.isPlaying && !string.IsNullOrEmpty(shot.video)) {
                if (videoPlayer == null) { videoPlayer = narration.gameObject.AddComponent<UnityEngine.Video.VideoPlayer>(); videoTexture = new RenderTexture(1280,720,0); videoTexture.Create(); videoPlayer.renderMode = UnityEngine.Video.VideoRenderMode.RenderTexture; videoPlayer.targetTexture = videoTexture; videoPlayer.audioOutputMode = UnityEngine.Video.VideoAudioOutputMode.None; }
                videoPlayer.url = System.IO.Path.Combine(Application.streamingAssetsPath, shot.video); videoPlayer.Play(); picture.style.backgroundImage = Background.FromRenderTexture(videoTexture);
            }
            title.text = shot.title; subtitle.text = shot.subtitle; started = Time.realtimeSinceStartup;
        }
        void Tick()
        {
            if (!Playing) return;
            var shot = sequence.shots[index];
            float elapsed = Time.realtimeSinceStartup - started;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(.1f, shot.duration));
            picture.style.scale = new Scale(Vector3.one * Mathf.Lerp(shot.zoomFrom, shot.zoomTo, t));
            picture.style.translate = new Translate(Mathf.Lerp(shot.panFrom,shot.panTo,t), 0);
            picture.style.opacity = Mathf.Min(Mathf.Clamp01(elapsed/Mathf.Max(.01f,shot.fadeIn)), Mathf.Clamp01((shot.duration-elapsed)/Mathf.Max(.01f,shot.fadeOut)));
            if (t < 1) return;
            if (++index >= sequence.shots.Length) Stop(true); else ShowShot();
        }
        public void Skip() => Stop(true);
        public void Stop(bool notify)
        {
            tick?.Pause(); tick = null; overlay?.RemoveFromHierarchy(); overlay = null;
            if (videoPlayer != null) { videoPlayer.Stop(); videoPlayer = null; }
            if (videoTexture != null) { videoTexture.Release(); UnityEngine.Object.Destroy(videoTexture); videoTexture = null; }
            if (narration != null) { narration.Stop(); UnityEngine.Object.Destroy(narration.gameObject); narration = null; }
            var callback = completed; completed = null;
            if (notify) callback?.Invoke();
        }
    }
}




