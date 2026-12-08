using UnityEngine;

namespace Game.Themes
{
    /// <summary>
    /// Marks a theme's decoration (Christmas: the lights, wreaths, garlands and stockings on the kit room walls, the
    /// candy canes and the little tree on the rooftop). The theme pack switches it on with its theme and off again on
    /// Halloween; it has no collider and no logic. Room code that measures walls leaves it out (RoomKit's walls seen
    /// from above and how far a wall sinks), so a decoration never changes where a room's walls are.
    /// </summary>
    [DisallowMultipleComponent]
    public class ThemeDecor : MonoBehaviour
    {
    }
}
