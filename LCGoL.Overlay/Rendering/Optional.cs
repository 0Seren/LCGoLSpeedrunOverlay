using LCGoL.Core.Game;

namespace LCGoL.Overlay.Rendering;

/// <summary>A widget the runner can hide.</summary>
internal sealed class Optional(IWidget widget, Func<bool> shown) : IWidget
{
    public void Draw(in Canvas canvas, GameState state, in GameSnapshot game)
    {
        if (shown())
            widget.Draw(canvas, state, game);
    }
}
