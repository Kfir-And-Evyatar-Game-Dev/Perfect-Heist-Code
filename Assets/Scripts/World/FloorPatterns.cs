using UnityEngine;

/// <summary>The look of a level's floor tiles.</summary>
public enum FloorPattern
{
    /// <summary>A plain square (the tutorial garage).</summary>
    Plain,
    /// <summary>Polished marble: soft checker and thin veins (jewelry store).</summary>
    Marble,
    /// <summary>Wooden planks with grain (museum).</summary>
    Parquet,
    /// <summary>Speckled stone (bank).</summary>
    Granite,
}

/// <summary>
/// Draws floor tile pictures in code, so no image files are needed. The pictures are light
/// greys: the room colour (SetFloorColor) or the wall-cell colour tints them.
/// Each pattern comes in a few variants, so the floor doesn't look stamped.
/// </summary>
public static class FloorPatterns
{
    const float Base = 0.92f;

    // Marble.
    const float CheckerShade = 0.06f;           // the darker squares of the soft checker
    const float VeinFrequencyX = 0.11f, VeinFrequencyY = 0.07f, VeinWobble = 2.4f, VeinWidth = 0.07f, VeinShade = 0.1f;

    // Parquet.
    const int Planks = 4;                       // planks per tile
    const float PlankMin = 0.8f, PlankMax = 0.93f, GrainShade = 0.035f, GrainFrequency = 0.45f, JointShade = 0.6f;

    // Granite.
    const float SpeckleRange = 0.07f, DarkSpeckChance = 0.035f, LightSpeckChance = 0.03f;
    const float DarkSpeck = 0.6f, LightSpeck = 1f, GraniteBase = 0.86f;
    const int VariantSeed = 7919, PatternSeed = 104729;   // primes, so every (pattern, variant) gets its own seed
    const float MaxPhase = 10f;                           // random start of the vein and grain waves
    const float PlankGrainShift = 3f;                     // each plank's grain is shifted, so planks don't line up

    /// <summary>
    /// One tile picture, <paramref name="size"/> pixels square. <paramref name="grout"/> is the
    /// width of the frame in pixels (0 = no frame, as on wall cells).
    /// </summary>
    public static Texture2D Make(FloorPattern pattern, int size, int grout, Color groutShade, int variant)
    {
        var random = new System.Random(variant * VariantSeed + (int)pattern * PatternSeed);
        var pixels = new Color[size * size];
        float[] plank = new float[Planks];
        int[] joint = new int[Planks];
        for (int i = 0; i < Planks; i++)
        {
            plank[i] = Mathf.Lerp(PlankMin, PlankMax, (float)random.NextDouble());
            joint[i] = random.Next(size);
        }
        float phase = (float)random.NextDouble() * MaxPhase;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float v;
                switch (pattern)
                {
                    case FloorPattern.Marble:
                        bool dark = (x < size * Numbers.Half) != (y < size * Numbers.Half);   // a 2x2 checker
                        v = Base - (dark ? CheckerShade : 0f);
                        float vein = Mathf.Abs(Mathf.Sin(x * VeinFrequencyX + Mathf.Sin(y * VeinFrequencyY + phase) * VeinWobble));
                        if (vein < VeinWidth) v -= VeinShade * (1f - vein / VeinWidth);
                        break;

                    case FloorPattern.Parquet:
                        int plankHeight = size / Planks;
                        int p = Mathf.Min(Planks - 1, y / plankHeight);
                        v = plank[p] + GrainShade * Mathf.Sin(x * GrainFrequency + p * PlankGrainShift + phase);
                        if (y % plankHeight == 0 || x == joint[p]) v = JointShade;
                        break;

                    case FloorPattern.Granite:
                        double r = random.NextDouble();
                        v = GraniteBase + Numbers.Signed((float)random.NextDouble()) * SpeckleRange;
                        if (r < DarkSpeckChance) v = DarkSpeck;
                        else if (r > 1.0 - LightSpeckChance) v = LightSpeck;
                        break;

                    default:
                        v = 1f;
                        break;
                }

                Color c = new Color(v, v, v, 1f);
                bool edge = grout > 0 && (x < grout || y < grout || x >= size - grout || y >= size - grout);
                pixels[y * size + x] = edge ? c * groutShade : c;
            }
        }

        var texture = new Texture2D(size, size) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }

    /// <summary>Average brightness of a pattern (before tinting), to keep walls readable on it.</summary>
    public static float Brightness(FloorPattern pattern)
    {
        switch (pattern)
        {
            case FloorPattern.Marble: return Base - CheckerShade * Numbers.Half;
            case FloorPattern.Parquet: return (PlankMin + PlankMax) * Numbers.Half;
            case FloorPattern.Granite: return GraniteBase;
            default: return 1f;
        }
    }
}
