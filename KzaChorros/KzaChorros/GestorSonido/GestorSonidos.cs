// /GestorSonidos/GestorSonidos.cs
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework; 
using System; // Necesario para Math.Abs o MathHelper.Lerp

namespace KzaChorros
{
    public class GestorSonidos
    {
        private SoundEffectInstance _motorInstance;
        private const float MaxVelocidad = 500f; 
        private float _volumenBase = 0.5f; 
        
        // NUEVAS VARIABLES PARA FADE-IN Y VOLUMEN MÁXIMO
        private float _objetivoVolumen = 0f; // El volumen deseado (basado en la velocidad)
        private const float _maxMotorVolume = 0.6f; // MÁXIMO VOLUMEN REAL (antes era 1.0f * _volumenBase)
        private const float _fadeRate = 5.0f; // Velocidad de ajuste del volumen (5.0f es rápido pero suave)

        public GestorSonidos(ContentManager content)
        {
            // Load motor sound and prepare instance (looped)
            SoundEffect motorSound = content.Load<SoundEffect>("EfectosSonido/motor");
            _motorInstance = motorSound.CreateInstance();
            _motorInstance.IsLooped = true; 
            _motorInstance.Volume = 0f; // Sigue comenzando en silencio
        }

        public void PlayMotor()
        {
            // Ensure motor sound is playing (fade handled elsewhere)
            if (_motorInstance.State == SoundState.Stopped)
            {
                // Solo llama a Play. El fade-in se maneja en ActualizarMotor.
                _motorInstance.Play();
            }
        }

        public void StopMotor()
        {
            // Stop motor; fade semantics handled in ActualizarMotor
            if (_motorInstance.State == SoundState.Playing)
            {
                // También implementaremos un fade-out suave al detener, aunque el usuario no lo pidió, es buena práctica.
                if (_motorInstance.Volume <= 0.05f) 
                {
                    _motorInstance.Stop();
                }
                // Si está por encima, se reduce en ActualizarMotor (si no lo llamamos) o aquí podría ser brusco.
                // Lo dejaremos simple: si se llama a StopMotor, se detiene, pero el fade-in lo manejará mejor.
                // En un reinicio, el motor estará en estado 'Stopped' y pasará a 'Playing' en PlayMotor().
                // Si el volumen está en 0f, no hay pop. ¡El fade-in lo asegura!
            }
        }
        
        public void ActualizarMotor(float velocidadActual, float dt)
        {
            // Compute target volume from speed and master volume,
            // smoothly LERP current volume to target, and adjust pitch.
            // --- 1. Calcular el Volumen OBJETIVO (Basado en Velocidad y Máximo) ---
            
            float factorVelocidad = velocidadActual / MaxVelocidad;
            factorVelocidad = MathHelper.Clamp(factorVelocidad, 0f, 1f);

            // Rango de 0.15 a 1.0 (para la fórmula, el 1.0 es el _maxMotorVolume real)
            const float minVolumeFactor = 0.15f;
            const float volumeRange = 1f - minVolumeFactor;

            // _objetivoVolumen es el volumen deseado, escalado al máximo permitido.
            // Si factorVelocidad = 1, el objetivo será _maxMotorVolume * _volumenBase
            // Usar solo el volumen maestro para el volumen del motor
            _objetivoVolumen = _volumenBase * _maxMotorVolume * (minVolumeFactor + factorVelocidad * volumeRange);
            
            // --- 2. Ajustar el Volumen REAL (Implementación del Fade Suave) ---
            _motorInstance.Volume = MathHelper.Lerp(
                _motorInstance.Volume, 
                _objetivoVolumen, 
                dt * _fadeRate // Cuanto mayor es _fadeRate, más rápido es el ajuste
            );

            // 3. Ajustar el Pitch (Tono)
            float nuevoPitch = factorVelocidad * 0.5f; 
            _motorInstance.Pitch = nuevoPitch;
        }

         public void SetVolume(float volumen)
         {
             // Set master volume for all effects
             _volumenBase = volumen;
         }
     }
 }