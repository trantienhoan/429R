BL="G:/steam/steamapps/common/Blender/blender.exe"
"$BL" -b --factory-startup --python model.py 2>&1 | grep '^##\|Error\|line' ; "$BL" -b --factory-startup --python view.py 2>&1 | grep 'Error\|line'; python sheet.py v a b c d
