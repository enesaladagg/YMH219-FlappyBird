namespace FlappyBird.Models;

/// <summary>
/// Sanal oyun dünyasının sabit ölçüleri. Pencere hangi boyutta olursa olsun fizik bu
/// koordinatlarda hesaplanır; ekrana çizerken yalnızca ölçeklenir.
/// </summary>
public static class World
{
    public const float Width = 480f;
    public const float Height = 720f;
    public const float GroundHeight = 100f;
    public const float FloorY = Height - GroundHeight;
}
