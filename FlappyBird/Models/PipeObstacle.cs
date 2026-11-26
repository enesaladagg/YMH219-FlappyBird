namespace FlappyBird.Models;

/// <summary>
/// Üst + alt boru çifti. Oyun boyunca yeni nesne üretilmez; ekrandan çıkan boru
/// <see cref="Reset"/> ile sağ tarafa taşınarak tekrar kullanılır (Object Pooling).
/// </summary>
public sealed class PipeObstacle : GameEntity
{
    public const float PipeWidth = 74f;
    private const float CapOverhang = 5f;

    // Üst borunun çarpışma alanı ekranın üstüne de uzanır; kuş borunun üzerinden aşamaz.
    private const float SkyExtension = 1000f;

    public float X { get; private set; }
    public float GapCenterY { get; private set; }
    public float GapHeight { get; private set; }

    /// <summary>Sola doğru kayma hızı (piksel/sn); motor tarafından atanır.</summary>
    public float Speed { get; set; }

    /// <summary>Bu borudan puan alındı mı? Aynı boru iki kez puan vermez.</summary>
    public bool IsScored { get; set; }

    /// <summary>Paylaşılan görünüm; sahibi motordur, boru onu serbest bırakmaz.</summary>
    public PipeSkin? Skin { get; set; }

    public float GapTop => GapCenterY - GapHeight / 2;
    public float GapBottom => GapCenterY + GapHeight / 2;
    public float Right => X + PipeWidth;
    public float CenterX => X + PipeWidth / 2;
    public bool IsOffScreen => Right + CapOverhang < 0;

    public RectangleF TopRect => RectangleF.FromLTRB(X, -SkyExtension, Right, GapTop);
    public RectangleF BottomRect => RectangleF.FromLTRB(X, GapBottom, Right, World.FloorY);

    /// <summary>Borunun tüm durumunu sıfırlayıp yeniden konumlandırır.</summary>
    public void Reset(float x, float gapCenterY, float gapHeight)
    {
        X = x;
        GapCenterY = gapCenterY;
        GapHeight = gapHeight;
        IsScored = false;
        UpdateBounds();
    }

    public override void Update(float deltaTime)
    {
        X -= Speed * deltaTime;
        UpdateBounds();
    }

    public bool CollidesWith(PlayerBird bird) => bird.Intersects(TopRect) || bird.Intersects(BottomRect);

    public override void Render(Graphics g)
    {
        if (Skin is null || X > World.Width + CapOverhang || IsOffScreen) return;

        var saved = g.Save();
        g.TranslateTransform(X, 0);
        Skin.Draw(g, GapTop, GapBottom);
        g.Restore(saved);
    }

    private void UpdateBounds() => Bounds = new RectangleF(X, 0, PipeWidth, World.FloorY);
}
