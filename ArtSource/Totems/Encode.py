"""Encode the five Unity art review shots. Requires imageio-ffmpeg."""
from pathlib import Path
import subprocess, imageio_ffmpeg
ff=imageio_ffmpeg.get_ffmpeg_exe()
folder=Path("Docs/SpellVFX/Totems")
folder.mkdir(parents=True,exist_ok=True)
for idx,(name,seconds) in enumerate([("Assemble",10),("Reconnect",7),("Pursuit",13),("Running",12),("Burn",9)]):
    target=folder/(name+".mp4")
    subprocess.run([ff,'-y','-loglevel','error','-framerate','30','-i',f'Temp/Totems/{idx}_%04d.jpg',
        '-frames:v',str(seconds*30),'-vcodec','libx264','-preset','fast','-threads','5','-crf','15','-pix_fmt','yuv420p',
        '-movflags','+faststart',str(target)],check=True)
    frames,duration=imageio_ffmpeg.count_frames_and_secs(str(target))
    assert frames==seconds*30,(target,frames)
    print(target,frames,duration,flush=True)
