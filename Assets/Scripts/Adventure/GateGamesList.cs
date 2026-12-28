using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// Tells Free Play how to make the games of gates 2 and 3 (and gate 1's Knight's Arsenal), and when their cards can be pressed: their switch in Gate Games
    /// is on and their parts are there (docs/429-All-Gates-and-Runner.md, 2026-12-25).
    /// </summary>
    public static class GateGamesList
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Fill()
        {
            FreeGame.More[AdventureSettings.Kind.Arsenal] = (_ => WinterRangeSettings.I != null && WinterRangeSettings.I.arsenalSword != null && WinterRangeSettings.I.arsenalShield != null, () => new FieldArsenalGame());
            FreeGame.More[AdventureSettings.Kind.LastTower] = (_ => WinterRangeSettings.I != null && Game.Tower.TowerSettings.Offered, () => new Game.Tower.TowerGame());
            FreeGame.More[AdventureSettings.Kind.BoxingArena] = (_ => Boxing, () => new ArenaGame());
            FreeGame.More[AdventureSettings.Kind.FightClub] = (_ => Boxing, () => new FightClubGame());
            FreeGame.More[AdventureSettings.Kind.WinterValley] = (a => GateGameSettings.Gate3 && a.prefab != null, () => new WinterValleyGame());
            FreeGame.More[AdventureSettings.Kind.SnowBowling] = (a => GateGameSettings.Gate3 && a.prefab != null, () => new SnowBowlingGame());
        }

        private static bool Boxing => GateGameSettings.Gate2 && GateGameSettings.I.rivals.Length > 0;
    }
}
