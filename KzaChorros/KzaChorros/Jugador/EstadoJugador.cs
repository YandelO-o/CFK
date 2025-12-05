using System;
using Microsoft.Xna.Framework;

namespace KzaChorros;

public class EstadoJugador
{
    public const int MaxLife = 3;
    private const float _invulnerabilityTime = 1.0f; // 1 segundo
    private const float _slowDownTime = 0.5f; // NUEVO: Tiempo de ralentización (0.5 segundos)
    
    // Player life, score and timers for effects
    public int Score { get; set; }
    public int PlayerLife { get; private set; }
    public float InvulnerabilityTimer { get; private set; }
    public float SlowDownTimer { get; private set; } // NUEVO: Temporizador de ralentización

    // Variables para efectos de corazones
    public float HeartShakeTimer { get; private set; } // Temporizador para el efecto de pérdida
    public int LostHeartIndex { get; private set; } = -1; // Índice del corazón que se perdió/recuperó
    public float HeartPopTimer { get; private set; } // Temporizador para el efecto de recuperación

    // NUEVO: Variables de explosión
    public float ExplosionTimer { get; private set; }
    public float ExplosionDuration { get; private set; } = 0.5f; // 5 frames * 0.1s = 0.5s

    public EstadoJugador()
    {
        Reiniciar();
    }

    public void Reiniciar()
    {
        // Reset player state to defaults
        Score = 0;
        PlayerLife = MaxLife;
        InvulnerabilityTimer = 0f;
        SlowDownTimer = 0f;
        HeartShakeTimer = 0f;
        HeartPopTimer = 0f;
        LostHeartIndex = -1;
        ExplosionTimer = 0f; // NUEVO
    }

    public bool IsVulnerable()
    {
        // Returns whether player can be damaged
        return InvulnerabilityTimer <= 0;
    }

    public void UpdateInvulnerability(float dt)
    {
        // Count down invulnerability timer
        if (InvulnerabilityTimer > 0)
        {
            InvulnerabilityTimer -= dt;
            if (InvulnerabilityTimer < 0)
                InvulnerabilityTimer = 0f;
        }
    }

    public void UpdateHeartEffects(float dt)
    {
        // Update heart UI timers
        if (HeartShakeTimer > 0) HeartShakeTimer -= dt;
        if (HeartPopTimer > 0) HeartPopTimer -= dt;
    }
    
    // Explosion and slowdown timers management
    // NUEVO: Método para actualizar la explosión
    public void UpdateExplosion(float dt)
    {
        if (ExplosionTimer > 0)
        {
            ExplosionTimer -= dt;
            if (ExplosionTimer < 0)
                ExplosionTimer = 0f;
        }
    }

    // NUEVO: Método para actualizar el temporizador de ralentización
    public void UpdateSlowDown(float dt)
    {
        if (SlowDownTimer > 0)
        {
            SlowDownTimer -= dt;
            if (SlowDownTimer < 0)
                SlowDownTimer = 0f;
        }
    }

    public void PerderVida()
    {
        // Reduce life, start shake/pop/explosion effects and slowdown if needed
        if (IsVulnerable())
        {
            PlayerLife--;
            
            // INICIAR EFECTO DE PÉRDIDA
            HeartShakeTimer = 0.5f; // Duración del efecto de temblor
            LostHeartIndex = PlayerLife; // El corazón perdido es el que acaba de pasar de lleno a vacío.
            
            if (PlayerLife > 0)
            {
                InvulnerabilityTimer = _invulnerabilityTime;
                SlowDownTimer = _slowDownTime; // NUEVO: Activar ralentización al perder vida
            }
            else
            {
                // NUEVO: Iniciar explosión cuando se pierden todas las vidas
                ExplosionTimer = ExplosionDuration;
            }
        }
    }
    
    public void RecuperarVida()
    {
        // Heal player and trigger pop effect
        if (PlayerLife < MaxLife)
        {
            LostHeartIndex = PlayerLife; // Índice del corazón que se recuperará
            PlayerLife = Math.Min(MaxLife, PlayerLife + 1); 
            
            // INICIAR EFECTO DE RECUPERACIÓN
            HeartPopTimer = 0.3f; // Duración del efecto de pop
        }
    }
}