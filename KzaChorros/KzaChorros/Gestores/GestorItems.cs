using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace KzaChorros;

// Item manager: handles Coca-Cola pickups and their animation/movement
public class GestorItems
{
    private Random _rng;
    private Texture2D _cocaTexture;
    private Vector2[] _laneApex;
    private Vector2[] _laneEnd;
    
    private List<CocaCola> _cocas = new();
    public IReadOnlyList<CocaCola> Cocas => _cocas;

    private float _cocaSpawnTimer = 0f;
    private const float _cocaSpawnInterval = 5.0f; // Spawn cada 5 segundos
    
    private const float _cocaCollectibleMinT = 0.35f; // Distancia mínima para spawn (para otros gestores)
    
    private const float _cocaFrameTime = 0.1f;
    private const int _cocaFrameWidth = 41;
    private const int _cocaFrameHeight = 19;
    private const int _cocaFrameCount = 5;
    
    private const float _enemyBaseSpeed = 0.2f;
    private const float _enemyPlayerSpeedFactor = 0.8f;
    
    // Necesita la lista de enemigos para chequear espacio
    private GestorEnemigos _gestorEnemigos; // **DEPENDENCIA AÑADIDA**

    public GestorItems(Random rng, Texture2D cocaTexture, Vector2[] laneApex, Vector2[] laneEnd)
    {
        _rng = rng;
        _cocaTexture = cocaTexture;
        _laneApex = laneApex;
        _laneEnd = laneEnd;
    }
    
    // Se debe llamar después del constructor de GestorItems en Game1
    public void SetGestorEnemigos(GestorEnemigos gestorEnemigos)
    {
        _gestorEnemigos = gestorEnemigos;
    }

    public struct CocaCola
    {
        public int LaneIndex;
        public float T;
        public float Speed;
        public int Frame;
        public float FrameTimer;
    }

    public void Reiniciar()
    {
        _cocas.Clear();
        _cocaSpawnTimer = 0f;
    }
    
    public void Update(GameTime gameTime, float velocidadActual, float velocidadMax)
    {
        // Move items, animate frames, remove offscreen and spawn periodically
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        float playerSpeed = velocidadActual;
        
        // 1. Mover y Animar
        for (int i = 0; i < _cocas.Count; i++)
        {
            CocaCola c = _cocas[i];
            
            // Movimiento
            float totalSpeed = _enemyBaseSpeed + (c.Speed * playerSpeed * _enemyPlayerSpeedFactor);
            c.T += totalSpeed * dt;
            
            // Animación
            c.FrameTimer += dt;
            if (c.FrameTimer >= _cocaFrameTime)
            {
                c.FrameTimer -= _cocaFrameTime;
                c.Frame = (c.Frame + 1) % _cocaFrameCount;
            }
            
            _cocas[i] = c;
        }

        // 2. Eliminación (se fue de la pantalla)
        _cocas.RemoveAll(c => c.T >= 1.3f);
        
        // 3. Spawn
        _cocaSpawnTimer += dt;
        if (_cocaSpawnTimer >= _cocaSpawnInterval)
        {
            _cocaSpawnTimer = 0f;
            TrySpawnCoca();
        }
    }
    
    public void CheckCollisionAndCollect(Auto auto, EstadoJugador estadoJugador)
    {
        // Detect collision with auto and grant effects
        for (int i = _cocas.Count - 1; i >= 0; i--)
        {
            if (CheckCollisionAutoCoca(_cocas[i], auto))
            {
                // ¡COLECIONADO!
                estadoJugador.Score += 1000;
                estadoJugador.RecuperarVida(); // Llama a la lógica de pop si es necesario
                
                _cocas.RemoveAt(i);
            }
        }
    }
    
    private bool CheckCollisionAutoCoca(CocaCola c, Auto auto)
    {
        Rectangle rectAuto = GetAutoHitbox(auto);
        Rectangle rectCoca = GetCocaHitbox(c);
        return rectAuto.Intersects(rectCoca);
    }
    
    private Rectangle GetAutoHitbox(Auto auto)
    {
        Vector2 pos = auto.GetPosition();
        int ancho = (int)(auto.GetWidth());
        int alto = (int)(auto.GetHeight());

        return new Rectangle(
            (int)pos.X,
            (int)pos.Y,
            ancho,
            alto
        );
    }
    
    private Rectangle GetCocaHitbox(CocaCola c)
    {
        Vector2 apex = _laneApex[c.LaneIndex];
        Vector2 end = _laneEnd[c.LaneIndex];

        float t = MathHelper.Clamp(c.T, 0f, 1f);
        
        float eased = (float)Math.Pow(t, 1.5f); 

        Vector2 pos = Vector2.Lerp(apex, end, eased);

        const float minScale = 0.4f; 
        const float maxScale = 1.2f; 
        float scale = MathHelper.Lerp(minScale, maxScale, eased);

        Vector2 origin = new Vector2(_cocaFrameWidth / 2f, _cocaFrameHeight / 2f);

        int width = (int)(_cocaFrameWidth * scale);
        int height = (int)(_cocaFrameHeight * scale);

        return new Rectangle(
            (int)(pos.X - width / 2),
            (int)(pos.Y - height / 2),
            width,
            height
        );
    }

    private void TrySpawnCoca()
    {
        // Attempt to spawn an item in a free lane, avoiding nearby enemies/items
        const int CantidadCarriles = 5;
        int intentosMax = 10;
        const float _distanciaMinT = 0.35f; // Constante copiada del original
        
        while (intentosMax-- > 0)
        {
            int lane = _rng.Next(0, CantidadCarriles);
            bool ocupado = false;

            // Verificar que no haya un enemigo o otra Coca-Cola cerca en el mismo carril
            foreach (var e in _gestorEnemigos.Enemigos) // <--- USO LA LISTA DEL GESTOR DE ENEMIGOS
            {
                if (e.LaneIndex == lane && e.T < _distanciaMinT)
                {
                    ocupado = true;
                    break;
                }
            }
            
            if (!ocupado)
            {
                foreach (var c in _cocas)
                {
                    if (c.LaneIndex == lane && c.T < _cocaCollectibleMinT)
                    {
                        ocupado = true;
                        break;
                    }
                }
            }

            if (!ocupado)
            {
                // Spawn la Coca-Cola
                float speedFactor = 0.8f + (float)_rng.NextDouble() * 0.2f; 

                CocaCola nueva = new CocaCola
                {
                    LaneIndex = lane,
                    T = 0f,
                    Speed = speedFactor,
                    Frame = 0,
                    FrameTimer = 0f
                };

                _cocas.Add(nueva);
                break;
            }
        }
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        // Draw all Coca-Cola sprites with perspective scaling
        if (_cocas.Count == 0 || _cocaTexture == null)
            return;

        const float minScale = 0.4f; 
        const float maxScale = 1.2f; 

        foreach (var c in _cocas)
        {
            Vector2 apex = _laneApex[c.LaneIndex];
            Vector2 end = _laneEnd[c.LaneIndex];

            float t = MathHelper.Clamp(c.T, 0f, 1f);
            
            float eased = (float)Math.Pow(t, 1.5f); 

            Vector2 pos = Vector2.Lerp(apex, end, eased);
            float scale = MathHelper.Lerp(minScale, maxScale, eased);

            Vector2 origin = new Vector2(_cocaFrameWidth / 2f, _cocaFrameHeight / 2f);

            Rectangle sourceRect = new Rectangle(c.Frame * _cocaFrameWidth, 0, _cocaFrameWidth, _cocaFrameHeight);

            spriteBatch.Draw(
                _cocaTexture,
                pos,
                sourceRect,
                Color.White,
                0f,
                origin,
                scale,
                SpriteEffects.None,
                0f
            );
        }
    }
}