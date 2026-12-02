#!/usr/bin/env node
// WebGL 빌드의 로딩 성능/스모크 테스트 (헤드리스 Chrome + CDP, 외부 의존성 없음, Node 22+).
//
// 사용법:
//   node Tools/measure-load.mjs <url> [--net=4g|3g|none] [--cpu=4] [--smoke] [--out=<dir>]
//   예) node Tools/measure-load.mjs https://imsunghoon-com2us.github.io/ilsum/ --net=4g --cpu=4 --smoke
//
// 출력: 로딩 완료까지 걸린 시간, 전송 바이트(파일별), 콘솔 오류/예외 수. 캐시는 매번 비활성화한다.
// --smoke: 시작 버튼 터치 → 이동 → 공격 후 스크린샷을 저장하고, 예외가 있으면 종료 코드 1.
// 환경변수 CHROME 으로 Chrome 경로를 바꿀 수 있다. 로컬 서버 필요 시: (cd Builds/WebGL && python3 -m http.server 8765)
import { spawn } from 'node:child_process';
import { mkdirSync, rmSync, writeFileSync, mkdtempSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

const args = process.argv.slice(2);
const url = args.find((a) => !a.startsWith('--')) || 'http://localhost:8765/';
const opt = (k, d) => (args.find((a) => a.startsWith(`--${k}=`)) || `--${k}=${d}`).split('=')[1];
const net = opt('net', 'none'), cpu = Number(opt('cpu', '1')), smoke = args.includes('--smoke');
const out = opt('out', mkdtempSync(join(tmpdir(), 'ilsum-measure-')));
const CHROME = process.env.CHROME || '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome';
const PORT = 9333;

// 네트워크 프리셋: latency(ms), 다운로드(bytes/s)
const NET = { '4g': { l: 150, d: (1.6 * 1024 * 1024) / 8 }, '3g': { l: 300, d: (0.4 * 1024 * 1024) / 8 } };

const profile = join(out, 'profile');
rmSync(profile, { recursive: true, force: true });
mkdirSync(profile, { recursive: true });
const chrome = spawn(CHROME, [
  '--headless=new', '--no-sandbox', '--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader',
  '--ignore-gpu-blocklist', '--hide-scrollbars', '--mute-audio', '--autoplay-policy=no-user-gesture-required',
  `--remote-debugging-port=${PORT}`, `--user-data-dir=${profile}`, '--window-size=390,844', 'about:blank',
], { stdio: 'ignore' });

const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
let page;
for (let i = 0; i < 60 && !page; i++) {
  try { page = (await (await fetch(`http://127.0.0.1:${PORT}/json`)).json()).find((t) => t.type === 'page'); } catch {}
  if (!page) await sleep(200);
}
if (!page) { console.error('Chrome 에 연결하지 못했습니다.'); chrome.kill(); process.exit(2); }

const ws = new WebSocket(page.webSocketDebuggerUrl);
await new Promise((r) => (ws.onopen = r));
let id = 0; const pending = new Map();
const logs = [], errors = [], files = new Map();
ws.onmessage = (m) => {
  const d = JSON.parse(m.data);
  if (d.id && pending.has(d.id)) { pending.get(d.id)(d); pending.delete(d.id); return; }
  if (d.method === 'Runtime.consoleAPICalled') {
    const text = d.params.args.map((a) => a.value ?? a.description ?? '').join(' ');
    logs.push(text);
    if (d.params.type === 'error') errors.push(text);
  } else if (d.method === 'Runtime.exceptionThrown') {
    errors.push('EXCEPTION ' + (d.params.exceptionDetails.exception?.description ?? d.params.exceptionDetails.text));
  } else if (d.method === 'Network.responseReceived') {
    files.set(d.params.requestId, { url: d.params.response.url, status: d.params.response.status, bytes: 0 });
  } else if (d.method === 'Network.loadingFinished') {
    const f = files.get(d.params.requestId); if (f) f.bytes = d.params.encodedDataLength;
  }
};
const send = (method, params = {}) => new Promise((r) => { const i = ++id; pending.set(i, r); ws.send(JSON.stringify({ id: i, method, params })); });
const evalJs = async (e) => (await send('Runtime.evaluate', { expression: e, returnByValue: true })).result?.result?.value;
const shot = async (name) => { const r = await send('Page.captureScreenshot', { format: 'png' }); writeFileSync(join(out, name + '.png'), Buffer.from(r.result.data, 'base64')); };
const touch = (type, pts) => send('Input.dispatchTouchEvent', { type, touchPoints: pts.map(([x, y], i) => ({ x, y, id: i + 1 })) });

await send('Page.enable'); await send('Runtime.enable'); await send('Network.enable');
await send('Network.setCacheDisabled', { cacheDisabled: true });
await send('Emulation.setDeviceMetricsOverride', { width: 390, height: 844, deviceScaleFactor: 2, mobile: true });
await send('Emulation.setTouchEmulationEnabled', { enabled: true });
if (NET[net]) await send('Network.emulateNetworkConditions', { offline: false, latency: NET[net].l, downloadThroughput: NET[net].d, uploadThroughput: NET[net].d });
if (cpu > 1) await send('Emulation.setCPUThrottlingRate', { rate: cpu });

const t0 = Date.now();
await send('Page.navigate', { url });
let loaded = false;
while (Date.now() - t0 < 600000) {
  if (await evalJs("(()=>{const l=document.getElementById('loading');return !!l&&l.style.display==='none'})()")) { loaded = true; break; }
  await sleep(500);
}
const loadSec = (Date.now() - t0) / 1000;
await sleep(2000);
await shot('title');

if (smoke && loaded) {
  await touch('touchStart', [[195, 556]]); await sleep(60); await touch('touchEnd', []);
  await sleep(1500);
  await touch('touchStart', [[90, 600]]); await touch('touchMove', [[130, 570]]); await sleep(2500);
  for (let i = 0; i < 3; i++) { await touch('touchStart', [[300, 450]]); await sleep(60); await touch('touchEnd', []); await sleep(120); }
  await sleep(300);
  await shot('play');
}

const total = [...files.values()].reduce((s, f) => s + f.bytes, 0);
console.log(JSON.stringify({ url, net, cpu, loaded, loadSeconds: +loadSec.toFixed(1), totalMB: +(total / 1048576).toFixed(2),
  files: [...files.values()].filter((f) => f.bytes > 20000).map((f) => ({ file: f.url.split('/').pop(), status: f.status, MB: +(f.bytes / 1048576).toFixed(2) })),
  errorCount: errors.length, errors: errors.slice(0, 5), out }, null, 2));
ws.close(); chrome.kill();
process.exit(loaded && errors.length === 0 ? 0 : 1);
