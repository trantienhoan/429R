pm.Resume();
Game.Saving.PlayerBoosts.TryGetHealth(out float hp0); dom.SetData("clover_hp0", hp0);
Game.Saving.PlayerBoosts.HealToShare(0.12f); hud.Poke();
Game.Saving.PlayerBoosts.TryGetHealth(out float hp1);
return "health " + hp0 + " -> " + hp1 + " (12%) " + State();
