using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace KzaChorros;

public class Explosion
{
    private Texture2D _texture;
    private Vector2 _posicion;
    private float _timerTotal;
    private const float _duracionTotal = 1.0f; // CAMBIO: Aumentado de 0.5f a 1.0f (10 frames * 0.1s)
    private const float _tiempoFrameMs = 0.1f;
    
    private const int _frameWidth = 28;
    private const int _frameHeight = 28;
    private const int _frameCount = 5;
    private const float _escala = 3.5f; // NUEVO: Aumentar escala de 2f a 3.5f

    public float Timer => _timerTotal;
    public float Duration => _duracionTotal;
    public bool Activa => _timerTotal > 0f;

    // Explosion sprite sheet frame/time config
    public Explosion(Texture2D texture, Vector2 posicion)
    {
        // Initialize explosion lifetime and position
        _texture = texture;
        _posicion = posicion;
        _timerTotal = _duracionTotal;
    }

    public void Update(float dt)
    {
        // Decrease timer until inactive
        if (_timerTotal > 0f)
        {
            _timerTotal -= dt;
            if (_timerTotal < 0f)
                _timerTotal = 0f;
        }
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        // Compute current frame and draw centered at position with scale
        if (!Activa || _texture == null)
            return;

        // Calcular el frame actual
        int frame = (int)((_duracionTotal - _timerTotal) / _tiempoFrameMs);
        frame = MathHelper.Clamp(frame, 0, _frameCount - 1);

        Rectangle sourceRect = new Rectangle(frame * _frameWidth, 0, _frameWidth, _frameHeight);
        
        // Dibujar centrado en la posición
        Vector2 origin = new Vector2(_frameWidth / 2f, _frameHeight / 2f);
        
        spriteBatch.Draw(
            _texture,
            _posicion,
            sourceRect,
            Color.White,
            0f,
            origin,
            _escala, // CAMBIO: Usar _escala (3.5f) en lugar de 2f
            SpriteEffects.None,
            0f
        );
    }
}
