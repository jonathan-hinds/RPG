"""From project root, run Blender in background on the reviewed SevenActions file
with --python-exit-code 1 -P Tools/BakeCharacterMotion.py. Then use
Tools > RPG Clone > Animation > Import seven character actions in Unity.
This only evaluates Blender data in memory. The .blend is never saved.
"""
import json
from pathlib import Path
import re
import sys
import bpy
from mathutils import Matrix, Vector

scene = bpy.context.scene
rig = bpy.data.objects['rig']
run = Path('Assets/Player/Animations/Clips/CharacterTest_Run.anim').read_text()
tracks = rig.animation_data.nla_tracks


def first_keys(channel):
    # Read the exported generic skeleton and compare its first frame to Run.
    block = run.split('m_' + channel + 'Curves:')[1].split('\n  m_')[0]
    keys = {}
    for curve in block.split('  - curve:')[1:]:
        path = curve.split('path: ')[-1].strip()
        components = curve.split('value: ')[1].split('\n')[0]
        keys[path] = [float(v) for v in re.findall(r': ([^,}]+)', components)]
    return keys


rotations, positions = first_keys('Rotation'), first_keys('Position')


def sample():
    matrices = {'root': Matrix.Identity(4)}
    result = []
    for path in rotations:
        if path == 'root':
            result.extend(positions[path] + rotations[path])
            continue
        parent, key = path.rsplit('/', 1)
        name = 'c_root_master.x' if key == 'root.x' else key
        matrix = rig.pose.bones[name].matrix.copy()
        # ARP exports these stretch bones at the proximal joint, before the twist segment.
        for limb in ('arm', 'thigh'):
            if name.startswith(limb + '_stretch.'):
                matrix.translation = rig.pose.bones[limb + '.' + name[-1]].head
        matrices[path] = matrix
        local = matrices[parent].inverted() @ matrix
        p, q = local.to_translation(), local.to_quaternion()
        result.extend((-p.x, p.y, p.z, q.x, -q.y, -q.z, q.w))
    return result


for track in tracks:
    track.is_solo = False
clips = []
# Pass -- --interactions to bake only the new death/use tracks.
interactions = '--interactions' in sys.argv
actions = ('Death', 'UseStandingStart', 'UseStandingLoop') if interactions else (
    'Walk', 'SwimIdle', 'Swim', 'SwimBackwards', 'Loot', 'SitGroundDown', 'SitGroundUp')
for name in ('Run', *actions):
    track = tracks[name]
    track.mute = False
    track.is_solo = True
    frames = int(track.strips[0].frame_end)
    data = []
    for frame in range(1, frames + 1):
        scene.frame_set(frame)
        data.extend(sample())
    track.is_solo = False
    if name == 'Run':
        for i, path in enumerate(rotations):
            start = i * 7
            error = (Vector(data[start:start+3]) - Vector(positions[path])).length
            alignment = abs(Vector(data[start+3:start+7]).dot(Vector(rotations[path])))
            if error > .0002 or alignment < .9999:
                raise ValueError('Run calibration failed for ' + path)
    else:
        clips.append(dict(name=name, frames=frames, data=data))
with open('Library/interactionMotion.json' if interactions else 'Library/motion7.json', 'w') as output:
    json.dump(dict(paths=list(rotations), clips=clips), output)

