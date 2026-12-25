"""Check every frame for clipped edges and verify the cheek transition against the source."""
from zipfile import ZipFile
from pathlib import Path
import numpy as np
import cv2
cv2.setNumThreads(2)
report = []
with ZipFile(Path(__file__).resolve().parents[1] / 'cache/naitang.zip') as z:
    assert len(z.namelist()) == 768
    bounds = {}
    for key in sorted({p.split('/')[0] for p in z.namelist()}):
        frames = []
        for i in range(96):
            a = cv2.imdecode(np.frombuffer(z.read(f'{key}/{i}.png'),dtype=np.uint8),-1)[:,:,3]
            assert a.shape == (360,360) and a.max() == 255
            assert max(a[0].max(),a[-1].max(),a[:,0].max(),a[:,-1].max()) < 32, (key,i,'cut')
            if key == 'trans_idle_to_sleep' and 56 <= i <= 60:
                assert a[283,297] >= 240 and a[310,343] < 10, (key,i,'cheek')
            if i in (0,95):
                frames.append(a > 128)
        bounds[key] = frames
        report.append(f'{key} 96 frames RGBA, no cut edges')
def iou(a,b):
    return (a & b).sum() / (a | b).sum()
for key in ('idle','click_01','click_02','micro_idle','sleep'):
    score = iou(*bounds[key])
    assert score >= .94, (key,score)
    report.append(f'{key} first/last mask overlap {score:.4f}')
for key, start, stop in [('trans_idle_to_sleep','idle','sleep'),('trans_sleep_to_idle','sleep','idle')]:
    scores = iou(bounds[key][0],bounds[start][0]),iou(bounds[key][1],bounds[stop][0])
    assert min(scores) >= .94, (key,scores)
    report.append(f'{key} start/end anchor overlap {scores[0]:.4f}, {scores[1]:.4f}')
report.append('PASS cheek fur present at frames 56..60 with transparent background')
print('\n'.join(report))
