using FlappyBird.Models;

namespace FlappyBird.UI;

public enum UiAction
{
    StartGame,
    Restart,
    Menu,
    Resume,
    Easy,
    Normal,
    Hard,
    Shop,
    Mute,
    CloseShop,
    TabBirds,
    TabMaps,
    TabPipes,
    Item
}

/// <summary>Tuval üzerine çizilen buton (sanal dünya koordinatlarında).</summary>
public sealed record UiButton(UiAction Action, string Text, RectangleF Bounds, Cosmetic? Item = null);
