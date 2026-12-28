// Run manually with node tests/video-sampling.cjs [path to unpacked ui/app.js].
// Simulate the millisecond frame timestamps and microsecond seeks observed in Chromium.
const fs = require('node:fs')
const vm = require('node:vm')
const assert = require('node:assert/strict')
const path = require('node:path')
const { test } = require('node:test')
const file = process.argv[2] || path.join(__dirname, '../ui/app.js')
const src = fs.readFileSync(file, 'utf8')
const from = src.indexOf('function waitForVideo(')
const to = src.indexOf('function bytes(', from)
assert.ok(from >= 0 && to > from)

async function sample(duration, rate) {
  const listeners = new Map(), seeks = [], painted = []
  let time = 0
  const emit = name => queueMicrotask(() => listeners.get(name)())
  const media = {
    duration, videoWidth:240, videoHeight:160,
    addEventListener(k, f) { listeners.set(k, f) },
    removeEventListener(k) { listeners.delete(k) },
    set src(value) { emit('loadeddata') },
    get currentTime() { return time },
    set currentTime(t) {
      assert.ok(t > 0 && t < duration)
      seeks.push(t)
      time = Math.floor(t * 1e6) / 1e6
      emit('seeked')
    },
    removeAttribute() {}, load() {}
  }
  function drawImage() {
    let i = 0
    while (Math.round(1000 * (i+1) / rate) <= time * 1000) i++
    painted.push(i)
  }
  const extract = vm.runInNewContext(src.slice(from, to) + ';extractVideoFrames', {
    document:{createElement:tag=>tag==='video'?media:{getContext:()=>({drawImage})}},
    URL:{createObjectURL:()=> 'blob:test',revokeObjectURL(){}},setTimeout,clearTimeout
  })
  const result = await extract({size:100})
  assert.equal(listeners.size,0)
  assert.equal(seeks.length,painted.length-1)
  assert.equal(painted[0],0)
  assert.equal(result.canvases.length,painted.length)
  return painted
}

for (const [rate,seconds,count] of [[12,2,24],[12,4,48],[24,2,24],[30,4,48],[24,6,48],[24,9,48]]) {
  test(rate+' fps, '+seconds+'s keeps output order, timing and first frame', async () => {
    assert.deepEqual(await sample(seconds, rate),
      Array.from({length:count},(_,i)=>Math.floor(i * Math.min(6,seconds) * rate/count)))
  })
}
