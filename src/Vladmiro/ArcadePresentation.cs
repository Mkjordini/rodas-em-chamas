using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using System.Text;

namespace Vladmiro;

internal static class ArcadePresentation
{
    public static void Text(SpriteBatch batch, Texture2D font, string text, int x, int y, Color color)
    {
        foreach (char letter in text)
        {
            int index = Math.Clamp(letter - 32, 0, 94);
            var glyph = new Rectangle(index % 16 * 12, index / 16 * 20, 12, 20);
            batch.Draw(font, new Vector2(x, y), glyph, color);
            x += 11;
        }
    }

    public static SoundEffect Tone(float from, float to, float seconds, bool music = false)
    {
        const int sampleRate = 22050;
        int length = (int)(sampleRate * seconds);
        using var stream = new MemoryStream(length * 2);
        using var writer = new BinaryWriter(stream, Encoding.UTF8, true);
        double phase = 0;
        float[] notes = [110, 220, 130.81f, 220, 146.83f, 261.63f, 130.81f, 196];
        for (int i = 0; i < length; i++)
        {
            float t = i / (float)length;
            float beat = t * notes.Length;
            float frequency = music ? notes[(int)beat] : MathHelper.Lerp(from, to, t);
            phase += 2 * Math.PI * frequency / sampleRate;
            float envelope = music ? 1 - (beat % 1) : 1 - t;
            envelope *= Math.Min(1, i / 100f);
            double wave = Math.Sin(phase) + .25 * Math.Sin(phase * 2);
            writer.Write((short)(wave * envelope * 6500));
        }
        return new SoundEffect(stream.ToArray(), sampleRate, AudioChannels.Mono);
    }
}