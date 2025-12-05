using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace KzaChorros;

// Billboard manager: keeps left/right adverts moving with perspective
public class GestorCarteles
{
    private Texture2D _publicidadIzqTex;
    private Texture2D _publicidadDerTex;
    private List<CartelPublicidad> _carteles = new();
    private Random _rng;

    private const int _cartelesPorLado = 3;

    public GestorCarteles(Texture2D publicidadIzqTex, Texture2D publicidadDerTex, Random rng)
    {
        _publicidadIzqTex = publicidadIzqTex;
        _publicidadDerTex = publicidadDerTex;
        _rng = rng;
    }

    // Clase interna CartelPublicidad (moverla para que sea accesible)
    private struct CartelPublicidad
    {
        public Texture2D Texture { get; private set; }
        public bool LeftSide { get; private set; }
        public float T;
        public float Speed;

        public CartelPublicidad(Texture2D texture, bool leftSide, float initialT = 0f, float baseSpeed = 1.0f)
        {
            Texture = texture;
            LeftSide = leftSide;
            T = initialT;
            Speed = baseSpeed;
        }
    }

    public void InicializarCarteles()
    {
        // Create initial adverts spaced offscreen
        _carteles.Clear();
        float separacionT = 0.6f;

        for (int i = 0; i < _cartelesPorLado; i++)
        {
            float tInicial = -1.0f - i * separacionT;
            float baseSpeed = 0.7f + (float)_rng.NextDouble() * 0.4f;

            _carteles.Add(new CartelPublicidad(
                texture: _publicidadIzqTex,
                leftSide: true,
                initialT: tInicial,
                baseSpeed: baseSpeed
            ));

            _carteles.Add(new CartelPublicidad(
                texture: _publicidadDerTex,
                leftSide: false,
                initialT: tInicial,
                baseSpeed: baseSpeed
            ));
        }
    }

    public void Update(GameTime gameTime, float velocidadActual)
    {
        // Move adverts, wrap when offscreen and randomize speed
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        float separacionT = 0.6f;

        // 1. Mover carteles
        for (int i = 0; i < _carteles.Count; i++)
        {
            CartelPublicidad c = _carteles[i];
            c.T += c.Speed * velocidadActual * dt;
            _carteles[i] = c;
        }

        // 2. Encuentra el T más bajo (el más lejos)
        float tMin = float.MaxValue;
        foreach (var c in _carteles)
        {
            if (c.T < tMin)
                tMin = c.T;
        }

        // 3. Reposicionar los carteles que se van de la pantalla
        for (int i = _carteles.Count - 1; i >= 0; i--)
        {
            CartelPublicidad c = _carteles[i];
            if (c.T >= 1.2f)
            {
                // Mover el cartel al final de la fila de carteles (el T más pequeño)
                c.T = tMin - separacionT;
                c.Speed = 0.7f + (float)_rng.NextDouble() * 0.4f;
                _carteles[i] = c;
            }
        }
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        // Draw adverts with perspective transform and rotation
        if (_carteles.Count == 0)
            return;

        Vector2 startRight = new Vector2(420f, 241f);
        Vector2 startLeft = new Vector2(380f, 241f);

        Vector2 exitLeft = new Vector2(-250f, 430f);
        Vector2 exitRight = new Vector2(1050f, 430f);

        const float minScale = 0.2f;
        const float maxScale = 1.2f;

        foreach (var c in _carteles)
        {
            if (c.T < 0f)
                continue;

            float t = MathHelper.Clamp(c.T, 0f, 1.0f);
            
            // Efecto de perspectiva
            float eased = (float)Math.Pow(t, 1.5f); 

            Vector2 start = c.LeftSide ? startLeft : startRight;
            Vector2 exit = c.LeftSide ? exitLeft : exitRight;

            Vector2 pos = Vector2.Lerp(start, exit, eased);
            float scale = MathHelper.Lerp(minScale, maxScale, eased);

            Vector2 origin = new Vector2(c.Texture.Width / 2f, c.Texture.Height / 2f);

            float rotSign = c.LeftSide ? -1f : 1f;
            float rotation = rotSign * MathHelper.ToRadians(8f) * (1f - eased);

            spriteBatch.Draw(c.Texture, pos, null, Color.White, rotation, origin, scale, SpriteEffects.None, 0f);
        }
    }
}