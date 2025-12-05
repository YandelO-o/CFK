using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace KzaChorros.Graphics;

public class TextureRegion
{
    // === Propiedades ===
    public Texture2D Texture { get; set; }              // Textura completa (sprite sheet)
    public Rectangle SourceRectangle { get; set; }      // Región dentro de la textura

    public int Width => SourceRectangle.Width;          // Ancho del recorte
    public int Height => SourceRectangle.Height;        // Alto del recorte

    // === Constructor ===
    public TextureRegion(Texture2D texture, int x, int y, int width, int height)
    {
        Texture = texture;
        SourceRectangle = new Rectangle(x, y, width, height);
    }

    // === MÉTODOS DRAW ===

    /// <summary>
    /// Dibuja la región en la pantalla con posición y color básicos.
    /// </summary>
    public void Draw(SpriteBatch spriteBatch, Vector2 position, Color color)
    {
        Draw(spriteBatch, position, color, 0.0f, Vector2.Zero, Vector2.One, SpriteEffects.None, 0.0f);
    }

    /// <summary>
    /// Dibuja la región con control de rotación, origen, escala uniforme y efectos.
    /// </summary>
    public void Draw(SpriteBatch spriteBatch, Vector2 position, Color color,
                     float rotation, Vector2 origin, float scale,
                     SpriteEffects effects, float layerDepth)
    {
        Draw(
            spriteBatch,
            position,
            color,
            rotation,
            origin,
            new Vector2(scale, scale),   // convierte la escala flotante en Vector2 (X e Y iguales)
            effects,
            layerDepth
        );
    }

    /// <summary>
    /// Dibuja la región con control total (rotación, origen, escala por eje, efectos, capa).
    /// </summary>
    public void Draw(SpriteBatch spriteBatch, Vector2 position, Color color,
                     float rotation, Vector2 origin, Vector2 scale,
                     SpriteEffects effects, float layerDepth)
    {
        spriteBatch.Draw(
            Texture,               // textura completa
            position,              // posición en pantalla
            SourceRectangle,       // recorte de la textura
            color,                 // color (tinte)
            rotation,              // rotación en radianes
            origin,                // centro de rotación y escala
            scale,                 // escala (x, y)
            effects,               // efectos de espejo
            layerDepth             // profundidad de dibujo
        );
    }
}
