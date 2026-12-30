"""A separate study of the gate hanging with its rail. The in-game piece is built into the gate."""
import pathlib
script=(pathlib.Path(__file__).parent/'fort.py').read_text()
exec(script[:script.index('def houses():')])
start('Hanging')
flag(0,0,6.5,2.9)
end()
assets[name].hide_render=True
exec(script[script.index('scene.world='):script.index('B.data.objects.remove(floor')])
