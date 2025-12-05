using Microsoft.Xna.Framework;

namespace KzaChorros;

public class GestorCarriles
{
    private const int CantidadCarriles = 5;
    public Vector2[] LaneApex { get; } = new Vector2[CantidadCarriles];
    public Vector2[] LaneEnd { get; } = new Vector2[CantidadCarriles];

    public void DefinirCarriles()
    {
        // APEX de la carretera (punto común arriba)
        Vector2 apexBase = new Vector2(400f, 240f);

        // Zona de carretera abajo: entre x = 200 y x = 600
        const float xMin = 200f;
        const float xMax = 600f;
        const float yBottom = 520f; // Sale fuera de vista

        // 5 carriles espaciados
        float step = (xMax - xMin) / (CantidadCarriles - 1);

        for (int i = 0; i < CantidadCarriles; i++)
        {
            float xLane = xMin + step * i;
            LaneApex[i] = apexBase;
            LaneEnd[i] = new Vector2(xLane, yBottom);
        }
    }
}