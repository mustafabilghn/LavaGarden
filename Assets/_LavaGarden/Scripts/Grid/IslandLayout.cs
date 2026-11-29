using UnityEngine;

namespace LavaGarden.World
{
    /// <summary>
    /// Text map of an island, read by the editor scene builder. The first row is the far (north) side.
    /// Edit the rows, then run "Lava Garden > Rebuild Island Prototype Scene".
    ///
    ///  .  open sea                    L  lava                  B  cooled basalt
    ///  G  grass                       W  water spring          T  tree on grass
    ///  U  bush on grass               R  rock on basalt        D  dead tree on basalt
    ///  P  player start (grass)        S  delivery square       C  construction plot (2 x 2)
    /// </summary>
    [CreateAssetMenu(menuName = "Lava Garden/Island Layout", fileName = "IslandLayout")]
    public sealed class IslandLayout : ScriptableObject
    {
        public int decorationSeed = 7;
        [TextArea(16, 24)] public string[] rows = new string[0];
    }
}
