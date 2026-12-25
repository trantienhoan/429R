cd /k/WORK_2026/08_04/_claude/reskin_2026-12-25; B="G:/steam/steamapps/common/Blender/blender.exe"; F="K:/Repository/429R/Tools/Art/Reskin/429_Reskin.blend"
r(){ "$B" -b --factory-startup --python part.py -- $1 $2 2>&1 | grep 'Error\|line' ; }
w1(){ r bugs spider & r bugs spider3 & r bugs roach & r bugs bee & r fam Pumpkin,Pumpkin_Evil,Pumpkin_Fat,Pumpkin_Bowling & r fam Pumpkin_Mob,Pumpkin_Boss & wait; }
w2(){ r fam Snowball,Snowball_Evil,Snowball_Fat,Snowball_Bowling,Snowball_Mob_Head & r fam Snowman_Boss & r fam Ghost_1,Ghost_2,Ghost_3,Flying_Slime,Giant_Slime,Boss_Rear_Pumpkin,Boss_Rear_Snow & r weapons Baseball_Bat,Wooden_Sword,Wooden_Shield,Tool_Hammer,Whack_Mallet,Broom,Frying_Pan & r weapons Boong_Hammer,Boong_Bone,Skull_Gun,Skull_Bullet,Bus_Boong,Flip_Flops,Flip_Flops_2 & r weapons Magic_Bow,Light_Arrow,Pillow,Elon_Boong,Range_Hammer,Snowball,Bowling_Ball & wait; }
w1; w2; FORCE=1 "$B" -b --factory-startup --python build_blend.py 2>&1 | grep '^## saved\|Error\|line'
