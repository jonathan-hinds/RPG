"""Build matching silhouettes without bevels, buried hardware or individual steps."""
import pathlib
source=(pathlib.Path(__file__).parent/'fort.py').read_text()
exec(source[:source.index("for n in ['PitchJar'")].replace('far=False','far=True'))
for n,o in assets.items():
 B.ops.object.select_all(action='DESELECT');o.select_set(True);B.context.view_layer.objects.active=o
 B.ops.export_scene.fbx(filepath=str(out/(n+'Far.fbx')),use_selection=True,bake_space_transform=True,axis_forward='-Z',axis_up='Y',path_mode='STRIP',bake_anim=False)
