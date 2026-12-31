# Castle test: saveoff

2026-12-31 17:50, Unity Editor, no headset, theme Christmas, castle off.

| | What | Measured |
|---|---|---|
| pass | the test player can't die | health kept at 1000 |
| pass | the switch is off | On False |
| pass | gone on: in Storage, at its open door | Castle Door - Storage, road castle |
| pass | the door is unlocked, nothing is paid twice, the piece is still had | Unlocked, paid 0, Shield_Gear True |
| pass | the same run, the same hats on offer | bedroom.midnight,bedroom.pillows, storage.boxes |
| pass | down the hallway: the Bedroom has begun, the player is still outside it. Quit here | Castle - Bedroom, Inside, bedroom, 1.4 m before its door |
| | the save in the hallway | checkpoint CP 2.5 - BR, {"version":1,"id":"7b2805a3","route":"main","room":"Bedroom","seed":519140714,"runs":1,"variants":["storage=storage.boxes","bedroom="],"choices":["castle.road=castle","hats.bedroom=bedroom.midnight,bedroom.pillows"],"powers":[],"ranks":[],"gains":0,"dry":0,"lying":"","settled":["room.storage","castle.piece.storage"],"sweets":[],"sweetLeader":0,"pending":"","recent":[],"pieces":["Shield_Gear"],"gatePieces":0,"bonusPieces":0,"seedPower":0,"owed":[],"challenge":1,"defends":[],"wanted":0,"wantedOf":0} |
| pass | a game over: the castle is gone | Walk Tuttorial |
| pass | the next run takes the old road | MiniBR_MagicTable, road old |
| pass | and its piece opens the old green path | Clean Mini |
| pass | no errors in the console | 0 |

10 passed, 0 failed, 31 s.
