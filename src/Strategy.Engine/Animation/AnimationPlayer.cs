using Microsoft.Xna.Framework;

namespace Strategy.Engine.Animation;

/// <summary>Playback state for one <see cref="AnimationClip"/>.</summary>
public sealed class AnimationPlayer
{
    private float _elapsed;

    /// <summary>Clip currently assigned, or null before <see cref="Play"/>.</summary>
    public AnimationClip? Clip { get; private set; }

    /// <summary>Zero-based frame currently displayed.</summary>
    public int FrameIndex { get; private set; }

    /// <summary>True while a looping clip is running, or until a one-shot clip reaches the last frame.</summary>
    public bool IsPlaying { get; private set; }

    /// <summary>Source rectangle for the current frame, or null when no clip is assigned.</summary>
    public Rectangle? CurrentSource => Clip?.GetSource(FrameIndex);

    /// <summary>Starts a clip. Passing the clip that is already playing does not restart it unless requested.</summary>
    public void Play(AnimationClip clip, bool restart = true)
    {
        ArgumentNullException.ThrowIfNull(clip);
        if (!restart && ReferenceEquals(Clip, clip) && IsPlaying)
        {
            return;
        }

        Clip = clip;
        FrameIndex = 0;
        _elapsed = 0f;
        IsPlaying = true;
    }

    /// <summary>Advances playback by the elapsed seconds from the game clock.</summary>
    public void Update(float deltaSeconds)
    {
        if (!IsPlaying || Clip is null || deltaSeconds <= 0f)
        {
            return;
        }

        _elapsed += deltaSeconds;
        while (_elapsed >= Clip.SecondsPerFrame)
        {
            _elapsed -= Clip.SecondsPerFrame;
            int next = FrameIndex + 1;
            if (next < Clip.FrameCount)
            {
                FrameIndex = next;
                continue;
            }

            if (Clip.Loop)
            {
                FrameIndex = 0;
                continue;
            }

            FrameIndex = Clip.FrameCount - 1;
            IsPlaying = false;
            break;
        }
    }
}
