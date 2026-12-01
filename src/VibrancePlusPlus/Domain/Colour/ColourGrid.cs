using System;

namespace VibrancePlusPlus.Domain.Colour;

public readonly struct ColourGrid : IEquatable<ColourGrid>
{
    private const int Side = 5;
    private const int Count = Side * Side;

    private static readonly float[] Luma = { 0.2126f, 0.7152f, 0.0722f };

    private readonly float[]? _matrix;

    private ColourGrid(float[] matrix) => _matrix = matrix;

    public float[] Cells => _matrix ?? Empty._matrix!;

    public static ColourGrid Empty { get; } = FromDiagonal(1f, 1f, 1f);

    private static ColourGrid FromDiagonal(float red, float green, float blue)
    {
        var matrix = new float[Count];

        for (int index = 0; index < Side; index++)
            matrix[index * Side + index] = 1f;

        matrix[0] = red;
        matrix[6] = green;
        matrix[12] = blue;

        return new ColourGrid(matrix);
    }

    public static ColourGrid Vivid(float strength)
    {
        var matrix = new float[Count];
        float neutral = 1f - strength;

        for (int channel = 0; channel < 3; channel++)
        {
            float weight = neutral * Luma[channel];

            for (int source = 0; source < 3; source++)
                matrix[channel * Side + source] = weight;

            matrix[channel * Side + channel] += strength;
        }

        matrix[18] = 1f;
        matrix[24] = 1f;

        return new ColourGrid(matrix);
    }

    public static ColourGrid Punch(float strength)
    {
        var matrix = new float[Count];
        matrix[0] = strength;
        matrix[6] = strength;
        matrix[12] = strength;
        matrix[18] = 1f;
        matrix[24] = 1f;

        float shift = (1f - strength) * 0.5f;
        matrix[20] = shift;
        matrix[21] = shift;
        matrix[22] = shift;

        return new ColourGrid(matrix);
    }

    public static ColourGrid Lift(float amount)
    {
        float[] matrix = (float[])Empty.Cells.Clone();
        matrix[20] = amount;
        matrix[21] = amount;
        matrix[22] = amount;

        return new ColourGrid(matrix);
    }

    public static ColourGrid Balance(float warmth, float shade)
    {
        float red = 1f + warmth * 0.22f + shade * 0.08f;
        float green = 1f - shade * 0.16f;
        float blue = 1f - warmth * 0.22f + shade * 0.08f;

        return FromDiagonal(red, green, blue);
    }

    public static ColourGrid operator *(ColourGrid first, ColourGrid second)
    {
        float[] left = first.Cells;
        float[] right = second.Cells;
        var product = new float[Count];

        for (int inner = 0; inner < Side; inner++)
        {
            for (int row = 0; row < Side; row++)
            {
                float weight = left[row * Side + inner];

                if (weight == 0f) continue;

                int rightRow = inner * Side;
                int targetRow = row * Side;

                for (int column = 0; column < Side; column++)
                    product[targetRow + column] += weight * right[rightRow + column];
            }
        }

        return new ColourGrid(product);
    }

    public static ColourGrid Blend(ColourGrid from, ColourGrid to, float weight)
    {
        float[] start = from.Cells;
        float[] end = to.Cells;
        var mixed = new float[Count];
        float remaining = 1f - weight;

        for (int index = 0; index < Count; index++)
            mixed[index] = start[index] * remaining + end[index] * weight;

        return new ColourGrid(mixed);
    }

    public bool Equals(ColourGrid other)
    {
        float[] left = Cells;
        float[] right = other.Cells;

        for (int index = 0; index < Count; index++)
        {
            if (MathF.Abs(left[index] - right[index]) > 0.0005f)
                return false;
        }

        return true;
    }

    public override bool Equals(object? obj) => obj is ColourGrid other && Equals(other);

    public override int GetHashCode()
    {
        var hash = new HashCode();

        foreach (float value in Cells)
            hash.Add(MathF.Round(value, 3));

        return hash.ToHashCode();
    }
}
