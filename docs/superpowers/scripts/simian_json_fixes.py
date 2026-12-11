# Sửa lại json Spine Khỉ sau mỗi lần 2D xuất lại (chạy lại an toàn, sửa rồi thì bỏ qua).
# 1) Gậy mất ở các đòn: idle/move ẩn slot gay_nhu_y_fr (alpha 0); anim nào chỉ key "rgb" (không alpha)
#    thì Spine giữ alpha 0 từ anim trước → đổi timeline đó thành "rgba" alpha ff, thêm key trắng ở frame 0.
# Cách chạy: python simian_json_fixes.py
import re, sys

PATH = r'G:/Project Unity/Hero Tower/Assets/_Game/Model_Spine/Character/Divine Simian/hero_Divine_simian.json'
SLOT = 'gay_nhu_y_fr'

s = open(PATH, encoding='utf-8').read()
anims_at = s.find('"animations"')
if anims_at < 0: sys.exit('không thấy "animations"')

# timeline "rgb" của slot gậy: "gay_nhu_y_fr": {\n<tab>"rgb": [ ...keys... ]
pat = re.compile(r'("' + SLOT + r'": \{\s*)"rgb": \[(.*?)\]', re.S)
fixed = []

def fix(m):
    keys = m.group(2)
    keys = re.sub(r'"color": "([0-9a-fA-F]{6})"', r'"color": "\1ff"', keys)
    first_time = re.search(r'\{\s*"time"', keys)
    starts_at_zero = not first_time  # key đầu không có "time" = frame 0
    if not starts_at_zero:
        indent = re.match(r'(\s*)', keys).group(1)
        keys = indent + '{ "color": "ffffffff" },' + keys
    fixed.append(1)
    return m.group(1) + '"rgba": [' + keys + ']'

head, body = s[:anims_at], s[anims_at:]
body = pat.sub(fix, body)
if fixed:
    open(PATH, 'w', encoding='utf-8', newline='\n').write(head + body)
print('staff rgb->rgba: %d timeline' % len(fixed))
