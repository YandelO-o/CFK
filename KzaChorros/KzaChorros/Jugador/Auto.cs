using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace KzaChorros;

public class Auto
{
    private Texture2D _textura;
    private Vector2 _posicion;
    private float _tiempoPorFrame = 0.05f; 
    private float _temporizador = 0f;

    private int _anchoFrame = 44;
    private int _altoFrame = 25;
    private int _frameActual = 3; 
    private int _totalFrames;

    private bool _animandoIzquierda = false;
    private bool _animandoDerecha = false;
    private bool regresando = false;

    private int dirreccion = 0;

    // Sprite and animation data for the player car
    // Movement speed (pixels per second)
    private float _velocidad = 400f; // píxeles por segundo
    
    public Auto(Texture2D textura, Vector2 posicion/*, LimitesCarretera limitesCarretera = null*/)
    {
        // Constructor: set texture and initial position
        _textura = textura;
        _posicion = posicion;
        _totalFrames = textura.Width / _anchoFrame;
        // _limitesCarretera = limitesCarretera;
    }

    public void Update(GameTime gameTime)
    {
        // Handle lateral input, update position and frame animation
        var teclado = Keyboard.GetState();
        float delta = (float)gameTime.ElapsedGameTime.TotalSeconds;

        // Animación + movimiento hacia la izquierda (tecla A)
        if (teclado.IsKeyDown(Keys.A))
        {
            _animandoIzquierda = true;
            _animandoDerecha = false;
            regresando = false;
            dirreccion = -1;

            _posicion.X -= _velocidad * delta;
        }
        // Animación + movimiento hacia la derecha (tecla D)
        else if (teclado.IsKeyDown(Keys.D))
        {
            _animandoDerecha = true;
            _animandoIzquierda = false;
            regresando = false;
            dirreccion = 1;

            _posicion.X += _velocidad * delta;
        }
        else
        {
            _animandoIzquierda = false;
            _animandoDerecha = false;
            regresando = true;
        }

        // Keep the car inside screen bounds (blocks applied externally)
        if (_posicion.X < 0)
            _posicion.X = 0;

        if (_posicion.X > 800 - _anchoFrame * 2)
            _posicion.X = 800 - _anchoFrame * 2;

        // Advance animation frames based on current movement state
        _temporizador += delta;
        if (_temporizador >= _tiempoPorFrame)
        {
            _temporizador = 0f;

            if (_animandoIzquierda)
            {
                _frameActual--;
                if (_frameActual < 0)
                    _frameActual = 0;
            }
            else if (_animandoDerecha)
            {
                _frameActual++;
                if (_frameActual >= _totalFrames)
                    _frameActual = _totalFrames - 1;
            }
            else if (regresando)
            {
                if (dirreccion == -1)
                {
                    _frameActual++;
                    if (_frameActual >= 3)
                    {
                        _frameActual = 3;
                        dirreccion = 0;
                        regresando = false;
                    }
                }
                else if (dirreccion == 1)
                {
                    _frameActual--;
                    if (_frameActual <= 3)
                    {
                        _frameActual = 3;
                        dirreccion = 0;
                        regresando = false;
                    }
                }
            }
        }
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        // Draw current animation frame scaled
        Rectangle origen = new Rectangle(_frameActual * _anchoFrame, 0, _anchoFrame, _altoFrame);

        spriteBatch.Draw(
            _textura,
            _posicion,
            origen,
            Color.White,
            0f,
            Vector2.Zero,
            2f,
            SpriteEffects.None,
            0f
        );
    }

    // -------- MÉTODOS PÚBLICOS --------

    public Vector2 GetPosition()
    {
        return _posicion;
    }

    public float GetWidth()
    {
        return _anchoFrame * 2f;
    }

    public float GetHeight()
    {
        return _altoFrame * 2f;
    }
    
    // NUEVO: Restringe el auto si intersecta con rectángulos bloqueadores.
    public void ConstrainByBlocks(Rectangle leftBlock, Rectangle rightBlock)
    {
        Rectangle autoRect = new Rectangle(
            (int)_posicion.X,
            (int)_posicion.Y,
            (int)GetWidth(),
            (int)GetHeight()
        );

        // Si intersecta con el bloque izquierdo, desplazar a la derecha del bloque
        if (autoRect.Intersects(leftBlock))
        {
            _posicion.X = leftBlock.Right;
        }

        // Si intersecta con el bloque derecho, desplazar a la izquierda del bloque
        if (autoRect.Intersects(rightBlock))
        {
            _posicion.X = rightBlock.Left - GetWidth();
        }
    }
}
