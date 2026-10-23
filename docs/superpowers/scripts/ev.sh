#!/bin/bash
# usage: ev.sh "<C# expression returning object>"
P="G:/Project Unity/Hero Tower"
timeout 180 unity recompile --format json --project-path "$P" 2>&1 | grep '"message"' | head -5
timeout 120 unity status --until-ready --project-path "$P" >/dev/null 2>&1
J=$(timeout 60 unity command eval "return $1;" --detach --project-path "$P" 2>&1 | tail -1 | awk '{print $2}')
timeout 590 unity job wait $J --project-path "$P" 2>&1 | tail -1
