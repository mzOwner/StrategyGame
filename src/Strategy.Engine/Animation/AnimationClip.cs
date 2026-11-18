using Microsoft.Xna.Framework;

namespace Strategy.Engine.Animation;

/// <summary>
/// A horizontal strip of equal-sized frames.
/// </summary>
public sealed class AnimationClip
{
    /// <summary>Creates a clip. Frame timing must be positive.</summary>
    public AnimationClip(string name, int frameWidth, int frameHeight, int frameCount, float secondsPerFrame, bool loop)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (frameWidth < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(frameWidth), frameWidth, "Frame width must be at least 1.");
        }

        if (frameHeight < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(frameHeight), frameHeight, "Frame height must be at least 1.");
        }

        if (frameCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(frameCount), frameCount, "A clip needs at least one frame.");
        }

        if (secondsPerFrame <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(secondsPerFrame), secondsPerFrame, "Frame time must be positive.");
        }

        Name = name;
        FrameWidth = frameWidth;
        FrameHeight = frameHeight;
        FrameCount = frameCount;
        SecondsPerFrame = secondsPerFrame;
        Loop = loop;
    }

    /// <summary>Name used by the animation manager.</summary>
    public string Name { get; }

    /// <summary>Width of one frame in the strip.</summary>
    public int FrameWidth { get; }

    /// <summary>Height of one frame in the strip.</summary>
    public int FrameHeight { get; }

    /// <summary>Number of frames in the strip.</summary>
    public int FrameCount { get; }

    /// <summary>Seconds each frame stays visible.</summary>
    public float SecondsPerFrame { get; }

    /// <summary>True when playback returns to the first frame.</summary>
    public bool Loop { get; }

    /// <summary>Source rectangle for a zero-based frame index.</summary>
    public Rectangle GetSource(int frameIndex)
    {
        if (frameIndex < 0 || frameIndex >= FrameCount)
        {
            throw new ArgumentOutOfRangeException(nameof(frameIndex), frameIndex, "Frame index is outside the clip.");
        }

        return new Rectangle(frameIndex * FrameWidth, 0, FrameWidth, FrameHeight);
    }
}
