using LCGoL.Core.Game;

namespace LCGoL.Overlay.Rendering;

/// <summary>One self-contained piece of the overlay.</summary>
internal interface IWidget
{
    void Draw(in Canvas canvas, GameState state, in GameSnapshot game);
}
