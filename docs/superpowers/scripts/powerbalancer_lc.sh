#!/bin/bash
# usage: lc.sh <Check|Apply> <rootPath> <edits> <outname>
P="G:/Project Unity/Hero Tower"
SP="${SP:-$TEMP}"  # thư mục ghi file kết quả
timeout 180 unity recompile --format json --project-path "$P" 2>&1 | grep '"code": "CS' -A3 | grep message | head -5
timeout 120 unity status --until-ready --project-path "$P" >/dev/null 2>&1
if [ "$1" = "Check" ]; then
  CODE="return HeroTower.Editor.PowerBalancer.ZZ_LevelCheck.Check(@\"$2\", @\"$3\", @\"$SP/$4.txt\");"
elif [ "$1" = "Tune" ]; then
  CODE="return HeroTower.Editor.PowerBalancer.ZZ_LevelCheck.Tune(@\"$2\", @\"$3\", @\"$SP/$4.txt\");"
else
  CODE="return HeroTower.Editor.PowerBalancer.ZZ_LevelCheck.Apply(@\"$2\", @\"$3\");"
fi
J=$(timeout 60 unity command eval "$CODE" --detach --project-path "$P" 2>&1 | tail -1 | awk '{print $2}')
timeout 590 unity job wait $J --project-path "$P" 2>&1 | tail -1
[ "$1" != "Apply" ] && cat "$SP/$4.txt"
