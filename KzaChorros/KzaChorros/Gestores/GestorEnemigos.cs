using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace KzaChorros;

// Enemy manager: spawns and advances enemy cars; avoids item overlap
public class GestorEnemigos
{
    private Random _rng;
    public Texture2D FalconTexture { get; private set; }
    private Vector2[] _laneApex;
    private Vector2[] _laneEnd;
    private GestorItems _gestorItems; // **DEPENDENCIA AÑADIDA**

    private List<EnemyCar> _enemigos = new();
    public IReadOnlyList<EnemyCar> Enemigos => _enemigos;

    private float _tiempoSpawn = 0f;
    private float _siguienteSpawn = 1.0f; 
    
    private const float _enemyBaseSpeed = 0.2f;
    private const float _enemyPlayerSpeedFactor = 0.8f;
    private const float _distanciaMinT = 0.35f;
    
    public GestorEnemigos(Random rng, Texture2D falconTexture, Vector2[] laneApex, Vector2[] laneEnd, GestorItems gestorItems)
    {
        _rng = rng;
        FalconTexture = falconTexture;
        _laneApex = laneApex;
        _laneEnd = laneEnd;
        _gestorItems = gestorItems;
    }

    public struct EnemyCar
    {
        public int LaneIndex;
        public float T;
        public float Speed; 
    }

    public void Reiniciar()
    {
        _enemigos.Clear();
        _tiempoSpawn = 0f;
        _siguienteSpawn = 1.0f; // Game1 lo inicializa con la función de spawn
    }

    public void Update(GameTime gameTime, float velocidadActual, float velocidadMax, Func<float, float> randomIntervalFunc)
    {
        // Advance enemies, remove offscreen, and spawn based on dynamic timer
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

        // 1. Avance de todos los enemigos
        for (int i = 0; i < _enemigos.Count; i++)
        {
            EnemyCar e = _enemigos[i];
            float totalSpeed = _enemyBaseSpeed + (e.Speed * velocidadActual * _enemyPlayerSpeedFactor);
            e.T += totalSpeed * dt;
            _enemigos[i] = e;
        }

        // 2. Eliminar enemigos que ya salieron de la pantalla
        _enemigos.RemoveAll(e => e.T >= 1.3f);

        // 3. Lógica de Spawn Individual con Tasa Dinámica
        _tiempoSpawn += dt;

        if (_tiempoSpawn >= _siguienteSpawn)
        {
            float playerSpeedNorm = MathHelper.Clamp(velocidadActual / velocidadMax, 0f, 1f);

            _tiempoSpawn = 0f;
            _siguienteSpawn = randomIntervalFunc(playerSpeedNorm);

            TrySpawnEnemy(); 
        }
    }
    
    private void TrySpawnEnemy()
    {
        // Try spawn in a lane that has no close enemies or items
        const int CantidadCarriles = 5;
        int intentosMax = 10;
        const float _cocaCollectibleMinT = 0.35f; // Constante copiada del original
        
        while (intentosMax-- > 0)
        {
            int lane = _rng.Next(0, CantidadCarriles);
            bool ocupado = false;

            // Verificar la condición de distancia mínima entre autos (al inicio de la pantalla)
            foreach (var e in _enemigos)
            {
                if (e.LaneIndex == lane && e.T < _distanciaMinT)
                {
                    ocupado = true;
                    break;
                }
            }
            
            // Adicionalmente, verificar si hay una Coca-Cola cerca
            if (!ocupado)
            {
                foreach (var c in _gestorItems.Cocas) // <--- USO LA LISTA DEL GESTOR DE ITEMS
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
                float speedFactor = 0.5f + (float)_rng.NextDouble() * 0.5f; 

                EnemyCar nuevo = new EnemyCar
                {
                    LaneIndex = lane,
                    T = 0f,
                    Speed = speedFactor
                };

                _enemigos.Add(nuevo);
                break;
            }
        }
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        // Draw enemies with perspective scaling
        if (_enemigos.Count == 0 || FalconTexture == null)
            return;

        const float minScale = 0.3f;
        const float maxScale = 2.0f;

        foreach (var e in _enemigos)
        {
            Vector2 apex = _laneApex[e.LaneIndex];
            Vector2 end = _laneEnd[e.LaneIndex];

            float t = MathHelper.Clamp(e.T, 0f, 1f);
            
            float eased = (float)Math.Pow(t, 1.5f); 

            Vector2 pos = Vector2.Lerp(apex, end, eased);
            float scale = MathHelper.Lerp(minScale, maxScale, eased);

            Vector2 origin = new Vector2(FalconTexture.Width / 2f, FalconTexture.Height / 2f);

            spriteBatch.Draw(
                FalconTexture,
                pos,
                null,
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