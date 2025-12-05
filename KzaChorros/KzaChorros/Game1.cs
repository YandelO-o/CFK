using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Media;
using Microsoft.Xna.Framework.Audio;

namespace KzaChorros;

public class Game1 : Game
{
    private GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;
    private SpriteFont _font;
    private Texture2D _pixel;
    private Texture2D _tituloTexture;
    private KeyboardState tecladoAnterior;
    private MouseState ratónAnterior; // NUEVO: Rastrear estado anterior del ratón
    private SoundEffectInstance musicaMenu;
    private Texture2D _autoTextureCache; // Caché para ReiniciarJuego
    private Random _rng = new();

    // Managers and core objects (handles game systems)
    private Auto _auto;
    private EstadoJugador _estadoJugador;
    private GestorCarriles _gestorCarriles;
    private GestorCarteles _gestorCarteles;
    private GestorEnemigos _gestorEnemigos;
    private GestorItems _gestorItems;
    private GestorSonidos _gestorSonidos;
    // REMOVED: private LimitesCarretera _limitesCarretera; // NUEVO
    private Rectangle _leftBlock;  // BLOQUE INVISIBLE IZQUIERDO
    private Rectangle _rightBlock; // BLOQUE INVISIBLE DERECHO
    private const int _cornerBlockWidth = 100;  // ajuste si querés más/menos espacio
    private const int _cornerBlockHeight = 220; // ajuste si querés más/menos altura
    
    // Scenes state
    private GameScene escenaActual = GameScene.StartGame;
    private GameScene escenaAnterior = GameScene.Menu;
    
    // Audio settings (master volume and pause flag)
    private bool musicaPausada = false;
    private float volumen = 1f;   // master volume (afecta todo)

    // Title animation state
    private float _tituloScale = 1f;
    private float _tituloScaleTime = 0f;
    
    // Menu indices
    private int menuIndex = 0;
    private int ajustesIndex = 0;

    // HUD assets and heart sprite frames
    private Texture2D _corazonTexture; // Textura de corazones
    private const int _corazonFrameWidth = 19;
    private const int _corazonFrameHeight = 18;
    
    // Explosion visual + sound
    private Texture2D _explosionTexture;
    private SoundEffectInstance _explosionSound;
    private Explosion _explosion; // NUEVO: Instancia de Explosion

    // World speed state (affects obstacles/items)
    private float velocidadActual = 0f;
    private const float velocidadMax = 1.2f;
    private const float suavizadoAceleracion = 1.5f;

	// NUEVO: Tiempo de la partida (segundos)
	private float partidaTimer = 0f;
	private float partidaFinalTime = 0f;

    public enum GameScene
    {
        StartGame,
        Menu,
        Juego,
        Ajustes,
        GameOver 
    }

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;

        _graphics.PreferredBackBufferWidth = 800;
        _graphics.PreferredBackBufferHeight = 480;
        _graphics.ApplyChanges();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        
        // --- Carga de Música/Sonido ---
        Song musicaJuego = Content.Load<Song>("Music/MusicaFondo");
        MediaPlayer.Play(musicaJuego);
        MediaPlayer.IsRepeating = true;
        MediaPlayer.Volume = 0f;

        SoundEffect musicaMenuRaw = Content.Load<SoundEffect>("Music/MusicaFondo2");
        musicaMenu = musicaMenuRaw.CreateInstance();
        musicaMenu.IsLooped = true;
        musicaMenu.Volume = volumen;
        musicaMenu.Play();

        // CAMBIO: Inicializar GestorSonidos
        _gestorSonidos = new GestorSonidos(Content);
        
        // --- Carga de Texturas Generales ---
        Texture2D texturaAuto = Content.Load<Texture2D>("Autos/GreenCar");
        // Texture2D fondo = Content.Load<Texture2D>("Fondo/Mapa"); // Ya no es necesario cargar aquí si se carga en Draw
        _font = Content.Load<SpriteFont>("DefaultFont");
        _tituloTexture = Content.Load<Texture2D>("Logo/CarForceKilometers");
        _corazonTexture = Content.Load<Texture2D>("sprites/Corazon");
        
        // NUEVO: Cargar explosión
        _explosionTexture = Content.Load<Texture2D>("sprites/explosion");
        SoundEffect explosionSoundRaw = Content.Load<SoundEffect>("EfectosSonido/explosionsound");
        _explosionSound = explosionSoundRaw.CreateInstance();
        
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
        
        // --- Inicialización de Clases ---
        _estadoJugador = new EstadoJugador();
        
        // REMOVED: _limitesCarretera = new LimitesCarretera(300f);
        
        Vector2 posicionCentro = new Vector2(
            Window.ClientBounds.Width * 0.45f,
            Window.ClientBounds.Height * 0.8f
        );

        _auto = new Auto(texturaAuto, posicionCentro); // CAMBIO: ya no pasamos limitesCarretera

        // NUEVO: crear bloques invisibles en las esquinas inferiores
        int bw = _cornerBlockWidth;
        int bh = _cornerBlockHeight;
        _leftBlock  = new Rectangle(0, Window.ClientBounds.Height - bh, bw, bh);
        _rightBlock = new Rectangle(Window.ClientBounds.Width - bw, Window.ClientBounds.Height - bh, bw, bh);

        _gestorCarriles = new GestorCarriles();
        _gestorCarriles.DefinirCarriles();
        
        _gestorCarteles = new GestorCarteles(
            Content.Load<Texture2D>("sprites/publicidad"),
            Content.Load<Texture2D>("sprites/publicidad2"),
            _rng
        );
        _gestorCarteles.InicializarCarteles();
        
        // **PASO 1:** Inicializar GestorItems *primero*
        _gestorItems = new GestorItems(
            _rng,
            Content.Load<Texture2D>("Sprites/Coca"),
            _gestorCarriles.LaneApex,
            _gestorCarriles.LaneEnd
        );
        
        // **PASO 2:** Inicializar GestorEnemigos, inyectándole el GestorItems
        // La textura del enemigo se cachea directamente aquí para no forzar la recarga en ReiniciarJuego
        Texture2D texturaEnemigo = Content.Load<Texture2D>("carro/Auto2");
        _gestorEnemigos = new GestorEnemigos(
            _rng,
            texturaEnemigo,
            _gestorCarriles.LaneApex,
            _gestorCarriles.LaneEnd,
            _gestorItems // <-- Inyección de dependencia
        );
        
        // **PASO 3:** Inyectar el GestorEnemigos en el GestorItems (para la dependencia circular de spawn)
        _gestorItems.SetGestorEnemigos(_gestorEnemigos);
        
        // Inicializar estado de juego
        ReiniciarJuegoEstado();
    }
    
    // Función de cálculo de intervalo de spawn (se mantiene en Game1)
    private float RandomSpawnInterval(float playerSpeedNorm)
    {
        // LÍMITES DE TIEMPO DE APARICIÓN DINÁMES
        const float _fastIntervalMin = 0.5f;
        const float _fastIntervalMax = 1.0f;
        const float _slowIntervalMin = 1.5f;
        const float _slowIntervalMax = 2.5f;

        float currentMin = MathHelper.Lerp(_slowIntervalMin, _fastIntervalMin, playerSpeedNorm);
        float currentMax = MathHelper.Lerp(_slowIntervalMax, _fastIntervalMax, playerSpeedNorm);

        return currentMin + (float)_rng.NextDouble() * (currentMax - currentMin);
    }

    private bool TeclaPresionada(Keys key, KeyboardState actual)
    {
        return actual.IsKeyDown(key) && !tecladoAnterior.IsKeyDown(key);
    }

    protected override void Update(GameTime gameTime)
    {
		var teclado = Keyboard.GetState();
		float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

		// --- NUEVO: Gestión global de mute del motor en cualquier interfaz que NO sea el juego ---
		if (escenaActual != GameScene.Juego)
		{
			// Pedir al gestor que baje el motor (fade hacia 0) en todas las interfaces que no sean la principal.
			_gestorSonidos.ActualizarMotor(0f, dt);
		}
		// al volver a Juego el motor se reanudará normalmente (PlayMotor se llama en la rama Juego)

		if (escenaActual == GameScene.StartGame && TeclaPresionada(Keys.Escape, teclado))
            Exit();

        if (escenaActual == GameScene.Menu && TeclaPresionada(Keys.Escape, teclado))
            Exit();

        if (TeclaPresionada(Keys.Tab, teclado))
        {
            if (escenaActual == GameScene.Juego)
            {
                escenaAnterior = GameScene.Juego;
                escenaActual = GameScene.Ajustes;
                ajustesIndex = 0;
            }
            else if (escenaActual == GameScene.Ajustes && escenaAnterior == GameScene.Juego)
            {
                escenaActual = GameScene.Juego;
            }
        }

        // Update gameplay only when in Juego scene
        // - advance timers, handle player input, movement and world updates
        if (escenaActual == GameScene.Juego)
        {
            // NUEVO: incrementar temporizador de la partida SOLO mientras estás en la escena Juego
            partidaTimer += dt;

            // --- CAMBIO: sistema de dificultad por HITOS (step)
            // Cada 'stepDuration' segundos aumentamos la dificultad en 'stepIncrement' hasta 'maxExtra'.
            // Ejemplo por defecto: cada 30s +0.2, tope +1.0 -> multiplicador 1.0..2.0
            const float stepDuration = 30f;      // segundos por nivel
            const float stepIncrement = 0.2f;    // incremento por nivel (20%)
            const float maxExtra = 1.0f;         // tope extra (100% => multiplicador máximo 2.0)

            int pasos = (int)(partidaTimer / stepDuration);
            float dificultadExtra = Math.Min(maxExtra, pasos * stepIncrement);
            float dificultadMultiplicadora = 1f + dificultadExtra;
            // --- fin cambio ---

            // NUEVO: Actualizar temporizador de ralentización
            _estadoJugador.UpdateSlowDown(dt);

            // --- NUEVO: actualizar el auto y aplicar colisiones con bloques ---
            // Aseguramos que el Auto procese input/movimiento cada frame.
            _auto.Update(gameTime);
            _auto.ConstrainByBlocks(_leftBlock, _rightBlock);
            // --- fin actualización Auto ---

            // --------- ACTUALIZACIÓN DE LA VELOCIDAD (ACELERACIÓN / FRENADO) ---------
            {
                // Lectura de inputs
                bool wPresionada = teclado.IsKeyDown(Keys.W);
                bool sPresionada = teclado.IsKeyDown(Keys.S);
                bool isSlowed = _estadoJugador.SlowDownTimer > 0;

                // Definir objetivo de velocidad
                float velocidadObjetivo = wPresionada ? velocidadMax : 0f;
                if (isSlowed)
                {
                    const float slowDownFactor = 0.2f;
                    velocidadObjetivo = Math.Min(velocidadObjetivo, velocidadMax * slowDownFactor);
                }

                // Elegir tasa de suavizado según input:
                // - Acelerar normalmente -> tasa base
                // - Frenar con S -> mucho más rápida (freno fuerte)
                // - No presionar nada -> desaceleración MUCHO más lenta (coasting lento)
                float tasaSuavizado;
                if (wPresionada)
                    tasaSuavizado = suavizadoAceleracion;                 // acelerar normal
                else if (sPresionada)
                    tasaSuavizado = suavizadoAceleracion * 6f;           // frenado fuerte
                else
                    tasaSuavizado = suavizadoAceleracion * 0.2f;         // COAST: desacelera mucho más lento (antes 0.6)

                // Aplicar lerp hacia el objetivo usando la tasa elegida
                velocidadActual += (velocidadObjetivo - velocidadActual) * tasaSuavizado * dt;

                // Clamp final
                if (velocidadActual < 0f) velocidadActual = 0f;
                if (velocidadActual > velocidadMax) velocidadActual = velocidadMax;

                // Actualizar sonido del motor con la velocidad escalada (NO afectada por dificultad global)
                _gestorSonidos.ActualizarMotor(velocidadActual * (500f / velocidadMax), dt);
            }
            // --------- FIN BLOQUE VELOCIDAD ---------

            // --- NUEVO: aplicar dificultad progresiva a gestores (obstáculos/objetos)
            float velocidadParaGestores = velocidadActual * dificultadMultiplicadora;
            _gestorCarteles.Update(gameTime, velocidadParaGestores);
            _gestorItems.Update(gameTime, velocidadParaGestores, velocidadMax);
            _gestorEnemigos.Update(gameTime, velocidadParaGestores, velocidadMax, RandomSpawnInterval);
            
            // 1. Aumentar puntuación
            _estadoJugador.Score += (int)(velocidadActual * 100 * dt);
            
            // 2. Manejar invulnerabilidad y efectos de corazones
            _estadoJugador.UpdateInvulnerability(dt);
            _estadoJugador.UpdateHeartEffects(dt);
            
            // 3. Actualizar elementos del juego
            // _gestorCarteles.Update(gameTime, velocidadActual);
            // _gestorItems.Update(gameTime, velocidadActual, velocidadMax);
            // _gestorEnemigos.Update(gameTime, velocidadActual, velocidadMax, RandomSpawnInterval);
            
            // 4. Chequear colisiones con enemigos
            if (_estadoJugador.IsVulnerable() && CheckCollisionAutoEnemigos())
            {
                _estadoJugador.PerderVida();
                if (_estadoJugador.PlayerLife <= 0)
                {
                    // NUEVO: Crear explosión en la posición actual del auto
                    Vector2 explosionPos = _auto.GetPosition() + new Vector2(_auto.GetWidth() / 2f, _auto.GetHeight() / 2f);
                    _explosion = new Explosion(_explosionTexture, explosionPos);

                    // NUEVO: Reproducir sonido de explosión
                    if (_explosionSound.State == SoundState.Stopped)
                    {
                        _explosionSound.Play();
                    }

                    // NUEVO: guardar tiempo final al terminar la partida
                    partidaFinalTime = partidaTimer;
                    escenaActual = GameScene.GameOver;
                }
            }
            
            // 5. Chequear colisiones con items (Coca-Cola)
            _gestorItems.CheckCollisionAndCollect(_auto, _estadoJugador);
            
        }
        else if (escenaActual != GameScene.Ajustes || escenaAnterior != GameScene.Juego) // CAMBIO: Solo reiniciar si NO estás en Ajustes viniendo del Juego
        {
            velocidadActual = 0f;
            // Ya pedimos al gestor que baje el motor arriba, no es necesario duplicar aquí.
        }

        switch (escenaActual)
        {
            case GameScene.StartGame:
                UpdateStartGame(teclado, gameTime);
                break;

            case GameScene.Menu:
                UpdateMenu(teclado, gameTime);
                break;

            case GameScene.Juego:
                // Mantener reproducción del motor cuando estés en la escena de juego.
                _gestorSonidos.PlayMotor();
                break;

            case GameScene.Ajustes:
                // CAMBIO: Detener el motor al pausar/ajustar
                _gestorSonidos.StopMotor(); 
                UpdateAjustes(teclado);
                break;
                
            case GameScene.GameOver: 
                // CAMBIO: Detener el motor al terminar el juego
                _gestorSonidos.StopMotor(); 
                UpdateGameOver(gameTime, teclado);
                break;
        }

        UpdateMusica();

        tecladoAnterior = teclado;
        base.Update(gameTime);
    }

    // --------- GAME OVER ---------
    private void UpdateGameOver(GameTime gameTime, KeyboardState teclado)
    {
        // NUEVO: Actualizar explosión
        if (_explosion != null && _explosion.Activa)
        {
            _explosion.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
        }
        
        if (TeclaPresionada(Keys.Enter, teclado) || TeclaPresionada(Keys.Space, teclado))
        {
            ReiniciarJuegoCompleto();
            escenaActual = GameScene.Juego;
        }
        else if (TeclaPresionada(Keys.Escape, teclado))
        {
            ReiniciarJuegoCompleto();
            escenaActual = GameScene.Menu;
            escenaAnterior = GameScene.Menu;
        }

        // NUEVO: Entrada de Ratón
        MouseState raton = Mouse.GetState();
        if (ratónAnterior.LeftButton == ButtonState.Released && raton.LeftButton == ButtonState.Pressed)
        {
            Vector2 mousePos = new Vector2(raton.X, raton.Y);
            // Detectar área de botones (aproximada)
            if (mousePos.Y > 200 && mousePos.Y < 300)
            {
                ReiniciarJuegoCompleto();
                escenaActual = GameScene.Juego;
            }
        }
        ratónAnterior = raton;
    }

    private void ReiniciarJuegoCompleto()
    {
        // Reinicia todos los estados de los gestores y el jugador
        ReiniciarJuegoEstado();
        
        // Reiniciar posición del auto
        Vector2 posicionCentro = new Vector2(
            Window.ClientBounds.Width * 0.45f,
            Window.ClientBounds.Height * 0.8f
        );
        
        Texture2D texturaAuto = (_autoTextureCache ??= Content.Load<Texture2D>("Autos/GreenCar"));
        _auto = new Auto(texturaAuto, posicionCentro); // CAMBIO: ya no pasamos limitesCarretera

        // NUEVO: reiniciar temporizadores de partida
        partidaTimer = 0f;
        partidaFinalTime = 0f;
    }

    private void ReiniciarJuegoEstado()
    {
        _estadoJugador.Reiniciar();
        velocidadActual = 0f;
        _gestorEnemigos.Reiniciar();
        _gestorItems.Reiniciar();
        _explosion = null; // NUEVO: Limpiar explosión al reiniciar

        // Asegurar temporizadores limpias
        partidaTimer = 0f;
        partidaFinalTime = 0f;
    }


    private void UpdateMusica()
    {
        // CAMBIO: Usar _gestorSonidos.SetVolume()
        _gestorSonidos.SetVolume(volumen);

        if (musicaPausada)
        {
            MediaPlayer.Volume = 0f;
            musicaMenu.Volume = 0f;
            return;
        }

        if (escenaActual == GameScene.Juego)
        {
            MediaPlayer.Volume = volumen;
            musicaMenu.Volume = 0f;
        }
        else
        {
            MediaPlayer.Volume = 0f;
            musicaMenu.Volume = volumen;
        }
    }

    // --------- START GAME / MENU / AJUSTES (Sin cambios de lógica) ---------
    private void UpdateStartGame(KeyboardState teclado, GameTime gameTime)
    {
        _tituloScaleTime += (float)gameTime.ElapsedGameTime.TotalSeconds;
        float baseScale = 1.0f;
        float amplitude = 0.1f;
        _tituloScale = baseScale + amplitude * (float)Math.Sin(_tituloScaleTime * 2.5f);

        if (TeclaPresionada(Keys.Enter, teclado) || TeclaPresionada(Keys.Space, teclado))
        {
            escenaActual = GameScene.Menu;
            escenaAnterior = GameScene.Menu;
        }
    }

    private void UpdateMenu(KeyboardState teclado, GameTime gameTime)
    {
        _tituloScaleTime += (float)gameTime.ElapsedGameTime.TotalSeconds;
        float baseScale = 1.0f;
        float amplitude = 0.1f;
        _tituloScale = baseScale + amplitude * (float)Math.Sin(_tituloScaleTime * 1.5f);

        // NUEVO: Entrada de Teclado
        if (TeclaPresionada(Keys.Down, teclado))
        {
            menuIndex++;
            if (menuIndex > 2) menuIndex = 0;
        }
        else if (TeclaPresionada(Keys.Up, teclado))
        {
            menuIndex--;
            if (menuIndex < 0) menuIndex = 2;
        }

        // NUEVO: Entrada de Ratón
        MouseState raton = Mouse.GetState();
        UpdateMenuMouse(raton);

        if (TeclaPresionada(Keys.Enter, teclado) || (ratónAnterior.LeftButton == ButtonState.Released && raton.LeftButton == ButtonState.Pressed))
        {
            switch (menuIndex)
            {
                case 0:
                    ReiniciarJuegoCompleto();
                    escenaActual = GameScene.Juego;
                    break;

                case 1:
                    escenaAnterior = GameScene.Menu;
                    escenaActual = GameScene.Ajustes;
                    ajustesIndex = 0;
                    break;

                case 2:
                    Exit();
                    break;
            }
        }

        ratónAnterior = raton;
    }

    // NUEVO: Método para detectar clicks de ratón en el menú
    private void UpdateMenuMouse(MouseState raton)
    {
        Vector2 mousePos = new Vector2(raton.X, raton.Y);
        
        // Botones aproximados (JUGAR, AJUSTES, SALIR)
        Vector2[] buttonPositions = new Vector2[3];
        buttonPositions[0] = new Vector2(400, 200); // JUGAR
        buttonPositions[1] = new Vector2(400, 240); // AJUSTES
        buttonPositions[2] = new Vector2(400, 280); // SALIR
        
        const float buttonRadius = 50f;
        
        for (int i = 0; i < buttonPositions.Length; i++)
        {
            if (Vector2.Distance(mousePos, buttonPositions[i]) < buttonRadius)
            {
                menuIndex = i;
                break;
            }
        }
    }

    private void UpdateAjustes(KeyboardState teclado)
    {
        // Opciones: 0=MASTER, 1=MUSICA, 2=VOLVER MENU, 3=VOLVER JUEGO (si aplica)
        int maxIndex = (escenaAnterior == GameScene.Juego) ? 3 : 2;

        if (TeclaPresionada(Keys.Down, teclado))
        {
            ajustesIndex++;
            if (ajustesIndex > maxIndex) ajustesIndex = 0;
        }
        else if (TeclaPresionada(Keys.Up, teclado))
        {
            ajustesIndex--;
            if (ajustesIndex < 0) ajustesIndex = maxIndex;
        }

        // NUEVO: Entrada de ratón para seleccionar opción con hover
        MouseState raton = Mouse.GetState();
        UpdateAjustesMouse(raton);

        if (ajustesIndex == 0)
        {
            if (teclado.IsKeyDown(Keys.Left))
            {
                volumen -= 0.01f;
                if (volumen < 0f) volumen = 0f;
            }
            else if (teclado.IsKeyDown(Keys.Right))
            {
                volumen += 0.01f;
                if (volumen > 1f) volumen = 1f;
            }
            _gestorSonidos.SetVolume(volumen); 
        }
        else
        {
            // Para las otras opciones no hay ajuste con izquierda/derecha por ahora
        }

        // Activar la opción con ENTER o clic izquierdo
        if (TeclaPresionada(Keys.Enter, teclado) || (ratónAnterior.LeftButton == ButtonState.Released && raton.LeftButton == ButtonState.Pressed))
        {
            switch (ajustesIndex)
            {
                case 0: // master volume (no acción en Enter)
                    break;
                case 1: // toggle música
                    musicaPausada = !musicaPausada;
                    break;
                case 2: // volver al menú
                    escenaAnterior = GameScene.Menu;
                    escenaActual = GameScene.Menu;
                    menuIndex = 0;
                    break;
                case 3: // volver al juego (solo si venías del juego)
                    if (escenaAnterior == GameScene.Juego)
                        escenaActual = GameScene.Juego;
                    break;
            }
        }

        if (TeclaPresionada(Keys.Escape, teclado) && escenaAnterior == GameScene.Menu)
        {
            escenaActual = GameScene.Menu;
            menuIndex = 0;
        }

        // actualizar estado anterior del ratón
        ratónAnterior = raton;
    }

    // NUEVO: Método para detectar clicks de ratón en ajustes
    private void UpdateAjustesMouse(MouseState raton)
    {
        Vector2 mousePos = new Vector2(raton.X, raton.Y);
        int maxIndex = (escenaAnterior == GameScene.Juego) ? 3 : 2;
        
        Vector2[] optionPositions = new Vector2[4];
        optionPositions[0] = new Vector2(400, 160); // VOLUMEN (master)
        optionPositions[1] = new Vector2(400, 200); // MUSICA
        optionPositions[2] = new Vector2(400, 240); // VOLVER AL MENU
        optionPositions[3] = new Vector2(400, 280); // VOLVER AL JUEGO (si aplica)
        
        const float optionRadius = 50f;
        
        for (int i = 0; i <= maxIndex; i++)
        {
            if (Vector2.Distance(mousePos, optionPositions[i]) < optionRadius)
            {
                ajustesIndex = i;
                break;
            }
        }
    }

    // --------- DRAW ---------

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.Black);

        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);

        Texture2D fondo = Content.Load<Texture2D>("Fondo/Mapa"); 
        _spriteBatch.Draw(fondo, Vector2.Zero, Color.White);

        bool showGameplay = (escenaActual == GameScene.Juego) ||
                            (escenaActual == GameScene.Ajustes && escenaAnterior == GameScene.Juego) ||
                            (escenaActual == GameScene.GameOver);

        if (showGameplay)
        {
            _gestorCarteles.Draw(_spriteBatch);
            _gestorEnemigos.Draw(_spriteBatch);
            _gestorItems.Draw(_spriteBatch); 
            
            // Efecto de parpadeo por invulnerabilidad
            bool drawing = _estadoJugador.IsVulnerable() || (Math.Floor(_estadoJugador.InvulnerabilityTimer * 10) % 2 == 0);
            
            if (drawing)
            {
                _auto.Draw(_spriteBatch);
            }
            
            DrawLifeAndScore(gameTime);
        }

        switch (escenaActual)
        {
            case GameScene.StartGame:
                DrawStartGame();
                break;

            case GameScene.Menu:
                DrawMenu();
                break;

            case GameScene.Ajustes:
                DrawAjustes();
                break;
                
            case GameScene.GameOver: 
                DrawGameOver();
                break;
        }

        // NUEVO: HUD - Mostrar temporizador arriba-centro únicamente mientras el jugador está en gameplay activo
        bool showTimeHud = (escenaActual == GameScene.Juego) || (escenaActual == GameScene.Ajustes && escenaAnterior == GameScene.Juego);
        if (showTimeHud)
        {
            string tiempoTexto = FormatTime(partidaTimer);
            Vector2 size = _font.MeasureString(tiempoTexto);
            Vector2 pos = new Vector2((Window.ClientBounds.Width - size.X) / 2f, 10f);
            _spriteBatch.DrawString(_font, tiempoTexto, pos, Color.White);
        }

        _spriteBatch.End();
        base.Draw(gameTime);
    }
    
    // --------- DRAW SPEEDOMETER ---------
    private void DrawSpeedometer()
    {
        const float speedFactor = 250f; 
        int velocidadDisplay = (int)(Math.Max(0, velocidadActual) * speedFactor);
        
        string textoVelocidad = $"{velocidadDisplay}KM";
        Vector2 size = _font.MeasureString(textoVelocidad);
        
        // Posicionar debajo del score with more margin
        Vector2 pos = new Vector2(10, 50); // CAMBIO: Aumentado de 35 a 50
        
        _spriteBatch.DrawString(_font, textoVelocidad, pos, Color.White);
    }
    
    // --------- DRAW GAME OVER / LIFE AND SCORE ---------
    private void DrawGameOver()
	{
	    Color overlayColor = new Color(0, 0, 0, 180);
	    Rectangle screenRect = new Rectangle(0, 0, GraphicsDevice.Viewport.Width, GraphicsDevice.Viewport.Height);
	    _spriteBatch.Draw(_pixel, screenRect, overlayColor);
	    
	    // NUEVO: Dibujar explosión (si está activa)
	    if (_explosion != null && _explosion.Activa)
	    {
	        _explosion.Draw(_spriteBatch);
	    }
	    
	    // Mostrar métricas finales: SCORE y TIME
	    DrawCentered("GAME OVER", 140f, Color.Red);
	    DrawCentered($"SCORE: {_estadoJugador.Score}", 200f, Color.White);
	    DrawCentered($"TIME: {FormatTime(partidaFinalTime)}", 240f, Color.White);
	    DrawCentered("Presiona ENTER para reiniciar", 300f, Color.White);
	}

    private void DrawLifeAndScore(GameTime gameTime)
    {
        _spriteBatch.DrawString(_font, $"SCORE: {_estadoJugador.Score}", new Vector2(10, 10), Color.White);
        
        DrawSpeedometer(); // Ahora se dibuja debajo automáticamente
        
        if (_corazonTexture == null) return;

        const int _maxLife = EstadoJugador.MaxLife;
        const float scaleBase = 2.0f; 
        const float spacing = 5f; 

        float totalWidth = (_maxLife * _corazonFrameWidth * scaleBase) + ((_maxLife - 1) * spacing);
        
        float startX = Window.ClientBounds.Width - totalWidth - 10;
        float startY = 10f; 

        for (int i = 0; i < _maxLife; i++)
        {
            int frame = (i < _estadoJugador.PlayerLife) ? 0 : 1; 
            
            Rectangle sourceRect = new Rectangle(frame * _corazonFrameWidth, 0, _corazonFrameWidth, _corazonFrameHeight);
            
            Vector2 drawPos = new Vector2(startX + i * (_corazonFrameWidth * scaleBase + spacing), startY);
            
            float currentScale = scaleBase;
            float verticalOffset = 0f;
            
            // --- EFECTO DE PÉRDIDA/RECUPERACIÓN (usa el estado del jugador) ---
            float heartShakeTimer = _estadoJugador.HeartShakeTimer;
            float heartPopTimer = _estadoJugador.HeartPopTimer;
            int lostHeartIndex = _estadoJugador.LostHeartIndex;
            
            if (i == lostHeartIndex && heartShakeTimer > 0)
            {
                // EFECTO DE PÉRDIDA: Temblor horizontal
                float shakeIntensity = MathHelper.Lerp(3f, 0f, heartShakeTimer / 0.5f);
                drawPos.X += (float)_rng.NextDouble() * shakeIntensity * 2 - shakeIntensity;
                
                // Movimiento vertical del corazón perdido
                float t = heartShakeTimer / 0.5f; 
                verticalOffset = (float)Math.Sin(t * MathHelper.Pi) * -10f; 
            }
            else if (i == lostHeartIndex && heartPopTimer > 0)
            {
                // EFECTO DE RECUPERACIÓN: Pop (crece y se encoge)
                float t = heartPopTimer / 0.3f; 
                currentScale = scaleBase + (float)Math.Sin(t * MathHelper.Pi) * 0.3f; 
            }

            _spriteBatch.Draw(
                _corazonTexture,
                new Vector2(drawPos.X, drawPos.Y + verticalOffset),
                sourceRect,
                Color.White,
                0f,
                Vector2.Zero,
                currentScale,
                SpriteEffects.None,
                0f
            );
        }
    }

    private void DrawCentered(string text, float y, Color color)
    {
        Vector2 size = _font.MeasureString(text);
        float x = (Window.ClientBounds.Width - size.X) / 2f;
        _spriteBatch.DrawString(_font, text, new Vector2(x, y), color);
    }

    private void DrawStartGame()
    {
        DrawAnimatedTitle(80f);
        DrawCentered("PRESIONA ENTER", 240f, Color.White);
    }

    private void DrawAnimatedTitle(float y)
    {
        if (_tituloTexture == null)
            return;

        float maxWidth = Window.ClientBounds.Width * 0.9f;
        float baseScale = maxWidth / _tituloTexture.Width;

        float finalScale = baseScale * _tituloScale;

        Vector2 origin = new Vector2(_tituloTexture.Width / 2f, _tituloTexture.Height / 2f);

        float maxAngleRadians = MathHelper.ToRadians(5f);
        float rotation = maxAngleRadians * (float)Math.Sin(_tituloScaleTime * 1.5f);

        Vector2 drawPos = new Vector2(
            Window.ClientBounds.Width / 2f,
            y + (_tituloTexture.Height * finalScale) / 2f
        );

        _spriteBatch.Draw(
            _tituloTexture,
            drawPos,
            null,
            Color.White,
            rotation,
            origin,
            finalScale,
            SpriteEffects.None,
            0f
        );
    }

    private void DrawMenu()
    {
        DrawAnimatedTitle(40f);

        Color colorJugar   = (menuIndex == 0) ? Color.Yellow : Color.White;
        Color colorAjustes = (menuIndex == 1) ? Color.Yellow : Color.White;
        Color colorSalir   = (menuIndex == 2) ? Color.Yellow : Color.White;

        DrawCentered("JUGAR", 200f, colorJugar);
        DrawCentered("AJUSTES", 240f, colorAjustes);
        DrawCentered("SALIR", 280f, colorSalir);
    }

    private void DrawAjustes()
    {
        DrawCentered("AJUSTES", 100f, Color.White);

        int bloques = 10;
        int bloquesLlenos = (int)(volumen * bloques);
        string barra = "[";

        for (int i = 0; i < bloques; i++)
            barra += (i < bloquesLlenos) ? "=" : " ";
        barra += "]";

        int porcentaje = (int)(volumen * 100);

        Color colorVolumen = (ajustesIndex == 0) ? Color.Yellow : Color.White;
        Color colorMusica = (ajustesIndex == 1) ? Color.Yellow : Color.White;
        Color colorVolverMenu = (ajustesIndex == 2) ? Color.Yellow : Color.White;
        Color colorVolverJuego = (ajustesIndex == 3 && escenaAnterior == GameScene.Juego) ? Color.Yellow : Color.White;

        DrawCentered($"VOLUMEN {barra} {porcentaje}%", 160f, colorVolumen);

        string textoMusica = musicaPausada ? "REANUDAR MUSICA" : "PAUSAR MUSICA";
        DrawCentered(textoMusica, 200f, colorMusica);
        DrawCentered("VOLVER AL MENU PRINCIPAL", 240f, colorVolverMenu);
        if (escenaAnterior == GameScene.Juego)
            DrawCentered("VOLVER AL JUEGO", 280f, colorVolverJuego);
    }

    // --------- COLISIÓN (Lógica de Hitbox se queda en Game1 por dependencia de Texturas/Ventana) ---------

    private bool CheckCollisionAutoEnemigos()
    {
        Rectangle rectAuto = GetAutoHitbox();

        foreach (var e in _gestorEnemigos.Enemigos)
        {
            Rectangle rectEnemy = GetEnemyHitbox(e);
            if (rectAuto.Intersects(rectEnemy))
                return true;
        }

        return false;
    }

    private Rectangle GetAutoHitbox()
    {
        Vector2 pos = _auto.GetPosition();
        int ancho = (int)(_auto.GetWidth());
        int alto = (int)(_auto.GetHeight());

        // La caja de colisión del auto es exactamente el sprite en pantalla
        return new Rectangle(
            (int)pos.X,
            (int)pos.Y,
            ancho,
            alto
        );
    }

    // Nota: EnemyCar es un struct interno en GestorEnemigos, pero la función de colisión
    // debe estar aquí para usar las coordenadas de carril y la textura del gestor.
    private Rectangle GetEnemyHitbox(GestorEnemigos.EnemyCar e)
    {
        Vector2 apex = _gestorCarriles.LaneApex[e.LaneIndex];
        Vector2 end = _gestorCarriles.LaneEnd[e.LaneIndex];

        float t = MathHelper.Clamp(e.T, 0f, 1f);
        
        // Efecto de perspectiva para enemigos
        float eased = (float)Math.Pow(t, 1.5f); 

        const float minScale = 0.3f;
        const float maxScale = 2.0f;
        Texture2D texture = _gestorEnemigos.FalconTexture; 

        Vector2 pos = Vector2.Lerp(apex, end, eased);
        float scale = MathHelper.Lerp(minScale, maxScale, eased);

        // Alto y Ancho se obtienen de la textura cargada en el gestor
        int width = (int)(texture.Width * scale);
        int height = (int)(texture.Height * scale);

        return new Rectangle(
            (int)(pos.X - width / 2),
            (int)(pos.Y - height / 2),
            width,
            height
        );
    }

    // Formatea segundos a "min.sec.milis" -> ejemplo: "2.05.123"
    private string FormatTime(float seconds)
    {
        int mins = (int)(seconds / 60f);
        int secs = (int)(seconds % 60f);
        int millis = (int)((seconds - Math.Floor(seconds)) * 1000f);
        return $"{mins}.{secs:D2}.{millis:D3}";
    }
}