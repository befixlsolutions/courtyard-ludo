using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace GharGharLudo
{
    /// <summary>
    /// Plays a real model's clips by motion (idle, walk, happy, sad) without an Animator Controller asset,
    /// using a small playable graph. Missing clips fall back to idle, and a model with no rig simply stays still
    /// while the figure's procedural motion (bob, lean, crawl rock) moves it.
    /// </summary>
    public sealed class ModelAnimator : MonoBehaviour
    {
        CharacterLibrary.Entry _entry;
        Animator _animator;
        PlayableGraph _graph;
        AnimationClip _current;

        public bool HasClips => _animator != null && _entry != null && _entry.Clips != null && _entry.Clips.Length > 0;

        public void Init(CharacterLibrary.Entry entry, Animator animator)
        {
            _entry = entry;
            _animator = animator;
            if (_animator != null) _animator.applyRootMotion = false;
            Play(CharacterLibrary.Motion.Idle);
        }

        public void Play(CharacterLibrary.Motion motion)
        {
            if (!HasClips) return;
            var clip = CharacterLibrary.Pick(_entry, motion);
            if (clip == null && motion == CharacterLibrary.Motion.Crawl) clip = CharacterLibrary.Pick(_entry, CharacterLibrary.Motion.Walk);
            if (clip == null) clip = CharacterLibrary.Pick(_entry, CharacterLibrary.Motion.Idle);
            if (clip == null) clip = _entry.Clips[0];
            if (clip == _current && _graph.IsValid()) return;
            _current = clip;
            if (_graph.IsValid()) _graph.Destroy();
            AnimationPlayableUtilities.PlayClip(_animator, clip, out _graph);
        }

        void OnDestroy()
        {
            if (_graph.IsValid()) _graph.Destroy();
        }
    }
}
