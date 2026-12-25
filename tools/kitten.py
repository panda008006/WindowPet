"""Bake WindowPet's own alpha WebM clips into the same native cache as the desktop pets."""
from pathlib import Path
import subprocess
import zipfile
import struct

root = Path(__file__).resolve().parents[1]
keys = ['idle', 'drag', 'click_01', 'click_02', 'micro_idle', 'trans_idle_to_sleep', 'sleep', 'trans_sleep_to_idle']
(root / 'cache').mkdir(exist_ok=True)
out = root / 'cache' / 'naitang.zip'
tmp = out.with_suffix('.part')
with zipfile.ZipFile(tmp, 'w', zipfile.ZIP_STORED) as archive:
    for key in keys:
        # libvpx preserves the second VP9 alpha stream. Keep all 24 frames per second.
        inputs = ['-c:v', 'libvpx-vp9', '-i', str(root / 'clips' / (key + '.webm'))]
        filters = ['-vf', 'scale=360:360:flags=lanczos,format=rgba']
        if key == 'trans_idle_to_sleep':
            # Original 1280x720 footage was framed at (210,-106) on an 826 px square.
            # Green bounce on pale cheek fur causes a hole after frame 52. Recover
            # only that region of the moving shot underneath the existing alpha.
            inputs += ['-i', str(root / 'clips' / (key + '-source.mp4'))]
            hi = 'max(r(X,Y),b(X,Y))'
            spill = f'max(0,g(X,Y)-{hi})'
            graph = (
                "[1:v]settb=1/24,setpts=N,crop=236:232:786:408,format=gbrap,"
                f"geq=r='r(X,Y)+{spill}*0.25':g='min(g(X,Y),{hi})':b='b(X,Y)+{spill}*0.22':"
                f"a='if(gte(N,52),255*clip(({hi}-90)/30,0,1)*clip((0.405*g(X,Y)-{spill})/16,0,1),0)',"
                "format=rgba,scale=103:101:flags=area,format=rgba,pad=360:360:251:224:color=black@0,format=rgba[fill];"
                "[0:v]settb=1/24,setpts=N,scale=360:360:flags=lanczos,format=rgba[pet];"
                "[fill][pet]overlay=format=rgb:shortest=1,format=rgba[out]"
            )
            filters = ['-filter_complex', graph, '-map', '[out]']
        raw = subprocess.check_output([
            'ffmpeg', '-hide_banner', '-loglevel', 'error', '-nostdin',
            *inputs, *filters, '-an', '-c:v', 'png', '-compression_level', '5',
            '-f', 'image2pipe', '-'
        ])
        start = 0
        for i in range(96):
            if raw[start:start+8] != b'\x89PNG\r\n\x1a\n' or raw[start+25] != 6:
                raise ValueError((key, i, 'missing RGBA'))
            end = start + 8
            while end < len(raw):
                length, tag = struct.unpack_from('>I4s', raw, end)
                end += length + 12
                if tag == b'IEND':
                    break
            if end > len(raw) or tag != b'IEND':
                raise ValueError((key, i, 'bad frame'))
            archive.writestr(zipfile.ZipInfo(f'{key}/{i}.png'), raw[start:end])
            start = end
        if start != len(raw):
            raise ValueError((key, 'frame count changed'))
        print(key, '96 frames', len(raw), flush=True)
tmp.replace(out)
print(out.name, out.stat().st_size)
