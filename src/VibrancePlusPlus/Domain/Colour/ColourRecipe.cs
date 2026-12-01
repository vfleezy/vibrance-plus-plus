using System;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using VibrancePlusPlus.Foundations;

namespace VibrancePlusPlus.Domain.Colour;

public sealed class ColourRecipe : ObservableNode
{
    public const int Middle = 50;
    public const int PlainTop = 100;
    public const int BoostTop = 200;

    private readonly int[] _slots = { Middle, Middle, Middle, Middle, Middle };
    private bool _boost;

    public int Vividness
    {
        get => _slots[0];
        set => Store(0, value, BoostTop);
    }

    public bool Boost
    {
        get => _boost;
        set
        {
            if (!Assign(ref _boost, value)) return;

            Notify(nameof(Ceiling));

            if (!value && _slots[0] > PlainTop)
            {
                _slots[0] = PlainTop;
                Notify(nameof(Vividness));
            }

            Notify(nameof(AtRest));
        }
    }

    [JsonIgnore]
    public int Ceiling => _boost ? BoostTop : PlainTop;

    public int Contrast
    {
        get => _slots[1];
        set => Store(1, value, PlainTop);
    }

    public int Lift
    {
        get => _slots[2];
        set => Store(2, value, PlainTop);
    }

    public int Warmth
    {
        get => _slots[3];
        set => Store(3, value, PlainTop);
    }

    public int Shade
    {
        get => _slots[4];
        set => Store(4, value, PlainTop);
    }

    [JsonIgnore]
    public bool AtRest =>
        _slots[0] == Middle &&
        _slots[1] == Middle &&
        _slots[2] == Middle &&
        _slots[3] == Middle &&
        _slots[4] == Middle;

    public ColourGrid ToColourGrid()
    {
        if (AtRest) return ColourGrid.Empty;

        float warmth = (_slots[3] - Middle) / 50f;
        float shade = (_slots[4] - Middle) / 50f;
        float vividness = _slots[0] / 50f;
        float contrast = _slots[1] / 50f;
        float lift = (_slots[2] - Middle) / 100f;

        ColourGrid grid = ColourGrid.Balance(warmth, shade);
        grid *= ColourGrid.Vivid(vividness);
        grid *= ColourGrid.Punch(contrast);
        grid *= ColourGrid.Lift(lift);

        return grid;
    }

    public void Repair()
    {
        _slots[0] = Math.Clamp(_slots[0], 0, _boost ? BoostTop : PlainTop);
        _slots[1] = Math.Clamp(_slots[1], 0, PlainTop);
        _slots[2] = Math.Clamp(_slots[2], 0, PlainTop);
        _slots[3] = Math.Clamp(_slots[3], 0, PlainTop);
        _slots[4] = Math.Clamp(_slots[4], 0, PlainTop);
    }

    public void Clear()
    {
        Vividness = Middle;
        Boost = false;
        Contrast = Middle;
        Lift = Middle;
        Warmth = Middle;
        Shade = Middle;
    }

    private void Store(int slot, int value, int ceiling, [CallerMemberName] string? member = null)
    {
        int next = Math.Clamp(value, 0, ceiling);

        if (_slots[slot] == next) return;

        _slots[slot] = next;
        Notify(member);
        Notify(nameof(AtRest));
    }
}
