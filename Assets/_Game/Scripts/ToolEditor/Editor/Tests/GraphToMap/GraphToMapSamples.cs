namespace HeroTower.Tests.GraphToMap
{
    public static class GraphToMapSamples
    {
        public const string Level81 = @"level 81
theme 1
start 100
floors 3          # số tầng tối đa, bỏ trống = tự chọn

# id    loại     số     [@ x,y]   (x,y = toạ độ trên sơ đồ, không bắt buộc)
S       start           @ 0,4
B1      buff     5      @ 1,1
M1      reward   12     @ 2,1
E2      enemy    15     @ 3,1
E1      enemy    9      @ 1,4
X1_2    trap     4      @ 2,4
X2_2    enemy    17     @ 3,4
X2_3    range    20     @ 4,2
X1_1    range    10     @ 1,7
X2_1    buff     5      @ 2,7
X3_1    range    17     @ 3,7
X3_2    trap     6      @ 4,6
BOSS    boss     28     @ 5,4  !     # ""!"" = ghim, không được dời

# đường nối (vô hướng)
S-B1 S-E1 S-X1_1 S-X2_1 S-X3_1
B1-M1 M1-E2 E1-E2 E2-BOSS
X1_1-X2_1 X2_1-X3_1 X1_1-X1_2 X1_2-X2_2 X2_1-X2_2
X2_2-X2_3 X2_2-BOSS X2_3-BOSS X3_1-X3_2 X3_2-BOSS
";
    }
}
